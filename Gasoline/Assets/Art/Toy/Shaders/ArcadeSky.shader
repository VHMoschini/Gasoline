// Fliperama escuro em volta da máquina: penumbra roxa e luzes desfocadas de outras máquinas, que acendem e apagam devagar.
Shader "Gasoline/ArcadeSky"
{
    Properties { _Top ("Topo", Color) = (0.04,0.02,0.10,1) _Mid ("Meio", Color) = (0.20,0.06,0.32,1) _Horizon ("Clarão", Color) = (0.62,0.14,0.46,1) _Bokeh ("Luzes", Range(0,1)) = 0.5 }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Top, _Mid, _Horizon; half _Bokeh;
            struct v2f { float4 pos:SV_POSITION; float3 d:TEXCOORD0; };
            v2f vert (float4 v:POSITION) { v2f o; o.pos = UnityObjectToClipPos(v); o.d = v.xyz; return o; }
            float3 rnd (float2 p) { float3 q = frac(p.xyx * float3(0.1031, 0.1030, 0.0973)); q += dot(q, q.yxz + 33.33); return frac((q.xxy + q.yzz) * q.zyx); }
            half3 layer (float2 uv, float cells, float t)
            {
                float2 p = uv * cells, id = floor(p); id.x = fmod(id.x + cells * 4, cells * 4); float3 h = rnd(id + cells); float2 q = frac(p) - 0.5 - (h.xy - 0.5) * 0.45;
                half r = 0.13 + 0.14 * h.z, d = length(q), a = smoothstep(r, r * 0.86, d) * (0.55 + 0.45 * smoothstep(r * 0.4, r, d)) * step(0.45, h.y);
                half3 c = saturate(abs(frac(h.x + float3(0, 0.67, 0.33)) * 6 - 3) - 1); c = lerp(c, half3(1, 0.75, 0.45), 0.35);
                return c * a * (0.35 + 0.65 * (0.5 + 0.5 * sin(t * (0.5 + h.z) + h.x * 40)));
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.d); half h = saturate(d.y);
                half3 c = lerp(_Horizon.rgb, _Mid.rgb, smoothstep(0, 0.2, h)); c = lerp(c, _Top.rgb, smoothstep(0.12, 0.65, h));
                float2 uv = float2(atan2(d.x, d.z) / 6.2832 * 4 + 4, d.y * 1.6 + 2);
                half band = smoothstep(-0.02, 0.05, d.y) * smoothstep(0.62, 0.10, d.y);
                c += (layer(uv, 6, _Time.y) * 0.75 + layer(uv + 0.37, 11, _Time.y * 1.3) * 0.5) * band * _Bokeh;
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
}
