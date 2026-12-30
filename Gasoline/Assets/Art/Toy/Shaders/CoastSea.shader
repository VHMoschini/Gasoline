// Mar da Riviera: turquesa no raso, azul no fundo, céu refletido, trilha de sol cintilando e espuma na beira.
// cor do vértice: r = distância da terra / 80 m, com 9 m de folga (0 = 9 m para dentro da praia).
Shader "Gasoline/CoastSea"
{
    Properties
    {
        _Shallow ("Raso", Color) = (0.32,0.80,0.76,1)
        _Mid ("Meio", Color) = (0.06,0.52,0.66,1)
        _Deep ("Fundo", Color) = (0.03,0.27,0.47,1)
        _SkyLow ("Céu no horizonte", Color) = (1,0.86,0.68,1)
        _SkyHigh ("Céu de cima", Color) = (0.42,0.68,0.88,1)
        _Glint ("Trilha de sol", Range(0,3)) = 1.4
        _Noise ("Ruído", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+2" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            sampler2D _Noise; fixed4 _Shallow, _Mid, _Deep, _SkyLow, _SkyHigh, _LightColor0; half _Glint;
            struct v2f { float4 pos:SV_POSITION; float3 w:TEXCOORD0; half land:TEXCOORD1; UNITY_FOG_COORDS(2) };
            v2f vert (float4 v:POSITION, fixed4 c:COLOR) { v2f o; o.w = mul(unity_ObjectToWorld, v).xyz; o.pos = mul(UNITY_MATRIX_VP, float4(o.w, 1)); o.land = c.r; UNITY_TRANSFER_FOG(o, o.pos); return o; }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 e = _WorldSpaceCameraPos - i.w; float far = length(e); half3 v = e / far; float t = _Time.y; float2 p = i.w.xz;
                half4 a = tex2D(_Noise, p * 0.021 + float2(t * 0.012, t * 0.008)), b = tex2D(_Noise, p * 0.053 + float2(-t * 0.017, t * 0.013) + a.rg * 0.05), g = tex2D(_Noise, p * 0.0031);
                half calm = saturate(1.05 - far / 420);
                a = lerp(half4(0.5,0.5,0.5,0.5), a, 0.25 + 0.75 * calm); b = lerp(half4(0.5,0.5,0.5,0.5), b, calm);   // longe o desenho some: não aparece a repetição
                half2 s = ((a.rg - 0.5) * 0.7 + (b.gr - 0.5) * 0.9) * (0.10 + 0.26 * calm);
                half3 n = normalize(half3(s.x, 1, s.y));
                half d = i.land * 80 - 9 + (g.r - 0.5) * 16;
                half3 c = lerp(_Shallow.rgb, _Mid.rgb, smoothstep(2, 24, d)); c = lerp(c, _Deep.rgb, smoothstep(26, 70, d));
                c *= 0.88 + 0.35 * (a.g + b.r - 0.75 + (g.g - 0.5) * 0.8);
                half nv = saturate(dot(n, v)), f = 1 - nv; f = 0.04 + 0.82 * f * f * f * f;
                half3 r = reflect(-v, n);
                c = lerp(c, lerp(_SkyLow.rgb, _SkyHigh.rgb, smoothstep(0, 0.42, abs(r.y))), f);
                half h = saturate(dot(r, _WorldSpaceLightPos0.xyz)), h8 = h * h; h8 *= h8; h8 *= h8;
                half sharp = h8 * h8 * h8 * h8;
                c += _LightColor0.rgb * _Glint * (sharp * 0.75 + h8 * smoothstep(0.60, 0.78, b.a * 0.55 + a.b * 0.5) * 0.45);
                // espuma: duas línguas que chegam na beira e o rendado
                half wave = frac(d * 0.11 + t * 0.10 + a.r * 0.5), foam = smoothstep(0.70, 0.95, wave) * smoothstep(0.35, 0.6, b.g + a.b * 0.3) * smoothstep(16, 2, d) * 0.8;
                foam = max(foam, smoothstep(-2.5, -6, i.land * 80 - 9 + b.r * 3 + sin(t * 0.7) * 1.2) * 0.75);
                c = lerp(c, half3(0.98, 0.98, 0.95), saturate(foam) * 0.85 * calm);
                fixed4 o = fixed4(c, 1); UNITY_APPLY_FOG(i.fogCoord, o); return o;
            }
            ENDCG
        }
    }
}
