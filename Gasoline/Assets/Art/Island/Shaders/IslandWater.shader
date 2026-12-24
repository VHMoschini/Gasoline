// Mar opaco: cor da profundidade vem do mapa da ilha (A = perto da areia), espuma e brilho por ruído.
Shader "Gasoline/IslandWater"
{
    Properties
    {
        _Map ("Mapa da ilha", 2D) = "white" {}
        _Detail ("Detalhe (G = células)", 2D) = "gray" {}
        _Rect ("x0, z0, 1/tamanho", Vector) = (0,0,0.001,0)
        _Deep ("Mar aberto", Color) = (0.05,0.42,0.72,1)
        _Foam ("Espuma", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+2" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            sampler2D _Map, _Detail; float4 _Rect; fixed4 _Deep, _Foam, _LightColor0;
            struct v2f { float4 pos:SV_POSITION; float4 uv:TEXCOORD0; float3 view:TEXCOORD1; UNITY_FOG_COORDS(2) };
            v2f vert (float4 v:POSITION)
            {
                v2f o; o.pos = UnityObjectToClipPos(v);
                float3 w = mul(unity_ObjectToWorld, v).xyz;
                o.uv.xy = (w.xz - _Rect.xy) * _Rect.z; o.uv.zw = w.xz;
                o.view = _WorldSpaceCameraPos - w;
                UNITY_TRANSFER_FOG(o, o.pos); return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float t = _Time.y;
                half a = tex2D(_Detail, i.uv.zw * 0.021 + float2(t * 0.010, t * 0.006)).g;
                half b = tex2D(_Detail, i.uv.zw * 0.034 - float2(t * 0.008, t * 0.013)).g;
                half cells = a * b;
                fixed4 m = tex2D(_Map, i.uv.xy + (a - 0.5) * 0.003);
                half2 e = step(0, i.uv.xy) * step(i.uv.xy, 1);
                half inside = e.x * e.y;
                half3 c = lerp(_Deep.rgb, m.rgb, inside);
                half shore = m.a * inside;
                half fres = pow(1 - saturate(normalize(i.view).y), 4);
                c += smoothstep(0.42, 0.75, cells) * (0.10 + 0.22 * shore);
                c = lerp(c, unity_FogColor.rgb, fres * 0.35);
                half wave = sin(shore * 13 - t * 1.4 + b * 3) * 0.5 + 0.5;
                half foam = smoothstep(0.80, 0.97, shore + cells * 0.25) + smoothstep(0.72, 0.9, wave) * smoothstep(0.35, 0.75, shore) * smoothstep(0.15, 0.4, cells + 0.12);
                half3 l = UNITY_LIGHTMODEL_AMBIENT.rgb + _LightColor0.rgb * 0.75;
                c = lerp(c, _Foam.rgb, saturate(foam) * 0.9) * l;
                fixed4 o = fixed4(c, 1);
                UNITY_APPLY_FOG(i.fogCoord, o); return o;
            }
            ENDCG
        }
    }
    Fallback "VertexLit"
}
