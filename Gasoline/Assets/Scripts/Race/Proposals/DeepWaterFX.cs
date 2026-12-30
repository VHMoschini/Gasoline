using System;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;
using Gasoline.FX;

namespace Gasoline.Proposals
{
    /// <summary>
    /// Câmera debaixo d'água (Atlântida): ondulação leve, feixes de luz e vinheta azul numa passada só. Fica desligado por padrão;
    /// quem liga é o perfil do mapa. No perfil Baixo o pós-processamento inteiro já está desligado.
    /// </summary>
    [Serializable]
    [PostProcess(typeof(DeepWaterFXRenderer), PostProcessEvent.AfterStack, "Gasoline/Deep Water", false)]
    public sealed class DeepWaterFX : PostProcessEffectSettings
    {
        public FloatParameter wave = new FloatParameter { value = 0.0045f };
        public FloatParameter rays = new FloatParameter { value = 0.5f };
        public FloatParameter edge = new FloatParameter { value = 0.8f };
        public ColorParameter tint = new ColorParameter { value = new Color(0.02f, 0.30f, 0.42f) };
        public ColorParameter light = new ColorParameter { value = new Color(0.60f, 0.98f, 1f) };

        public override bool IsEnabledAndSupported(PostProcessRenderContext context) { return enabled.value && !context.stereoActive && !context.isSceneView; }
    }

    [UnityEngine.Scripting.Preserve]
    public sealed class DeepWaterFXRenderer : PostProcessEffectRenderer<DeepWaterFX>
    {
        private static readonly int DeepId = Shader.PropertyToID("_Deep"), ViewId = Shader.PropertyToID("_DeepView"), TintId = Shader.PropertyToID("_DeepTint"), RayId = Shader.PropertyToID("_DeepRay");
        private Shader _shader;

        public override void Init() { _shader = Resources.Load<Shader>("DeepWaterFX"); }

        public override void Render(PostProcessRenderContext context)
        {
            if (_shader == null) { context.command.BlitFullscreenTriangle(context.source, context.destination); return; }
            PropertySheet s = context.propertySheets.Get(_shader); Vector3 f = context.camera.transform.forward;
            s.properties.SetVector(DeepId, new Vector4(settings.wave.value * FXQuality.Motion, settings.rays.value, settings.edge.value, context.camera.aspect));
            // o giro volta ao mesmo lugar em 360 graus sem salto visível: o seno do shader repete a cada volta (5 e 11,3 quase inteiros)
            s.properties.SetVector(ViewId, new Vector4(Mathf.Atan2(f.x, f.z) * 2f, f.y, Time.time % 1000f, 0f));
            s.properties.SetColor(TintId, settings.tint.value); s.properties.SetColor(RayId, settings.light.value);
            context.command.BlitFullscreenTriangle(context.source, context.destination, s, 0);
        }
    }
}
