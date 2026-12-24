using System.Collections;
using UnityEngine;
using Gasoline.FX;

namespace Gasoline.Events
{
    /// <summary>
    /// Telégrafo de perigo (seção 3.2 do relatório de tech art): durante N segundos
    /// liga marcas no chão que pulsam (anel vermelho), faz renderers piscarem em
    /// vermelho (MaterialPropertyBlock, sem instanciar material) e toca efeitos de
    /// "vai acontecer" (fogo crescendo, poeira caindo). O pulso acelera até o fim.
    ///
    /// Não usa luz em tempo real: o brilho vem de material aditivo e do bloom.
    /// O som de aviso é opcional (o projeto ainda não tem o arquivo).
    /// </summary>
    public class TelegraphAction : TrackAction
    {
        [Header("Duração")]
        [Min(0.1f)] public float duration = 3f;
        [Tooltip("Pulsos por segundo no começo e no fim (no máximo 3/s por acessibilidade nos flashes fortes).")]
        public Vector2 pulseRate = new Vector2(1.2f, 3f);

        [Header("Marcas no chão (ligadas durante o aviso)")]
        public GameObject[] markers = new GameObject[0];
        public Color markerColor = new Color(1f, 0.15f, 0.05f, 0.9f);
        public bool keepMarkersAfter = false;

        [Header("Renderers que piscam")]
        public Renderer[] flashRenderers = new Renderer[0];
        public Color flashColor = new Color(1f, 0.25f, 0.15f, 1f);

        [Header("Efeitos que começam no aviso")]
        public ParticleSystem[] playFX = new ParticleSystem[0];

        [Header("Som (opcional, sem arquivo no projeto ainda)")]
        public AudioSource warningSound;

        [Header("Câmera")]
        [Tooltip("Vira a câmera do jogador levemente para o perigo durante o telégrafo (look-at assist, sem tirar o controle).")]
        public bool cameraAssist = true;
        [Tooltip("Ponto de interesse. Vazio = centro dos marcadores e renderers piscando.")]
        public Transform cameraFocus;
        [Tooltip("Segundos a mais de assist depois do fim do telégrafo (para ver o impacto).")]
        public float cameraAssistExtra = 0.8f;

        private static readonly int TintId = Shader.PropertyToID("_TintColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private MaterialPropertyBlock _mpb;

        protected override void Execute()
        {
            StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            for (int i = 0; i < markers.Length; i++)
                if (markers[i] != null) markers[i].SetActive(true);
            for (int i = 0; i < playFX.Length; i++)
                if (playFX[i] != null) { playFX[i].gameObject.SetActive(true); playFX[i].Play(true); }
            if (warningSound != null) warningSound.Play();
            if (cameraAssist) CameraMoments.FocusDanger(FocusPoint(), duration + cameraAssistExtra);

            float t = 0f;
            float phase = 0f;
            while (t < duration)
            {
                float dt = Time.deltaTime;
                t += dt;
                float u = Mathf.Clamp01(t / duration);
                phase += dt * Mathf.Lerp(pulseRate.x, pulseRate.y, u);
                float pulse = 0.5f + 0.5f * Mathf.Sin(phase * Mathf.PI * 2f);

                Color m = markerColor;
                m.a *= Mathf.Lerp(0.35f, 1f, pulse);
                for (int i = 0; i < markers.Length; i++)
                {
                    if (markers[i] == null) continue;
                    Renderer r = markers[i].GetComponent<Renderer>();
                    if (r == null) continue;
                    r.GetPropertyBlock(_mpb);
                    _mpb.SetColor(TintId, m);
                    r.SetPropertyBlock(_mpb);
                    markers[i].transform.localScale = Vector3.one * Mathf.Lerp(0.9f, 1.08f, pulse);
                }

                Color f = Color.Lerp(Color.white, flashColor, pulse * Mathf.Lerp(0.4f, 1f, u));
                for (int i = 0; i < flashRenderers.Length; i++)
                {
                    Renderer r = flashRenderers[i];
                    if (r == null) continue;
                    r.GetPropertyBlock(_mpb);
                    _mpb.SetColor(ColorId, f);
                    r.SetPropertyBlock(_mpb);
                }
                yield return null;
            }

            for (int i = 0; i < flashRenderers.Length; i++)
                if (flashRenderers[i] != null) flashRenderers[i].SetPropertyBlock(null);

            if (!keepMarkersAfter)
                for (int i = 0; i < markers.Length; i++)
                    if (markers[i] != null) markers[i].SetActive(false);
        }

        private Vector3 FocusPoint()
        {
            if (cameraFocus != null) return cameraFocus.position;
            Vector3 sum = Vector3.zero;
            int n = 0;
            for (int i = 0; i < markers.Length; i++)
                if (markers[i] != null) { sum += markers[i].transform.position; n++; }
            for (int i = 0; i < flashRenderers.Length; i++)
                if (flashRenderers[i] != null) { sum += flashRenderers[i].bounds.center; n++; }
            return n > 0 ? sum / n : transform.position;
        }

        public override void Revert()
        {
            for (int i = 0; i < markers.Length; i++)
                if (markers[i] != null) markers[i].SetActive(false);
            for (int i = 0; i < flashRenderers.Length; i++)
                if (flashRenderers[i] != null) flashRenderers[i].SetPropertyBlock(null);
        }
    }
}
