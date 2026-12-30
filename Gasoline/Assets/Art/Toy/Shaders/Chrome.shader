// Aço cromado de pinball: espelha de verdade a pintura da mesa (o raio refletido cai no plano dela) e, para cima, uma sala
// escura com tubos de luz. Sem cubemap nem sonda de reflexo.
Shader "Gasoline/Chrome"
{
    Properties
    {
        _Table ("Pintura da mesa", 2D) = "gray" {}
        _Plane ("Altura da mesa: y = a z + b (xy)", Vector) = (0.075,13.9,0,0)
        _Rect ("Retângulo da mesa (x0, z0, 1/largura, 1/fundo)", Vector) = (-180,-240,0.00278,0.00199)
        _Top ("Alto da sala", Color) = (0.30,0.29,0.46,1)
        _Side ("Paredes", Color) = (0.86,0.72,0.96,1)
        _Tube ("Tubos de luz", Color) = (1,0.97,0.92,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            sampler2D _Table; float4 _Plane, _Rect; fixed4 _Top, _Side, _Tube;
            struct v2f { float4 pos:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1; UNITY_FOG_COORDS(2) };
            v2f vert (float4 v:POSITION, float3 n:NORMAL)
            {
                v2f o; o.w = mul(unity_ObjectToWorld, v).xyz; o.pos = mul(UNITY_MATRIX_VP, float4(o.w, 1)); o.n = UnityObjectToWorldNormal(n); UNITY_TRANSFER_FOG(o, o.pos); return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.n), v = normalize(_WorldSpaceCameraPos - i.w), r = reflect(-v, n);
                // para cima: gradiente da sala e três tubos compridos
                half3 up = lerp(_Side.rgb, _Top.rgb, smoothstep(-0.05, 0.55, r.y));
                half t = smoothstep(0.045, 0.02, abs(abs(r.x + 0.1) - 0.34)) + smoothstep(0.05, 0.02, abs(r.x + 0.1));
                up += _Tube.rgb * t * smoothstep(0.25, 0.4, r.y) * smoothstep(1.02, 0.86, r.y) * 1.3;
                // para baixo: onde o raio encontra a mesa
                float den = _Plane.x * r.z - r.y, h = max(0.2, i.w.y - _Plane.x * i.w.z - _Plane.y), far = h / max(den, 0.02);
                float2 q = i.w.xz + r.xz * far; float2 uv = (q - _Rect.xy) * _Rect.zw;
                half3 low = tex2Dlod(_Table, float4(uv, 0, saturate(far / 60) * 5 + 1)).rgb;
                half in1 = step(0, uv.x) * step(uv.x, 1) * step(0, uv.y) * step(uv.y, 1);
                low = lerp(_Side.rgb * 0.6, low, in1) * saturate(0.45 + h * 0.16 + far * 0.03);
                half3 c = lerp(up, low, smoothstep(0.03, 0.10, den) * 0.94);
                half f = 1 - saturate(dot(n, v)); c = c * half3(0.90, 0.93, 1.0) + f * f * f * 0.35;
                half s = saturate(dot(r, normalize(float3(-0.35, 0.85, -0.4)))); c += pow(s, 90) * 1.6;
                fixed4 o = fixed4(c, 1); UNITY_APPLY_FOG(i.fogCoord, o); return o;
            }
            ENDCG
        }
    }
}
