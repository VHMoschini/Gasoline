// Peças da cozinha e da serra: cor de vértice (sem textura), uma passada. Cor já vem com a oclusão assada;
// alfa = quanto do sol chega. uv.x = brilho especular (_Gloss) ou balanço do vento (_Wind); uv.y = luz própria.
Shader "Gasoline/ToyKit"
{
    Properties
    {
        _Color ("Tinta", Color) = (1,1,1,1)
        _Gloss ("Brilho (usa uv.x)", Range(0,2)) = 1
        _Wind ("Vento (usa uv.x)", Range(0,2)) = 0
        _Rim ("Contorno de céu", Range(0,1)) = 0.2
        _Snow ("Neve nas faces de cima", Range(0,1)) = 0
        _Hop ("Pulo da torcida (m, usa uv2.x)", Range(0,4)) = 0
        _SnowColor ("Cor da neve", Color) = (0.95,0.98,1,1)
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
            #include "UnityCG.cginc"
            fixed4 _Color, _SnowColor; half _Rim, _Wind, _Gloss, _Snow, _Hop; fixed4 _LightColor0;
            struct appdata { float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; float2 u2:TEXCOORD1; fixed4 color:COLOR; };
            struct v2f { float4 pos:SV_POSITION; half4 lit:TEXCOORD0; half3 n:TEXCOORD1; half3 h:TEXCOORD2; UNITY_FOG_COORDS(3) };
            v2f vert (appdata v)
            {
                v2f o;
                float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
                float ph = dot(w.xz, float2(0.11, 0.17));
                w.xz += float2(sin(_Time.y * 1.3 + ph), cos(_Time.y * 1.05 + ph * 1.3)) * v.uv.x * _Wind * 0.5;
                w.y += abs(sin(_Time.y * (4.2 + v.u2.x * 1.7) + v.u2.x * 40)) * _Hop;
                o.pos = mul(UNITY_MATRIX_VP, float4(w, 1));
                half3 n = UnityObjectToWorldNormal(v.normal);
                half d = dot(n, _WorldSpaceLightPos0.xyz) * 0.5 + 0.5;
                half up = n.y * 0.5 + 0.5;
                half3 amb = UNITY_LIGHTMODEL_AMBIENT.rgb * lerp(half3(0.98, 0.84, 0.76), half3(1.02, 1.08, 1.14), up);
                half3 view = normalize(_WorldSpaceCameraPos - w);
                half rim = pow(1 - saturate(abs(dot(n, view))), 3) * _Rim * up;
                half shade = dot(v.color.rgb, 0.5) * 0.4 + 0.6;
                half3 c = lerp(v.color.rgb * _Color.rgb, _SnowColor.rgb * shade, smoothstep(0.45, 0.75, n.y) * _Snow * (1 - saturate(v.uv.y)));
                half3 r = c * (amb + _LightColor0.rgb * d * d * v.color.a) + rim * unity_FogColor.rgb;
                o.lit = half4(lerp(r, c * 1.25, saturate(v.uv.y)), v.uv.x * _Gloss * (0.25 + 0.75 * v.color.a) * (1 - saturate(v.uv.y)));
                o.n = n; o.h = normalize(view + _WorldSpaceLightPos0.xyz);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                half s = saturate(dot(normalize(i.n), normalize(i.h)));
                s *= s; s *= s; s *= s; s *= s; s *= s;
                fixed4 c = fixed4(i.lit.rgb + _LightColor0.rgb * s * i.lit.a * 0.55, 1);
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }
    }
    Fallback "VertexLit"
}
