using System;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

namespace Gasoline.FX
{
    /// <summary>
    /// Motion blur da câmera para celular: uma passada, sem textura de profundidade nem de movimento.
    /// Quem liga é o <see cref="PostFXQuality"/>, conforme a opção do jogador (GameSettings.MotionBlur).
    /// O shader fica numa pasta Resources para entrar no APK sem ligação em cena.
    /// </summary>
    [Serializable]
    [PostProcess(typeof(CameraBlurRenderer), PostProcessEvent.BeforeStack, "Gasoline/Camera Blur", false)]
    public sealed class CameraBlur : PostProcessEffectSettings
    {
        [Tooltip("Tempo de obturador (s): quanto do movimento vira borrão. Não depende do FPS.")]
        public FloatParameter shutter = new FloatParameter { value = 1f / 90f };
        [Tooltip("Borrão máximo, em fração da altura da tela.")]
        public FloatParameter maxLength = new FloatParameter { value = 0.04f };

        /// <summary>Carro do jogador: fica nítido. Sem ele não há borrão (abertura do mapa, menus).</summary>
        [NonSerialized] public static Transform Car;

        public override bool IsEnabledAndSupported(PostProcessRenderContext context)
        {
            return enabled.value && Car != null && Application.isPlaying && !context.isSceneView && !context.stereoActive;
        }
    }

    [UnityEngine.Scripting.Preserve]
    public sealed class CameraBlurRenderer : PostProcessEffectRenderer<CameraBlur>
    {
        private const float CorridorHalf = 9f, Ceiling = 14f, Far = 150f;
        private static readonly int PrevId = Shader.PropertyToID("_BlurPrev"), TanId = Shader.PropertyToID("_BlurTan"),
            UpId = Shader.PropertyToID("_BlurUp"), SideId = Shader.PropertyToID("_BlurSide"),
            RoomId = Shader.PropertyToID("_BlurRoom"), CarId = Shader.PropertyToID("_BlurCar");

        private Shader _shader;
        private Vector3 _pos;
        private Quaternion _rot;
        private int _frame = -10;

        public override void Init() { _shader = Resources.Load<Shader>("CameraBlur"); }

        public override void Render(PostProcessRenderContext context)
        {
            Camera cam = context.camera;
            Transform t = cam.transform;
            Vector3 pos = t.position;
            Quaternion rot = t.rotation;
            float dt = Time.deltaTime;

            // corte de câmera, reset do carro ou pausa: nada de borrão neste quadro
            Vector3 move = pos - _pos;
            Quaternion turn = Quaternion.Inverse(_rot) * rot;
            bool still = _shader == null || dt <= 0f || _frame != Time.frameCount - 1
                         || move.sqrMagnitude > 64f || Quaternion.Angle(_rot, rot) > 20f;
            Quaternion oldInv = Quaternion.Inverse(_rot);
            _pos = pos; _rot = rot; _frame = Time.frameCount;
            if (still) { context.command.BlitFullscreenTriangle(context.source, context.destination); return; }

            float k = settings.shutter.value / dt;
            // quadro lento: com k < 1 só parte do movimento conta; k > 1 prolonga
            Quaternion q = Quaternion.SlerpUnclamped(Quaternion.identity, turn, k);
            Vector3 shift = oldInv * move * k;
            // Transform usa z para a frente; o shader usa z negativo para a frente
            Matrix4x4 flip = Matrix4x4.Scale(new Vector3(1f, 1f, -1f));
            Matrix4x4 prev = flip * Matrix4x4.TRS(shift, q, Vector3.one) * flip;

            float tan = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            Vector3 car = CameraBlur.Car.position;
            Vector3 fwd = Vector3.ProjectOnPlane(t.forward, Vector3.up).normalized;
            Quaternion inv = Quaternion.Inverse(rot);
            Vector3 up = inv * Vector3.up, side = inv * Vector3.Cross(Vector3.up, fwd);
            float height = Mathf.Clamp(pos.y - car.y, 1f, 6f);

            Vector3 mid = cam.WorldToViewportPoint(car + Vector3.up * 0.6f);
            float size = mid.z > 0.5f ? 1f / (2f * tan * mid.z) : 0f;      // 1 m na altura da tela
            Vector4 ellipse = size > 0f
                ? new Vector4(mid.x, mid.y, cam.aspect / (2.2f * size), 1f / (1.5f * size))
                : new Vector4(-9f, -9f, 1f, 1f);

            PropertySheet sheet = context.propertySheets.Get(_shader);
            sheet.properties.SetMatrix(PrevId, prev);
            sheet.properties.SetVector(TanId, new Vector4(tan * cam.aspect, tan, 1f / (tan * cam.aspect), 1f / tan));
            sheet.properties.SetVector(UpId, new Vector4(up.x, up.y, -up.z, 1f / height));
            sheet.properties.SetVector(SideId, new Vector4(side.x, side.y, -side.z, 1f / CorridorHalf));
            sheet.properties.SetVector(RoomId, new Vector4(1f / Ceiling, 1f / Far, settings.maxLength.value, cam.aspect));
            sheet.properties.SetVector(CarId, ellipse);
            context.command.BlitFullscreenTriangle(context.source, context.destination, sheet, FXQuality.IsHigh ? 1 : 0);
        }
    }
}
