using System.Collections.Generic;
using UnityEngine;
using Gasoline.AI;
using Gasoline.Core;
using Gasoline.FX;
using Gasoline.Track;

namespace Gasoline.Proposals
{
    /// <summary>
    /// A torradeira que arremessa sem parar o carro. Ela se arma conforme o carro se aproxima: a alavanca desce, a resistência
    /// acende, as três lâmpadas contam e o corpo encolhe tremendo. O carro atravessa embalado, pisa na mola da saída e ela solta
    /// tudo de uma vez: carro, torradas e fumaça. O tempo de voo sai da velocidade de entrada. O +Z daqui é o sentido da saída.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class ToasterLaunch : MonoBehaviour
    {
        public Transform landing;
        [Tooltip("Rota da prateleira: o bot que cai aqui passa a seguir por ela.")] public TrackDefinition track;
        public string routeId = "prateleira";
        [Tooltip("A que distância da mola (m) ela começa a se armar.")] public float approach = 46f;
        [Tooltip("Meia largura da entrada (m).")] public float halfWidth = 8.5f;
        [Tooltip("Altura do voo acima da saída (m).")] public float apex = 10f;
        public Vector2 flightSeconds = new Vector2(1.05f, 1.4f), landSpeed = new Vector2(27f, 33f);

        [Header("Peças")]
        public Transform toaster, lever, hot, tray;
        public Transform[] lamps = new Transform[0], toasts = new Transform[0];
        public ParticleSystem steam, burst;
        public float leverDrop = 6f, trayDrop = 0.34f, trayKick = 2.6f, toastHeight = 26f;

        private class Rider { public RaceParticipant p; public Vector3 from, velocity; public float t, seconds, pull, gravity; }
        private readonly List<Rider> _riders = new List<Rider>();
        private readonly Dictionary<RaceParticipant, float> _done = new Dictionary<RaceParticipant, float>();
        private float _charge, _popped = -99f;
        private Vector3 _leverRest, _trayRest, _hotSize, _size;
        private Vector3[] _toastRest;
        private Quaternion[] _toastTurn;
        private int _tick;
        public int Launches { get; private set; }

        private void Awake() { GetComponent<BoxCollider>().isTrigger = true; }

        private void Start()
        {
            _leverRest = lever.localPosition; _trayRest = tray.localPosition; _hotSize = hot.localScale; _size = toaster.localScale;
            _toastRest = new Vector3[toasts.Length]; _toastTurn = new Quaternion[toasts.Length];
            for (int i = 0; i < toasts.Length; i++) { _toastRest[i] = toasts[i].position; _toastTurn[i] = toasts[i].rotation; }
            hot.gameObject.SetActive(false);
            foreach (Transform l in lamps) l.gameObject.SetActive(false);
        }

        private void OnTriggerStay(Collider other)
        {
            RaceParticipant p = other.GetComponentInParent<RaceParticipant>();
            float last;
            if (!CarGrab.CanGrab(p) || p.car.gravity <= 0f) return;
            if (_done.TryGetValue(p, out last) && Time.time - last < 3f) return;
            _done[p] = Time.time;

            // mesma direção e embalo de quem entrou: a parábola só completa o que falta para chegar na prateleira
            SphereCollider ball = p.sphereRigidbody.GetComponent<SphereCollider>();
            float rest = ball != null ? ball.radius * p.sphereRigidbody.transform.lossyScale.y : 0.5f;
            Vector3 from = p.sphereRigidbody.position, to = landing.position + Vector3.up * rest + landing.right * (Vector3.Dot(from - transform.position, transform.right) * 0.4f);
            float speed = Mathf.Max(1f, Vector3.Dot(p.sphereRigidbody.linearVelocity, transform.forward)), far = new Vector2(to.x - from.x, to.z - from.z).magnitude;
            Rider r = new Rider { p = p, from = from, seconds = Mathf.Clamp(far / speed, flightSeconds.x, flightSeconds.y), gravity = p.car.gravity };
            float rise = Mathf.Max(apex, to.y - from.y + 2f), root = (Mathf.Sqrt(2f * rise) + Mathf.Sqrt(2f * (rise - (to.y - from.y)))) / r.seconds;
            r.pull = root * root;
            r.velocity = (to - from) / r.seconds + Vector3.up * (0.5f * r.pull * r.seconds);
            _riders.Add(r);
            p.car.gravity = 0f;
            p.safetyGraceUntil = Mathf.Max(p.safetyGraceUntil, Time.time + r.seconds + 1f);
            Guide(p);
            CarCartoon.Of(p).Kick(7f);
            if (p.IsLocalPlayer) RaceSignals.RaiseCameraShake(0.7f, 0.3f);

            _popped = Time.time; _charge = 0f; Launches++;
            if (steam != null) steam.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (burst != null) burst.Play(true);
        }

        private void Guide(RaceParticipant p)
        {
            AIDriver ai = p.GetComponent<AIDriver>();
            TrackBranch b = track != null ? track.branches.Find(q => q.routeId == routeId) : null;
            if (ai == null || !ai.enabled || b == null) return;
            List<TrackNode> path = new List<TrackNode>(track.nodes.Count + b.nodes.Length);
            for (int i = 0; i < b.entryNode; i++) path.Add(track.nodes[i]);
            path.AddRange(b.nodes);
            int end = path.Count + 1;
            for (int i = b.exitNode; i < track.nodes.Count; i++) path.Add(track.nodes[i]);
            ai.CommitToPath(path, end);
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime, near = 0f;
            var cars = SceneryHit.Cars;
            for (int i = 0; i < cars.Count; i++)
            {
                RaceParticipant p = cars[i];
                if (p == null || p.sphereRigidbody == null) continue;
                Vector3 l = transform.InverseTransformPoint(p.sphereRigidbody.position);
                if (l.z > 0f || l.z < -approach || Mathf.Abs(l.x) > halfWidth || Mathf.Abs(l.y) > 5f) continue;
                if (Vector3.Dot(p.sphereRigidbody.linearVelocity, transform.forward) > 3f) near = Mathf.Max(near, 1f + l.z / approach);
            }
            _charge = near > _charge ? Mathf.MoveTowards(_charge, near, dt * 4f) : Mathf.MoveTowards(_charge, near, dt * 1.2f);
            if (steam != null && _charge > 0.15f != steam.isEmitting) { if (_charge > 0.15f) steam.Play(true); else steam.Stop(true, ParticleSystemStopBehavior.StopEmitting); }

            for (int i = _riders.Count - 1; i >= 0; i--)
            {
                Rider r = _riders[i];
                if (r.p == null) { _riders.RemoveAt(i); continue; }
                Rigidbody sphere = r.p.sphereRigidbody, body = r.p.bodyRigidbody;
                // alguém o levou para outro lugar no meio do voo
                if (sphere.isKinematic || (sphere.position - r.from).sqrMagnitude > 140f * 140f) { r.p.car.gravity = r.gravity; _riders.RemoveAt(i); continue; }
                r.t = Mathf.Min(r.seconds, r.t + dt);
                Vector3 want = r.from + r.velocity * r.t + Vector3.down * (0.5f * r.pull * r.t * r.t), v = r.velocity + Vector3.down * (r.pull * r.t);
                if (r.t < r.seconds)
                {
                    Vector3 go = Vector3.ClampMagnitude((want - sphere.position) / dt, 90f);
                    sphere.linearVelocity = go; body.linearVelocity = go; body.angularVelocity = Vector3.zero;
                    Vector3 flat = new Vector3(v.x, 0f, v.z);
                    Quaternion nose = Quaternion.Slerp(Quaternion.LookRotation(Vector3.Lerp(flat, v, 0.5f)), landing.rotation, Mathf.InverseLerp(0.75f, 1f, r.t / r.seconds));
                    body.MoveRotation(Quaternion.Slerp(body.rotation, nose, 0.22f));
                    continue;
                }
                Vector3 run = landing.forward * Mathf.Clamp(new Vector2(v.x, v.z).magnitude, landSpeed.x, landSpeed.y);
                sphere.linearVelocity = run; body.linearVelocity = run;
                r.p.car.gravity = r.gravity;
                Guide(r.p);
                CarCartoon.Of(r.p).Kick(-8f);
                // a prateleira acaba num salto alto por cima da rampa: não conta como fora da pista
                r.p.safetyGraceUntil = Mathf.Max(r.p.safetyGraceUntil, Time.time + 6.5f);
                if (r.p.IsLocalPlayer) RaceSignals.RaiseCameraShake(0.7f, 0.3f);
                _done[r.p] = Time.time;
                _riders.RemoveAt(i);
            }
        }

        private void OnDisable() { foreach (Rider r in _riders) if (r.p != null && r.p.car != null) r.p.car.gravity = r.gravity; _riders.Clear(); }

        private void Update()
        {
            float now = Time.time, after = now - _popped, k = _charge;
            bool pop = after < 1.6f && k < 0.3f;
            float press = Mathf.Clamp01(k / 0.35f), down = 1f - Mathf.Pow(1f - press, 3f), glow = Mathf.SmoothStep(0f, 1f, (k - 0.05f) / 0.55f), shake = Mathf.Clamp01((k - 0.3f) / 0.6f);
            float sy = 1f - 0.24f * Mathf.SmoothStep(0f, 1f, (k - 0.35f) / 0.6f), kick = 0f;
            int lit = k > 0.78f ? 3 : k > 0.52f ? 2 : k > 0.26f ? 1 : 0;
            if (pop)
            {
                // estica e assenta balançando
                sy = 1f + 0.36f * Mathf.Exp(-after * 4.2f) * Mathf.Cos(after * 17f);
                down = Mathf.Exp(-after * 9f) * Mathf.Cos(after * 30f) * 0.6f; glow = Mathf.Max(glow, Mathf.Clamp01(1f - after * 1.4f));
                // a mola sobe junto com o carro, nunca na frente dele
                kick = Mathf.SmoothStep(0f, 1f, (after - 0.05f) / 0.14f) * Mathf.Exp(-after * 4f) * Mathf.Abs(Mathf.Cos(Mathf.Max(0f, after - 0.19f) * 11f)); if (after < 0.5f) lit = 3;
            }
            if (lit != _tick) { _tick = lit; for (int i = 0; i < lamps.Length; i++) lamps[i].gameObject.SetActive(i < lit); }
            float w = 1f / Mathf.Sqrt(sy);
            toaster.localScale = new Vector3(_size.x * w, _size.y * sy, _size.z * Mathf.Lerp(1f, w, 0.5f));
            toaster.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(now * 47f) * shake * shake * 1.8f);
            lever.localPosition = _leverRest + Vector3.down * leverDrop * down;
            tray.localPosition = _trayRest + Vector3.up * (trayKick * kick - trayDrop * Mathf.Clamp01(k));
            if (hot.gameObject.activeSelf != glow > 0.02f) hot.gameObject.SetActive(glow > 0.02f);
            float pulse = Mathf.Lerp(0.985f, 1f, glow) + Mathf.Sin(now * 30f) * 0.004f * glow;
            hot.localScale = new Vector3(_hotSize.x * pulse, _hotSize.y * pulse, _hotSize.z * Mathf.Max(0.05f, glow));
            for (int i = 0; i < toasts.Length; i++)
            {
                float t = after - i * 0.07f, life = 1.5f, h = -4.2f * down, spin = 0f;
                if (t > 0f && t < life) { float q = t / life; h = 4f * q * (1f - q) * toastHeight; spin = Mathf.SmoothStep(0f, 1f, q) * 360f; }
                else if (t >= life && t < life + 0.5f) h = Mathf.Sin((t - life) * 18f) * Mathf.Exp(-(t - life) * 8f) * 1.2f;
                toasts[i].SetPositionAndRotation(_toastRest[i] + Vector3.up * h, _toastTurn[i] * Quaternion.Euler(i == 0 ? spin : -spin, 0f, 0f));
            }
        }
    }
}
