// Fogo do rastro: tubo aberto somado por cima, com ruído correndo para trás. uv.x = volta, uv.y = 0 na cabeça e 1 na ponta.
// Serve também para a onda de choque (_Flow = 0 deixa parado).
Shader "Gasoline/CometTail"
{
    Properties { _Noise ("Ruído", 2D) = "gray" {} _Hot ("Perto", Color) = (1,0.85,0.45,1) _Cold ("Longe", Color) = (1,0.28,0.06,1) _Power ("Força", Range(0,4)) = 1.6 _Flow ("Velocidade", Float) = 1.6 _Fill ("Miolo cheio", Range(0,1)) = 0 _Tile ("Repetições", Vector) = (2,0.7,0,0) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" }
        Blend One One ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _Noise; fixed4 _Hot, _Cold; half _Power, _Fill; float _Flow; float4 _Tile;
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 w:TEXCOORD1; half3 n:TEXCOORD2; };
            v2f vert (float4 v:POSITION, float3 n:NORMAL, float2 uv:TEXCOORD0) { v2f o; o.w = mul(unity_ObjectToWorld, v).xyz; o.pos = mul(UNITY_MATRIX_VP, float4(o.w, 1)); o.n = UnityObjectToWorldNormal(n); o.uv = uv; return o; }
            fixed4 frag (v2f i) : SV_Target
            {
                half a = tex2D(_Noise, i.uv * _Tile.xy - float2(0, _Time.y * _Flow)).g, b = tex2D(_Noise, i.uv * _Tile.xy * 2.1 - float2(0.3, _Time.y * _Flow * 1.7)).r;
                half y = i.uv.y, edge = saturate(abs(dot(normalize(i.n), normalize(_WorldSpaceCameraPos - i.w)))), k = saturate((a + b) - 0.55 + _Fill * 0.5 - y * 0.55) * 2.4;
                k *= smoothstep(1, 0.5, y) * smoothstep(0, 0.05, y) * lerp(edge * edge, edge, _Fill);
                return fixed4(lerp(_Hot.rgb, _Cold.rgb, saturate(y * 1.9)) * k * _Power, 1);
            }
            ENDCG
        }
    }
}
