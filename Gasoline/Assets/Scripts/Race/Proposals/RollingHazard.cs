using UnityEngine;
using Gasoline.Core;

namespace Gasoline.Proposals
{
    /// <summary>
    /// Bolas que rolam por um caminho e recomeçam (limões gigantes ladeira abaixo, a bola de aço do pinball).
    /// Empurram o carro para o lado; nunca o prendem.
    /// </summary>
    public class RollingHazard : MonoBehaviour
    {
        public Vector3[] path = new Vector3[0];
        public Transform[] balls = new Transform[0];
        public float radius = 1.8f, speed = 16f;
        [Tooltip("Metros entre uma bola e a seguinte.")]
        public float spacing = 40f;
        [Tooltip("Altura dos quiques (m) e metros entre eles.")]
        public float hop = 1.2f, hopEvery = 14f;
        public float push = 11f, lift = 5f, keepSpeed = 0.8f;
        [Tooltip("O caminho fecha nele mesmo.")]
        public bool closed;
        [Tooltip("As bolas a partir deste índice só entram na última volta. -1 = todas desde o começo.")]
        public int lastLapFrom = -1;
        [Tooltip("Desvio lateral de cada bola em relação ao caminho (m). Vazio = no meio.")]
        public float[] lanes = new float[0];
        public GameObject[] lastLapOn = new GameObject[0], lastLapOff = new GameObject[0];

        [Tooltip("Estouro na batida (suco, faíscas).")]
        public ParticleSystem burst;
        [Tooltip("Quanto a bola amassa e salta quando um carro bate nela. 0 = dura (aço).")]
        public float squash = 0.45f, bounce = 9f;

        private float[] _soft, _up, _vup, _aside, _vaside;
        private Vector3[] _scale;
        private readonly SceneryHit _hit = new SceneryHit();
        private float[] _s;
        private float _length, _t, _party = -1f;
        public int Hits { get { return _hit.Count; } }

        private void Start()
        {
            _s = new float[path.Length];
            for (int i = 1; i < path.Length; i++) _s[i] = _s[i - 1] + Vector3.Distance(path[i], path[i - 1]);
            _soft = new float[balls.Length]; _up = new float[balls.Length]; _vup = new float[balls.Length]; _aside = new float[balls.Length]; _vaside = new float[balls.Length];
            _scale = new Vector3[balls.Length];
            for (int i = 0; i < balls.Length; i++) _scale[i] = balls[i].localScale;
            _length = path.Length > 0 ? _s[path.Length - 1] : 0f;
        }

        private Vector3 At(float s, out Vector3 fwd)
        {
            int lo = 0, hi = path.Length - 1;
            while (hi - lo > 1) { int m = (lo + hi) / 2; if (_s[m] <= s) lo = m; else hi = m; }
            fwd = (path[hi] - path[lo]).normalized;
            return Vector3.Lerp(path[lo], path[hi], Mathf.InverseLerp(_s[lo], _s[hi], s));
        }

        /// <summary>Alguém abriu a última volta: solta as bolas extras.</summary>
        private void Party()
        {
            RaceDirector d = RaceDirector.Instance;
            if (d == null || !d.IsRacing) return;
            RaceParticipant p = d.LocalPlayer != null && !d.LocalPlayer.finished ? d.LocalPlayer : d.Leader;
            if (p == null || p.lap < d.TotalLaps || d.TotalLaps < 2) return;
            _party = _t;
            for (int i = 0; i < lastLapOn.Length; i++) lastLapOn[i].SetActive(true);
            for (int i = 0; i < lastLapOff.Length; i++) lastLapOff[i].SetActive(false);
            RaceSignals.RaiseCameraShake(0.7f, 0.8f);
        }

        private void FixedUpdate()
        {
            if (_length < 1f) return;
            float dt = Time.fixedDeltaTime;
            _t += speed * dt;
            var cars = SceneryHit.Cars;
            if (lastLapFrom >= 0 && _party < 0f) Party();
            float span = closed ? _length : Mathf.Max(_length, spacing * balls.Length);
            for (int i = 0; i < balls.Length; i++)
            {
                bool extra = lastLapFrom >= 0 && i >= lastLapFrom;
                // as bolas extras saem todas do começo do caminho, uma atrás da outra
                float s = extra ? _party < 0f ? -1f : _t - _party - (i - lastLapFrom) * spacing * 0.12f : Mathf.Repeat(_t - i * spacing, span);
                if (extra && s > 0f) s = Mathf.Repeat(s, _length);
                bool on = s >= 0f && s < _length;
                if (balls[i].gameObject.activeSelf != on) balls[i].gameObject.SetActive(on);
                if (!on) continue;
                Vector3 fwd, p = At(s, out fwd);
                if (i < lanes.Length) p += Vector3.Cross(Vector3.up, fwd).normalized * lanes[i];
                p.y += radius + Mathf.Abs(Mathf.Sin(s / hopEvery * Mathf.PI)) * hop;
                // depois da batida: salta para o lado, amassa e volta para a linha dela
                _vup[i] -= 26f * dt; _up[i] += _vup[i] * dt;
                if (_up[i] <= 0f) { if (_vup[i] < -6f && squash > 0f) _soft[i] = Mathf.Max(_soft[i], 0.6f); _up[i] = 0f; _vup[i] = 0f; }
                _aside[i] = Mathf.Clamp(_aside[i] + _vaside[i] * dt, -7f, 7f); _vaside[i] = (_vaside[i] - _aside[i] * 3f * dt) * Mathf.Exp(-1.6f * dt);
                p += Vector3.up * _up[i] + Vector3.Cross(Vector3.up, fwd).normalized * _aside[i];
                if (_soft[i] > 0f)
                {
                    _soft[i] = Mathf.Max(0f, _soft[i] - dt / 0.55f);
                    float j = Mathf.Sin((1f - _soft[i]) * 15f) * _soft[i] * squash;
                    balls[i].localScale = Vector3.Scale(_scale[i], new Vector3(1f + j, 1f - j, 1f + j));
                }
                balls[i].position = p;
                balls[i].Rotate(Vector3.Cross(Vector3.up, fwd).normalized, speed * dt / radius * Mathf.Rad2Deg, Space.World);
                for (int c = 0; c < cars.Count; c++)
                {
                    RaceParticipant car = cars[c];
                    if (car == null) continue;
                    Vector3 d = car.bodyRigidbody.position - p;
                    float reach = radius + 1.3f;
                    if (d.sqrMagnitude > reach * reach || !_hit.Ready(car)) continue;
                    // para o lado em que o carro já está, e um pouco para a frente dele
                    Vector3 side = Vector3.Cross(Vector3.up, fwd);
                    side *= Vector3.Dot(d, side) >= 0f ? 1f : -1f;
                    _soft[i] = 1f; _vup[i] = bounce; _up[i] = Mathf.Max(_up[i], 0.01f); _vaside[i] -= Mathf.Sign(Vector3.Dot(side, Vector3.Cross(Vector3.up, fwd))) * bounce;
                    if (burst != null) { burst.transform.position = Vector3.Lerp(p, car.bodyRigidbody.position, 0.5f); burst.Emit(18); }
                    _hit.Push(car, side * push + Vector3.up * lift, keepSpeed, 0.8f, 0.6f);
                }
            }
        }
    }
}
