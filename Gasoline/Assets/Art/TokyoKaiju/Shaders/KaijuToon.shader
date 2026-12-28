// Kaiju: boneco de vinil iluminado pela cidade. Uma passada: lua em duas faixas suaves, contorno de
// neon (ciano de um lado, magenta do outro), brilho largo e cristais acesos pelo alfa da textura.
Shader "Gasoline/KaijuToon"
{
    Properties
    {
        _MainTex ("Pele (A = brilho próprio)", 2D) = "white" {}
        _RimL ("Neon da esquerda da câmera", Color) = (0.15, 0.85, 1, 1)
        _RimR ("Neon da direita da câmera", Color) = (1, 0.25, 0.75, 1)
        _Rim ("Força do contorno", Range(0,2)) = 0.75
        _Gloss ("Brilho de vinil", Range(0,1)) = 0.28
        _Fill ("Luz de preenchimento", Range(0,1)) = 0.34
        _Glow ("Brilho dos cristais", Range(0,4)) = 1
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
            #include "UnityCG.cginc"
            sampler2D _MainTex; float4 _MainTex_ST;
            half4 _RimL, _RimR; half _Rim, _Gloss, _Fill, _Glow, _GasEmissive; fixed4 _LightColor0;
            struct appdata { float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; };
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half3 n:TEXCOORD1; float3 w:TEXCOORD2; UNITY_FOG_COORDS(3) };
            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.n = UnityObjectToWorldNormal(v.normal);
                o.w = mul(unity_ObjectToWorld, v.vertex).xyz;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 t = tex2D(_MainTex, i.uv);
                half3 n = normalize(i.n), v = normalize(_WorldSpaceCameraPos - i.w);
                half ndv = saturate(dot(n, v));
                half side = dot(n, UNITY_MATRIX_V[0].xyz);      // -1 esquerda da tela, 1 direita

                half d = dot(n, _WorldSpaceLightPos0.xyz) * 0.5 + 0.5;
                half band = smoothstep(0.34, 0.52, d) * 0.55 + smoothstep(0.66, 0.82, d) * 0.45;
                half3 amb = UNITY_LIGHTMODEL_AMBIENT.rgb * lerp(0.75, 1.3, n.y * 0.5 + 0.5);
                // preenchimento de frente: de perto e de noite, o rosto nunca vira silhueta
                half3 lit = amb + _LightColor0.rgb * band * 0.75 + _Fill * (0.35 + 0.65 * ndv);
                lit = lerp(dot(lit, half3(0.3, 0.59, 0.11)), lit, 0.5);    // a luz da noite tinge só metade: mantém o azul e o creme do conceito
                half3 c = t.rgb * lit;

                half rim = smoothstep(0.45, 0.85, 1 - ndv) * _Rim;
                c += (_RimL.rgb * saturate(0.15 - side) + _RimR.rgb * saturate(0.15 + side)) * rim * (0.35 + 0.65 * t.rgb);

                half3 h = normalize(_WorldSpaceLightPos0.xyz + v);
                half s = saturate(dot(n, h)); s *= s; s *= s; s *= s; s *= s;    // ^16
                c += smoothstep(0.25, 0.75, s) * _Gloss * (1.1 - dot(t.rgb, half3(0.3, 0.59, 0.11)));    // no creme quase não brilha: não estoura em branco

                half3 neon = t.rgb * (1 + _GasEmissive * 0.6 * _Glow) * min(_Glow, 1.6);
                c = lerp(c, neon, saturate(t.a * min(_Glow, 1.4)));

                fixed4 o = fixed4(c, 1);
                half3 clear = c;
                UNITY_APPLY_FOG(i.fogCoord, o);
                o.rgb = lerp(o.rgb, clear, max(0.25, t.a * 0.6));   // a névoa não apaga o astro da fase
                return o;
            }
            ENDCG
        }
    }
    Fallback "VertexLit"
}
