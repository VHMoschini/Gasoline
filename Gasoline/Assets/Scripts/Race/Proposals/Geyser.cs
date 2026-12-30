using UnityEngine;
using Gasoline.Combat;
using Gasoline.Core;

namespace Gasoline.Proposals
{
    /// <summary>
    /// Gêiser de bolhas: antes de estourar, o buraco borbulha e incha; depois sobe uma coluna de bolhas que joga o carro
    /// para cima dentro de uma bolha grande, que estoura no alto. Enche um pouco do medidor.
    /// </summary>
    public class Geyser : MonoBehaviour
    {
        [Tooltip("Bolhinhas de aviso, coluna de bolhas e respingo do estouro.")]
        public ParticleSystem simmer, bubbles, pop;
        [Tooltip("Domo que incha no buraco antes de estourar, e a bolha que leva o carro.")]
        public Transform dome, wrap;
        [Tooltip("Aviso: anel que pisca cada vez mais rápido, disco que enche (cheio = estoura) e facho para ver de longe.")]
        public Renderer ring, beam;
        public Transform fill;
        public Color calm = new Color(1f, 0.86f, 0.2f, 0.9f), danger = new Color(1f, 0.16f, 0.12f, 1f);
        public float radius = 3.4f, every = 6f, warn = 2.4f, last = 1.8f, phase, lift = 12f, forward = 5f, gain = 0.15f;
        public float wrapSize = 7.4f, wrapSeconds = 1.15f;

        private readonly SceneryHit _hit = new SceneryHit();
        private bool _on, _warn;
        private RaceParticipant _who;
        private float _held;
        public int Hits { get { return _hit.Count; } }

        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private MaterialPropertyBlock _b;

        private void Start() { _b = new MaterialPropertyBlock(); if (wrap != null) wrap.gameObject.SetActive(false); }

        /// <summary>Sinal de tempo: pisca de 1,5 a 6 vezes por segundo, do amarelo ao vermelho, e o disco cresce até a borda.</summary>
        private void Signal(float t)
        {
            bool wait = t < warn, on = wait || t < warn + last;
            if (ring.enabled != on) { ring.enabled = on; beam.enabled = on; fill.gameObject.SetActive(on); }
            if (!on) return;
            float u = Mathf.Clamp01(t / warn), beat = 1.5f * t + 2.25f * t * u;   // integral de 1,5 + 4,5 u
            float lit = !wait ? 1f : Mathf.Repeat(beat, 1f) < 0.55f ? 1f : 0.18f; Color c = Color.Lerp(calm, danger, wait ? u * u * (3f - 2f * u) : 1f);
            Color r = c; r.a *= lit; _b.SetColor(ColorId, r); ring.SetPropertyBlock(_b);
            r.a = c.a * lit * (wait ? 0.10f + 0.24f * u : 0.12f); _b.SetColor(ColorId, r); beam.SetPropertyBlock(_b);
            float s = wait ? Mathf.Max(0.02f, u) : 1f; fill.localScale = new Vector3(s, 1f, s);
        }

        private void FixedUpdate()
        {
            float t = Mathf.Repeat(Time.time + phase, every);
            bool warnNow = t < warn, on = t >= warn && t < warn + last;
            if (warnNow != _warn && simmer != null) { if (warnNow) simmer.Play(); else simmer.Stop(); }
            if (on != _on && bubbles != null)
            {
                if (on) bubbles.Play(); else bubbles.Stop();
                if (on && pop != null) { pop.transform.position = transform.position + Vector3.up * 0.8f; pop.Emit(16); }
            }
            _warn = warnNow; _on = on;
            if (!on) return;
            var cars = SceneryHit.Cars;
            for (int c = 0; c < cars.Count; c++)
            {
                RaceParticipant p = cars[c];
                if (p == null) continue;
                Vector3 d = p.bodyRigidbody.position - transform.position;
                if (Mathf.Abs(d.y) > 4f || new Vector2(d.x, d.z).sqrMagnitude > (radius + 0.8f) * (radius + 0.8f) || !_hit.Ready(p)) continue;
                _hit.Push(p, Vector3.up * lift + transform.forward * forward, 1f, 1.5f, 0.4f);
                CarBoost b = BoostCombat.Instance != null ? BoostCombat.Instance.Of(p) : null;
                if (b != null) b.Gain(gain, CarBoost.Source.Energy);
                if (wrap == null || (_who != null && !p.IsLocalPlayer)) continue;
                _who = p; _held = 0f; wrap.gameObject.SetActive(true);
            }
        }

        private void LateUpdate()
        {
            if (ring != null) Signal(Mathf.Repeat(Time.time + phase, every));
            if (dome != null)
            {
                float t = Mathf.Repeat(Time.time + phase, every), k = t < warn ? Mathf.Pow(t / warn, 3f) : t < warn + 0.08f ? 1.25f : 0f;
                float w = 1f + 0.09f * Mathf.Sin(Time.time * 21f) * k;
                dome.localScale = new Vector3(k * w, Mathf.Max(0.001f, k * (2f - w)), k * w);
            }
            if (_who == null || wrap == null) return;
            _held += Time.deltaTime;
            if (_held > wrapSeconds || !_who.isActiveAndEnabled)
            {
                if (pop != null) { pop.transform.position = wrap.position; pop.Emit(18); }
                wrap.gameObject.SetActive(false); _who = null; return;
            }
            float grow = Mathf.SmoothStep(0.45f, 1f, _held / 0.22f), jelly = Mathf.Sin(_held * 24f) * 0.10f * Mathf.Exp(-_held * 2.4f);
            wrap.position = _who.bodyRigidbody.transform.position + Vector3.up * 1.1f;
            if (Camera.main != null) wrap.rotation = Camera.main.transform.rotation;
            wrap.localScale = new Vector3(1f + jelly, 1f - jelly, 1f) * (wrapSize * grow);
        }
    }
}
