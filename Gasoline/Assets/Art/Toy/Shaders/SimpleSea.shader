// Água simples dos mapas novos: plano opaco, ondas por seno, brilho do sol e cor mais clara no horizonte.
Shader "Gasoline/SimpleSea"
{
    Properties
    {
        _Deep ("Cor de perto", Color) = (0.05,0.42,0.62,1)
        _Far ("Cor de longe", Color) = (0.35,0.72,0.85,1)
        _Glint ("Brilho", Range(0,1)) = 0.5
        _Scale ("Tamanho da onda", Float) = 0.12
        _Noise ("Ruído", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+2" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            sampler2D _Noise; fixed4 _Deep, _Far; half _Glint; float _Scale;
            struct v2f { float4 pos:SV_POSITION; float3 w:TEXCOORD0; UNITY_FOG_COORDS(1) };
            v2f vert (float4 v:POSITION) { v2f o; o.pos = UnityObjectToClipPos(v); o.w = mul(unity_ObjectToWorld, v).xyz; UNITY_TRANSFER_FOG(o, o.pos); return o; }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 e = _WorldSpaceCameraPos - i.w; float far = length(e.xz);
                float2 p = i.w.xz * _Scale; float t = _Time.y;
                fixed4 a = tex2D(_Noise, p * 0.16 + float2(t * 0.011, t * 0.007)), b = tex2D(_Noise, p * 0.37 - float2(t * 0.016, t * -0.010) + a.rg * 0.06), g = tex2D(_Noise, p * 0.021);
                half c = (a.g + b.r - 1) * 1.5, fade = saturate(1 - far / 420);
                half3 col = lerp(_Far.rgb, _Deep.rgb, saturate(normalize(e).y * 2.2));
                col *= 1 + (g.r - 0.5) * 0.30;
                col += c * 0.07 * fade + smoothstep(0.55, 0.85, c * (0.6 + b.a * 0.6)) * _Glint * fade;
                fixed4 r = fixed4(col, 1);
                UNITY_APPLY_FOG(i.fogCoord, r);
                return r;
            }
            ENDCG
        }
    }
}
