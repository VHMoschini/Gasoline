using UnityEngine;
using Gasoline.Core;
using Gasoline.Track;

namespace Gasoline.AI
{
    /// <summary>
    /// Piloto controlado pelo computador.
    ///
    /// Não dirige o carro direto: escreve num <see cref="ScriptedInputProvider"/>,
    /// exatamente a mesma entrada que o jogador usa. Trocar IA por humano (ou por um
    /// player de rede) é só trocar o provider.
    ///
    /// Tem a própria máquina de estados (Correndo / Desviando / Recuperando /
    /// Esperando), então dá para adicionar comportamentos novos (Atacar, Bloquear,
    /// Usar item) registrando mais um estado.
    /// </summary>
    [RequireComponent(typeof(ScriptedInputProvider))]
    public class AIDriver : MonoBehaviour
    {
        public static class AIState
        {
            public const string Waiting = "Waiting";
            public const string Racing = "Racing";
            public const string Avoiding = "Avoiding";
            public const string Recovering = "Recovering";
        }

        [Header("Configuração")]
        public AIDriverProfile profile;

        [Header("Referências (auto)")]
        public TrackDefinition track;
        public RaceParticipant participant;
        public CarPhysics car;

        [Header("Debug")]
        public bool drawDebug = false;
        [SerializeField] private string currentState;
        [SerializeField] private float debugTargetSpeed;

        private ScriptedInputProvider _input;
        private StateMachine<AIDriver> _machine;

        private int _nodeHint;
        private float _lateralOffset;
        private float _lateralTarget;
        private float _mistakeTimer;
        private float _stuckTimer;
        private float _noiseSeed;
        private float _speedScale = 1f;

        private Vector3 _aimPoint;

        private Transform Body { get { return car != null && car.carBody != null ? car.carBody.transform : transform; } }

        private void Awake()
        {
            _input = GetComponent<ScriptedInputProvider>();
            if (participant == null) participant = GetComponent<RaceParticipant>();
            if (car == null) car = GetComponentInChildren<CarPhysics>();
            if (track == null) track = FindFirstObjectByType<TrackDefinition>();

            _noiseSeed = Random.value * 100f;
            if (profile != null) _lateralTarget = profile.preferredLine;

            BuildStateMachine();
        }

        private void Start()
        {
            if (track != null)
                _nodeHint = track.ClosestActiveNode(transform.position, 0);

            _machine.Change(AIState.Waiting);
        }

        private void OnEnable()
        {
            RaceSignals.RaceStarted += OnRaceStarted;
            RaceSignals.RaceEnded += OnRaceEnded;
            RaceSignals.RouteStateChanged += OnRouteChanged;
        }

        private void OnDisable()
        {
            RaceSignals.RaceStarted -= OnRaceStarted;
            RaceSignals.RaceEnded -= OnRaceEnded;
            RaceSignals.RouteStateChanged -= OnRouteChanged;
        }

        private void OnRaceStarted() { _machine.Change(AIState.Racing); }
        private void OnRaceEnded() { /* a IA continua rodando até cruzar a linha */ }

        private void OnRouteChanged(string routeId, bool open)
        {
            // O caminho ativo mudou: reposiciona a dica de busca para não mirar num nó morto.
            if (track != null)
                _nodeHint = track.ClosestActiveNode(transform.position, 0);
        }

        private void Update()
        {
            _machine.Tick(Time.deltaTime);
            currentState = _machine.CurrentId;
        }

        // ------------------------------------------------------------------
        // Máquina de estados
        // ------------------------------------------------------------------

        private void BuildStateMachine()
        {
            _machine = new StateMachine<AIDriver>(this);

            _machine.Register(new DelegateState<AIDriver>(AIState.Waiting,
                enter: ai => ai._input.Reset()));

            _machine.Register(new DelegateState<AIDriver>(AIState.Racing,
                tick: (ai, dt) =>
                {
                    ai.Drive(dt, 0f);
                    if (ai.DetectStuck(dt)) ai._machine.Change(AIState.Recovering);
                    else if (ai.DetectObstacle()) ai._machine.Change(AIState.Avoiding);
                }));

            _machine.Register(new DelegateState<AIDriver>(AIState.Avoiding,
                tick: (ai, dt) =>
                {
                    ai.Drive(dt, ai.profile != null ? ai.profile.avoidStrength : 0.5f);
                    if (ai.DetectStuck(dt)) ai._machine.Change(AIState.Recovering);
                    else if (!ai.DetectObstacle() && ai._machine.TimeInState > 0.5f) ai._machine.Change(AIState.Racing);
                }));

            _machine.Register(new DelegateState<AIDriver>(AIState.Recovering,
                enter: ai => ai._stuckTimer = 0f,
                tick: (ai, dt) =>
                {
                    // ré com o volante invertido para sair do muro
                    Vector3 toTarget = ai.ComputeAim(0f) - ai.Body.position;
                    float side = Mathf.Sign(Vector3.Dot(ai.Body.right, toTarget));
                    ai._input.Set(-side, -1f, 0f);

                    if (ai._machine.TimeInState > 1.4f) ai._machine.Change(AIState.Racing);
                }));
        }

        // ------------------------------------------------------------------
        // Condução
        // ------------------------------------------------------------------

        private void Drive(float dt, float avoidBias)
        {
            if (track == null || track.ActiveNodeCount == 0 || car == null)
            {
                _input.Reset();
                return;
            }

            AIDriverProfile p = profile;
            float lookAhead = p != null ? p.lookAhead : 14f;
            float speedKmh = participant != null ? participant.SpeedKmh : 0f;

            if (p != null)
                lookAhead += speedKmh * p.lookAheadSpeedFactor * 0.1f;

            UpdateMistake(dt);
            UpdateRubberBand();

            _lateralOffset = Mathf.MoveTowards(_lateralOffset, _lateralTarget + avoidBias * _avoidSide, dt * 2f);
            _aimPoint = ComputeAim(lookAhead);

            Transform body = Body;
            Vector3 toTarget = _aimPoint - body.position;
            toTarget.y = 0f;

            float angle = Vector3.SignedAngle(body.forward, toTarget, Vector3.up);
            float steer = Mathf.Clamp(angle / 28f, -1f, 1f);

            if (p != null && p.steerNoise > 0f)
                steer += (Mathf.PerlinNoise(_noiseSeed, Time.time * 0.7f) - 0.5f) * 2f * p.steerNoise;

            // Velocidade alvo pela curvatura do trecho à frente
            float curvature = SampleCurvatureAhead(lookAhead);
            float confidence = p != null ? p.cornerConfidence : 0.85f;
            float cornerFactor = Mathf.Lerp(1f, 0.42f, Mathf.Clamp01(curvature / confidence));

            float baseSpeed = car.MaxSpeed * (p != null ? p.speedMultiplier : 0.9f) * _speedScale;
            float targetSpeed = baseSpeed * cornerFactor;
            if (_mistakeTimer > 0f) targetSpeed *= 0.6f;
            debugTargetSpeed = targetSpeed;

            float currentSpeed = speedKmh / 3.6f;
            float throttle;
            if (currentSpeed < targetSpeed - 1f) throttle = 1f;
            else if (currentSpeed > targetSpeed + 3f) throttle = -0.35f;
            else throttle = 0.25f;

            // Drift assistido em curvas muito fechadas
            float handbrake = 0f;
            if (p != null && Mathf.Abs(angle) > p.driftAngle && currentSpeed > targetSpeed * 0.8f)
                handbrake = 1f;

            _input.Set(steer, throttle, handbrake);
        }

        private float _avoidSide = 1f;

        private Vector3 ComputeAim(float lookAhead)
        {
            int idx = track.ClosestActiveNode(Body.position, _nodeHint);
            _nodeHint = idx;

            float walked = 0f;
            int cursor = idx;
            while (walked < lookAhead)
            {
                int next = track.WrapIndex(cursor + 1);
                walked += Vector3.Distance(track.GetActiveNode(cursor).position,
                                           track.GetActiveNode(next).position);
                cursor = next;
                if (walked > lookAhead + 200f) break;
            }

            TrackNode node = track.GetActiveNode(cursor);
            float clamped = Mathf.Clamp(_lateralOffset, -0.75f, 0.75f);
            return node.PointAt(clamped);
        }

        private float SampleCurvatureAhead(float distance)
        {
            int idx = track.ClosestActiveNode(Body.position, _nodeHint);
            float walked = 0f;
            int cursor = idx;
            float worst = 0f;
            int guard = 0;

            while (walked < distance * 1.6f && guard++ < 64)
            {
                TrackNode n = track.GetActiveNode(cursor);
                if (n.curvature > worst) worst = n.curvature;

                int next = track.WrapIndex(cursor + 1);
                walked += Vector3.Distance(n.position, track.GetActiveNode(next).position);
                cursor = next;
            }

            return worst;
        }

        private void UpdateMistake(float dt)
        {
            if (profile == null) return;

            if (_mistakeTimer > 0f)
            {
                _mistakeTimer -= dt;
                return;
            }

            if (Random.value < profile.mistakeChance * dt)
            {
                _mistakeTimer = profile.mistakeDuration;
                _lateralTarget = Mathf.Clamp(profile.preferredLine + Random.Range(-0.5f, 0.5f), -0.7f, 0.7f);
            }
        }

        private void UpdateRubberBand()
        {
            _speedScale = 1f;

            if (profile == null || !profile.rubberBanding) return;

            RaceDirector director = RaceDirector.Instance;
            if (director == null || director.LocalPlayer == null || participant == null) return;

            float delta = director.LocalPlayer.Progress - participant.Progress; // >0 = IA está atrás
            float normalized = Mathf.Clamp(delta, -0.5f, 0.5f) * 2f;            // -1..1

            if (normalized > 0f) _speedScale = 1f + normalized * profile.catchUpBoost;
            else _speedScale = 1f + normalized * profile.leadHandicap;
        }

        private bool DetectObstacle()
        {
            if (profile == null) return false;

            Transform body = Body;
            Vector3 origin = body.position + Vector3.up * 0.6f;
            RaycastHit hit;

            if (Physics.SphereCast(origin, 1.1f, body.forward, out hit, profile.avoidDistance))
            {
                if (hit.collider.GetComponentInParent<RaceParticipant>() == participant)
                    return false;

                // desvia para o lado com mais espaço
                float side = Vector3.Dot(body.right, hit.point - origin);
                _avoidSide = side > 0f ? -1f : 1f;
                return true;
            }

            return false;
        }

        private bool DetectStuck(float dt)
        {
            float speed = participant != null ? participant.SpeedKmh : 0f;
            if (speed < 4f) _stuckTimer += dt;
            else _stuckTimer = 0f;

            return _stuckTimer > 2.2f;
        }

        private void OnDrawGizmos()
        {
            if (!drawDebug || !Application.isPlaying) return;
            Gizmos.color = Color.magenta;
            Gizmos.DrawSphere(_aimPoint + Vector3.up * 0.5f, 0.7f);
            Gizmos.DrawLine(Body.position, _aimPoint);
        }
    }
}
