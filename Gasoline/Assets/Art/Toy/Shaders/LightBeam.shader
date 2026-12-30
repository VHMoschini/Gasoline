// Facho de luz no ar (sol entre as casas, luz da superfície no fundo do mar): fita que gira para a câmera em volta do próprio eixo.
// uv.x = -1..1 na largura, uv.y = 0 embaixo e 1 em cima; uv2 = largura e fase; normal = eixo.
Shader "Gasoline/LightBeam"
{
    Properties
    {
        _Color ("Cor", Color) = (1,0.8,0.5,1)
        _Power ("Força", Range(0,1)) = 0.25
        _Speed ("Velocidade do balanço", Float) = 0.4
        _Reach ("Some a esta distância", Float) = 260
    }
    SubShader
    {
        Tags { "Queue"="Transparent+20" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One OneMinusSrcColor ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color; half _Power, _Speed; float _Reach;
            struct appdata { float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; float2 u2:TEXCOORD1; };
            struct v2f { float4 pos:SV_POSITION; half2 uv:TEXCOORD0; half k:TEXCOORD1; half ph:TEXCOORD2; };
            v2f vert (appdata v)
            {
                v2f o; float3 w = mul(unity_ObjectToWorld, v.vertex).xyz, e = _WorldSpaceCameraPos - w;
                float3 side = normalize(cross(v.normal, e) + 1e-4); float far = length(e);
                o.k = _Power * saturate((far - 5) / 22) * saturate(1.6 - far / _Reach) * (0.72 + 0.28 * sin(_Time.y * _Speed + v.u2.y));
                w += side * v.uv.x * v.u2.x * (0.6 + 0.4 * (1 - v.uv.y));
                o.pos = mul(UNITY_MATRIX_VP, float4(w, 1)); o.uv = v.uv; o.ph = v.u2.y; return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                half x = 1 - abs(i.uv.x), t = _Time.y * _Speed;
                half streak = 0.65 + 0.2 * sin(i.uv.x * 9 + i.ph * 3 + t) + 0.15 * sin(i.uv.x * 21 - i.ph - t * 1.6);
                half a = x * x * (3 - 2 * x) * streak * smoothstep(0, 0.35, i.uv.y) * smoothstep(1, 0.7, i.uv.y);
                return fixed4(_Color.rgb * a * i.k, 1);
            }
            ENDCG
        }
    }
}
