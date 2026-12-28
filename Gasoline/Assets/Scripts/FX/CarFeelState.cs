using System;
using UnityEngine;
using Gasoline.Core;

namespace Gasoline.FX
{
    /// <summary>
    /// Estado de "sensação" do carro, SÓ LEITURA, para os efeitos (câmera, fumaça,
    /// áudio, faíscas, carroceria). Todos os componentes de FX leem daqui e de mais
    /// nenhum lugar, para funcionarem igual no jogador, na IA e em carros remotos.
    ///
    /// Tudo é derivado de estado observável (Rigidbody, transform e os campos
    /// públicos do CarPhysics). Nada aqui escreve no CarPhysics nem no Rigidbody.
    /// Se o Rigidbody for cinemático (carro remoto interpolado pela rede), a
    /// velocidade vem da diferença de posição entre quadros físicos.
    ///
    /// ---------------------------------------------------------------------------
    /// PARA O IAN (itens 0.2 e 0.3 do TECHART_GAMEFEEL_EVENTOS.md):
    /// Este componente é a ponte temporária. Quando o CarPhysics expuser
    ///   IsGrounded (raycast em cache), Speed01, SlipAngleDeg, Drift01, IsBoosting,
    ///   Throttle e os eventos Landed, Impact, BoostStarted/BoostEnded, DriftEnded
    /// (e o BoostPad chamar algo como car.NotifyBoost()), troque o corpo de
    /// FixedUpdate/OnCollisionEnter por um simples repasse desses valores e eventos.
    /// A API pública abaixo NÃO muda, então nenhum efeito precisa ser mexido.
    /// ---------------------------------------------------------------------------
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-50)]
    public class CarFeelState : MonoBehaviour
    {
        [Header("Referências (vazio = acha sozinho)")]
        public CarPhysics car;

        [Header("Drift")]
        [Tooltip("Ângulo de deriva (graus) em que o drift começa a contar.")]
        public float slipStartDeg = 12f;
        [Tooltip("Ângulo de deriva (graus) em que o drift é máximo.")]
        public float slipFullDeg = 32f;
        [Tooltip("Velocidade lateral (m/s) em que o drift começa / é máximo. O CarPhysics antigo usava 10 m/s binário.")]
        public Vector2 lateralRange = new Vector2(9f, 22f);
        [Tooltip("Abaixo desta velocidade (m/s) não há drift (manobra parada).")]
        public Vector2 speedGate = new Vector2(5f, 14f);

        [Header("Contato com o chão")]
        [Tooltip("Folga além do raio da esfera para considerar no chão.")]
        public float groundSlack = 0.45f;
        [Tooltip("Tempo mínimo no ar para contar como aterrissagem.")]
        public float minAirTime = 0.18f;

        [Header("Impacto")]
        [Tooltip("Variação de velocidade mínima (m/s) para contar como batida.")]
        public float minImpactDeltaV = 2.5f;
        public float impactCooldown = 0.15f;

        // ---------------- API pública (estável) ----------------

        public bool IsGrounded { get; private set; }
        /// <summary>Velocidade para a frente sobre MaxSpeed (sem boost), 0..1.</summary>
        public float Speed01 { get; private set; }
        /// <summary>Velocidade para a frente sobre MaxSpeed, sem teto (passa de 1 no boost).</summary>
        public float SpeedRatio { get; private set; }
        public float SpeedMS { get; private set; }
        /// <summary>Ângulo com sinal entre a frente do carro e a velocidade, no plano. + = derivando para a direita.</summary>
        public float SlipAngleDeg { get; private set; }
        /// <summary>Quantidade de drift, 0..1, suavizada.</summary>
        public float Drift01 { get; private set; }
        public bool IsBoosting { get; private set; }
        /// <summary>Acelerador, -1..1 (entrada do provider; 0 sem controle).</summary>
        public float Throttle { get; private set; }
        /// <summary>Velocidade no espaço local da carroceria (x lateral, y vertical, z frente).</summary>
        public Vector3 LocalVelocity { get; private set; }
        public Vector3 WorldVelocity { get; private set; }
        public float AirTime { get; private set; }
        public float DriftTime { get; private set; }

        /// <summary>Velocidade vertical (m/s, positiva) ao tocar o chão.</summary>
        public event Action<float> Landed;
        /// <summary>Ponto, normal e variação de velocidade (m/s) da batida.</summary>
        public event Action<Vector3, Vector3, float> Impact;
        /// <summary>O carro acabou de pular (CarJump avisa; não dá para deduzir da física).</summary>
        public event Action Jumped;
        public event Action BoostStarted;
        public event Action BoostEnded;
        /// <summary>Duração (s) do drift que acabou de fechar.</summary>
        public event Action<float> DriftEnded;

        public Rigidbody Body { get; private set; }
        public Rigidbody Sphere { get; private set; }

        private RaceParticipant _participant;
        private bool _participantLooked;
        /// <summary>Participante da corrida dono deste carro (pode ser nulo fora da corrida).</summary>
        public RaceParticipant Participant
        {
            get
            {
                if (!_participantLooked || _participant == null)
                {
                    _participant = GetComponentInParent<RaceParticipant>();
                    _participantLooked = true;
                }
                return _participant;
            }
        }

        /// <summary>É o carro do jogador deste aparelho?</summary>
        public bool IsLocalPlayer
        {
            get
            {
                if (!_participantLooked || _participant == null)
                {
                    _participant = GetComponentInParent<RaceParticipant>();
                    _participantLooked = true;
                }
                return _participant != null && _participant.IsLocalPlayer;
            }
        }

        // ---------------- interno ----------------

        private float _radius = 0.5f;
        private Vector3 _lastPos;
        private bool _hasLastPos;
        private float _prevVy;
        private float _lastImpactTime = -10f;
        private bool _wasDrifting;
        private readonly RaycastHit[] _hits = new RaycastHit[6];

        private void Awake()
        {
            if (car == null) car = GetComponent<CarPhysics>();
            if (car == null) car = GetComponentInParent<CarPhysics>();
            if (car != null)
            {
                Body = car.carBody;
                Sphere = car.rb;
                if (Sphere != null)
                {
                    SphereCollider sc = Sphere.GetComponent<SphereCollider>();
                    if (sc != null) _radius = sc.radius * Mathf.Max(Sphere.transform.lossyScale.x, 0.01f);

                    CarCollisionRelay relay = Sphere.GetComponent<CarCollisionRelay>();
                    if (relay == null) relay = Sphere.gameObject.AddComponent<CarCollisionRelay>();
                    relay.state = this;
                }
            }
        }

        private void FixedUpdate()
        {
            if (car == null || Body == null) return;
            float dt = Time.fixedDeltaTime;

            // velocidade: do Rigidbody, ou da posição se for cinemático (carro remoto)
            Vector3 v;
            if (Body.isKinematic)
            {
                Vector3 p = Body.position;
                v = _hasLastPos ? (p - _lastPos) / Mathf.Max(dt, 1e-4f) : Vector3.zero;
                _lastPos = p;
                _hasLastPos = true;
            }
            else
            {
                v = Body.linearVelocity;
            }
            WorldVelocity = v;

            Transform bt = Body.transform;
            Vector3 local = bt.InverseTransformDirection(v);
            LocalVelocity = local;

            // chão: um raycast por quadro físico (o CarPhysics faz o dele; não mexemos)
            bool grounded = ProbeGround();

            // aterrissagem
            if (!grounded) AirTime += dt;
            else
            {
                if (!IsGrounded && AirTime >= minAirTime)
                {
                    float vy = Mathf.Max(0f, -_prevVy);
                    if (Landed != null) Landed(vy);
                }
                AirTime = 0f;
            }
            IsGrounded = grounded;
            _prevVy = v.y;

            // velocidade
            float max = Mathf.Max(1f, car.MaxSpeed);
            SpeedMS = v.magnitude;
            SpeedRatio = Mathf.Abs(local.z) / max;
            Speed01 = Mathf.Clamp01(SpeedRatio);

            // deriva
            Vector3 flatV = Vector3.ProjectOnPlane(v, Vector3.up);
            Vector3 flatF = Vector3.ProjectOnPlane(bt.forward, Vector3.up);
            float slip = 0f;
            if (flatV.sqrMagnitude > 9f && flatF.sqrMagnitude > 1e-4f && Vector3.Dot(flatV, flatF) > 0f)
                slip = Vector3.SignedAngle(flatF, flatV, Vector3.up);
            SlipAngleDeg = slip;

            float bySlip = Mathf.InverseLerp(slipStartDeg, slipFullDeg, Mathf.Abs(slip));
            float byLateral = Mathf.InverseLerp(lateralRange.x, lateralRange.y, Mathf.Abs(local.x));
            float gate = Mathf.InverseLerp(speedGate.x, speedGate.y, flatV.magnitude);
            float target = grounded ? Mathf.Max(bySlip, byLateral) * gate : 0f;

            // sobe rápido, desce um pouco mais devagar (evita piscar entre quadros)
            float rate = target > Drift01 ? 14f : 6f;
            Drift01 = Mathf.MoveTowards(Drift01, target, rate * dt);

            bool drifting = Drift01 > 0.25f;
            if (drifting) DriftTime += dt;
            if (_wasDrifting && Drift01 < 0.08f)
            {
                if (DriftTime > 0.3f && DriftEnded != null) DriftEnded(DriftTime);
                DriftTime = 0f;
                _wasDrifting = false;
            }
            if (drifting) _wasDrifting = true;

            // boost: placa na pista (speedBoostMultiplier) ou medidor (nitroMultiplier)
            bool boosting = car.SpeedMultiplier > 1.01f;
            if (boosting != IsBoosting)
            {
                IsBoosting = boosting;
                if (boosting) { if (BoostStarted != null) BoostStarted(); }
                else if (BoostEnded != null) BoostEnded();
            }

            // acelerador
            float throttle = 0f;
            if (car.canMove)
            {
                IVehicleInputProvider provider = car.inputProvider as IVehicleInputProvider;
                if (provider != null) throttle = provider.Vertical;
                else if (InputManager.Instance != null) throttle = InputManager.Instance.GetVertical();
            }
            Throttle = Mathf.Clamp(throttle, -1f, 1f);
        }

        public void NotifyJump() { if (Jumped != null) Jumped(); }

        private bool ProbeGround()
        {
            if (Sphere == null) return false;
            Vector3 origin = Sphere.position;
            float dist = _radius + groundSlack;
            int mask = car.drivableSurface.value == 0 ? Physics.DefaultRaycastLayers : car.drivableSurface.value;
            int n = Physics.RaycastNonAlloc(origin, Vector3.down, _hits, dist, mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Rigidbody hitRb = _hits[i].rigidbody;
                if (hitRb == Sphere || hitRb == Body) continue;
                return true;
            }
            return false;
        }

        // A carroceria (Rigidbody da raiz) recebe as colisões direto aqui.
        private void OnCollisionEnter(Collision collision)
        {
            ReportCollision(collision, Body);
        }

        /// <summary>Chamado pelo CarCollisionRelay da esfera e pelas colisões da carroceria.</summary>
        public void ReportCollision(Collision collision, Rigidbody self)
        {
            if (collision.contactCount == 0) return;
            if (Time.time - _lastImpactTime < impactCooldown) return;

            ContactPoint c = collision.GetContact(0);

            // contato com o chão (normal para cima) é aterrissagem, não batida
            if (c.normal.y > 0.65f) return;

            // outro carro: conta, mas sem dobrar (os dois lados reportam)
            float mass = self != null ? Mathf.Max(1f, self.mass) : 1000f;
            float dv = collision.impulse.magnitude / mass;
            if (dv < minImpactDeltaV)
            {
                // impulso pode vir zerado em alguns contatos: usa a velocidade relativa
                float rel = Vector3.Dot(collision.relativeVelocity, c.normal);
                dv = Mathf.Abs(rel) * 0.5f;
                if (dv < minImpactDeltaV) return;
            }

            _lastImpactTime = Time.time;
            if (Impact != null) Impact(c.point, c.normal, dv);
        }
    }
}
