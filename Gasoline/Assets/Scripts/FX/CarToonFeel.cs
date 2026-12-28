using UnityEngine;
using Gasoline.Core;

namespace Gasoline.FX
{
    /// <summary>
    /// O lado engraçado do carro. Tudo visual: física e colisor não mudam.
    ///  - lataria de borracha: amassa na batida e na aterrissagem, estica no boost;
    ///  - balão de quadrinho e estrelas na batida forte, e estrelinhas girando em cima de quem ficou tonto;
    ///  - estouro no escapamento ao fechar um drift;
    ///  - quem explode volta tostado e soltando fumaça.
    /// Com "reduzir movimento" a lataria mexe bem menos.
    /// </summary>
    public class CarToonFeel : MonoBehaviour
    {
        public CarFeelState state;
        public CarLook look;
        [Tooltip("O mesmo filho visual do CarBodyFeel (ele mexe em posição e rotação; aqui só na escala).")]
        public Transform visual;

        [Header("Borracha")]
        public float squashPerMS = 0.03f;
        public float maxSquash = 0.3f;
        public float stiffness = 210f, damping = 11f;
        public float boostStretch = 0.1f;

        [Header("Batida")]
        public GameObject hitPrefab;
        [Tooltip("Variação de velocidade (m/s) para o balão e para ficar tonto.")]
        public float hitDeltaV = 6f, dizzyDeltaV = 11f;
        public float maxDistance = 70f;
        public ParticleSystem dizzy;

        [Header("Escapamento e fuligem")]
        public ParticleSystem[] pops = new ParticleSystem[0];
        public ParticleSystem sootSmoke;

        private static float _nextHit;
        private Vector3 _base = Vector3.one, _s, _v;
        private float _stretch;
        private bool _exploded;
        private Transform _hitFx;
        private Vector3 _hitOffset;
        private float _hitUntil;

        private void Awake()
        {
            if (state == null) state = GetComponentInParent<CarFeelState>();
            if (visual != null) _base = visual.localScale;
        }

        private void OnEnable()
        {
            _nextHit = 0f;
            if (state != null)
            {
                state.Impact += OnImpact;
                state.Landed += OnLanded;
                state.Jumped += OnJumped;
                state.DriftEnded += OnDriftEnded;
            }
            RaceSignals.ParticipantExploded += OnExploded;
            RaceSignals.ParticipantRespawned += OnRespawned;
        }

        private void OnDisable()
        {
            if (state != null)
            {
                state.Impact -= OnImpact;
                state.Landed -= OnLanded;
                state.Jumped -= OnJumped;
                state.DriftEnded -= OnDriftEnded;
            }
            RaceSignals.ParticipantExploded -= OnExploded;
            RaceSignals.ParticipantRespawned -= OnRespawned;
            if (visual != null) visual.localScale = _base;
        }

        private void Start()
        {
            if (hitPrefab != null) FXPool.Prewarm(hitPrefab, 3);
        }

        private void OnImpact(Vector3 point, Vector3 normal, float dv)
        {
            // amassa no eixo da pancada e engorda nos outros dois
            Vector3 n = visual != null ? visual.InverseTransformDirection(normal) : normal;
            float a = Mathf.Min(dv * squashPerMS, maxSquash) * 14f;
            float x = Mathf.Abs(n.x), z = Mathf.Abs(n.z);
            _v += new Vector3(-x * a + z * a * 0.6f, a * 0.55f, -z * a + x * a * 0.4f);

            if (dv < hitDeltaV || hitPrefab == null) return;
            if (FXQuality.IsLow && !state.IsLocalPlayer) return;
            if (dizzy != null && dv >= dizzyDeltaV) dizzy.Play(true);
            if (Time.time < _nextHit) return;
            Camera cam = Camera.main;
            if (cam == null || (cam.transform.position - point).sqrMagnitude > maxDistance * maxDistance) return;
            _nextHit = Time.time + 0.45f;
            // a 200 km/h um balão parado no asfalto sai da tela em 0,1 s: ele acompanha o carro
            _hitOffset = (point - Center) * 0.6f + Vector3.up * 1.7f;
            ParticleSystem fx = FXPool.Spawn(hitPrefab, Center + _hitOffset, Quaternion.identity, 3);
            _hitFx = fx != null ? fx.transform : null;
            _hitUntil = Time.time + 0.85f;     // 3 instâncias a cada 0,45 s: ninguém reusa antes disso
        }

        private void OnLanded(float vy)
        {
            if (vy < 2f) return;
            float a = Mathf.Min(vy * squashPerMS, maxSquash) * 14f;
            _v += new Vector3(a * 0.5f, -a, a * 0.35f);
        }

        private void OnJumped() { _v += new Vector3(-1.3f, 3.6f, -0.9f); }   // estica para cima

        private void OnDriftEnded(float seconds)
        {
            if (seconds < 0.7f || (FXQuality.IsLow && !state.IsLocalPlayer)) return;
            for (int i = 0; i < pops.Length; i++)
                if (pops[i] != null) pops[i].Play(true);
        }

        private void OnExploded(RaceParticipant who, RaceParticipant by, string cause)
        {
            if (state != null && who == state.Participant) _exploded = true;
        }

        private void OnRespawned(RaceParticipant who)
        {
            if (!_exploded || state == null || who != state.Participant) return;
            _exploded = false;
            if (look != null) look.MakeSooty();
            if (sootSmoke != null) sootSmoke.Play(true);
            if (dizzy != null) dizzy.Play(true);
            _v += new Vector3(1.6f, -3.2f, 1.2f);   // cai na pista feito gelatina
        }

        private Vector3 Center { get { return state != null && state.Body != null ? state.Body.position : transform.position; } }

        private void LateUpdate()
        {
            if (_hitFx != null)
            {
                if (Time.time < _hitUntil) _hitFx.position = Center + _hitOffset;
                else _hitFx = null;
            }
            if (visual == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.033f);
            _v += (-stiffness * _s - damping * _v) * dt;
            _s += _v * dt;
            float m = FXQuality.Motion;
            _stretch = Mathf.Lerp(_stretch, state != null && state.IsBoosting ? boostStretch : 0f, 1f - Mathf.Exp(-9f * dt));
            Vector3 s = Vector3.ClampMagnitude(_s, 0.4f) * m;
            float st = _stretch * m;
            visual.localScale = Vector3.Scale(_base, new Vector3(1f + s.x - st * 0.4f, 1f + s.y - st * 0.45f, 1f + s.z + st));
        }
    }
}
