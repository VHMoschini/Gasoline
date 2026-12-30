// Poeira no ar: nuvem macia desenhada por conta (círculo x ruído do Toy_Detail), da cor da névoa, sem borda dura.
// Some perto da câmera para não tapar a pista. Partícula: uv 0..1, cor com alfa.
Shader "Gasoline/ToyDust"
{
    Properties
    {
        _Detail ("Ruído (G = manchas)", 2D) = "gray" {}
        _Near ("Some a menos de (m)", Float) = 14
        _Low ("1 / altura em que a base some (m)", Float) = 0.22
        _Follow ("Base na altura da pista (0 = no zero do mapa)", Float) = 1
        _Rag ("Esfarrapado", Range(0,2)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-5" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _Detail; float _Near, _DustFloor, _Follow; half _Rag, _Low;
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct v2f { float4 pos:SV_POSITION; float4 uv:TEXCOORD0; half4 c:TEXCOORD1; half h:TEXCOORD2; };
            v2f vert (appdata v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex);
                float d = -UnityObjectToViewPos(v.vertex.xyz).z;
                o.uv = float4(v.uv, v.uv * 0.35 + v.color.a * 3.1 + _Time.y * 0.015);
                o.h = (mul(unity_ObjectToWorld, v.vertex).y - _DustFloor * _Follow) * _Low;   // desmancha rente ao chão: sem linha de corte
                o.c = v.color; o.c.a *= saturate(d / _Near - 0.35);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                half2 q = i.uv.xy * 2 - 1; half f = saturate(1 - dot(q, q));
                half n = tex2D(_Detail, i.uv.zw).g;
                return fixed4(i.c.rgb, i.c.a * f * saturate(i.h) * saturate(f * 1.6 + (n - 0.5) * 2.2 * _Rag));
            }
            ENDCG
        }
    }
}
