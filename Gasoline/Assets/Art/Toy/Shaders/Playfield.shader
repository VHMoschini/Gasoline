// Pintura de máquina de pinball (mesa e painel): textura chapada com verniz por cima. O alfa marca as lâmpadas embutidas,
// que acendem em ondas. A cor do vértice traz a sombra assada; a textura usa a primeira UV.
Shader "Gasoline/Playfield"
{
    Properties
    {
        _MainTex ("Pintura (a = lâmpada)", 2D) = "white" {}
        _Noise ("Ruído", 2D) = "gray" {}
        _Light ("Luz da pintura", Range(0,2)) = 0.95
        _Lamp ("Força das lâmpadas", Range(0,4)) = 1.9
        _Speed ("Velocidade da onda", Float) = 1.1
        _Wave ("Onda (por metro, x y z)", Vector) = (0.012,0.02,0.021,0)
        _Varnish ("Verniz", Range(0,1)) = 0.45
        _EnvHigh ("Reflexo de cima", Color) = (0.55,0.25,0.75,1)
        _EnvLow ("Reflexo do horizonte", Color) = (1,0.45,0.6,1)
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
            #include "UnityCG.cginc"
            sampler2D _MainTex, _Noise; half _Light, _Lamp, _Varnish; float _Speed; float4 _Wave; fixed4 _EnvHigh, _EnvLow;
            struct appdata { float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 w:TEXCOORD1; half3 n:TEXCOORD2; fixed4 col:TEXCOORD3; UNITY_FOG_COORDS(4) };
            v2f vert (appdata v)
            {
                v2f o; o.w = mul(unity_ObjectToWorld, v.vertex).xyz; o.pos = mul(UNITY_MATRIX_VP, float4(o.w, 1));
                o.uv = v.uv; o.n = UnityObjectToWorldNormal(v.normal); o.col = v.color; UNITY_TRANSFER_FOG(o, o.pos); return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 t = tex2D(_MainTex, i.uv);
                half g = tex2D(_Noise, i.w.xz * 0.045 + i.w.y * 0.03).a, big = tex2D(_Noise, i.w.xz * 0.006).r;
                half3 c = t.rgb * _Light * (0.93 + 0.14 * g) * (0.92 + 0.16 * big) * lerp(half3(0.42, 0.34, 0.62), half3(1, 1, 1), i.col.r) * (0.72 + 0.28 * i.col.a);
                half wave = 0.5 + 0.5 * cos(6.2832 * (dot(i.w, _Wave.xyz) - _Time.y * _Speed)); wave *= wave;
                c = lerp(c, t.rgb * (0.55 + _Lamp * wave), t.a);
                half3 v = normalize(_WorldSpaceCameraPos - i.w), r = reflect(-v, normalize(i.n));
                half f = 1 - saturate(dot(v, normalize(i.n))); f *= f; f *= f;
                half strip = smoothstep(0.62, 0.8, sin(r.x * 9 + big * 1.5)) * smoothstep(0.02, 0.3, r.y);   // lâmpadas compridas refletidas no verniz
                c += lerp(_EnvLow.rgb, _EnvHigh.rgb, saturate(r.y * 2.2)) * (f + strip * 0.10) * _Varnish * (0.4 + 0.6 * i.col.r);
                fixed4 o = fixed4(c, 1); UNITY_APPLY_FOG(i.fogCoord, o); return o;
            }
            ENDCG
        }
    }
}
