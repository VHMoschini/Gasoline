using UnityEngine;
using Gasoline.Core;
using Gasoline.Track;

namespace Gasoline.Proposals
{
    /// <summary>
    /// Snowboarders nas valas de neve que acompanham a pista: descem um pouco à frente do jogador, sobem de uma
    /// parede à outra, voam fazendo manobra e às vezes atravessam por cima da pista para a vala do outro lado.
    /// Onde não há vala, deslizam pela crista do barranco. Só visual, sem colisão.
    /// </summary>
    public class SnowPark : MonoBehaviour
    {
        /// <summary>Corte da vala: distância do centro da pista e altura em relação ao asfalto. A malha usa o mesmo.</summary>
        public static readonly Vector2[] Section =
        {
            new Vector2(16.2f, 0.9f), new Vector2(17.2f, 2.5f), new Vector2(18.3f, 3.35f), new Vector2(19.5f, 3.6f),
            new Vector2(19.9f, 2.5f), new Vector2(20.7f, 1.2f), new Vector2(22.2f, 0.1f), new Vector2(24.4f, -0.45f), new Vector2(27.4f, -0.45f),
            new Vector2(30.2f, 0.25f), new Vector2(32.6f, 1.8f), new Vector2(34.4f, 4.1f), new Vector2(35.5f, 6.6f), new Vector2(35.9f, 8.6f),
            new Vector2(36.8f, 8.95f), new Vector2(41f, 8.8f), new Vector2(43.5f, 7.6f), new Vector2(47f, 4.4f), new Vector2(52f, 0f)
        };
        public const int LipIn = 3, LipOut = 13;

        public static float Profile(float lateral)
        {
            for (int i = 1; i < Section.Length; i++)
                if (lateral <= Section[i].x) return Mathf.Lerp(Section[i - 1].y, Section[i].y, Mathf.InverseLerp(Section[i - 1].x, Section[i].x, lateral));
            return Section[Section.Length - 1].y;
        }

        public TrackDefinition track;
        public SkinnedMeshRenderer[] riders = new SkinnedMeshRenderer[0];
        [Tooltip("Metros à frente do jogador.")]
        public float[] ahead = new float[0];
        [Tooltip("Quanto de vala existe em cada nó, de 0 a 1 (esquerda e direita).")]
        public float[] left = new float[0], right = new float[0];
        [Tooltip("Metros do fim do traçado em que eles somem.")]
        public float finishMargin = 150f;
        public ParticleSystem spray;
        [Range(0f, 1f)] public float crossChance = 0.55f;

        private enum Mode { Ride, Air, Cross }
        private class State { public float s, t, time, side = 1f, height, spin, flip, u; public bool outward = true; public Mode mode; public int trick, count; public float grab, fly; public Vector3 last; public Quaternion rot = Quaternion.identity; public bool placed; }
        private State[] _st;
        private float[] _arc;
        private float _emit;

        private void Awake()
        {
            _arc = new float[Section.Length];
            for (int i = LipIn + 1; i <= LipOut; i++) _arc[i] = _arc[i - 1] + (Section[i] - Section[i - 1]).magnitude;
            _st = new State[riders.Length];
            for (int i = 0; i < _st.Length; i++) _st[i] = new State { side = i % 2 == 0 ? 1f : -1f, outward = i % 3 != 0, time = 1.7f + 0.13f * i, t = 0.3f * i, count = i };
        }

        /// <summary>u: 0 = borda de dentro, 1 = borda de fora, medido pela superfície.</summary>
        private Vector2 OnWall(float u, out Vector2 normal)
        {
            float a = Mathf.Clamp01(u) * _arc[LipOut]; int i = LipIn + 1;
            while (i < LipOut && _arc[i] < a) i++;
            Vector2 d = (Section[i] - Section[i - 1]).normalized; normal = new Vector2(-d.y, d.x);
            return Vector2.Lerp(Section[i - 1], Section[i], Mathf.InverseLerp(_arc[i - 1], _arc[i], a));
        }

        private float Pipe(float side, int lo, float f)
        {
            float[] w = side > 0f ? right : left; if (w.Length == 0) return 0f;
            int a = Mathf.Min(lo, w.Length - 1), b = Mathf.Min(lo + 1, w.Length - 1);
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, Mathf.Lerp(w[a], w[b], f)));
        }

        private void Update()
        {
            RaceDirector d = RaceDirector.Instance;
            RaceParticipant who = d == null ? null : d.LocalPlayer != null ? d.LocalPlayer : d.Leader;
            float dt = Time.deltaTime, now = Time.time;
            if (track == null || who == null || track.ActiveNodeCount < 2 || dt <= 0f) return;
            float me = (who.Progress - who.lap) * track.ActiveLength, end = track.ActiveLength - finishMargin;
            _emit += dt; bool puff = _emit > 0.05f; if (puff) _emit = 0f;

            for (int i = 0; i < riders.Length; i++)
            {
                State r = _st[i]; Transform body = riders[i].transform;
                float want = me + ahead[i] + Mathf.Sin(now * 0.45f + i * 2.1f) * 8f, was = r.s;
                // não volta para trás: quando o jogador para, eles esperam brincando no lugar
                r.s = r.placed ? Mathf.Max(r.s, Mathf.Lerp(r.s, want, 1f - Mathf.Exp(-2.5f * dt))) : want;
                bool show = r.s < end && r.s > 1f;
                if (riders[i].enabled != show) riders[i].enabled = show;
                if (!show) continue;
                float speed = r.placed ? (r.s - was) / dt : 0f;

                Vector3 road, f; int lo; float k; At(r.s, out road, out f, out lo, out k);
                Vector3 flat = new Vector3(f.x, 0f, f.z).normalized, across = Vector3.Cross(Vector3.up, flat);
                float w = Pipe(r.side, lo, k);
                r.t += dt;
                if (r.t >= r.time) Next(r, w, Pipe(-r.side, lo, k), speed);
                float q = Mathf.Clamp01(r.t / r.time), lat, y; Vector3 up = Vector3.up; Vector2 n = Vector2.up;

                if (r.mode == Mode.Cross)
                {
                    lat = r.side * Mathf.Lerp(-Section[LipIn].x, Section[LipIn].x, q); y = Section[LipIn].y + r.height * 4f * q * (1f - q);
                }
                else
                {
                    if (r.mode == Mode.Ride) { float e = Mathf.Lerp(q, q * q * (3f - 2f * q), 0.45f); r.u = r.outward ? e : 1f - e; }
                    Vector2 p = OnWall(r.u, out n);
                    // sem vala: a crista do barranco vira corrimão
                    p = Vector2.Lerp(new Vector2(14.3f + r.u * 0.7f, 3.1f), p, w); n = Vector2.Lerp(Vector2.up, n, w).normalized;
                    if (r.mode == Mode.Air) { float arc = 4f * q * (1f - q); p.y += r.height * arc * Mathf.Lerp(0.3f, 1f, w); p.x += (r.u > 0.5f ? -1f : 1f) * arc * 0.9f * w; n = Vector2.Lerp(n, Vector2.up, arc).normalized; }
                    lat = r.side * p.x; y = p.y; up = (across * (n.x * r.side) + Vector3.up * n.y).normalized;
                }

                Vector3 pos = road + across * lat + Vector3.up * y;
                Vector3 local = new Vector3(lat, y, 0f), rate = r.placed ? (local - r.last) / dt : Vector3.zero; r.last = local;
                Vector3 dir = f * Mathf.Max(9f, speed * 0.4f) + across * Mathf.Clamp(rate.x, -22f, 22f) + Vector3.up * Mathf.Clamp(rate.y, -16f, 16f) * (r.mode == Mode.Ride ? 1f : 0.35f);
                dir = Vector3.ProjectOnPlane(dir, up); if (dir.sqrMagnitude < 0.01f) dir = flat;
                Quaternion look = Quaternion.LookRotation(dir, up);
                r.rot = r.placed ? Quaternion.Slerp(r.rot, look, 1f - Mathf.Exp(-11f * dt)) : look;

                // manobra: gira em torno do corpo, não da prancha
                Quaternion turn = r.rot; float grab = 0f, fly = 0f;
                if (r.mode != Mode.Ride)
                {
                    float e = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.04f, 0.94f, q)), hold = Mathf.SmoothStep(0f, 1f, Mathf.Min(q, 1f - q) * 4.5f);
                    float size = r.mode == Mode.Cross ? 1f : w;
                    turn = r.rot * Quaternion.Euler(r.flip * e * (size > 0.5f ? 1f : 0f), r.spin * e * (size > 0.5f ? 1f : 0f), 0f);
                    if (r.trick % 2 == 0) grab = hold * size; else fly = hold * size;
                }
                r.grab = Mathf.Lerp(r.grab, grab, 1f - Mathf.Exp(-14f * dt)); r.fly = Mathf.Lerp(r.fly, fly, 1f - Mathf.Exp(-14f * dt));
                if (riders[i].sharedMesh.blendShapeCount > 1) { riders[i].SetBlendShapeWeight(0, r.grab * 100f); riders[i].SetBlendShapeWeight(1, r.fly * 100f); }
                float mid = 1.7f * body.localScale.y;
                body.SetPositionAndRotation(pos + r.rot * Vector3.up * mid - turn * Vector3.up * mid, turn);
                r.placed = true;

                if (puff && spray != null && r.mode == Mode.Ride && speed > 6f)
                {
                    ParticleSystem.EmitParams ep = new ParticleSystem.EmitParams();
                    ep.position = pos - dir.normalized * 1.8f; ep.velocity = f * speed * 0.35f + up * 4f + across * (Mathf.Sin(now * 31f + i) * 2.5f);
                    spray.Emit(ep, r.t < 0.12f ? 4 : 1);
                }
            }
        }

        private void Next(State r, float here, float there, float speed)
        {
            r.t = 0f; r.count++;
            int roll = Mathf.Abs((r.count * 7919 + (int)(r.s * 3f)) % 1000); float chance = roll / 1000f;
            if (r.mode != Mode.Ride)
            {
                if (r.mode == Mode.Cross) { r.outward = true; r.u = 0f; }
                r.mode = Mode.Ride; r.time = 1.45f + 0.4f * chance; return;
            }
            bool inner = !r.outward; r.u = r.outward ? 1f : 0f; r.outward = !r.outward; r.trick = roll % 5;
            if (inner && here > 0.95f && there > 0.95f && speed > 8f && chance < crossChance)
            {
                r.mode = Mode.Cross; r.side = -r.side; r.time = 2.3f; r.height = 10.5f; r.spin = (roll % 2 == 0 ? 720f : 540f) * (roll % 3 == 0 ? -1f : 1f); r.flip = roll % 4 == 1 ? -360f : 0f;
                if (r.flip != 0f) r.spin = 0f;
                return;
            }
            r.mode = Mode.Air; r.time = 1.0f + 0.45f * chance; r.height = 3.4f + 3.6f * chance;
            r.spin = r.trick == 0 ? 360f : r.trick == 1 ? 0f : r.trick == 2 ? -360f : r.trick == 3 ? 0f : 720f; r.flip = r.trick == 3 ? -360f : 0f;
        }

        private void At(float s, out Vector3 position, out Vector3 forward, out int lo, out float t)
        {
            lo = 0; int hi = track.ActiveNodeCount - 1;
            while (hi - lo > 1) { int mid = (lo + hi) / 2; if (track.GetActiveNode(mid).distance <= s) lo = mid; else hi = mid; }
            TrackNode a = track.GetActiveNode(lo), b = track.GetActiveNode(hi);
            t = Mathf.InverseLerp(a.distance, b.distance, s);
            position = Vector3.Lerp(a.position, b.position, t); forward = Vector3.Slerp(a.forward, b.forward, t);
        }
    }
}
