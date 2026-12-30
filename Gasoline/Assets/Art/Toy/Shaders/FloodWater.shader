// Enchente: água transparente que mostra o que está embaixo. uv.x do vértice = altura do chão ali, então a cor, a espuma da
// beirada e a transparência seguem a profundidade enquanto a lâmina sobe. Correnteza e ondas vêm do NV_Noise; _FloodWake
// são os carros dentro d'água (x, z, tamanho, força).
Shader "Gasoline/FloodWater"
{
    Properties
    {
        _Noise ("Ruído", 2D) = "gray" {}
        _Shallow ("Raso", Color) = (0.42,0.52,0.47,1)
        _Deep ("Fundo", Color) = (0.13,0.24,0.25,1)
        _SkyLow ("Reflexo do horizonte", Color) = (0.62,0.69,0.75,1)
        _SkyHigh ("Reflexo do alto", Color) = (0.36,0.43,0.52,1)
        _Foam ("Espuma", Color) = (0.93,0.97,0.96,1)
        _Flow ("Correnteza (x, z, velocidade)", Vector) = (-1,0,6,0)
        _Rain ("Pingos", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-20" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            sampler2D _Noise; fixed4 _Shallow, _Deep, _SkyLow, _SkyHigh, _Foam; float4 _Flow; half _Rain; float4 _FloodWake[8];
            struct v2f { float4 pos:SV_POSITION; float4 w:TEXCOORD0; UNITY_FOG_COORDS(1) };
            v2f vert (float4 v:POSITION, float2 uv:TEXCOORD0)
            {
                v2f o; float3 w = mul(unity_ObjectToWorld, v).xyz; float t = _Time.y;
                w.y += (sin(w.x * 0.21 + t * 2.1) + sin(w.z * 0.27 - t * 1.6 + w.x * 0.08)) * 0.07 * saturate(w.y - uv.x);
                o.pos = mul(UNITY_MATRIX_VP, float4(w, 1)); o.w = float4(w, uv.x); UNITY_TRANSFER_FOG(o, o.pos); return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float t = _Time.y; float3 e = _WorldSpaceCameraPos - i.w.xyz; float far = length(e); half3 v = e / far;
                float2 f = _Flow.xy, p = i.w.xz, q = float2(dot(p, f), dot(p, float2(-f.y, f.x)));
                fixed4 a = tex2D(_Noise, float2(q.x * 0.030 - t * _Flow.z * 0.030, q.y * 0.075));
                fixed4 b = tex2D(_Noise, float2(q.x * 0.071 - t * _Flow.z * 0.050, q.y * 0.110 + t * 0.03) + a.rg * 0.10);
                half depth = i.w.y - i.w.w, wake = 0; half2 push = 0;
                for (int k = 0; k < 8; k++)
                {
                    float2 d = p - _FloodWake[k].xy; half r = length(d), s = _FloodWake[k].w * saturate(1 - r / max(0.1, _FloodWake[k].z));
                    wake = max(wake, s * (0.55 + 0.45 * sin(r * 3.2 - t * 13))); push += d / max(0.2, r) * s * 0.5;
                }
                half2 n2 = (half2(a.g + b.r, a.r + b.g) - 1) * 0.42 + push * (b.a - 0.2);
                half ring = 0;
                if (far < 60)
                {
                    float2 c = p * 1.25, id = floor(c); half2 h = frac(sin(float2(dot(id, float2(12.98, 78.23)), dot(id, float2(39.34, 11.13)))) * 4375.5);
                    half life = frac(t * 1.5 + h.x), r = length(frac(c) - 0.3 - h * 0.4);
                    ring = smoothstep(0.06, 0, abs(r - life * 0.36)) * (1 - life) * step(0.45, h.y) * _Rain * saturate(1.4 - far / 45);
                }
                half3 n = normalize(half3(n2.x, 1, n2.y)); half nv = saturate(dot(n, v)), fr = pow(1 - nv, 3);
                half3 sky = lerp(_SkyLow.rgb, _SkyHigh.rgb, saturate(reflect(-v, n).y * 1.5));
                half3 col = lerp(_Shallow.rgb, _Deep.rgb, saturate(depth * 0.85));
                col = lerp(col, sky, saturate(0.16 + fr * 0.75));
                col += smoothstep(0.62, 0.95, a.g * 0.5 + b.g * 0.5) * 0.16 * _SkyLow.rgb;
                half shore = smoothstep(0.42, 0.05, depth - (b.g - 0.5) * 0.5) * (0.55 + 0.45 * b.a);
                half streak = smoothstep(0.66, 0.80, a.r * 0.55 + b.g * 0.45) * (0.35 + 0.65 * smoothstep(0.55, 0.15, b.b));
                half foam = saturate(max(max(shore, streak * 0.85), wake * smoothstep(0.15, 0.55, b.g + wake * 0.5)) + ring * 0.6);
                col = lerp(col, _Foam.rgb, foam);
                fixed4 r4 = fixed4(col, saturate(depth * 7) * max(lerp(0.70, 0.94, saturate(depth * 0.8 + fr)), foam));
                UNITY_APPLY_FOG(i.fogCoord, r4);
                return r4;
            }
            ENDCG
        }
    }
}
