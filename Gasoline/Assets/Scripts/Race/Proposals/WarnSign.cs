using System;
using UnityEngine;

namespace Gasoline.Proposals
{
    /// <summary>
    /// Aviso de "vai cair aqui": contorno que pisca cada vez mais rápido, do amarelo ao vermelho, miolo que vai enchendo
    /// (cheio = bateu) e uma luz de pé para ver de longe. As três partes usam material Gasoline/Bubble.
    /// </summary>
    [Serializable]
    public class WarnSign
    {
        public Renderer ring, beam;
        public Transform fill;
        [Tooltip("O miolo enche ao longo do comprimento (+Z), e não do centro para fora.")]
        public bool along;
        public Color calm = new Color(1f, 0.86f, 0.2f, 0.95f), danger = new Color(1f, 0.14f, 0.10f, 1f);
        public float beamPower = 0.42f;

        private static readonly int ColorId = Shader.PropertyToID("_Color");
        [NonSerialized] private MaterialPropertyBlock _b;
        [NonSerialized] private Renderer _fill;
        [NonSerialized] private Camera _cam;

        public void Hide()
        {
            if (ring != null) ring.enabled = false;
            if (beam != null) beam.enabled = false;
            if (fill != null) fill.gameObject.SetActive(false);
        }

        /// <summary>t = segundos desde que o aviso apareceu; warn = quando bate. Depois de warn fica aceso, sem piscar.</summary>
        public void Show(float t, float warn)
        {
            if (_b == null) { _b = new MaterialPropertyBlock(); _fill = fill.GetComponent<Renderer>(); }
            float u = Mathf.Clamp01(t / warn), beat = 1.5f * t + 2.25f * t * u;   // de 1,5 a 6 piscadas por segundo
            bool wait = t < warn;
            float lit = !wait || Mathf.Repeat(beat, 1f) < 0.55f ? 1f : 0.3f, enter = Mathf.Clamp01(t / 0.2f);
            Color c = Color.Lerp(calm, danger, u * u * (3f - 2f * u)), r = c;
            ring.enabled = beam.enabled = true;
            if (!fill.gameObject.activeSelf) fill.gameObject.SetActive(true);
            r.a = c.a * lit * enter; _b.SetColor(ColorId, r); ring.SetPropertyBlock(_b);
            // quem atravessa a luz não pode ficar com a tela inteira tingida: ela some perto da câmera
            if (_cam == null) _cam = Camera.main;
            float far = _cam != null ? Mathf.Clamp01((Vector3.Distance(_cam.transform.position, beam.bounds.center) - 14f) / 26f) : 1f;
            r.a = c.a * enter * far * beamPower * (0.35f + 0.65f * u) * (0.6f + 0.4f * lit); _b.SetColor(ColorId, r); beam.SetPropertyBlock(_b);
            r.a = 0.85f * enter; _b.SetColor(ColorId, r); _fill.SetPropertyBlock(_b);
            float s = Mathf.Max(0.02f, u);
            fill.localScale = along ? new Vector3(1f, 1f, s) : new Vector3(s, 1f, s);
        }
    }
}
