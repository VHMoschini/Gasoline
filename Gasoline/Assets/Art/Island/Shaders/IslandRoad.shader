// Pista: pedra, madeira e zebra na mesma textura. Sombra assada do mapa x sombra dos carros em tempo real.
// Cor do vértice = luz extra local (caverna, tocha); alfa = quanto do sol chega.
Shader "Gasoline/IslandRoad"
{
    Properties
    {
        _MainTex ("Pista", 2D) = "white" {}
        _Map ("Mapa da ilha (A = sombra)", 2D) = "white" {}
        _Rect ("x0, z0, 1/tamanho", Vector) = (0,0,0.001,0)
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
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"
            sampler2D _MainTex, _Map; float4 _Rect;
            struct appdata { float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct v2f { float4 pos:SV_POSITION; float4 uv:TEXCOORD0; half4 glow:TEXCOORD1; half3 sun:TEXCOORD2; UNITY_FOG_COORDS(3) SHADOW_COORDS(4) };
            v2f vert (appdata v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex);
                float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.uv = float4(v.uv, (w.xz - _Rect.xy) * _Rect.z);
                o.glow = v.color;
                half3 n = UnityObjectToWorldNormal(v.normal);
                o.sun = _LightColor0.rgb * saturate(dot(n, _WorldSpaceLightPos0.xyz) * 0.8 + 0.2);
                UNITY_TRANSFER_FOG(o, o.pos); TRANSFER_SHADOW(o); return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                fixed3 t = tex2D(_MainTex, i.uv.xy).rgb;
                half s = tex2D(_Map, i.uv.zw).a * i.glow.a * SHADOW_ATTENUATION(i);
                half3 l = UNITY_LIGHTMODEL_AMBIENT.rgb * lerp(0.45, 1, i.glow.a) + i.sun * s + i.glow.rgb;
                fixed4 c = fixed4(t * l, 1);
                UNITY_APPLY_FOG(i.fogCoord, c); return c;
            }
            ENDCG
        }
    }
    Fallback "VertexLit"
}
