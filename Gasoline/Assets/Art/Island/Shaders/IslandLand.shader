// Terreno: mapa da ilha visto de cima (A = sombra assada) + ruído de detalhe; barranco usa a cor de rocha do vértice.
Shader "Gasoline/IslandLand"
{
    Properties
    {
        _Map ("Mapa da ilha", 2D) = "white" {}
        _Detail ("Detalhe (R)", 2D) = "gray" {}
        _Rect ("x0, z0, 1/tamanho", Vector) = (0,0,0.001,0)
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
            #include "UnityCG.cginc"
            sampler2D _Map, _Detail; float4 _Rect; fixed4 _LightColor0;
            struct appdata { float4 vertex:POSITION; float3 normal:NORMAL; fixed4 color:COLOR; };
            struct v2f { float4 pos:SV_POSITION; float4 uv:TEXCOORD0; half4 rock:TEXCOORD1; half4 sun:TEXCOORD2; UNITY_FOG_COORDS(3) };
            v2f vert (appdata v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex);
                float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.uv.xy = (w.xz - _Rect.xy) * _Rect.z;
                o.uv.zw = float2(w.x + w.z, w.y * 2.2) * 0.045;
                half3 n = UnityObjectToWorldNormal(v.normal);
                o.rock = half4(v.color.rgb, smoothstep(0.80, 0.58, n.y));
                half d = saturate(dot(n, _WorldSpaceLightPos0.xyz) * 0.75 + 0.25);
                o.sun = half4(_LightColor0.rgb * d, 0.85 + 0.15 * n.y);
                UNITY_TRANSFER_FOG(o, o.pos); return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 m = tex2D(_Map, i.uv.xy);
                half d = tex2D(_Detail, i.uv.xy * 58).r, d2 = tex2D(_Detail, i.uv.zw).r;
                half3 a = m.rgb * (0.80 + 0.40 * d);
                half3 r = i.rock.rgb * (0.76 + 0.46 * smoothstep(0.2, 0.8, d2));
                a = lerp(a, r, i.rock.a);
                fixed4 c = fixed4(a * (UNITY_LIGHTMODEL_AMBIENT.rgb * i.sun.a + i.sun.rgb * m.a), 1);
                UNITY_APPLY_FOG(i.fogCoord, c); return c;
            }
            ENDCG
        }
    }
    Fallback "VertexLit"
}
