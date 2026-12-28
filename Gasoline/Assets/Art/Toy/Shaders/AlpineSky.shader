// Céu de serra: degradê, sol e duas cordilheiras desenhadas por conta, sem malha nem textura.
Shader "Gasoline/AlpineSky"
{
    Properties
    {
        _Top ("Topo", Color) = (0.16,0.44,0.86,1)
        _Mid ("Meio", Color) = (0.45,0.74,0.97,1)
        _Horizon ("Horizonte (igual à névoa)", Color) = (0.80,0.89,0.98,1)
        _Snow ("Neve ao sol", Color) = (1,0.98,0.94,1)
        _Rock ("Face na sombra", Color) = (0.52,0.66,0.88,1)
        _SunDir ("Direção do sol", Vector) = (0.4,0.6,-0.5,0)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            fixed4 _Top, _Mid, _Horizon, _Snow, _Rock; float4 _SunDir;
            struct v2f { float4 pos:SV_POSITION; float3 d:TEXCOORD0; };
            v2f vert (float4 v:POSITION) { v2f o; o.pos = UnityObjectToClipPos(v); o.d = v.xyz; return o; }
            float tri(float x) { return abs(frac(x) * 2 - 1); }
            // x = altura da crista; y = lado da face (0..1)
            float2 ridge(float a, float f, float s)
            {
                float p = a * f + s, h = tri(p) * 0.55 + tri(p * 2.7 + 0.31) * 0.27 + tri(p * 6.1 + 0.7) * 0.11 + tri(p * 14.3) * 0.05;
                return float2(h, step(0.5, frac(p * 2.7 + 0.31)) * 0.6 + step(0.5, frac(p * 6.1 + 0.7)) * 0.4);
            }
            half3 range(half3 c, float a, float y, float f, float s, float base, float amp, half haze)
            {
                float2 r = ridge(a, f, s); float top = base + r.x * amp, e = fwidth(y) + 0.0006;
                float jag = tri(a * f * 19 + s) * 0.022 + tri(a * f * 43) * 0.012;
                half3 m = lerp(_Rock.rgb, _Snow.rgb, r.y);
                m = lerp(m * half3(0.70, 0.78, 0.92), m, smoothstep(0, 0.004, y - top * 0.55 - jag));
                m = lerp(_Horizon.rgb, m, (1 - haze) * smoothstep(-0.01, 0.13, y));
                return lerp(c, m, smoothstep(e, -e, y - top));
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.d); half h = saturate(d.y);
                half3 c = lerp(_Horizon.rgb, _Mid.rgb, smoothstep(0, 0.26, h));
                c = lerp(c, _Top.rgb, smoothstep(0.18, 0.8, h));
                half s = saturate(dot(d, normalize(_SunDir.xyz)));
                c += half3(1, 0.9, 0.7) * (smoothstep(0.9970, 0.9985, s) + pow(s, 30) * 0.28);
                float a = atan2(d.x, d.z) / 6.2831853;
                c = range(c, a, d.y, 9, 0.13, 0.05, 0.21, 0.55);
                c = range(c, a, d.y, 13, 0.41, 0.00, 0.17, 0.25);
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
}
