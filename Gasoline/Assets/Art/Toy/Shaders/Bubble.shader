// Bolhas e espuma: textura com transparência, cor do vértice, sem luz. Some perto da câmera para não tapar a vista.
Shader "Gasoline/Bubble"
{
    Properties { _MainTex ("Textura", 2D) = "white" {} _Color ("Cor", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            sampler2D _MainTex; fixed4 _Color;
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 c:COLOR; UNITY_FOG_COORDS(1) };
            v2f vert (float4 v:POSITION, float2 uv:TEXCOORD0, fixed4 c:COLOR)
            {
                v2f o; o.pos = UnityObjectToClipPos(v); o.uv = uv; o.c = c * _Color;
                o.c.a *= saturate((-UnityObjectToViewPos(v.xyz).z - 1.5) / 4);
                UNITY_TRANSFER_FOG(o, o.pos); return o;
            }
            fixed4 frag (v2f i) : SV_Target { fixed4 o = tex2D(_MainTex, i.uv) * i.c; UNITY_APPLY_FOG(i.fogCoord, o); return o; }
            ENDCG
        }
    }
}
