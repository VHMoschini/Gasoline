// Alvo no chão que vai enchendo até a pancada, e o facho de luz em cima dele (_Beam = 1) para ser visto de longe.
// uv = -1..1 no alvo; no facho uv.y = altura (0 no chão, 1 em cima).
Shader "Gasoline/DangerRing"
{
    Properties
    {
        _Color ("Cor mirando", Color) = (1, 0.62, 0.10, 1)
        _Hot ("Cor travado", Color) = (1, 0.12, 0.06, 1)
        _Fill ("Quanto encheu", Range(0,1)) = 0.5
        _Lock ("Travado", Range(0,1)) = 0
        _Beam ("Facho", Float) = 0
        _Glow ("Brilho", Float) = 1.5
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-10" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off Cull Off Offset -3, -3
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half4 _Color, _Hot; half _Fill, _Lock, _Beam, _Glow;
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            v2f vert (float4 v:POSITION, float2 uv:TEXCOORD0) { v2f o; o.pos = UnityObjectToClipPos(v); o.uv = uv; return o; }
            half4 frag (v2f i) : SV_Target
            {
                half blink = lerp(1, 0.72 + 0.28 * sin(_Time.y * 34), _Lock);
                half3 c = lerp(_Color.rgb, _Hot.rgb, _Lock) * _Glow;
                if (_Beam > 0.5) { half h = 1 - i.uv.y; return half4(c, h * h * lerp(0.30, 0.5, _Lock) * blink); }
                half r = length(i.uv), w = max(fwidth(r), 0.012);
                half edge = smoothstep(0.86 - w, 0.86, r) * (1 - smoothstep(1 - w, 1, r));
                half disc = 1 - smoothstep(_Fill * 0.86 - w, _Fill * 0.86, r);
                half back = 1 - smoothstep(0.86 - w, 0.86, r);
                half a = saturate(edge + disc * 0.72 * blink + back * 0.20);
                return half4(c + edge * 0.35, a);
            }
            ENDCG
        }
    }
}
