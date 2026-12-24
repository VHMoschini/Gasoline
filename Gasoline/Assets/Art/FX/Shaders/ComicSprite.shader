// Balões, estrelas e clarão de quadrinho. A profundidade é puxada na direção da câmera, para o
// desenho não ser cortado pelo asfalto nem engolido pela própria fumaça.
Shader "Gasoline/ComicSprite"
{
    Properties
    {
        _MainTex ("Desenho", 2D) = "white" {}
        _Pull ("Quanto puxa para a câmera", Range(0,0.9)) = 0.35
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+20" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float4 _MainTex_ST; float _Pull;
            struct appdata { float4 vertex:POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; };
            struct v2f { float4 pos:SV_POSITION; fixed4 col:COLOR; float2 uv:TEXCOORD0; };
            v2f vert (appdata v)
            {
                v2f o;
                float3 vp = UnityObjectToViewPos(v.vertex);
                o.pos = mul(UNITY_MATRIX_P, float4(vp, 1));
                float4 near = mul(UNITY_MATRIX_P, float4(vp * (1 - _Pull), 1));
                o.pos.z = near.z / near.w * o.pos.w;
                o.col = v.color;
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target { return tex2D(_MainTex, i.uv) * i.col; }
            ENDCG
        }
    }
}
