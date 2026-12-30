// Céu da Lua: preto de verdade, estrelas de tamanhos e cores diferentes, a faixa da Via Láctea, o Sol com halo e, de vez em
// quando, uma estrela cadente.
Shader "Gasoline/SpaceSky"
{
    Properties
    {
        _Top ("Vazio", Color) = (0.006,0.008,0.024,1) _Mid ("Névoa da faixa", Color) = (0.22,0.16,0.42,1) _Horizon ("Miolo da faixa", Color) = (0.85,0.55,0.50,1)
        _Noise ("Ruído", 2D) = "gray" {}
        _SunDir ("Direção do sol", Vector) = (0,1,0,0)
        _Band ("Eixo da faixa", Vector) = (0.42,0.62,0.66,0)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Top, _Mid, _Horizon; sampler2D _Noise; float4 _SunDir, _Band;
            struct v2f { float4 pos:SV_POSITION; float3 d:TEXCOORD0; };
            v2f vert (float4 v:POSITION) { v2f o; o.pos = UnityObjectToClipPos(v); o.d = v.xyz; return o; }
            float3 rnd (float3 p) { p = frac(p * float3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yxz + 33.33); return frac((p.xxy + p.yxx) * p.zyx); }
            half3 stars (float3 d, float n, half many)
            {
                float3 p = d * n, id = floor(p), h = rnd(id); float3 q = normalize(id + 0.25 + h * 0.5);
                half r = length(d - q) * n, on = step(1 - many, h.z), size = 0.05 + 0.16 * h.x * h.x;
                return lerp(half3(0.65, 0.8, 1), half3(1, 0.82, 0.62), h.y) * on * smoothstep(size, 0, r) * (0.75 + 0.25 * sin(_Time.y * (1 + h.x * 4) + h.y * 40));
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.d), b = normalize(_Band.xyz); half off = dot(d, b);
                half n = tex2D(_Noise, d.xy * 0.42 + d.z * 0.21).r * 0.6 + tex2D(_Noise, d.zy * 1.3 + d.x * 0.6).g * 0.4;
                half band = exp(-off * off * 13) , core = exp(-pow(off + (n - 0.5) * 0.16, 2) * 70);
                half3 c = _Top.rgb + _Mid.rgb * band * (0.10 + 0.8 * saturate(n * 1.9 - 0.62)) + _Horizon.rgb * core * saturate(n * 2.2 - 0.85) * 0.55;
                c += stars(d, 38, 0.05 + 0.05 * band) * 1.5 + stars(d, 90, 0.06 + 0.20 * band) * 1.1;
                half s = saturate(dot(d, normalize(_SunDir.xyz)));
                c += half3(1, 0.96, 0.88) * (smoothstep(0.99955, 0.9998, s) * 4 + pow(s, 900) * 0.9 + pow(s, 40) * 0.10);
                // estrela cadente: um risco a cada 7 s, em lugares diferentes
                float k = floor(_Time.y / 7), u = frac(_Time.y / 7) * 9; float3 h = rnd(float3(k, k + 7, k + 13)), a = normalize(float3(h.x * 2 - 1, 0.35 + h.y * 0.4, h.z * 2 - 1)), g = normalize(cross(a, float3(0.2, 1, 0.1)) - a * 0 + float3(0, -0.35, 0));
                float3 e = d - a; float x = dot(e, g), y = length(e - g * x); c += half3(0.8, 0.95, 1) * step(u, 1) * smoothstep(0.0035, 0, y) * smoothstep(u * 0.5 - 0.22, u * 0.5, x) * step(x, u * 0.5) * (1 - u);
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
}
