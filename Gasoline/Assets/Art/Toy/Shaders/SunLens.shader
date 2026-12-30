// Lente suja contra o sol: raios saindo do sol na tela, clarão e a poeira do vidro que só aparece na contraluz.
// O vértice já vem em coordenada de tela; a posição do sol sai da câmera que estiver desenhando. _Vis = quanto do sol chega ali (SunLens.cs).
Shader "Gasoline/SunLens"
{
    Properties
    {
        _Dirt ("Sujeira da lente", 2D) = "black" {}
        _Noise ("Ruído", 2D) = "gray" {}
        _Color ("Cor da luz", Color) = (1,0.82,0.52,1)
        _Sun ("Direção do sol", Vector) = (0,1,0,0)
        _Rays ("Raios", Range(0,2)) = 0.8
        _Glow ("Clarão", Range(0,2)) = 0.6
        _Dust ("Poeira", Range(0,2)) = 0.8
        _Vis ("Sol visível", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Overlay-10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One OneMinusSrcColor ZWrite Off ZTest Always Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _Dirt, _Noise; fixed4 _Color; float4 _Sun; half _Rays, _Glow, _Dust, _Vis;
            struct v2f { float4 pos:SV_POSITION; float2 d:TEXCOORD0; float2 uv:TEXCOORD1; half k:TEXCOORD2; };
            v2f vert (float4 v:POSITION)
            {
                v2f o; float aspect = _ScreenParams.x / _ScreenParams.y;
                float3 s = normalize(_Sun.xyz); half facing = dot(-UNITY_MATRIX_V[2].xyz, s);
                float4 c = mul(UNITY_MATRIX_VP, float4(_WorldSpaceCameraPos + s * 500, 1));
                float2 p = clamp(c.xy / max(c.w, 0.01), -2.2, 2.2);
                o.k = _Vis * smoothstep(0.25, 0.85, facing);
                // fora de cena vira um ponto: não gasta nada quando a câmera está de costas
                o.pos = o.k > 0.01 ? float4(v.xy, UNITY_NEAR_CLIP_VALUE, 1) : float4(2, 2, 2, 1);
                o.d = (v.xy - p) * float2(aspect, 1) * 0.5; o.uv = v.xy * float2(aspect, 1) * 0.5 + 0.5;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float r = length(i.d), a = atan2(i.d.y, i.d.x) * 0.1591549, t = _Time.y;
                half n = tex2Dlod(_Noise, float4(a * 2, t * 0.006, 0, 0)).r, m = tex2Dlod(_Noise, float4(a * 5 + 0.3, 0.4 - t * 0.009, 0, 0)).r;
                half ray = smoothstep(0.42, 0.85, n * 0.6 + m * 0.5) * exp(-r * 1.5) * saturate(r * 5);
                half glow = exp(-r * 4.2) + exp(-r * 1.3) * 0.22;
                half dust = tex2D(_Dirt, i.uv).r * (exp(-r * 1.7) + 0.05);
                half3 c = _Color.rgb * (ray * _Rays + glow * _Glow + dust * _Dust) * i.k;
                return fixed4(saturate(c), 1);
            }
            ENDCG
        }
    }
}
