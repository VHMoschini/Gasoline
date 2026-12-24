Shader "Gasoline/NightSky"
{
    Properties
    {
        _Top ("Topo", Color) = (0.02,0.03,0.09,1)
        _Mid ("Meio", Color) = (0.12,0.07,0.25,1)
        _Horizon ("Clarão da cidade", Color) = (0.55,0.22,0.45,1)
        _MoonDir ("Direção da lua", Vector) = (-0.6,0.35,0.6,0)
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
            fixed4 _Top, _Mid, _Horizon; float4 _MoonDir;
            struct v2f { float4 pos:SV_POSITION; float3 d:TEXCOORD0; };
            v2f vert (float4 v:POSITION) { v2f o; o.pos = UnityObjectToClipPos(v); o.d = v.xyz; return o; }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.d);
                half h = saturate(d.y);
                half3 c = lerp(_Horizon.rgb, _Mid.rgb, smoothstep(0, 0.22, h));
                c = lerp(c, _Top.rgb, smoothstep(0.15, 0.7, h));
                float3 g = floor(d * 160);
                half s = frac(sin(dot(g, float3(12.9898, 78.233, 37.719))) * 43758.5453);
                c += step(0.9985, s) * smoothstep(0.12, 0.4, h) * 0.6;
                half m = dot(d, normalize(_MoonDir.xyz));
                c = lerp(c, half3(1.0, 0.95, 0.85), smoothstep(0.9984, 0.9988, m));
                c += half3(0.5, 0.35, 0.6) * pow(saturate(m), 60) * 0.45;
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
}
