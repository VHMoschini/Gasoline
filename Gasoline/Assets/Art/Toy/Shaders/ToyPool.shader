// Poça de luz no chão: multiplica o que já está desenhado (destino * (1 + luz)), então o asfalto e a terra
// aparecem com a cor deles, iluminados. uv = -1..1; cor do vértice = luz; alfa = força.
Shader "Gasoline/ToyPool"
{
    Properties { _Power ("Força", Range(0,6)) = 1.7 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-20" "IgnoreProjector"="True" }
        Blend DstColor One
        ZWrite Off Cull Off Offset -2, -2
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half _Power;
            struct v2f { float4 pos:SV_POSITION; half2 uv:TEXCOORD0; half3 c:TEXCOORD1; };
            v2f vert (float4 v:POSITION, float2 uv:TEXCOORD0, fixed4 col:COLOR)
            {
                v2f o; o.pos = UnityObjectToClipPos(v); o.uv = uv;
                o.c = col.rgb * col.a * _Power * saturate((230 + UnityObjectToViewPos(v.xyz).z) / 90);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target { half f = saturate(1 - dot(i.uv, i.uv)); return fixed4(i.c * f * f, 1); }
            ENDCG
        }
    }
}
