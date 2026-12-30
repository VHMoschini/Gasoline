// Cometa: casca de rocha com fendas de lava que pulsam (ruído por três lados, no espaço da peça) e o nariz em brasa
// virado para onde ele voa (_Dir, no mundo).
Shader "Gasoline/Comet"
{
    Properties
    {
        _Noise ("Ruído", 2D) = "gray" {}
        _Scale ("Repetições por metro", Float) = 0.055
        _Lava ("Lava", Color) = (1,0.36,0.08,1) _Core ("Miolo da fenda", Color) = (1,0.88,0.42,1)
        _Dir ("Para onde voa", Vector) = (0,-1,0,0)
        _Heat ("Brasa do nariz", Range(0,2)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _Noise; float _Scale; fixed4 _Lava, _Core, _LightColor0; float4 _Dir; half _Heat;
            struct appdata { float4 vertex:POSITION; float3 normal:NORMAL; fixed4 color:COLOR; };
            struct v2f { float4 pos:SV_POSITION; float3 o:TEXCOORD0; float3 w:TEXCOORD1; half3 n:TEXCOORD2; half3 on:TEXCOORD3; fixed4 c:TEXCOORD4; };
            v2f vert (appdata v) { v2f o; o.o = v.vertex.xyz; o.w = mul(unity_ObjectToWorld, v.vertex).xyz; o.pos = mul(UNITY_MATRIX_VP, float4(o.w, 1)); o.n = UnityObjectToWorldNormal(v.normal); o.on = v.normal; o.c = v.color; return o; }
            fixed4 frag (v2f i) : SV_Target
            {
                half3 b = abs(normalize(i.on)); b *= b; b /= b.x + b.y + b.z; float3 p = i.o * _Scale;
                half4 g = tex2D(_Noise, p.zy) * b.x + tex2D(_Noise, p.xz) * b.y + tex2D(_Noise, p.xy) * b.z;
                half3 n = normalize(i.n), v = normalize(_WorldSpaceCameraPos - i.w);
                half nose = saturate(dot(n, normalize(_Dir.xyz)) * 0.5 + 0.5); nose = nose * nose * _Heat;
                half gap = g.b + (g.g - 0.5) * 0.12 - nose * 0.10, crack = 1 - smoothstep(0.10, 0.30, gap), core = 1 - smoothstep(0.03, 0.14, gap), beat = 0.82 + 0.18 * sin(_Time.y * 5 + g.r * 14);
                half d = dot(n, _WorldSpaceLightPos0.xyz) * 0.5 + 0.5;
                half3 c = i.c.rgb * (0.55 + 0.9 * g.a) * (UNITY_LIGHTMODEL_AMBIENT.rgb * 0.8 + _LightColor0.rgb * d * d);
                c = lerp(c, _Lava.rgb * beat * 1.25, crack); c = lerp(c, _Core.rgb * 1.5, core * beat);
                half f = 1 - saturate(dot(n, v)); c += _Lava.rgb * (nose * (0.30 + 0.9 * f) + f * f * 0.35);
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
}
