// Chão do carro num quad só: sombra de contato (A), luz de baixo e farol (RGB), pré-multiplicado.
//  R da textura = luz de baixo, G = facho do farol, A = sombra.
Shader "Gasoline/CarGround"
{
    Properties
    {
        _MainTex ("Máscaras", 2D) = "black" {}
        _Under ("Cor da luz de baixo", Color) = (0,0,0,0)
        _Head ("Cor do farol", Color) = (0,0,0,0)
        _Shadow ("Força da sombra", Range(0,1)) = 0.62
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-20" "IgnoreProjector"="True" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Offset -2, -2
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            sampler2D _MainTex; half _Shadow;
            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(half4, _Under)
                UNITY_DEFINE_INSTANCED_PROP(half4, _Head)
            UNITY_INSTANCING_BUFFER_END(Props)
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half3 under:TEXCOORD1; half3 head:TEXCOORD2; half fog:TEXCOORD3; };
            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.under = UNITY_ACCESS_INSTANCED_PROP(Props, _Under).rgb;
                o.head = UNITY_ACCESS_INSTANCED_PROP(Props, _Head).rgb;
                o.fog = 1;
                #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
                    UNITY_CALC_FOG_FACTOR(o.pos.z);
                    o.fog = saturate(unityFogFactor);
                #endif
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 t = tex2D(_MainTex, i.uv);
                return fixed4((t.r * i.under + t.g * i.head) * i.fog, t.a * _Shadow * i.fog);
            }
            ENDCG
        }
    }
}
