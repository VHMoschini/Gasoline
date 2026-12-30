// Vista de dentro d'água, numa passada: a imagem ondula como atrás de água, feixes de luz descem de cima, as bordas escurecem
// para o azul e um véu claro sobe com a distância do centro. Só o mapa Atlântida liga (perfil próprio).
Shader "Hidden/Gasoline/DeepWaterFX"
{
    HLSLINCLUDE
        #include "Packages/com.unity.postprocessing/PostProcessing/Shaders/StdLib.hlsl"
        TEXTURE2D_SAMPLER2D(_MainTex, sampler_MainTex);
        float4 _Deep;      // x: onda, y: feixes, z: vinheta, w: proporção
        float4 _DeepView;  // x: giro da câmera, y: inclinação, z: tempo
        half4 _DeepTint, _DeepRay;

        half4 Frag(VaryingsDefault i) : SV_Target
        {
            float2 uv = i.texcoord, q = float2((uv.x - 0.5) * _Deep.w, uv.y - 0.5); float t = _DeepView.z;
            float2 off = float2(sin(q.y * 11.0 + t * 1.7) + 0.6 * sin(q.y * 23.0 - t * 2.3 + q.x * 4.0), cos(q.x * 9.0 + t * 1.3) + 0.6 * sin(q.x * 19.0 + t * 2.1));
            float r = dot(q, q);
            // o meio (carro e pista) quase não mexe; as bordas ondulam
            float2 p = uv + off * _Deep.x * (0.18 + saturate(r * 2.2));
            half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, clamp(p, 0.001, 0.999));
            // feixes: ângulo a partir de um ponto acima da tela, que anda com o giro da câmera
            float2 s = float2(q.x, 1.15 - _DeepView.y * 0.6 - q.y); float a = q.x / max(s.y, 0.15) * 2.4 + _DeepView.x;
            half ray = 0.5 + 0.5 * sin(a * 5.0 + t * 0.35); ray *= 0.5 + 0.5 * sin(a * 11.3 - t * 0.5 + 1.7); ray = ray * ray * (0.6 + 0.4 * sin(a * 23.0 + t * 0.8));
            half fall = smoothstep(-0.35, 0.55, q.y);
            half3 light = _DeepRay.rgb * ray * fall * _Deep.y;
            c.rgb = c.rgb + light * (1.0 - c.rgb);
            half v = saturate(r * 1.5 - 0.10) * _Deep.z;
            c.rgb = lerp(c.rgb, _DeepTint.rgb * (0.35 + 0.65 * c.rgb), v);
            return c;
        }
    ENDHLSL
    SubShader { Cull Off ZWrite Off ZTest Always Pass { HLSLPROGRAM
        #pragma vertex VertDefault
        #pragma fragment Frag
    ENDHLSL } }
}
