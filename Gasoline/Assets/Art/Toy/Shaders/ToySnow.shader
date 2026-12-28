// Encosta de neve: cor do vértice (neve ou rocha) x luz assada num mapa visto de cima (R = céu, G = sol),
// com um grão que repete e brilhos de gelo perto da câmera.
Shader "Gasoline/ToySnow"
{
    Properties
    {
        _MainTex ("Grão", 2D) = "white" {}
        _Map ("Mapa de cima (R = céu, G = sol)", 2D) = "white" {}
        _Rect ("x0, z0, 1/largura, 1/comprimento", Vector) = (0,0,0.001,0.001)
        _Shade ("Cor da sombra", Color) = (0.62,0.76,1,1)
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
            sampler2D _MainTex, _Map; float4 _Rect; fixed4 _Shade, _LightColor0;
            struct v2f { float4 pos:SV_POSITION; float4 uv:TEXCOORD0; half4 col:TEXCOORD1; half near:TEXCOORD2; UNITY_FOG_COORDS(3) };
            v2f vert (float4 v:POSITION, float3 n:NORMAL, fixed4 c:COLOR)
            {
                v2f o; o.pos = UnityObjectToClipPos(v);
                float3 w = mul(unity_ObjectToWorld, v).xyz;
                o.uv = float4(w.xz / 17.0, (w.xz - _Rect.xy) * _Rect.zw);
                o.col = half4(c.rgb, saturate(dot(UnityObjectToWorldNormal(n), _WorldSpaceLightPos0.xyz) * 0.85 + 0.15));
                o.near = saturate(1.2 - distance(_WorldSpaceCameraPos, w) / 60);
                UNITY_TRANSFER_FOG(o, o.pos); return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                fixed3 t = tex2D(_MainTex, i.uv.xy).rgb;
                fixed2 m = tex2D(_Map, i.uv.zw).rg;
                half3 c = i.col.rgb * t * (UNITY_LIGHTMODEL_AMBIENT.rgb * lerp(_Shade.rgb, 1.08, m.r) * (0.5 + 0.5 * m.r) + _LightColor0.rgb * i.col.a * m.g);
                half g = tex2D(_MainTex, i.uv.yx * 7.3).g * tex2D(_MainTex, i.uv.xy * 5.1 + 0.37).g;
                c += smoothstep(0.985, 1.0, g) * i.near * m.g * 0.5;
                fixed4 o = fixed4(c, 1);
                UNITY_APPLY_FOG(i.fogCoord, o); return o;
            }
            ENDCG
        }
    }
    Fallback "VertexLit"
}
