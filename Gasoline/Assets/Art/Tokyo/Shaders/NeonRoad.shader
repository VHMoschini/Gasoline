// Asfalto molhado: a luz dos letreiros vem assada na cor do vértice (RGB) e o reflexo
// de um cubemap da própria cidade. Uma passada, sem luz em tempo real.
Shader "Gasoline/NeonRoad"
{
    Properties
    {
        _MainTex ("Asfalto com faixas", 2D) = "gray" {}
        _Noise ("Poças (R)", 2D) = "gray" {}
        _Cube ("Reflexo da cidade", CUBE) = "black" {}
        _Reflect ("Força do reflexo", Range(0,3)) = 1.1
        _Pool ("Força das poças de luz", Range(0,3)) = 1.2
        _Base ("Luz base", Range(0,2)) = 0.75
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
            #pragma multi_compile _ SHADOWS_SCREEN
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"
            sampler2D _MainTex, _Noise; samplerCUBE _Cube;
            half _Reflect, _Pool, _Base, _Fade; fixed4 _LightColor0;
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float2 wuv:TEXCOORD1; float3 view:TEXCOORD2; half4 col:COLOR0; UNITY_FOG_COORDS(3) SHADOW_COORDS(4) };
            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.uv = v.uv; o.wuv = w.xz * 0.035; o.col = v.color;
                o.view = w - _WorldSpaceCameraPos;
                UNITY_TRANSFER_FOG(o, o.pos);
                TRANSFER_SHADOW(o);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                #ifdef _FADE
                clip(_Fade - frac(52.9829 * frac(dot(floor(i.pos.xy), float2(0.06711, 0.00584)))) - 0.01);
                #endif
                half3 a = tex2D(_MainTex, i.uv).rgb;
                half n = tex2D(_Noise, i.wuv).r;
                half puddle = smoothstep(0.42, 0.62, n);
                half3 vdir = normalize(i.view);
                half fres = 0.10 + 0.90 * pow(1 - saturate(-vdir.y), 4);
                half3 r = vdir; r.y = abs(r.y) * 0.8 + 0.10 + (n - 0.5) * 0.10;
                half3 refl = texCUBElod(_Cube, half4(r, lerp(3.2, 0.8, puddle))).rgb;
                half sh = SHADOW_ATTENUATION(i);
                half3 lit = (UNITY_LIGHTMODEL_AMBIENT.rgb * 1.3 + _LightColor0.rgb * 0.5 * sh + 0.18) * _Base;
                half3 pool = i.col.rgb * _Pool;
                half3 c = a * (lit + pool * 2.2) * lerp(1, 0.62, puddle);
                c += (refl * _Reflect + pool * 0.35) * fres * lerp(0.35, 1, puddle) * lerp(0.65, 1, sh);
                fixed4 o = fixed4(c, 1);
                UNITY_APPLY_FOG(i.fogCoord, o);
                return o;
            }
            ENDCG
        }
    }
    Fallback "VertexLit"
}
