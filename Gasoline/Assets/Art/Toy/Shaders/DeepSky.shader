// Céu visto do fundo: o azul do nevoeiro no horizonte e, lá em cima, a superfície da água com a luz passando por ela.
Shader "Gasoline/DeepSky"
{
    Properties
    {
        _Top ("Superfície", Color) = (0.62,0.95,0.98,1)
        _Mid ("Meio", Color) = (0.16,0.60,0.74,1)
        _Horizon ("Fundo", Color) = (0.08,0.42,0.56,1)
        _SunDir ("Direção da luz", Vector) = (0.2,1,0.1,0)
        _Noise ("Ruído", 2D) = "gray" {}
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
            #include "UnityCG.cginc"
            fixed4 _Top, _Mid, _Horizon; float4 _SunDir; sampler2D _Noise;
            struct v2f { float4 pos:SV_POSITION; float3 d:TEXCOORD0; };
            v2f vert (float4 v:POSITION) { v2f o; o.pos = UnityObjectToClipPos(v); o.d = v.xyz; return o; }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.d); half h = saturate(d.y); float t = _Time.y;
                half3 c = lerp(_Horizon.rgb, _Mid.rgb, smoothstep(0.02, 0.45, h));
                float2 p = d.xz / max(d.y, 0.08) * 0.16; half2 b = tex2D(_Noise, p * 0.35 + t * 0.006).rg - 0.5;
                half e1 = tex2D(_Noise, p * 0.8 + b * 0.3 + float2(t * 0.013, 0)).b, e2 = tex2D(_Noise, p * 0.62 - b * 0.3 - float2(0, t * 0.011)).b;
                half net = 1 - saturate(min(e1, e2) * 2.4 + abs(e1 - e2) * 0.8); net *= net;
                half up = smoothstep(0.16, 0.75, h), s = saturate(dot(d, normalize(_SunDir.xyz)));
                c = lerp(c, _Top.rgb, up * (0.35 + 0.65 * net) * 0.8 + pow(s, 10) * 0.55 + pow(s, 60) * 0.5);
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
}
