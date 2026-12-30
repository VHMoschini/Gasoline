using UnityEngine;
using Gasoline.Core;
using Gasoline.FX;

namespace Gasoline.Proposals
{
    /// <summary>
    /// Gato agachado ao lado da reta que brinca de caçar os carros. Quando alguém vem chegando, ele ergue a pata por cima da
    /// pista e um alvo aparece no asfalto, com um facho para ser visto de longe. O alvo segue o carro, trava (fica vermelho e
    /// pisca) e vai enchendo até a pancada. Ocupa só um lado da pista: dá para trocar de lado ou frear. Quem fica debaixo vira
    /// panqueca; quem passa raspando pula com o tranco. O +Z do gato aponta para a pista, o X corre junto dela.
    /// </summary>
    public class CatHunter : MonoBehaviour
    {
        [Header("Peças")]
        public Transform body, rump, head, tail, arm, paw, claws;
        [Tooltip("Alvo no chão (raio 1) e facho (raio 1, altura 1).")] public Renderer ring, beam;
        public Transform[] pupils = new Transform[0];
        public ParticleSystem dust;

        [Header("Pista, no espaço do gato")]
        [Tooltip("Meio da pista à frente do gato (m) e até onde a pata alcança para os lados.")]
        public float roadZ = 41f;
        public float reachX = 13f, roadY = 0.1f;
        [Tooltip("Quanto o centro do alvo sai do meio da pista (m): o outro lado fica sempre livre.")] public float side = 4.6f;
        [Tooltip("Sentido da corrida no X do gato: +1 ou -1.")] public float travel = 1f;

        [Header("Bote")]
        public float warnSeconds = 2.2f, strikeSeconds = 0.12f, holdSeconds = 0.7f, returnSeconds = 0.75f;
        [Tooltip("Parte do aviso em que o alvo ainda segue o carro. Depois trava.")] [Range(0f, 1f)] public float aimShare = 0.45f;
        public float cooldown = 6f, firstAfter = 12f, radius = 5.4f, waveRadius = 14f, lunge = 9f, hover = 12.5f;
        [Tooltip("Tempo achatado (s) e velocidade nele (m/s).")] public float flatSeconds = 1.5f, flatSpeed = 11f;

        private readonly SceneryHit _hit = new SceneryHit();
        private float _raise, _phase = -1f, _next = -1f, _hunt, _metre = -1f;
        private Vector3 _target, _pawRest, _shoulder, _bodyRest, _rumpRest, _headRest;
        private Quaternion _rumpTurn, _tailTurn;
        private RaceParticipant _prey;
        private bool _landed, _bounce;
        private Vector3[] _pupilRest;
        private MaterialPropertyBlock _block;
        private static readonly int Fill = Shader.PropertyToID("_Fill"), Lock = Shader.PropertyToID("_Lock");
        public int Hits { get { return _hit.Count; } }
        public int Strikes { get; private set; }
        /// <summary>Tempo do bote em curso (s), ou -1. Para os testes.</summary>
        public float Phase { get { return _phase; } }

        private void Start()
        {
            _pawRest = paw.localPosition; _shoulder = arm.localPosition;
            _bodyRest = body.localPosition; _rumpRest = rump.localPosition; _headRest = head.localPosition;
            _rumpTurn = rump.localRotation; _tailTurn = tail.localRotation;
            _pupilRest = new Vector3[pupils.Length];
            for (int i = 0; i < pupils.Length; i++) _pupilRest[i] = pupils[i].localPosition;
            _block = new MaterialPropertyBlock();
            ring.enabled = beam.enabled = false; claws.localScale = Vector3.one * 0.01f;
        }

        private void FixedUpdate()
        {
            var cars = SceneryHit.Cars;
            if (_phase < 0f)
            {
                if (cars.Count == 0) { _next = Time.time + firstAfter; return; }
                if (Time.time >= _next) Choose();
                return;
            }
            float slam = warnSeconds + strikeSeconds;
            if (_phase < warnSeconds * aimShare && _prey != null) Aim(slam - _phase, 0.16f);
            float was = _phase;
            _phase += Time.fixedDeltaTime;
            if (was < slam && _phase >= slam) Land(cars);
            if (_phase >= slam && _phase < slam + holdSeconds)
            {
                Vector3 at = transform.TransformPoint(_target);
                for (int i = 0; i < cars.Count; i++)
                {
                    RaceParticipant p = cars[i];
                    Vector3 away;
                    if (p == null || !Near(p, at, radius, out away) || !_hit.Ready(p)) continue;
                    if (_phase - slam < 0.16f) { Squash(p); if (p.IsLocalPlayer) _phase = Mathf.Max(_phase, slam + 0.16f); _bounce |= p.IsLocalPlayer; }
                    else _hit.Push(p, away * 9f + Vector3.up * 3f, 0.6f, 1.5f, 0.7f);      // bateu na pata parada
                }
            }
            // acertou o jogador: a pata sobe logo, senão a câmera dele fica dentro dela
            if (_bounce && _phase > slam + 0.18f && _phase < slam + holdSeconds) { _phase = slam + holdSeconds; _bounce = false; }
            if (_phase > slam + holdSeconds + returnSeconds) { _phase = -1f; _next = Time.time + cooldown; _prey = null; }
        }

        private bool Near(RaceParticipant p, Vector3 at, float reach, out Vector3 away)
        {
            Vector3 d = p.bodyRigidbody.position - at; bool level = Mathf.Abs(d.y) < 5f; d.y = 0f;
            away = d.sqrMagnitude > 0.1f ? d.normalized : transform.right;
            return level && d.magnitude < reach;
        }

        private void Squash(RaceParticipant p)
        {
            _hit.Push(p, Vector3.zero, 0.4f, 3f, 1.4f);
            CarCartoon.Of(p).Pancake(flatSeconds, flatSpeed);
        }

        /// <summary>Metros de pista até o ponto da pancada.</summary>
        private float Metres(RaceDirector d, RaceParticipant p) { return d.track.DistanceAhead(Mathf.Repeat(p.Progress, 1f), _metre); }

        /// <summary>
        /// Escolhe quem vai estar ao alcance quando a pata cair. O jogador tem preferência: se ele está para chegar,
        /// o gato não gasta o bote com um rival.
        /// </summary>
        private void Choose()
        {
            RaceDirector d = RaceDirector.Instance;
            if (d == null || d.track == null) return;
            if (_metre < 0f) _metre = d.track.ActiveNodeFraction(d.track.ClosestActiveNodeFull(transform.TransformPoint(new Vector3(0f, roadY, roadZ))));
            float slam = warnSeconds + strikeSeconds;
            RaceParticipant me = d.LocalPlayer;
            bool saving = me != null && !me.finished && Metres(d, me) < 420f;
            var cars = SceneryHit.Cars;
            for (int i = 0; i < cars.Count; i++)
            {
                RaceParticipant p = cars[i];
                if (!CarGrab.CanGrab(p) || (saving && p != me)) continue;
                float speed = p.sphereRigidbody.linearVelocity.magnitude, eta = Metres(d, p) / Mathf.Max(1f, speed);
                if (speed < 14f || eta > slam || eta < slam * 0.8f) continue;
                _prey = p; _phase = 0f; _landed = false; Strikes++;
                _target = new Vector3(0f, roadY, roadZ);
                Aim(slam, 1f);
                if (p.IsLocalPlayer) CameraMoments.FocusDanger(transform.TransformPoint(_target + Vector3.up * 6f), warnSeconds * 0.7f);
                return;
            }
        }

        /// <summary>Leva o alvo para onde o carro vai estar daqui a alguns segundos.</summary>
        private void Aim(float seconds, float share)
        {
            RaceDirector d = RaceDirector.Instance;
            float ahead = Metres(d, _prey); if (ahead > d.track.ActiveLength * 0.5f) ahead -= d.track.ActiveLength;
            float x = Mathf.Clamp((_prey.sphereRigidbody.linearVelocity.magnitude * seconds - ahead) * travel, -reachX, reachX);
            // só copia a faixa do carro quando ele já está na reta
            Vector3 l = transform.InverseTransformPoint(_prey.bodyRigidbody.position);
            float off = Mathf.Abs(l.z - roadZ) < 11f ? Mathf.Clamp(l.z - roadZ, -side, side) : 0f;
            if (Mathf.Abs(off) < 2.4f) off = 2.4f * (off < 0f ? -1f : 1f);      // nunca no meio: sobra um lado para passar
            _target = Vector3.Lerp(_target, new Vector3(x, roadY, roadZ + off), share);
        }

        private void Land(System.Collections.Generic.IReadOnlyList<RaceParticipant> cars)
        {
            _landed = true;
            Vector3 at = transform.TransformPoint(_target);
            if (dust != null) { dust.transform.position = at + Vector3.up * 0.4f; dust.Play(true); }
            // onda do tranco: quem escapou por pouco pula
            for (int i = 0; i < cars.Count; i++)
            {
                RaceParticipant p = cars[i]; Vector3 away;
                if (p == null || Near(p, at, radius, out away) || !Near(p, at, waveRadius, out away) || !CarGrab.CanGrab(p)) continue;
                Vector3 add = away * 2.5f + Vector3.up * 4.5f;
                p.sphereRigidbody.linearVelocity += add; p.bodyRigidbody.linearVelocity += add;
                CarCartoon.Of(p).Kick(4f);
            }
            RaceDirector d = RaceDirector.Instance;
            if (d == null || d.LocalPlayer == null) return;
            float near = 1f - Vector3.Distance(d.LocalPlayer.transform.position, at) / 80f;
            if (near > 0f) RaceSignals.RaiseCameraShake(1.5f * near, 0.45f);
        }

        private void Update()
        {
            float t = Time.time, dt = Time.deltaTime, slam = warnSeconds + strikeSeconds;
            float ph = _phase < 0f ? 0f : _phase;
            bool aiming = _phase >= 0f && ph < warnSeconds;
            _hunt = Mathf.MoveTowards(_hunt, _phase >= 0f && ph < slam + holdSeconds ? 1f : 0f, dt * 4f);

            // corpo: respira; no bote encolhe para trás e depois se atira
            float crouch = 0f, leap = 0f;
            if (aiming) crouch = Mathf.SmoothStep(0f, 1f, ph / (warnSeconds * 0.35f));
            else if (_phase >= 0f && ph < slam) { float k = (ph - warnSeconds) / strikeSeconds; crouch = 1f - k; leap = k * k; }
            else if (_phase >= 0f && ph < slam + holdSeconds) leap = 1f;
            else if (_phase >= 0f) leap = 1f - Overshoot((ph - slam - holdSeconds) / returnSeconds);
            Vector3 shift = new Vector3(0f, 0f, leap * lunge - crouch * 3f);
            float breath = Mathf.Sin(t * 1.9f) * 0.012f;
            body.localPosition = _bodyRest + shift;
            body.localScale = new Vector3(1f + crouch * 0.05f, 1f + breath - crouch * 0.12f, 1f + leap * 0.10f - crouch * 0.04f);
            // rebolada: acelera até o bote
            float wiggle = aiming ? Mathf.Sin(ph * Mathf.Lerp(13f, 26f, ph / warnSeconds)) * Mathf.Clamp01(ph * 3f) : 0f;
            rump.localPosition = _rumpRest + shift * (leap > 0f ? 0.55f : 1f) + new Vector3(wiggle * 1.5f, crouch * 1.6f, 0f);
            rump.localRotation = _rumpTurn * Quaternion.Euler(0f, wiggle * 7f, wiggle * 6f);
            tail.localRotation = _tailTurn * Quaternion.Euler(0f, Mathf.Sin(t * Mathf.Lerp(1.5f, 7f, _hunt)) * Mathf.Lerp(20f, 9f, _hunt), 0f);
            Head(shift, crouch, dt);
            Paw(ph, slam);
            Mark(ph, slam);
        }

        private void Head(Vector3 shift, float crouch, float dt)
        {
            head.localPosition = _headRest + shift + Vector3.down * crouch * 2.6f;
            Vector3 look = new Vector3(Mathf.Sin(Time.time * 0.4f) * 30f, 0f, roadZ);
            if (_phase >= 0f) look = _landed || _prey == null ? _target : transform.InverseTransformPoint(_prey.transform.position);
            else
            {
                RaceDirector d = RaceDirector.Instance;
                RaceParticipant who = d == null ? null : d.LocalPlayer != null ? d.LocalPlayer : d.Leader;
                if (who != null) { Vector3 l = transform.InverseTransformPoint(who.transform.position); if (l.z > 0f) look = l; }
            }
            Vector3 to = look - head.localPosition - Vector3.up * 8f;
            float yaw = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -62f, 62f), pitch = Mathf.Clamp(Mathf.Atan2(-to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -8f, 22f);
            Quaternion want = Quaternion.Euler(pitch, yaw, Mathf.Sin(Time.time * 0.6f) * 4f * (1f - _hunt));
            head.localRotation = Quaternion.Slerp(head.localRotation, want, 1f - Mathf.Exp(-Mathf.Lerp(3f, 11f, _hunt) * dt));
            float lead = Mathf.DeltaAngle(head.localEulerAngles.y, yaw), blink = _hunt < 0.1f && Mathf.Repeat(Time.time, 5.3f) < 0.16f ? 0.1f : 1f;
            for (int i = 0; i < pupils.Length; i++)
            {
                pupils[i].localPosition = Vector3.Lerp(pupils[i].localPosition, _pupilRest[i] + Vector3.right * Mathf.Clamp(lead / 25f, -1f, 1f) * 1.1f, 10f * dt);
                pupils[i].localScale = new Vector3(Mathf.Lerp(0.75f, 2.5f, _hunt), blink, 1f);
            }
        }

        private void Paw(float ph, float slam)
        {
            Vector3 up = _target + new Vector3(0f, hover, -2f), at = _pawRest, size = Vector3.one * big;
            float pitch = 0f, claw = 0f;
            if (_phase >= 0f && ph < warnSeconds)
            {
                float u = ph / warnSeconds, k = Overshoot(Mathf.Clamp01(u / 0.32f));
                at = Vector3.LerpUnclamped(_pawRest, up, k); at.y += Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI) * 6f; pitch = -40f * Mathf.Clamp01(k);
                size = Vector3.one * Mathf.Lerp(1f, big, Mathf.Clamp01(k));
                claw = Mathf.Clamp01((u - aimShare) / 0.08f);
                if (u > aimShare) at += new Vector3(Mathf.Sin(ph * 43f), 0f, Mathf.Cos(ph * 37f)) * 0.3f;      // travou: treme
                float back = Mathf.SmoothStep(0f, 1f, (u - 0.80f) / 0.2f); at.y += back * 5f; pitch -= back * 30f;      // toma impulso
            }
            else if (_phase >= 0f && ph < slam)
            {
                float k = (ph - warnSeconds) / strikeSeconds; claw = 1f;
                at = Vector3.Lerp(up + Vector3.up * 5f, _target, k * k); pitch = Mathf.Lerp(-70f, 8f, k);
                size = new Vector3(0.88f, 0.88f, 1.35f) * big;
            }
            else if (_phase >= 0f && ph < slam + holdSeconds)
            {
                float k = ph - slam; at = _target; claw = 1f;
                float s = Mathf.Exp(-k * 8f) * Mathf.Cos(k * 32f);      // achata e assenta
                size = new Vector3(1f + 0.35f * s, 1f - 0.5f * s, 1f + 0.35f * s) * big;
            }
            else if (_phase >= 0f)
            {
                float k = Mathf.Clamp01((ph - slam - holdSeconds) / returnSeconds);
                at = Vector3.Lerp(_target, _pawRest, Mathf.SmoothStep(0f, 1f, k)); at.y += Mathf.Sin(Mathf.Pow(k, 0.45f) * Mathf.PI) * 15f;
                size = Vector3.one * Mathf.Lerp(big, 1f, k); pitch = -30f * Mathf.Sin(k * Mathf.PI); claw = 1f - k * 3f;
            }
            else size = Vector3.one;
            _raise = Mathf.MoveTowards(_raise, _phase >= 0f && ph < slam + holdSeconds ? 1f : 0f, Time.deltaTime * 4f);      // braço alto: dá para passar por baixo dele
            Vector3 shoulder = _shoulder + (body.localPosition - _bodyRest) + Vector3.up * 8f * _raise, wrist = at + new Vector3(0f, Mathf.Lerp(3.4f, 8f, _raise), -1f), along = wrist - shoulder;
            float len = Mathf.Max(1f, along.magnitude), thin = Mathf.Clamp(Mathf.Sqrt(22f / len), 0.85f, 1.15f);      // estica e afina
            arm.localPosition = shoulder; arm.localRotation = Quaternion.LookRotation(along); arm.localScale = new Vector3(thin, thin, len);
            paw.localPosition = at; paw.localScale = size;
            paw.localRotation = Quaternion.Euler(pitch, Mathf.Atan2(at.x - shoulder.x, Mathf.Max(8f, at.z - shoulder.z)) * Mathf.Rad2Deg, 0f);
            claws.localScale = Vector3.one * Mathf.Max(0.01f, claw);
        }

        /// <summary>Alvo e facho: entram estourando, seguem o carro, travam em vermelho e enchem até a pancada.</summary>
        private void Mark(float ph, float slam)
        {
            bool show = _phase >= 0f && ph < slam + 0.12f;
            if (ring.enabled != show) ring.enabled = beam.enabled = show;
            if (!show) return;
            float u = ph / slam, grow = Overshoot(Mathf.Clamp01(ph / 0.35f)), wave = ph > slam ? 1f + (ph - slam) * 6f : 1f;
            ring.transform.localPosition = beam.transform.localPosition = _target + Vector3.up * 0.06f;
            ring.transform.localScale = new Vector3(1f, 1f, 1f) * (radius * 1.12f * grow * wave);
            beam.transform.localScale = new Vector3(radius * grow, hover * 0.9f, radius * grow);
            _block.SetFloat(Fill, Mathf.Clamp01(u)); _block.SetFloat(Lock, ph > warnSeconds * aimShare ? 1f : 0f);
            ring.SetPropertyBlock(_block); beam.SetPropertyBlock(_block);
        }

        private const float big = 1.45f;

        private static float Overshoot(float k) { k = Mathf.Clamp01(k) - 1f; return 1f + 2.6f * k * k * k + 1.6f * k * k; }
    }
}
