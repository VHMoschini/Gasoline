using UnityEngine;
using Gasoline.Core;
using Gasoline.Track;

namespace Gasoline.Proposals
{
    /// <summary>
    /// Bola de aço de pinball. Passa a corrida inteira solta na mesa, fora da pista: quica nos pinos, nos rebatedores, nas
    /// paredes e na borda da pista. De vez em quando salta a mureta e atravessa na frente do jogador; a faixa em que ela
    /// vai cruzar acende antes e vai enchendo. Só a bola principal atravessa: as extras da última volta
    /// quicam fora da pista, porque três bolas no caminho atrapalhavam (pedido do Ian).
    /// </summary>
    public class SteelBalls : MonoBehaviour
    {
        public TrackDefinition track;
        public Transform[] balls = new Transform[0], shadows = new Transform[0];
        [Tooltip("As bolas a partir deste índice só entram na última volta.")]
        public int extraFrom = 1;
        public GameObject[] lastLapOn = new GameObject[0];
        public float radius = 3.2f, speed = 58f;
        [Tooltip("Mesa: y = x * z + y. Limites: x0, z0, x1, z1. edge = meia largura da pista com acostamento.")]
        public Vector2 plane = new Vector2(0.075f, 13.875f);
        public Vector4 bounds = new Vector4(-176f, -238f, 176f, 258f);
        public float edge = 12f;
        [Tooltip("Pinos e enfeites: x, z, raio. Os primeiros estufam quando levam a bolada.")]
        public Vector3[] posts = new Vector3[0];
        public Transform[] pops = new Transform[0];
        [Header("Invasão da pista")]
        public WarnSign sign = new WarnSign();
        public Transform mark;
        public float warnSeconds = 2.4f, crossSeconds = 0.75f, every = 9f, firstAt = 12f;
        public float push = 13f, lift = 5f, keepSpeed = 0.78f;
        public ParticleSystem burst;
        [Header("Trilho de arame")]
        public Vector3[] rail = new Vector3[0];
        public Transform[] railBalls = new Transform[0];
        public float railSpeed = 26f;

        private enum Mode { Roam, Aim, Cross }
        private class Ball { public Vector2 p, v; public Mode mode; public Vector2 from, to; public float t, time, high, mix; public bool on; }

        private readonly SceneryHit _hit = new SceneryHit();
        private Ball[] _b;
        private Vector3[] _n, _r;
        private float[] _pop, _rs;
        private Vector3[] _popSize;
        private float _clock, _next, _look, _signT = -1f;
        private bool _party;
        public int Hits { get { return _hit.Count; } }
        public int Crossings { get; private set; }
        public int Bounces { get; private set; }
        public bool Warning { get { return _signT >= 0f; } }

        private void Start()
        {
            int n = track.ActiveNodeCount;
            _n = new Vector3[n]; _r = new Vector3[n];
            for (int i = 0; i < n; i++) _n[i] = track.GetActiveNode(i).position;
            for (int i = 0; i < n; i++) { Vector3 f = _n[(i + 1) % n] - _n[(i + n - 1) % n]; f.y = 0f; _r[i] = Vector3.Cross(Vector3.up, f.normalized); }
            _b = new Ball[balls.Length];
            for (int i = 0; i < balls.Length; i++)
            {
                Vector3 q = balls[i].position; float a = 2.1f + i * 1.9f;
                _b[i] = new Ball { p = new Vector2(q.x, q.z), v = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * speed, on = i < extraFrom };
                balls[i].gameObject.SetActive(_b[i].on); shadows[i].gameObject.SetActive(_b[i].on);
            }
            _pop = new float[pops.Length]; _popSize = new Vector3[pops.Length];
            for (int i = 0; i < pops.Length; i++) _popSize[i] = pops[i].localScale;
            _rs = new float[rail.Length + 1];
            for (int i = 1; i <= rail.Length; i++) _rs[i] = _rs[i - 1] + Vector3.Distance(rail[i - 1], rail[i % rail.Length]);
            _next = firstAt; sign.Hide(); mark.gameObject.SetActive(false);
        }

        private float Table(float z) { return plane.x * z + plane.y; }

        /// <summary>Distância até o eixo da pista, ponto do eixo mais perto e altura do asfalto ali.</summary>
        private float Road(Vector2 p, out Vector2 at, out float y)
        {
            int best = 0; float d = 1e9f;
            for (int i = 0; i < _n.Length; i++) { float x = _n[i].x - p.x, z = _n[i].z - p.y, e = x * x + z * z; if (e < d) { d = e; best = i; } }
            d = 1e9f; at = p; y = 0f;
            for (int s = -1; s <= 0; s++)
            {
                Vector3 a = _n[(best + s + _n.Length) % _n.Length], b = _n[(best + s + 1) % _n.Length];
                Vector2 a2 = new Vector2(a.x, a.z), ab = new Vector2(b.x, b.z) - a2; float k = Mathf.Clamp01(Vector2.Dot(p - a2, ab) / Mathf.Max(0.01f, ab.sqrMagnitude));
                Vector2 q = a2 + ab * k; float e = (p - q).magnitude;
                if (e < d) { d = e; at = q; y = Mathf.Lerp(a.y, b.y, k); }
            }
            return d;
        }

        private void Bounce(Ball b, Vector2 n, float kick)
        {
            float into = Vector2.Dot(b.v, n);
            if (into >= 0f) return;
            b.v -= 2f * into * n;
            float a = Random.Range(-0.16f, 0.16f), c = Mathf.Cos(a), s = Mathf.Sin(a);
            b.v = new Vector2(b.v.x * c - b.v.y * s, b.v.x * s + b.v.y * c).normalized * (speed * kick);
            if (Vector2.Dot(b.v, n) < 8f) b.v += n * 14f;
            Bounces++;
            if (burst != null && kick > 1.1f) { burst.transform.position = new Vector3(b.p.x - n.x * radius, Table(b.p.y) + 2f, b.p.y - n.y * radius); burst.Emit(5); }
        }

        private void Roam(Ball b, float dt)
        {
            b.v.y -= 9f * dt;   // a mesa é inclinada
            b.v = b.v.normalized * Mathf.MoveTowards(b.v.magnitude, speed, 26f * dt);
            b.p += b.v * dt;
            if (b.p.x < bounds.x + radius) { b.p.x = bounds.x + radius; Bounce(b, Vector2.right, 1f); }
            if (b.p.x > bounds.z - radius) { b.p.x = bounds.z - radius; Bounce(b, Vector2.left, 1f); }
            if (b.p.y < bounds.y + radius) { b.p.y = bounds.y + radius; Bounce(b, Vector2.up, 1.15f); }
            if (b.p.y > bounds.w - radius) { b.p.y = bounds.w - radius; Bounce(b, Vector2.down, 1f); }
            for (int i = 0; i < posts.Length; i++)
            {
                float x = b.p.x - posts[i].x, z = b.p.y - posts[i].y, r = posts[i].z + radius, e = x * x + z * z;
                if (e >= r * r) continue;
                Vector2 n = e > 0.01f ? new Vector2(x, z) / Mathf.Sqrt(e) : Vector2.up;
                b.p = new Vector2(posts[i].x, posts[i].y) + n * r;
                Bounce(b, n, i < pops.Length ? 1.45f : 1.05f);
                if (i < pops.Length) _pop[i] = 1f;
            }
            Vector2 at; float y, d = Road(b.p, out at, out y), clear = edge + radius + 0.9f;
            if (d < clear) { Vector2 n = d > 0.01f ? (b.p - at) / d : Vector2.right; b.p = at + n * clear; Bounce(b, n, 1f); }
        }

        /// <summary>Procura um ponto na frente do jogador em que a bola chegue junto com ele, por um caminho livre.</summary>
        private bool Plan(RaceParticipant who)
        {
            Vector3 v = who.sphereRigidbody.linearVelocity; v.y = 0f;
            float near = Mathf.Max(20f, v.magnitude) * warnSeconds + 8f, walked = 0f; int n = who.NodeHint % _n.Length;
            for (int guard = 0; walked < near && guard < 80; guard++) { walked += Vector3.Distance(_n[n], _n[(n + 1) % _n.Length]); n = (n + 1) % _n.Length; }
            float travel = warnSeconds - crossSeconds * 0.5f, reach = edge + radius + 2.5f;
            for (int j = 0; j < 9; j++, n = (n + 1) % _n.Length)
                for (int i = 0; i < Mathf.Min(extraFrom, _b.Length); i++)   // as extras nunca invadem
                {
                    Ball b = _b[i];
                    if (!b.on || b.mode != Mode.Roam) continue;
                    Vector2 c = new Vector2(_n[n].x, _n[n].z), r = new Vector2(_r[n].x, _r[n].z); float s = Vector2.Dot(b.p - c, r) >= 0f ? 1f : -1f;
                    Vector2 e = c + r * s * reach, x = c - r * s * reach, at; float y, far = (e - b.p).magnitude;
                    if (far < travel * 22f || far > travel * 100f) continue;
                    if (Road(x - r * s * 5f, out at, out y) < edge + radius + 1f || x.x < bounds.x + 4f || x.x > bounds.z - 4f || x.y < bounds.y + 4f || x.y > bounds.w - 4f) continue;
                    bool open = true;
                    for (int k = 0; k <= 14 && open; k++) open = Road(Vector2.Lerp(b.p, e, k / 14f), out at, out y) > edge + radius * 0.8f;
                    if (!open) continue;
                    b.mode = Mode.Aim; b.from = b.p; b.to = e; b.t = 0f; b.time = travel; b.v = (x - e) / crossSeconds; b.high = Mathf.Min(7f, far * 0.07f);
                    _signT = 0f;
                    Vector3 o = _n[n] + _r[n] * s * edge + Vector3.up * 0.1f, dir = -_r[n] * s;
                    mark.SetPositionAndRotation(o, Quaternion.LookRotation(dir)); mark.gameObject.SetActive(true);
                    return true;
                }
            return false;
        }

        private void Party(RaceDirector d)
        {
            RaceParticipant p = d.LocalPlayer != null && !d.LocalPlayer.finished ? d.LocalPlayer : d.Leader;
            if (p == null || p.lap < d.TotalLaps || d.TotalLaps < 2) return;
            _party = true;
            for (int i = extraFrom; i < _b.Length; i++) { _b[i].on = true; balls[i].gameObject.SetActive(true); shadows[i].gameObject.SetActive(true); }
            for (int i = 0; i < lastLapOn.Length; i++) lastLapOn[i].SetActive(true);
            RaceSignals.RaiseCameraShake(0.6f, 0.7f);
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            RaceDirector d = RaceDirector.Instance;
            bool racing = d != null && d.IsRacing;
            if (racing)
            {
                _clock += dt; _look -= dt;
                if (!_party) Party(d);
                if (_clock > _next && _signT < 0f && _look <= 0f)
                {
                    _look = 0.08f;
                    RaceParticipant who = d.LocalPlayer != null && !d.LocalPlayer.finished ? d.LocalPlayer : d.Leader;
                    if (who != null && Plan(who)) _next = _clock + warnSeconds + every * Random.Range(0.8f, 1.3f);
                }
            }
            if (_signT >= 0f)
            {
                _signT += dt; sign.Show(_signT, warnSeconds - crossSeconds * 0.5f);
                if (_signT > warnSeconds + crossSeconds * 0.6f) { _signT = -1f; sign.Hide(); mark.gameObject.SetActive(false); }
            }
            var cars = SceneryHit.Cars;
            for (int i = 0; i < _b.Length; i++)
            {
                Ball b = _b[i];
                if (!b.on) continue;
                float hop = 0f;
                if (b.mode == Mode.Roam) Roam(b, dt);
                else
                {
                    b.t += dt; float k = Mathf.Clamp01(b.t / b.time);
                    b.p = Vector2.Lerp(b.from, b.to, k);
                    if (b.mode == Mode.Aim) { hop = Mathf.Sin(k * Mathf.PI) * b.high; if (k >= 1f) { b.mode = Mode.Cross; b.from = b.to; b.to = b.from + b.v * crossSeconds; b.t = 0f; b.time = crossSeconds; Crossings++; } }
                    else if (k >= 1f) { b.mode = Mode.Roam; b.v = b.v.normalized * speed; }
                }
                b.mix = Mathf.MoveTowards(b.mix, b.mode == Mode.Roam ? 0f : 1f, dt * 3f);
                float y = Table(b.p.y);
                if (b.mix > 0f)
                {
                    // sobe a borda, passa por cima da mureta e desce do outro lado
                    Vector2 at; float road, off = Road(b.p, out at, out road), near = 1f - Mathf.Clamp01((off - edge - 0.5f) / 6f), curb = (off - edge) / 2.2f;
                    y = Mathf.Lerp(y, Mathf.Max(y, road), near * near * (3f - 2f * near)) + b.mix * 1.5f * Mathf.Exp(-curb * curb);
                }
                Vector3 p = new Vector3(b.p.x, y + radius + hop, b.p.y);
                balls[i].position = p;
                shadows[i].position = new Vector3(p.x, y + 0.12f, p.z); shadows[i].localScale = Vector3.one * (1f + hop * 0.06f);
                for (int c = 0; c < cars.Count; c++)
                {
                    RaceParticipant car = cars[c];
                    if (car == null) continue;
                    Vector3 e = car.bodyRigidbody.position - p; float reach = radius + 1.2f;
                    if (Mathf.Abs(e.y) > radius + 1.5f) continue;
                    e.y = 0f;
                    if (e.sqrMagnitude > reach * reach || !_hit.Ready(car)) continue;
                    Vector3 way = new Vector3(b.v.x, 0f, b.v.y).normalized;
                    if (burst != null) { burst.transform.position = Vector3.Lerp(p, car.bodyRigidbody.position, 0.5f); burst.Emit(22); }
                    _hit.Push(car, (e.normalized + way * 0.6f).normalized * push + Vector3.up * lift, keepSpeed, 1.2f, 0.7f);
                }
            }
            for (int i = 0; i < pops.Length; i++)
            {
                if (_pop[i] <= 0f) continue;
                _pop[i] = Mathf.Max(0f, _pop[i] - dt / 0.35f);
                float s = 1f + 0.22f * Mathf.Sin(_pop[i] * Mathf.PI); pops[i].localScale = Vector3.Scale(_popSize[i], new Vector3(s, 2f - s, s));
            }
            float len = _rs[rail.Length];
            for (int i = 0; i < railBalls.Length && len > 1f; i++)
            {
                float s = Mathf.Repeat(Time.time * railSpeed + i * len / railBalls.Length, len); int k = 0;
                while (k < rail.Length - 1 && _rs[k + 1] < s) k++;
                railBalls[i].position = Vector3.Lerp(rail[k], rail[(k + 1) % rail.Length], Mathf.InverseLerp(_rs[k], _rs[k + 1], s));
            }
        }
    }
}
