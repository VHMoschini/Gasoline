// Carro dos mapas: uma passada, sem luz em tempo real por carro. A luz dos letreiros chega por
// carro (_NeonL, _NeonR, _NeonUp), preenchida pelo CarLook a partir do CityGlow da cena.
// Sem CityGlow (mapas de dia) sobra sol + ambiente + reflexo, no mesmo estilo.
Shader "Gasoline/ToonCar"
{
    Properties
    {
        _MainTex ("Textura", 2D) = "white" {}
        _EmissionMap ("Faróis e lanternas", 2D) = "black" {}
        _Color ("Tinta", Color) = (1,1,1,1)
        _Reflect ("Reflexo da cidade", Range(0,2)) = 0.75
        _Rim ("Contorno de luz", Range(0,3)) = 1.1
        _Lights ("Força das lanternas", Range(0,4)) = 0.55
        _NeonL ("Luz da esquerda", Color) = (0,0,0,0)
        _NeonR ("Luz da direita", Color) = (0,0,0,0)
        _NeonUp ("Luz de cima (A = distância andada)", Vector) = (0,0,0,0)
        _Right ("Direita da pista (W = fuligem)", Vector) = (1,0,0,0)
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
            #pragma target 3.0
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            sampler2D _MainTex, _EmissionMap; float4 _MainTex_ST;
            half _Reflect, _Rim, _Lights; fixed4 _Color, _LightColor0;
            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(half4, _NeonL)
                UNITY_DEFINE_INSTANCED_PROP(half4, _NeonR)
                UNITY_DEFINE_INSTANCED_PROP(float4, _NeonUp)
                UNITY_DEFINE_INSTANCED_PROP(half4, _Right)
            UNITY_INSTANCING_BUFFER_END(Props)
            struct appdata { float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half3 n:TEXCOORD1; float3 w:TEXCOORD2; UNITY_FOG_COORDS(3) UNITY_VERTEX_INPUT_INSTANCE_ID };
            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.n = UnityObjectToWorldNormal(v.normal);
                o.w = mul(unity_ObjectToWorld, v.vertex).xyz;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            half _GasEmissive;
            fixed4 frag (v2f i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half4 nl = UNITY_ACCESS_INSTANCED_PROP(Props, _NeonL);
                half4 nr = UNITY_ACCESS_INSTANCED_PROP(Props, _NeonR);
                float4 up = UNITY_ACCESS_INSTANCED_PROP(Props, _NeonUp);
                half4 right = UNITY_ACCESS_INSTANCED_PROP(Props, _Right);

                half3 n = normalize(i.n);
                half3 v = normalize(_WorldSpaceCameraPos - i.w);
                half ndv = saturate(dot(n, v));
                half3 base = tex2D(_MainTex, i.uv).rgb * _Color.rgb;
                half3 emi = tex2D(_EmissionMap, i.uv).rgb;

                // sol/lua em duas faixas suaves: lê como desenho e combina com o cenário chapado
                half d = dot(n, _WorldSpaceLightPos0.xyz) * 0.5 + 0.5;
                half band = smoothstep(0.42, 0.50, d) * 0.6 + smoothstep(0.74, 0.80, d) * 0.4;
                half3 amb = UNITY_LIGHTMODEL_AMBIENT.rgb * lerp(0.60, 1.25, n.y * 0.5 + 0.5);

                // letreiros: cada lado da rua pinta o seu lado do carro
                half s = dot(n, right.xyz);
                half3 neon = nl.rgb * saturate(-s * 0.85 + 0.15) + nr.rgb * saturate(s * 0.85 + 0.15);
                half3 lit = amb + _LightColor0.rgb * band * 0.75 + neon * 0.75 + up.rgb * saturate(n.y) * 0.16;
                half3 c = base * lit;

                // reflexo da rua + faixas de luz que correm pela lataria com o carro andando
                half fres = pow(1 - ndv, 3);
                half3 r = reflect(-v, n);
                half3 refl = DecodeHDR(UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0, r, 2.5), unity_SpecCube0_HDR);
                half gloss = dot(base, half3(0.3, 0.59, 0.11)) * 0.5 + 0.5;
                c += refl * _Reflect * (0.05 + 0.45 * fres) * gloss;
                half3 fwd = half3(-right.z, 0, right.x);
                float run = frac((dot(i.w - float3(unity_ObjectToWorld._m03, 0, unity_ObjectToWorld._m23), fwd) + up.w) / 13.0);
                half bar = smoothstep(0.0, 0.03, run) * smoothstep(0.13, 0.05, run) * saturate(n.y * 1.6 - 0.35);
                c += up.rgb * bar * 0.42;
                c += (neon * 1.1 + amb * 0.3) * smoothstep(0.35, 0.8, fres) * _Rim;
                c *= 1.04 / (1 + 0.36 * max(c.r, max(c.g, c.b)));      // segura o estouro sem trocar a cor

                // fuligem: carro que acabou de explodir volta tostado
                half soot = right.w;
                c = lerp(c, dot(c, 0.33) * 0.22 + 0.012, saturate(soot * 1.25) * 0.93);
                c += emi * _Lights * (1 - soot * 0.6) * (1 + _GasEmissive);

                fixed4 o = fixed4(c, 1);
                UNITY_APPLY_FOG(i.fogCoord, o);
                return o;
            }
            ENDCG
        }
    }
    Fallback "VertexLit"
}
