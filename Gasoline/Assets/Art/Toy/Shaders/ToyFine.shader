// Peças com acabamento: mesma cor por vértice do ToyKit (rgb com oclusão assada, alfa = sol), mas com luz por
// pixel, reflexo falso do ambiente nas partes brilhantes e um grão de desgaste. Uma passada, uma textura pequena.
// uv.x = brilho (_Gloss) ou balanço do vento (_Wind); uv.y = luz própria.
Shader "Gasoline/ToyFine"
{
    Properties
    {
        _Detail ("Grão (R fino, G manchas, B riscos)", 2D) = "gray" {}
        _Tile ("Metros por repetição", Float) = 5
        _Grain ("Força do grão", Range(0,1)) = 0.22
        _Wear ("Força das manchas", Range(0,1)) = 0.25
        _Brush ("Força dos riscos", Range(0,1)) = 0.12
        _Gloss ("Brilho (usa uv.x)", Range(0,2)) = 1
        _Wind ("Vento (usa uv.x)", Range(0,2)) = 0
        _Rim ("Contorno de céu", Range(0,1)) = 0.2
        _Hop ("Pulo da torcida (m, usa uv2.x)", Range(0,4)) = 0
        _EnvHigh ("Reflexo de cima", Color) = (1,0.95,0.86,1)
        _EnvLow ("Reflexo de baixo", Color) = (0.34,0.28,0.28,1)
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
            sampler2D _Detail; float _Tile; half _Grain, _Wear, _Brush, _Gloss, _Wind, _Rim, _Hop; fixed4 _EnvHigh, _EnvLow, _LightColor0;
            struct appdata { float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; float2 u2:TEXCOORD1; fixed4 color:COLOR; };
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 col:TEXCOORD1; half3 n:TEXCOORD2; half3 view:TEXCOORD3; half2 mat:TEXCOORD4; UNITY_FOG_COORDS(5) };
            v2f vert (appdata v)
            {
                v2f o;
                float3 w = mul(unity_ObjectToWorld, v.vertex).xyz, p = v.vertex.xyz;
                float ph = dot(w.xz, float2(0.11, 0.17));
                w.xz += float2(sin(_Time.y * 1.3 + ph), cos(_Time.y * 1.05 + ph * 1.3)) * v.uv.x * _Wind * 0.5;
                w.y += abs(sin(_Time.y * (4.2 + v.u2.x * 1.7) + v.u2.x * 40)) * _Hop;
                o.pos = mul(UNITY_MATRIX_VP, float4(w, 1));
                // projeção inclinada: uma amostra só serve para topo, frente e lado, sem esticar
                o.uv = float2(p.x + p.z, p.y + (p.x - p.z) * 0.5) / _Tile;
                o.col = v.color;
                o.n = UnityObjectToWorldNormal(v.normal);
                o.view = normalize(_WorldSpaceCameraPos - w);
                o.mat = half2(v.uv.x * _Gloss, saturate(v.uv.y));
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                half3 n = normalize(i.n), v = normalize(i.view), l = _WorldSpaceLightPos0.xyz;
                half3 t = tex2D(_Detail, i.uv).rgb - 0.5;
                half worn = t.r * _Grain + t.g * _Wear + t.b * _Brush * (0.3 + i.mat.x);
                half3 c = i.col.rgb * (1 + worn * 1.6);
                half d = dot(n, l) * 0.5 + 0.5, up = n.y * 0.5 + 0.5, nv = saturate(abs(dot(n, v)));
                half3 amb = UNITY_LIGHTMODEL_AMBIENT.rgb * lerp(half3(0.98, 0.84, 0.76), half3(1.02, 1.08, 1.14), up);
                half3 r = c * (amb + _LightColor0.rgb * d * d * i.col.a);
                half f = 1 - nv; f *= f * f;
                half gloss = saturate(i.mat.x * (1 + t.g * 1.4));
                half3 h = reflect(-v, n);
                half3 env = lerp(_EnvLow.rgb, _EnvHigh.rgb, smoothstep(-0.12, 0.28, h.y));
                r = lerp(r, env * (0.35 + 0.65 * i.col.a), gloss * (0.07 + 0.42 * f));
                half s = saturate(dot(h, l)); s *= s; s *= s; s *= s; s *= s;
                r += _LightColor0.rgb * s * gloss * (0.2 + 0.8 * i.col.a) * 0.6 + f * _Rim * up * unity_FogColor.rgb;
                fixed4 o = fixed4(lerp(r, i.col.rgb * 1.25, i.mat.y), 1);
                UNITY_APPLY_FOG(i.fogCoord, o);
                return o;
            }
            ENDCG
        }
    }
    Fallback "VertexLit"
}
