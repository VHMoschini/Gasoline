using UnityEngine;
using Gasoline.Core;

namespace Gasoline.Proposals
{
    /// <summary>
    /// Água que toma um trecho da pista (enchente, túnel furado). Sobe até o nível final e, daí em diante, leva quem está
    /// nela na velocidade da correnteza: devagar numa rua alagada, depressa num jato. O que boia desce pelas laterais, com o
    /// meio livre; quem bate de verdade joga a coisa para longe (ela voa, gira, espirra água e volta a boiar) e perde embalo
    /// conforme o peso dela.
    /// </summary>
    public class Torrent : MonoBehaviour
    {
        [Tooltip("Meio da pista, no sentido da corrida.")]
        public Vector3[] path = new Vector3[0];
        [Tooltip("Faixa que a água cobre: centro (direita positiva) e meia largura.")]
        public float lane, halfWidth = 12f;
        [Tooltip("Lâmina d'água: sobe de lowY até highY em riseSeconds. Vazio = só a força.")]
        public Transform water;
        public float lowY, highY, riseSeconds = 6f;
        [Tooltip("Altura sobre o meio da pista até onde a água pega o carro, quando não há lâmina.")]
        public float reachUp = 4f;
        [Tooltip("Velocidade da correnteza (m/s) e quanto ela manda no carro (por segundo).")]
        public float flow = 17f, grab = 1.4f;
        public float swirl = 4f, swirlEvery = 1.7f;
        [Header("O que boia")]
        public Transform[] floats = new Transform[0];
        [Tooltip("Meia largura, altura e meio comprimento de cada um. Peso: 0 = cone, 1 = ônibus.")]
        public Vector3[] sizes = new Vector3[0];
        public float[] weights = new float[0];
        [Tooltip("Pisca-alerta: liga e desliga enquanto boiam.")]
        public GameObject[] blink = new GameObject[0];
        public float floatSpeed = 7f, floatSink = 0.45f;
        [Tooltip("Onde descem: fração da meia largura, um de cada lado.")]
        [Range(0f, 1f)] public float sideLane = 0.62f;
        [Tooltip("Água que os carros levantam e respingo da batida.")]
        public ParticleSystem splash, crash;

        private class Item { public float s, lat, home, vs, vlat, high, vup, yaw, vyaw, show; }

        private const float Fall = 24f;
        private static readonly int WakeId = Shader.PropertyToID("_FloodWake");
        private readonly SceneryHit _hit = new SceneryHit();
        private readonly Vector4[] _wake = new Vector4[8];
        private Item[] _items;
        private float[] _s;
        private float _t = -1f, _length, _wet, _spray;
        private int _wakes;
        public int Hits { get { return _hit.Count; } }
        /// <summary>Segundos-carro dentro d'água (para os testes).</summary>
        public float Wet { get { return _wet; } }
        public bool Running { get { return _t >= 0f; } }

        private void Awake()
        {
            _s = new float[path.Length];
            for (int i = 1; i < path.Length; i++) _s[i] = _s[i - 1] + Vector3.Distance(path[i], path[i - 1]);
            _length = path.Length > 0 ? _s[path.Length - 1] : 0f;
            if (water != null) { Level(lowY); water.gameObject.SetActive(false); }
            _items = new Item[floats.Length];
            for (int i = 0; i < floats.Length; i++)
            {
                float side = (i % 2 == 0 ? 1f : -1f) * sideLane * halfWidth;
                _items[i] = new Item { s = i * _length / floats.Length, home = lane + side, lat = lane + side };
                floats[i].gameObject.SetActive(false);
            }
            Shader.SetGlobalVectorArray(WakeId, _wake);
        }

        public void Begin()
        {
            if (_t >= 0f) return;
            _t = 0f;
            if (water != null) water.gameObject.SetActive(true);
        }

        private void Level(float y) { Vector3 p = water.position; p.y = y; water.position = p; }

        /// <summary>Ponto do caminho mais perto: posição, sentido e distância lateral.</summary>
        private bool Near(Vector3 q, out Vector3 at, out Vector3 fwd, out float side)
        {
            float best = 1e9f; at = fwd = Vector3.zero; side = 0f; bool inside = false;
            for (int i = 0; i < path.Length - 1; i++)
            {
                Vector3 ab = path[i + 1] - path[i]; ab.y = 0f;
                Vector3 aq = q - path[i]; aq.y = 0f;
                float raw = Vector3.Dot(aq, ab) / Mathf.Max(0.01f, ab.sqrMagnitude), k = Mathf.Clamp01(raw), d = (aq - ab * k).sqrMagnitude;
                if (d >= best) continue;
                best = d; at = Vector3.Lerp(path[i], path[i + 1], k); fwd = (path[i + 1] - path[i]).normalized;
                side = Vector3.Dot(q - at, Vector3.Cross(Vector3.up, fwd).normalized);
                inside = raw > -0.05f && raw < 1.05f;
            }
            return inside;
        }

        private void Wake(Vector3 at, float size, float force)
        {
            if (_wakes < _wake.Length) _wake[_wakes++] = new Vector4(at.x, at.z, size, force);
        }

        private static void Spray(ParticleSystem ps, Vector3 at, Vector3 push, float wide, int count)
        {
            if (ps == null) return;
            ParticleSystem.EmitParams e = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                Vector2 r = Random.insideUnitCircle;
                e.position = at + new Vector3(r.x, 0f, r.y) * wide;
                e.velocity = push * Random.Range(0.3f, 0.8f) + new Vector3(r.x * 5f, Random.Range(3f, 9f), r.y * 5f);
                ps.Emit(e, 1);
            }
        }

        private void FixedUpdate()
        {
            if (_t < 0f) return;
            float dt = Time.fixedDeltaTime;
            _t += dt;
            float up = Mathf.SmoothStep(0f, 1f, _t / Mathf.Max(0.1f, riseSeconds)), y = Mathf.Lerp(lowY, highY, up);
            if (water != null) Level(y);
            _wakes = 0;
            _spray += dt;
            bool spray = _spray > 0.05f;
            if (spray) _spray = 0f;
            var cars = SceneryHit.Cars;
            for (int i = 0; i < cars.Count; i++)
            {
                RaceParticipant p = cars[i];
                if (p == null || !CarGrab.CanGrab(p)) continue;
                Vector3 at, fwd, q = p.bodyRigidbody.position; float side;
                if (!Near(q, out at, out fwd, out side) || Mathf.Abs(side - lane) > halfWidth) continue;
                if (water != null ? q.y > y + 1.2f || at.y > y - 0.15f : q.y > at.y + reachUp || q.y < at.y - 3f) continue;
                // a força cresce com a profundidade e nas beiradas da faixa é menor
                float deep = water != null ? Mathf.Clamp01((y - at.y) / 0.8f) : Mathf.Clamp01((halfWidth - Mathf.Abs(side - lane)) / 3f);
                Vector3 v = p.sphereRigidbody.linearVelocity, right = Vector3.Cross(Vector3.up, fwd).normalized;
                Vector3 want = fwd * flow + right * (Mathf.Sin(Time.time * 6.283f / swirlEvery + i * 1.9f) * swirl);
                Vector3 add = (want - v) * (1f - Mathf.Exp(-grab * deep * dt));
                add.y = 0f;
                p.sphereRigidbody.linearVelocity += add; p.bodyRigidbody.linearVelocity += add;
                _wet += dt;
                float fast = Mathf.Clamp01(v.magnitude / 25f);
                Wake(q - v * 0.06f, 5.5f, 0.45f + 0.5f * fast);
                // rabo d'água dos dois lados de cada carro
                if (!spray || fast < 0.15f) continue;
                Vector3 foot = new Vector3(q.x, water != null ? y : at.y + 0.3f, q.z), out1 = right * 2.4f;
                Spray(splash, foot + out1 * 0.5f, v * 0.35f + out1 * 1.6f, 0.5f, 1);
                Spray(splash, foot - out1 * 0.5f, v * 0.35f - out1 * 1.6f, 0.5f, 1);
            }
            Drift(y, dt);
            for (int i = _wakes; i < _wake.Length; i++) _wake[i] = Vector4.zero;
            if (water != null) Shader.SetGlobalVectorArray(WakeId, _wake);
            bool lit = Mathf.Repeat(_t * 1.6f, 1f) < 0.5f;
            for (int i = 0; i < blink.Length; i++) if (blink[i] != null && blink[i].activeSelf != lit) blink[i].SetActive(lit);
        }

        private void Drift(float y, float dt)
        {
            var cars = SceneryHit.Cars;
            for (int i = 0; i < floats.Length; i++)
            {
                Item f = _items[i];
                float weight = i < weights.Length ? weights[i] : 0.5f;
                Vector3 size = i < sizes.Length ? sizes[i] : new Vector3(1.1f, 1.5f, 2.2f);
                // solta: a pancada passa e ela volta para a lateral em que vinha
                f.vs *= Mathf.Exp(-0.9f * dt); f.vyaw *= Mathf.Exp(-0.8f * dt);
                if (f.high <= 0f) { f.vlat += (f.home + Mathf.Sin(_t * 0.5f + i * 2.4f) * 0.8f - f.lat) * 1.6f * dt; f.vlat *= Mathf.Exp(-1.3f * dt); f.yaw = Mathf.LerpAngle(f.yaw, 0f, 1f - Mathf.Exp(-0.7f * dt)); }
                f.lat += f.vlat * dt; f.yaw += f.vyaw * dt;
                float limit = halfWidth - size.x - 0.6f;
                if (Mathf.Abs(f.lat - lane) > limit) { f.lat = lane + Mathf.Sign(f.lat - lane) * limit; f.vlat *= -0.45f; }
                float before = f.s;
                f.s = Mathf.Repeat(f.s + (floatSpeed * (0.85f + 0.1f * (i % 4)) + f.vs) * dt, _length);
                if (Mathf.Abs(f.s - before) > _length * 0.5f) { f.show = 0f; f.high = f.vup = f.vs = 0f; }
                bool flew = f.high > 0f;
                if (flew || f.vup > 0f) { f.vup -= Fall * dt; f.high = Mathf.Max(0f, f.high + f.vup * dt); }

                int k = 0;
                while (k < path.Length - 2 && _s[k + 1] < f.s) k++;
                Vector3 fwd = (path[k + 1] - path[k]).normalized, right = Vector3.Cross(Vector3.up, fwd).normalized;
                Vector3 p = Vector3.Lerp(path[k], path[k + 1], Mathf.InverseLerp(_s[k], _s[k + 1], f.s)) + right * f.lat;
                float road = p.y;
                bool dry = water != null && road > y - 0.45f;
                f.show = Mathf.MoveTowards(f.show, dry ? 0f : 1f, dt * 1.4f);
                bool on = f.show > 0f;
                if (floats[i].gameObject.activeSelf != on) floats[i].gameObject.SetActive(on);
                if (!on) continue;
                if (flew && f.high <= 0f)
                {
                    f.vup = 0f;
                    Spray(crash, new Vector3(p.x, y, p.z), Vector3.zero, size.z * 0.7f, 10);
                }
                // boia com o fundo na água; aparece e some mergulhando, nunca de repente
                float line = water != null ? Mathf.Max(road, y - floatSink) : road;
                p.y = line + f.high + Mathf.Sin(_t * 1.6f + i * 1.3f) * 0.12f - (1f - Mathf.SmoothStep(0f, 1f, f.show)) * (size.y + 1f);
                float lean = i * 37f % 34f - 17f, roll = Mathf.Clamp(f.vlat * 4f, -35f, 35f) * Mathf.Clamp01(f.high);
                Quaternion turn = Quaternion.LookRotation(fwd) * Quaternion.Euler(Mathf.Sin(_t * 1.3f + i) * 3f - f.vup * 1.2f, lean + f.yaw, Mathf.Sin(_t * 1.1f + i * 2f) * 4f - roll);
                floats[i].SetPositionAndRotation(p, turn);
                if (water != null) Wake(p, size.z * 1.9f, 0.55f);
                if (f.show < 0.7f) continue;

                for (int c = 0; c < cars.Count; c++)
                {
                    RaceParticipant car = cars[c];
                    if (car == null) continue;
                    // contato pela forma da coisa, não por um círculo em volta dela
                    Vector3 q = car.bodyRigidbody.position, l = Quaternion.Inverse(turn) * (q - p);
                    if (Mathf.Abs(l.x) > size.x + 1.1f || Mathf.Abs(l.z) > size.z + 1.6f || l.y > size.y + 0.6f || l.y < -2.5f || !_hit.Ready(car)) continue;
                    Vector3 v = car.sphereRigidbody.linearVelocity, away = p - q;
                    away.y = 0f; away.Normalize();
                    float into = Mathf.Max(6f, Vector3.Dot(v, away) - floatSpeed * Vector3.Dot(fwd, away)), light = 1.25f - weight;
                    f.vs += Vector3.Dot(away, fwd) * into * light + Vector3.Dot(v, fwd) * 0.25f * light;
                    f.vlat += Vector3.Dot(away, right) * into * light * 0.9f;
                    f.vup = Mathf.Lerp(12f, 5f, weight) * Mathf.Clamp(into / 14f, 0.6f, 1.3f); f.high = Mathf.Max(f.high, 0.01f);
                    f.vyaw += (Vector3.Dot(Vector3.Cross(away, v.normalized), Vector3.up) >= 0f ? 1f : -1f) * Mathf.Lerp(520f, 130f, weight);
                    Spray(crash, Vector3.Lerp(p, q, 0.5f) + Vector3.up * 0.5f, v * 0.5f, size.z * 0.4f, 14);
                    _hit.Push(car, -away * Mathf.Lerp(2f, 12f, weight) + Vector3.up * Mathf.Lerp(1.5f, 4.5f, weight), Mathf.Lerp(0.92f, 0.5f, weight), 0.9f, Mathf.Lerp(0.35f, 1f, weight));
                }
            }
        }
    }
}
