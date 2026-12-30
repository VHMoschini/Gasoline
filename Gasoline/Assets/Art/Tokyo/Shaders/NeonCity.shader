// Cenário noturno do Neon Touge: uma passada, sem luz em tempo real.
// Atlas x cor de vértice (a luz da rua já vem pintada no vértice); o alfa do atlas é a máscara de neon.
Shader "Gasoline/NeonCity"
{
    Properties
    {
        _MainTex ("Atlas (A = neon)", 2D) = "white" {}
        _Emission ("Força do neon", Range(0,3)) = 1.35
        _Base ("Luz do que não é neon", Range(0,2)) = 0.8
        _MaskScale ("Usar alfa como neon", Range(0,1)) = 1
        _VertexRange ("Faixa da cor de vértice (2 = malha combinada)", Float) = 2
        _Color ("Tinta", Color) = (1,1,1,1)
        [HideInInspector] _Fade ("Pontilhado (UpperFloors)", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_local_fragment _ _FADE
            #include "UnityCG.cginc"
            sampler2D _MainTex; float4 _MainTex_ST;
            half _Emission, _Base, _MaskScale, _VertexRange; fixed4 _Color; fixed4 _LightColor0;
            half _Fade, _GasEmissive;   // brilho acima de 1, só com câmera HDR (PostFXQuality): é o que o bloom pega
            struct appdata { float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half3 lit:TEXCOORD1; UNITY_FOG_COORDS(2) };
            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                half3 n = UnityObjectToWorldNormal(v.normal);
                // ambiente + lua, por vértice: relâmpago e tempestade também afetam a cidade
                half3 l = UNITY_LIGHTMODEL_AMBIENT.rgb * 1.3 + _LightColor0.rgb * saturate(dot(n, _WorldSpaceLightPos0.xyz)) * 0.7;
                o.lit = v.color.rgb * _VertexRange * _Color.rgb * (0.35 + l) * _Base;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                #ifdef _FADE
                clip(_Fade - frac(52.9829 * frac(dot(floor(i.pos.xy), float2(0.06711, 0.00584)))) - 0.01);
                #endif
                fixed4 t = tex2D(_MainTex, i.uv);
                half m = t.a * _MaskScale;
                half3 neon = t.rgb * _Emission;
                neon /= max(1, max(neon.r, max(neon.g, neon.b)) * 0.9);   // estoura sem trocar de cor (âmbar não vira amarelo)
                neon *= lerp(1, _Color.rgb, 0.8);
                // ACES lava as cores fortes (vermelho vira laranja): entra nele com a cor mais pura
                half lo = min(neon.r, min(neon.g, neon.b));
                neon = max(0, neon - lo * _GasEmissive * 0.75) * (1 + _GasEmissive * m);
                fixed4 c = fixed4(lerp(t.rgb * i.lit, neon, m), 1);
                half3 semNevoa = c.rgb;
                UNITY_APPLY_FOG(i.fogCoord, c);
                c.rgb = lerp(c.rgb, semNevoa, m * 0.35);   // neon fura um pouco a névoa
                return c;
            }
            ENDCG
        }
    }
    Fallback "VertexLit"
}
