// Cópia do ToyRoad para os mapas novos: o alfa da textura marca o que tem luz própria (0 = aceso), na força de _Glow.
// Pista, zebra e muro numa textura só. Cor do vértice = luz ambiente assada (rgb) e sol (alfa).
// Recebe a sombra dos carros em tempo real. _Map (opcional) = sombra assada vista de cima, para a serra.
Shader "Gasoline/ToyRoadNovo"
{
    Properties
    {
        _MainTex ("Textura", 2D) = "white" {}
        _Map ("Mapa de cima (R = céu, G = sol)", 2D) = "white" {}
        _Rect ("x0, z0, 1/largura, 1/comprimento", Vector) = (0,0,0.001,0.001)
        _Gloss ("Brilho", Range(0,2)) = 0.6
        _Glow ("Luz própria", Range(0,2)) = 0
        _Sheen ("Reflexo do céu", Range(0,1)) = 0.35
        _Noise ("Ruído (R largo, G médio, B células, A grão)", 2D) = "gray" {}
        _Dust ("Pó, areia ou desgaste (a = quanto)", Color) = (0.4,0.38,0.36,0.3)
        _Macro ("Variação larga", Range(0,1)) = 0.35
        _Cell ("Rachaduras", Range(0,1)) = 0.3
        [Toggle(_CAUSTICS)] _UseCaustics ("Fundo do mar", Float) = 0
        _Caustic ("Força da malha de luz", Range(0,2)) = 0.8
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma shader_feature_local _CAUSTICS
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"
            sampler2D _MainTex, _Map, _Noise; fixed4 _Dust; half _Macro, _Cell, _NovoWet; float4 _Rect; half _Gloss, _Sheen, _Glow, _Caustic;
            struct appdata { float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct v2f { float4 pos:SV_POSITION; float4 uv:TEXCOORD0; half4 col:TEXCOORD1; half4 n:TEXCOORD2; float3 view:TEXCOORD3; UNITY_FOG_COORDS(4) SHADOW_COORDS(5) };
            v2f vert (appdata v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex);
                float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.uv = float4(v.uv, (w.xz - _Rect.xy) * _Rect.zw);
                o.col = v.color;
                half3 n = UnityObjectToWorldNormal(v.normal);
                o.n = half4(n, saturate(dot(n, _WorldSpaceLightPos0.xyz) * 0.75 + 0.25));
                o.view = _WorldSpaceCameraPos - w;
                UNITY_TRANSFER_FOG(o, o.pos); TRANSFER_SHADOW(o); return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 t4 = tex2D(_MainTex, i.uv.xy); fixed3 t = t4.rgb;
                // ruído pela posição no mundo: a textura repete a cada 12 m, isto não
                float2 wp = (_WorldSpaceCameraPos - i.view).xz; fixed4 a = tex2D(_Noise, wp * 0.055), g = tex2D(_Noise, wp * 0.0093 + 0.31);
                half near = saturate(1.1 - length(i.view) * 0.01), asph = step(i.uv.x, 0.5);
                half side = asph * smoothstep(0.14, 0.24, abs(i.uv.x - 0.25)), dull = saturate(t4.a * 2 - 1) ;
                half dust = smoothstep(0.52, 0.80, g.r * 0.55 + a.g * 0.45 + side * 0.22) * _Dust.a * dull;
                t = lerp(t, _Dust.rgb, dust);
                t *= 1 + ((g.g - 0.5) * _Macro + (a.a - 0.5) * 0.22 * near) * dull;
                t *= 1 - (1 - smoothstep(0.015, 0.07, a.b)) * smoothstep(0.5, 0.75, g.g) * _Cell * asph * dull;
                half pool = _NovoWet * smoothstep(0.46, 0.60, g.r * 0.5 + a.r * 0.5) * asph; t *= 1 - _NovoWet * 0.34;
                fixed2 m = tex2D(_Map, i.uv.zw).rg;
                half sun = m.g * i.col.a * SHADOW_ATTENUATION(i);
                #ifdef _CAUSTICS
                    half2 bend = (g.rg - 0.5) * 0.22; float tm = _Time.y;
                    half e1 = tex2D(_Noise, wp * 0.0125 + bend + float2(tm * 0.011, tm * 0.006)).b, e2 = tex2D(_Noise, wp * 0.0100 - bend + float2(-tm * 0.008, tm * 0.010) + 0.41).b;
                    half ca = 1 - saturate(min(e1, e2) * 2.2 + abs(e1 - e2) * 0.9); ca *= ca; ca *= ca; sun *= 0.82 + ca * _Caustic * 3.2 * saturate(1.3 - length(i.view) * 0.006);
                #endif
                half3 v = normalize(i.view), n = normalize(i.n.xyz);
                half3 c = t * (UNITY_LIGHTMODEL_AMBIENT.rgb * 1.05 * i.col.rgb * m.r + _LightColor0.rgb * i.n.w * sun);
                half s = saturate(dot(n, normalize(v + _WorldSpaceLightPos0.xyz))); s *= s; s *= s; s *= s; s *= s; s *= s;
                half f = 1 - saturate(dot(n, v)); f *= f; f *= f;
                c += _LightColor0.rgb * s * (_Gloss + _NovoWet * 0.8) * sun + unity_FogColor.rgb * lerp(f * (_Sheen + _NovoWet * 0.5), 0.34 + 0.6 * f, pool) * i.col.g * m.r;
                c = lerp(c, t * 1.1, saturate((1 - t4.a) * _Glow));
                fixed4 o = fixed4(c, 1);
                UNITY_APPLY_FOG(i.fogCoord, o); return o;
            }
            ENDCG
        }
    }
    Fallback "VertexLit"
}
