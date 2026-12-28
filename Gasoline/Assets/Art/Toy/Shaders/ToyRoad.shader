// Pista, zebra e muro numa textura só. Cor do vértice = luz ambiente assada (rgb) e sol (alfa).
// Recebe a sombra dos carros em tempo real. _Map (opcional) = sombra assada vista de cima, para a serra.
Shader "Gasoline/ToyRoad"
{
    Properties
    {
        _MainTex ("Textura", 2D) = "white" {}
        _Map ("Mapa de cima (R = céu, G = sol)", 2D) = "white" {}
        _Rect ("x0, z0, 1/largura, 1/comprimento", Vector) = (0,0,0.001,0.001)
        _Gloss ("Brilho", Range(0,2)) = 0.6
        _Sheen ("Reflexo do céu", Range(0,1)) = 0.35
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
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"
            sampler2D _MainTex, _Map; float4 _Rect; half _Gloss, _Sheen;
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
                fixed3 t = tex2D(_MainTex, i.uv.xy).rgb;
                fixed2 m = tex2D(_Map, i.uv.zw).rg;
                half sun = m.g * i.col.a * SHADOW_ATTENUATION(i);
                half3 v = normalize(i.view), n = normalize(i.n.xyz);
                half3 c = t * (UNITY_LIGHTMODEL_AMBIENT.rgb * 1.05 * i.col.rgb * m.r + _LightColor0.rgb * i.n.w * sun);
                half s = saturate(dot(n, normalize(v + _WorldSpaceLightPos0.xyz))); s *= s; s *= s; s *= s; s *= s; s *= s;
                half f = 1 - saturate(dot(n, v)); f *= f; f *= f;
                c += _LightColor0.rgb * s * _Gloss * sun + unity_FogColor.rgb * f * _Sheen * i.col.g * m.r;
                fixed4 o = fixed4(c, 1);
                UNITY_APPLY_FOG(i.fogCoord, o); return o;
            }
            ENDCG
        }
    }
    Fallback "VertexLit"
}
