// Céu de dia desenhado; _IslandAsh (global, 0..1) escurece para o céu de cinza da erupção.
Shader "Gasoline/IslandSky"
{
    Properties
    {
        _Top ("Topo", Color) = (0.10,0.42,0.86,1)
        _Mid ("Meio", Color) = (0.35,0.74,0.97,1)
        _Horizon ("Horizonte", Color) = (0.80,0.94,0.97,1)
        _AshTop ("Cinza topo", Color) = (0.24,0.13,0.20,1)
        _AshHorizon ("Cinza horizonte", Color) = (0.95,0.50,0.28,1)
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
            #include "UnityCG.cginc"
            fixed4 _Top, _Mid, _Horizon, _AshTop, _AshHorizon; float4 _SunDir; half _IslandAsh;
            struct v2f { float4 pos:SV_POSITION; float3 d:TEXCOORD0; };
            v2f vert (float4 v:POSITION) { v2f o; o.pos = UnityObjectToClipPos(v); o.d = v.xyz; return o; }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.d);
                half h = saturate(d.y);
                half3 c = lerp(_Horizon.rgb, _Mid.rgb, smoothstep(0, 0.20, h));
                c = lerp(c, _Top.rgb, smoothstep(0.12, 0.75, h));
                half s = saturate(dot(d, normalize(_SunDir.xyz)));
                c += half3(1, 0.93, 0.7) * (smoothstep(0.9975, 0.9985, s) + pow(s, 40) * 0.30);
                half3 a = lerp(_AshHorizon.rgb, _AshTop.rgb, smoothstep(0, 0.42, h));
                a += half3(0.9, 0.35, 0.1) * pow(s, 14) * 0.25;
                return fixed4(lerp(c, a, _IslandAsh), 1);
            }
            ENDCG
        }
    }
}
