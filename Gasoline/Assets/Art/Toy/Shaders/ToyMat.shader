// ToyNovo com materiais: cada face escolhe um quadro da folha NV_Mats (reboco, pedra, telha, tábua, grama, coral...), com
// cor, manchas e relevo. A luz continua a do ToyNovo: cor e oclusão no vértice, sol assado no alfa, brilho por pixel.
// uv.x = brilho (_Gloss) ou balanço (_Wind); uv.y = luz própria + 2 x material; uv2 = metros na face.
// Fundo do mar (_CAUSTICS): malha de luz dançando em tudo que olha para cima.
Shader "Gasoline/ToyMat"
{
    Properties
    {
        _Noise ("Ruído (R largo, G médio, B células, A grão)", 2D) = "gray" {}
        _Mats ("Materiais (rgb multiplica, a = altura)", 2DArray) = "" {}
        _Tex ("Força da textura", Range(0,1.5)) = 1
        _Relief ("Relevo da textura", Range(0,3)) = 1
        _Macro ("Variação larga de cor", Range(0,1)) = 0.3
        _Tile ("Metros por repetição do ruído", Float) = 7
        _Gloss ("Brilho (usa uv.x)", Range(0,2)) = 1
        _Wind ("Vento (usa uv.x)", Range(0,2)) = 0
        _Rim ("Contorno de céu", Range(0,1)) = 0.2
        _EnvHigh ("Reflexo de cima", Color) = (1,0.95,0.86,1)
        _EnvLow ("Reflexo de baixo", Color) = (0.34,0.28,0.28,1)
        _Warm ("Luz rasante nas bordas", Color) = (0,0,0,0)
        [Toggle(_CAUSTICS)] _UseCaustics ("Fundo do mar", Float) = 0
        _Caustic ("Força da malha de luz", Range(0,2)) = 0.8
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma shader_feature_local _CAUSTICS
            #include "UnityCG.cginc"
            UNITY_DECLARE_TEX2DARRAY(_Mats);
            sampler2D _Noise; float _Tile; half _Tex, _Relief, _Macro, _Gloss, _Wind, _Rim, _Caustic; fixed4 _EnvHigh, _EnvLow, _LightColor0, _Warm;
            // metros por repetição de cada quadro
            static const float SIZE[16] = { 5, 8, 5, 3.4, 2.6, 5, 12, 6, 4, 3.2, 8, 2.6, 3.2, 5, 6, 3 };
            struct appdata { float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; float2 u2:TEXCOORD1; fixed4 color:COLOR; };
            struct v2f { float4 pos:SV_POSITION; float4 uv:TEXCOORD0; half4 col:TEXCOORD1; half3 n:TEXCOORD2; float3 view:TEXCOORD3; half3 mat:TEXCOORD4; UNITY_FOG_COORDS(5) float3 w:TEXCOORD6; };
            v2f vert (appdata v)
            {
                v2f o;
                float3 w = mul(unity_ObjectToWorld, v.vertex).xyz, p = v.vertex.xyz;
                float ph = dot(w.xz, float2(0.11, 0.17));
                w.xz += float2(sin(_Time.y * 1.3 + ph), cos(_Time.y * 1.05 + ph * 1.3)) * v.uv.x * _Wind * 0.5;
                o.pos = mul(UNITY_MATRIX_VP, float4(w, 1)); o.w = w;
                float id = floor(v.uv.y * 0.5 + 0.001);
                o.uv.xy = v.u2 / SIZE[(int)clamp(id, 0, 15)];
                o.uv.zw = float2(p.x + p.z, p.y + (p.x - p.z) * 0.5) / _Tile;
                o.col = v.color;
                o.n = UnityObjectToWorldNormal(v.normal);
                o.view = _WorldSpaceCameraPos - w;
                o.mat = half3(v.uv.x * _Gloss, saturate(v.uv.y - id * 2), id);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                half3 n = normalize(i.n), v = normalize(i.view), l = _WorldSpaceLightPos0.xyz;
                half4 g = tex2D(_Noise, i.uv.zw * 0.093 + 0.37), m = UNITY_SAMPLE_TEX2DARRAY(_Mats, float3(i.uv.xy, round(i.mat.z)));
                half near = saturate(1.25 - length(i.view) * 0.010), dull = (1 - i.mat.y) * (i.mat.z < 0.5 ? 0.35 : 1);   // liso: vidro, metal e pintura quase sem grão
                // relevo: inclina a normal pela derivada da altura na tela
                float3 px = ddx(i.view), py = ddy(i.view); float3 rx = cross(py, n), ry = cross(n, px); float det = dot(px, rx);
                float3 grad = sign(det) * (ddx(m.a) * rx + ddy(m.a) * ry);
                n = normalize(n * max(abs(det), 1e-6) - clamp(grad * _Relief * near * dull * 0.16, -abs(det) * 1.4, abs(det) * 1.4));
                half3 c = i.col.rgb * lerp(half3(1,1,1), m.rgb * 2, _Tex * dull) * (1 + (g.r - 0.5) * _Macro * 1.4);
                c *= lerp(half3(1.07, 1.0, 0.91), half3(0.93, 1.01, 1.08), lerp(0.5, g.g, saturate(_Macro * 2)));
                half d = dot(n, l) * 0.5 + 0.5, up = n.y * 0.5 + 0.5, nv = saturate(abs(dot(n, v)));
                half sun = i.col.a;
                #ifdef _CAUSTICS
                    // duas camadas de células que se cruzam: só fica claro onde as duas bordas coincidem
                    float2 q = i.w.xz + i.w.y * 0.45; float t = _Time.y;
                    half2 bend = (g.rg - 0.5) * 0.22;
                    half a1 = tex2D(_Noise, q * 0.0125 + bend + float2(t * 0.011, t * 0.006)).b, a2 = tex2D(_Noise, q * 0.0100 - bend + float2(-t * 0.008, t * 0.010) + 0.41).b;
                    half ca = 1 - saturate(min(a1, a2) * 2.2 + abs(a1 - a2) * 0.9); ca *= ca; ca *= ca;
                    sun *= 0.82 + ca * _Caustic * 3.2 * saturate(up * 1.7 - 0.45) * saturate(1.3 - length(i.view) * 0.006);
                #endif
                half3 amb = UNITY_LIGHTMODEL_AMBIENT.rgb * lerp(half3(0.98, 0.84, 0.76), half3(1.02, 1.08, 1.14), up);
                half3 r = c * (amb + _LightColor0.rgb * d * d * sun);
                half f = 1 - nv; f *= f * f;
                half gloss = saturate(i.mat.x * (0.6 + 0.8 * m.a));
                half3 rf = reflect(-v, n);
                half3 env = lerp(_EnvLow.rgb, _EnvHigh.rgb, smoothstep(-0.12, 0.28, rf.y));
                r = lerp(r, env * (0.35 + 0.65 * i.col.a), gloss * (0.07 + 0.42 * f));
                half s = saturate(dot(rf, l)); s *= s; s *= s; s *= s; s *= s;
                r += _LightColor0.rgb * s * gloss * (0.2 + 0.8 * i.col.a) * 0.6 + f * _Rim * up * unity_FogColor.rgb;
                // contraluz: borda acesa quando o sol está atrás da peça
                half back = saturate(dot(-v, l)); r += _Warm.rgb * f * back * back * i.col.a * dull;
                fixed4 o = fixed4(lerp(r, i.col.rgb * 1.25, i.mat.y), 1);
                UNITY_APPLY_FOG(i.fogCoord, o);
                return o;
            }
            ENDCG
        }
    }
    Fallback "VertexLit"
}
