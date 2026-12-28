// Brilho dos letreiros, placas e postes. Tudo numa malha por célula, aditivo, sem textura.
//  uv0 = canto (-1..1); uv1.x = raio, uv1.y = tipo (0 halo preso na placa, 1 ponto que vira rastro);
//  uv1.zw = miolo cheio do halo (0..1). Tipo 2 = facho de luz no ar: normal = eixo, uv1 = raio no fim,
//  2, raio na origem, comprimento; é um cartão que gira no eixo para encarar a câmera. O rastro estica o ponto na direção em que ele passou
//  pela tela: _GasStreak (mundo, m) = velocidade da câmera x tempo de exposição, vem do CityGlow.
Shader "Gasoline/NeonGlow"
{
    Properties
    {
        _Halo ("Força do halo", Range(0,2)) = 0.6
        _Point ("Força do ponto/rastro", Range(0,3)) = 1.5
        _Shaft ("Força do facho", Range(0,1)) = 0.5
        _Far ("Some a partir de (m)", Float) = 190
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-10" "IgnoreProjector"="True" }
        Blend One One
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            half _Halo, _Point, _Shaft, _GasShaftOff; float _Far; float4 _GasStreak;
            struct appdata { float4 vertex:POSITION; float3 normal:NORMAL; fixed4 color:COLOR; float2 uv:TEXCOORD0; float4 d:TEXCOORD1; };
            struct v2f { float4 pos:SV_POSITION; half3 col:COLOR0; half4 uv:TEXCOORD0; half fill:TEXCOORD1; half3 beam:TEXCOORD2; };
            v2f vert (appdata v)
            {
                v2f o;
                float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
                float3 toCam = _WorldSpaceCameraPos - w;
                float dist = length(toCam);
                float4 p;
                half k;
                half2 core = v.d.zw;
                half3 beam = 0;
                if (v.d.y > 1.5)
                {
                    // todos os vértices usam o meio do facho para distância e força: o cartão não deforma
                    float3 mid = w + v.normal * v.d.w * 0.5;
                    toCam = _WorldSpaceCameraPos - mid;
                    dist = length(toCam);
                    float3 dir = toCam / dist;
                    float3 side = cross(v.normal, dir);
                    float sl = max(length(side), 1e-3);
                    float2 flat = v.normal.xz;
                    float fl = length(flat);
                    half front = fl > 0.1 ? abs(dot(flat / fl, dir.xz)) : 1;   // letreiro visto de lado: facho estreito
                    float t = v.uv.y * 0.5 + 0.5;
                    float rad = lerp(v.d.z, v.d.x, t) * lerp(0.4, 1, front);
                    p = mul(UNITY_MATRIX_VP, float4(w + v.normal * v.d.w * t + side / sl * v.uv.x * rad, 1));
                    k = _Shaft * (1 - _GasShaftOff) * smoothstep(0.25, 0.7, sl) * lerp(0.5, 1, front);
                    beam = half3(v.uv.x * rad, rad, t);
                    core = 0;
                }
                else if (v.d.y < 0.5)
                {
                    p = mul(UNITY_MATRIX_VP, float4(w, 1));
                    k = _Halo * saturate(dot(v.normal, toCam / dist) * 3.0);
                }
                else
                {
                    float3 a = mul(UNITY_MATRIX_V, float4(w, 1)).xyz;
                    a *= 1 - min(0.35, 1.2 / dist);                       // sai da frente da própria placa
                    float3 b = a + mul((float3x3)UNITY_MATRIX_V, _GasStreak.xyz);
                    float za = max(-a.z, 0.3), zb = max(-b.z, 0.3);
                    float2 pa = a.xy / za, pb = b.xy / zb;
                    float2 dir = pb - pa;
                    float len = length(dir);
                    float rad = v.d.x / za;
                    float2 ax = len > 1e-4 ? dir / len : float2(1, 0);
                    float2 ay = float2(-ax.y, ax.x);
                    len = min(len, 0.55);
                    // esticado fica mais fino e mais longo, como luz numa foto de longa exposição
                    float st = saturate(len / max(rad * 2.5, 1e-4));
                    float thin = lerp(1, 0.42, st);
                    float2 q = pa + ax * (v.uv.x > 0 ? len + rad * thin : -rad * thin) + ay * v.uv.y * rad * thin;
                    p = mul(UNITY_MATRIX_P, float4(q * za, -za, 1));
                    core = half2(len / max(len + 2 * rad * thin, 1e-4), 0);
                    k = a.z > -0.4 ? 0 : _Point * lerp(0.55, 1, st);
                }
                k *= saturate((_Far - dist) / (_Far * 0.4)) * saturate((dist - 3.5) / 7);
                #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
                    UNITY_CALC_FOG_FACTOR_RAW(dist);
                    k *= lerp(0.35, 1, saturate(unityFogFactor));
                #endif
                if (k < 0.004) p = float4(2, 2, 2, 1);                    // descartado antes do raster
                o.pos = p;
                o.col = v.color.rgb * k;
                o.uv = half4(v.uv, core);
                o.beam = beam;
                o.fill = v.d.y < 0.5 ? 0.16 : 1;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                if (i.beam.y > 0.001)
                {
                    half x = i.beam.x / i.beam.y, side = saturate(1 - x * x), down = saturate(1 - i.beam.z);   // sem saturate a borda dá NaN, e o bloom HDR espalha
                    return fixed4(i.col * side * side * down * sqrt(down) * saturate(i.beam.z * 14 + 0.25), 1);
                }
                half2 q = max(abs(i.uv.xy) - i.uv.zw, 0) / (1 - i.uv.zw);
                half e = length(q), f = saturate(1 - e);
                // por cima da própria placa o halo é fraco: o preto continua preto e a letra legível
                return fixed4(i.col * f * f * lerp(i.fill, 1, saturate(e * 6)), 1);
            }
            ENDCG
        }
    }
}
