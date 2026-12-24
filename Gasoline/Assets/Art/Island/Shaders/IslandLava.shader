// Lava: corre no sentido de V, placas escuras por cima. Não recebe luz.
Shader "Gasoline/IslandLava"
{
    Properties
    {
        _Detail ("Detalhe", 2D) = "gray" {}
        _Speed ("Velocidade", Float) = 0.12
        _Boost ("Brilho", Range(0,2)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+1" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            sampler2D _Detail; half _Speed, _Boost;
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; UNITY_FOG_COORDS(1) };
            v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; UNITY_TRANSFER_FOG(o, o.pos); return o; }
            fixed4 frag (v2f i) : SV_Target
            {
                float t = _Time.y * _Speed;
                half a = tex2D(_Detail, i.uv * 0.06 - float2(0, t)).g;
                half b = tex2D(_Detail, i.uv * 0.11 - float2(t * 0.15, t * 1.4)).r;
                half k = saturate(a * 0.75 + b * 0.5);
                half3 c = lerp(half3(0.45, 0.06, 0.04), half3(1.0, 0.36, 0.05), smoothstep(0.18, 0.45, k));
                c = lerp(c, half3(1.0, 0.86, 0.32), smoothstep(0.50, 0.85, k));
                fixed4 o = fixed4(c * _Boost, 1); half3 raw = o.rgb;
                UNITY_APPLY_FOG(i.fogCoord, o);
                o.rgb = lerp(o.rgb, raw, 0.5); return o;
            }
            ENDCG
        }
    }
    Fallback "VertexLit"
}
