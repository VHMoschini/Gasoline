// Terra vista da Lua: textura de dia, nuvens (alfa) girando um pouco mais depressa, noite com luzes de cidade e atmosfera azul na borda.
Shader "Gasoline/Planet"
{
    Properties { _MainTex ("Dia (a = nuvem)", 2D) = "white" {} _Sun ("Direção do sol", Vector) = (0,1,0,0) _Air ("Atmosfera", Color) = (0.35,0.65,1,1) _Turn ("Giro (voltas por segundo)", Float) = 0.002 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float4 _Sun; fixed4 _Air; float _Turn;
            struct v2f { float4 pos:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1; float2 uv:TEXCOORD2; };
            v2f vert (float4 v:POSITION, float3 n:NORMAL, float2 uv:TEXCOORD0) { v2f o; o.pos = UnityObjectToClipPos(v); o.w = mul(unity_ObjectToWorld, v).xyz; o.n = UnityObjectToWorldNormal(n); o.uv = uv; return o; }
            fixed4 frag (v2f i) : SV_Target
            {
                half3 n = normalize(i.n), v = normalize(_WorldSpaceCameraPos - i.w); float t = _Time.y * _Turn;
                half3 c = tex2D(_MainTex, i.uv + float2(t, 0)).rgb; half cl = tex2D(_MainTex, i.uv + float2(t * 1.6 + 0.3, 0)).a, sh = tex2D(_MainTex, i.uv + float2(t * 1.6 + 0.304, 0.004)).a;
                half l = dot(n, normalize(_Sun.xyz)), day = smoothstep(-0.12, 0.35, l), f = 1 - saturate(dot(n, v));
                half sea = saturate((c.b - c.r) * 2.5), s = saturate(dot(reflect(-v, n), normalize(_Sun.xyz)));
                c = c * (1 - sh * 0.35) + pow(s, 22) * sea * 0.6; c = lerp(c, half3(1, 1, 1), cl * 0.92) * (0.03 + 1.12 * day);
                c += _Air.rgb * (f * f * f * 1.1 + 0.10) * (0.15 + day);
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
}
