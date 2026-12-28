// Superfície plana grande (piso, bancada, parede): textura que repete x luz assada em textura própria (R = céu, G = sol).
Shader "Gasoline/ToyPlane"
{
    Properties
    {
        _MainTex ("Textura", 2D) = "white" {}
        _Light ("Luz assada (R = céu, G = sol)", 2D) = "white" {}
        _Gloss ("Brilho", Range(0,2)) = 0.5
        _Sheen ("Reflexo do céu", Range(0,1)) = 0.3
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+1" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"
            sampler2D _MainTex, _Light; float4 _MainTex_ST; half _Gloss, _Sheen;
            struct appdata { float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; };
            struct v2f { float4 pos:SV_POSITION; float4 uv:TEXCOORD0; half4 n:TEXCOORD1; float3 view:TEXCOORD2; UNITY_FOG_COORDS(3) SHADOW_COORDS(4) };
            v2f vert (appdata v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex);
                float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.uv = float4(TRANSFORM_TEX(v.uv, _MainTex), v.uv);
                half3 n = UnityObjectToWorldNormal(v.normal);
                o.n = half4(n, saturate(dot(n, _WorldSpaceLightPos0.xyz) * 0.75 + 0.25));
                o.view = _WorldSpaceCameraPos - w;
                UNITY_TRANSFER_FOG(o, o.pos); TRANSFER_SHADOW(o); return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                fixed3 t = tex2D(_MainTex, i.uv.xy).rgb;
                fixed2 m = tex2D(_Light, i.uv.zw).rg;
                half sun = m.g * SHADOW_ATTENUATION(i);
                half3 v = normalize(i.view), n = i.n.xyz;
                half3 warm = lerp(half3(0.62, 0.50, 0.52), 1.06, m.r);
                half3 c = t * (UNITY_LIGHTMODEL_AMBIENT.rgb * warm * (0.35 + 0.65 * m.r) + _LightColor0.rgb * i.n.w * sun);
                half s = saturate(dot(n, normalize(v + _WorldSpaceLightPos0.xyz))); s *= s; s *= s; s *= s; s *= s; s *= s;
                half f = 1 - saturate(dot(n, v)); f *= f; f *= f;
                c += _LightColor0.rgb * s * _Gloss * sun + unity_FogColor.rgb * f * _Sheen * m.r;
                fixed4 o = fixed4(c, 1);
                UNITY_APPLY_FOG(i.fogCoord, o); return o;
            }
            ENDCG
        }
    }
    Fallback "VertexLit"
}
