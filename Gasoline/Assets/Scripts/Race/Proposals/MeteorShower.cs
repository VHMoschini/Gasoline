using UnityEngine;
using Gasoline.Core;
using Gasoline.Track;

namespace Gasoline.Proposals
{
    /// <summary>
    /// Cometas que caem na pista à frente do jogador. O alvo acende no chão bem antes, onde o jogador vai estar quando ele
    /// bater, e vai enchendo do meio para a borda: cheio = impacto. O cometa vem de frente, com rastro de fogo, e deixa a
    /// pista marcada por uns segundos. Sempre num lado, nunca no meio: dá para desviar.
    /// </summary>
    public class MeteorShower : MonoBehaviour
    {
        public TrackDefinition track;
        [Tooltip("Cada cometa: o conjunto (rocha e rastro), a rocha que gira, o aviso no chão, a marca queimada e a onda de choque.")]
        public Transform[] rocks = new Transform[0], cores = new Transform[0], marks = new Transform[0], scars = new Transform[0], waves = new Transform[0];
        public WarnSign[] signs = new WarnSign[0];
        public ParticleSystem dust, sparks;
        [Tooltip("warnSeconds = aviso inteiro; fallSeconds = quanto antes do impacto o cometa aparece no céu.")]
        public float every = 2.6f, warnSeconds = 3.6f, fallSeconds = 2.3f, hitRadius = 5.4f, far = 260f, lift = 9f, push = 9f, scarSeconds = 7f;
        [Tooltip("Metros além de onde o jogador vai estar no impacto.")]
        public Vector2 ahead = new Vector2(2f, 45f);

        private readonly SceneryHit _hit = new SceneryHit();
        private Vector3[] _at, _from;
        private float[] _t, _scar;
        private Vector3[] _coreSize;
        private float _next = 5f;
        private int _slot;
        public int Hits { get { return _hit.Count; } }

        private void Awake()
        {
            int n = rocks.Length;
            _at = new Vector3[n]; _from = new Vector3[n]; _t = new float[n]; _scar = new float[n]; _coreSize = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                _t[i] = _scar[i] = -1f; _coreSize[i] = scars[i].localScale;
                rocks[i].gameObject.SetActive(false); marks[i].gameObject.SetActive(false); scars[i].gameObject.SetActive(false); waves[i].gameObject.SetActive(false);
            }
        }

        private void Aim(RaceDirector d)
        {
            RaceParticipant who = d.LocalPlayer != null && !d.LocalPlayer.finished ? d.LocalPlayer : d.Leader;
            if (who == null) return;
            Vector3 v = who.sphereRigidbody.linearVelocity; v.y = 0f;
            float meters = Mathf.Max(18f, v.magnitude) * warnSeconds + Random.Range(ahead.x, ahead.y), walked = 0f;
            int n = who.NodeHint;
            for (int guard = 0; walked < meters && guard < 90; guard++) { walked += Vector3.Distance(track.GetActiveNode(n).position, track.GetActiveNode(n + 1).position); n++; }
            TrackNode node = track.GetActiveNode(n);
            Vector3 fwd = (track.GetActiveNode(n + 1).position - node.position).normalized, right = Vector3.Cross(Vector3.up, fwd).normalized;
            int i = _slot; _slot = (_slot + 1) % rocks.Length;
            _at[i] = node.PointAt((Random.value < 0.5f ? -1f : 1f) * Random.Range(0.42f, 0.66f));
            _from[i] = (fwd * 0.75f + right * Random.Range(-0.55f, 0.55f) + Vector3.up * 0.8f).normalized * far;
            _t[i] = 0f;
            Quaternion flat = Quaternion.LookRotation(fwd, Vector3.Cross(fwd, right));
            marks[i].SetPositionAndRotation(_at[i], flat); marks[i].gameObject.SetActive(true);
            scars[i].gameObject.SetActive(false); _scar[i] = -1f;
            scars[i].SetPositionAndRotation(_at[i] + Vector3.up * 0.06f, flat); waves[i].SetPositionAndRotation(_at[i] + Vector3.up * 0.2f, flat);
        }

        private void FixedUpdate()
        {
            RaceDirector d = RaceDirector.Instance;
            if (d == null || !d.IsRacing) return;
            float dt = Time.fixedDeltaTime;
            if (d.RaceTime > _next && _t[_slot] < 0f) { _next = d.RaceTime + every * Random.Range(0.75f, 1.25f); Aim(d); }
            for (int i = 0; i < rocks.Length; i++)
            {
                if (_scar[i] >= 0f)
                {
                    float s = _scar[i] += dt, w = s / 0.55f;
                    scars[i].localScale = _coreSize[i] * (Mathf.SmoothStep(0.6f, 1f, s / 0.12f) * Mathf.SmoothStep(1f, 0f, (s - scarSeconds) / 0.6f) + 0.001f);
                    if (waves[i].gameObject.activeSelf != w < 1f) waves[i].gameObject.SetActive(w < 1f);
                    if (w < 1f) waves[i].localScale = new Vector3(1f, 1f - w * w, 1f) * Mathf.Lerp(0.5f, 3.2f, Mathf.Sqrt(w));
                    if (s > scarSeconds + 0.6f) { _scar[i] = -1f; scars[i].gameObject.SetActive(false); }
                }
                if (_t[i] < 0f) continue;
                _t[i] += dt;
                signs[i].Show(_t[i], warnSeconds);
                float left = (warnSeconds - _t[i]) / fallSeconds;
                bool sky = left <= 1f;
                if (rocks[i].gameObject.activeSelf != sky) rocks[i].gameObject.SetActive(sky);
                if (sky)
                {
                    rocks[i].SetPositionAndRotation(_at[i] + _from[i] * Mathf.Max(0f, left), Quaternion.LookRotation(-_from[i]));
                    rocks[i].localScale = Vector3.one * Mathf.SmoothStep(0.1f, 1f, (1f - left) * 5f);
                    cores[i].Rotate(170f * dt, 110f * dt, 0f, Space.World);
                }
                if (_t[i] < warnSeconds) continue;
                _t[i] = -1f; _scar[i] = 0f;
                rocks[i].gameObject.SetActive(false); marks[i].gameObject.SetActive(false); scars[i].gameObject.SetActive(true); waves[i].gameObject.SetActive(true);
                Land(_at[i]);
            }
        }

        private void Land(Vector3 at)
        {
            if (dust != null) { dust.transform.position = at + Vector3.up; dust.Emit(16); }
            if (sparks != null) { sparks.transform.position = at + Vector3.up; sparks.Emit(26); }
            var cars = SceneryHit.Cars;
            for (int c = 0; c < cars.Count; c++)
            {
                RaceParticipant p = cars[c];
                if (p == null) continue;
                Vector3 d = p.bodyRigidbody.position - at;
                if (p.IsLocalPlayer && d.magnitude < 90f) RaceSignals.RaiseCameraShake(Mathf.Lerp(0.8f, 0.1f, d.magnitude / 90f), 0.35f);
                if (Mathf.Abs(d.y) > 4f) continue;
                d.y = 0f;
                if (d.magnitude > hitRadius + 1f || !_hit.Ready(p)) continue;
                _hit.Push(p, d.normalized * push + Vector3.up * lift, 0.7f, 1.5f, 0.8f);
            }
        }
    }
}
