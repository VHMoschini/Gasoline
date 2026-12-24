// Peças da ilha: cor de vértice (sem textura), uma passada. uv.x = balanço do vento, uv.y = brilho próprio.
Shader "Gasoline/IslandKit"
{
    Properties
    {
        _Color ("Tinta", Color) = (1,1,1,1)
        _Rim ("Contorno de céu", Range(0,1)) = 0.28
        _Wind ("Vento", Range(0,2)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            fixed4 _Color; half _Rim, _Wind; fixed4 _LightColor0;
            struct appdata { float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct v2f { float4 pos:SV_POSITION; half3 lit:TEXCOORD0; UNITY_FOG_COORDS(1) };
            v2f vert (appdata v)
            {
                v2f o;
                float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
                float ph = dot(w.xz, float2(0.11, 0.17));
                float t = _Time.y;
                w.xz += float2(sin(t * 1.3 + ph), cos(t * 1.05 + ph * 1.3)) * v.uv.x * _Wind * 0.55;
                w.y += sin(t * 2.1 + ph * 2.0) * v.uv.x * _Wind * 0.18;
                o.pos = mul(UNITY_MATRIX_VP, float4(w, 1));
                half3 n = UnityObjectToWorldNormal(v.normal);
                half d = dot(n, _WorldSpaceLightPos0.xyz) * 0.5 + 0.5;
                half up = n.y * 0.5 + 0.5;
                half3 amb = UNITY_LIGHTMODEL_AMBIENT.rgb * lerp(half3(0.95, 0.80, 0.72), half3(1.0, 1.08, 1.18), up);
                half3 lit = amb + _LightColor0.rgb * d * d;
                half3 view = normalize(_WorldSpaceCameraPos - w);
                half rim = pow(1 - saturate(abs(dot(n, view))), 3) * _Rim * up;
                half3 c = v.color.rgb * _Color.rgb;
                half3 r = c * lit + rim * unity_FogColor.rgb;
                o.lit = lerp(r, c * 1.25, saturate(v.uv.y));
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = fixed4(i.lit, 1);
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }
    }
    Fallback "VertexLit"
}
