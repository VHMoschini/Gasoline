// Facho de luz da janela: soma na tela, some perto da câmera e na qualidade Baixa.
Shader "Gasoline/ToyShaft"
{
    Properties { _Color ("Cor", Color) = (1,0.85,0.55,1) _Power ("Força", Range(0,1)) = 0.16 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+5" "IgnoreProjector"="True" }
        Cull Off ZWrite Off Blend One One
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color; half _Power, _GasShaftOff;
            struct v2f { float4 pos:SV_POSITION; half2 k:TEXCOORD0; };
            v2f vert (float4 v:POSITION, float2 uv:TEXCOORD0)
            {
                v2f o; o.pos = UnityObjectToClipPos(v);
                float d = -UnityObjectToViewPos(v.xyz).z;
                o.k = half2(uv.x, uv.y * _Power * (1 - _GasShaftOff) * saturate(d / 45 - 0.25));
                if (_GasShaftOff > 0.5) o.pos = float4(0, 0, 0, 0);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target { half e = 1 - i.k.x * i.k.x; return fixed4(_Color.rgb * i.k.y * e * e, 1); }
            ENDCG
        }
    }
}
