// Motion blur da câmera em uma passada só, sem textura de profundidade nem de movimento (caras no celular).
// A profundidade é a de um corredor imaginário: chão, paredes dos lados e teto em volta da câmera.
// O carro do jogador anda junto com a câmera, então fica nítido dentro de uma elipse.
Shader "Hidden/Gasoline/CameraBlur"
{
    HLSLINCLUDE
        #include "Packages/com.unity.postprocessing/PostProcessing/Shaders/StdLib.hlsl"

        TEXTURE2D_SAMPLER2D(_MainTex, sampler_MainTex);
        float4x4 _BlurPrev;     // ponto visto agora -> onde estava antes (espaço da câmera, já na escala do obturador)
        float4 _BlurTan;        // xy: tangente do meio FOV, zw: 1 / isso
        float4 _BlurUp;         // xyz: cima do mundo na câmera, w: 1 / altura da câmera
        float4 _BlurSide;       // xyz: lado da pista na câmera, w: 1 / meia largura do corredor
        float4 _BlurRoom;       // x: 1 / altura do teto, y: 1 / distância máxima, z: borrão máximo (fração da altura), w: proporção da tela
        float4 _BlurCar;        // xy: centro, zw: 1 / raio

        float Outside(float2 uv)
        {
            float2 d = (uv - _BlurCar.xy) * _BlurCar.zw;
            return saturate(dot(d, d) * 1.4 - 1.2);
        }

        float2 Velocity(float2 uv)
        {
            float3 dir = float3((uv * 2.0 - 1.0) * _BlurTan.xy, -1.0);
            float up = dot(dir, _BlurUp.xyz), side = abs(dot(dir, _BlurSide.xyz));
            float inv = max(max(-up * _BlurUp.w, up * _BlurRoom.x), max(side * _BlurSide.w, _BlurRoom.y));
            float3 before = mul(_BlurPrev, float4(dir, inv)).xyz;   // w = 1/distância: evita dividir
            float2 old = before.xy / max(-before.z, 0.05) * _BlurTan.zw * 0.5 + 0.5;
            float2 v = uv - old;
            float len = length(v * float2(_BlurRoom.w, 1.0));
            return v * min(1.0, _BlurRoom.z / max(len, 1e-5));
        }

        half4 Blur(float2 uv, int count)
        {
            half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
            // a pista à frente fica legível (é onde estão os rivais): o borrão cresce para as bordas
            float2 off = (uv - float2(0.5, 0.6)) * float2(_BlurRoom.w, 1.0);
            float2 v = Velocity(uv) * Outside(uv) * smoothstep(0.12, 0.75, length(off));
            // ruído por pixel: esconde os degraus das poucas amostras
            float noise = frac(52.9829189 * frac(dot(floor(uv * _ScreenParams.xy), float2(0.06711056, 0.00583715))));
            half4 sum = half4(c.rgb, 1.0);
            for (int k = 1; k < count; k++)
            {
                float2 p = uv - v * ((k - noise) / (float)(count - 1));
                half w = Outside(p);          // o carro não escorre para a pista
                sum += half4(SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, p, 0).rgb * w, w);
            }
            return half4(sum.rgb / sum.a, c.a);
        }

        half4 FragMid(VaryingsDefault i) : SV_Target { return Blur(i.texcoord, 5); }
        half4 FragHigh(VaryingsDefault i) : SV_Target { return Blur(i.texcoord, 9); }
    ENDHLSL

    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass { HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragMid
        ENDHLSL }
        Pass { HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragHigh
        ENDHLSL }
    }
}
