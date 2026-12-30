// Lâmpadas de letreiro: uma malha só para o mapa inteiro. uv.x = fase (0 a 1), uv.y = jeito de piscar
// (0 a 0,33 corrida, 0,34 a 0,66 alternado, acima disso suave).
Shader "Gasoline/Marquee"
{
    Properties { _Speed ("Velocidade", Float) = 1 _Low ("Apagada", Range(0,1)) = 0.28 _High ("Acesa", Range(0,3)) = 1.5 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            float _Speed; half _Low, _High;
            struct appdata { float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct v2f { float4 pos:SV_POSITION; half3 c:TEXCOORD0; UNITY_FOG_COORDS(1) };
            v2f vert (appdata v)
            {
                v2f o; float3 w = mul(unity_ObjectToWorld, v.vertex).xyz; o.pos = mul(UNITY_MATRIX_VP, float4(w, 1));
                float t = _Time.y * _Speed; half on;
                if (v.uv.y < 0.33) { on = frac(v.uv.x - t * 1.1); on = on * on * on; }
                else if (v.uv.y < 0.67) on = step(0.5, frac(v.uv.x + floor(t * 3) * 0.5));
                else on = 0.5 + 0.5 * sin(6.2832 * (v.uv.x - t * 0.5));
                half core = saturate(dot(UnityObjectToWorldNormal(v.normal), normalize(_WorldSpaceCameraPos - w)));
                o.c = v.color.rgb * lerp(_Low, _High, on) + on * core * core * 0.35;
                UNITY_TRANSFER_FOG(o, o.pos); return o;
            }
            fixed4 frag (v2f i) : SV_Target { fixed4 o = fixed4(i.c, 1); UNITY_APPLY_FOG(i.fogCoord, o); return o; }
            ENDCG
        }
    }
}
