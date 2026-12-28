using System.Collections.Generic;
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
            RaceSignals.ParticipantRespawned += OnRespawned;
        }

        private void OnDisable()
        {
            RaceSignals.RaceStarted -= OnRaceStarted;
            RaceSignals.RaceEnded -= OnRaceEnded;
            RaceSignals.RouteStateChanged -= OnRouteChanged;
            RaceSignals.ParticipantRespawned -= OnRespawned;
        }

        private void OnRespawned(RaceParticipant who)
        {
            if (who != participant) return;
            if (_machine.CurrentId == AIState.Recovering) _machine.Change(AIState.Racing);   // já está na pista: nada de ré
            _stuckTimer = 0f;
            _committed = null;
            _nodeHint = who.NodeHint;
        }

        private void OnRaceStarted() { _machine.Change(AIState.Racing); }
        private void OnRaceEnded() { /* a IA continua rodando até cruzar a linha */ }

        private void OnRouteChanged(string routeId, bool open)
        {
            if (_committed != null) return;   // termina o trecho antigo antes de olhar o novo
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
            float steer = Mathf.Clamp(angle / 15f, -1f, 1f); // com aderência, o mesmo volante faz uma curva mais aberta que antes

            if (p != null && p.steerNoise > 0f)
                steer += (Mathf.PerlinNoise(_noiseSeed, Time.time * 0.7f) - 0.5f) * 2f * p.steerNoise;

            // Velocidade alvo pela curvatura do trecho à frente
            float curvature = SampleCurvatureAhead(lookAhead);
            float confidence = p != null ? p.cornerConfidence : 0.85f;
            float cornerFactor = Mathf.Lerp(1f, 0.42f, Mathf.Clamp01(curvature / confidence));

            float baseSpeed = car.MaxSpeed * (p != null ? p.speedMultiplier : 0.9f) * _speedScale;
            float targetSpeed = baseSpeed * cornerFactor;

            // Teto pelo RAIO real da curva à frente. A curvatura por nó (ângulo / 35°)
            // quase não enxerga curva de drift com nós a 7 m: numa curva de R 45 m a
            // IA chegava a ~75 m/s, onde o carro só faz ~55 m/s, e batia no muro.
            float scan = Mathf.Max(40f, (speedKmh / 3.6f) * 0.9f);
            float radius = SampleMinRadiusAhead(scan);
            // Só aproveita o boost com pista aberta à frente; senão chega na curva rápido demais.
            _openRoad = SampleMinRadiusAhead(110f) > 90f;
            float boost = car.SpeedMultiplier > 1.05f && _openRoad ? car.SpeedMultiplier : 1f;
            targetSpeed *= boost;
            float cornerCap = SpeedLimitAhead(0.75f + 0.25f * Mathf.Clamp01(confidence), boost);
            targetSpeed = Mathf.Min(targetSpeed, cornerCap * _speedScale);
            if (_mistakeTimer > 0f) targetSpeed *= 0.6f;
            debugTargetSpeed = targetSpeed;

            float currentSpeed = speedKmh / 3.6f;
            float throttle;
            if (currentSpeed < targetSpeed - 1f) throttle = 1f;
            else if (currentSpeed > targetSpeed + 3f) throttle = -0.8f; // o freio agora é progressivo (CarPhysics.brakeDecel)
            else throttle = 0.25f;

            // Drift assistido em curvas muito fechadas
            float handbrake = 0f;
            if (p != null && Mathf.Abs(angle) > p.driftAngle && currentSpeed > targetSpeed * 0.8f)
                handbrake = 1f;
            // Com a aderência nova a IA faria toda curva "nos trilhos": nas de raio de drift
            // ela provoca a traseira, como o jogador.
            if (p != null && throttle > 0f && radius < 45f && Mathf.Abs(angle) > 14f && currentSpeed > 20f)
                handbrake = 1f;

            if (AtFinishArea) { throttle = currentSpeed > 3f ? -0.8f : 0f; handbrake = 0f; }

            _input.Set(steer, throttle, handbrake);
            _input.boost = WantsBoost(throttle, angle);
        }

        // ------------------------------------------------------------------
        // Boost do medidor (só existe se o mapa tiver um BoostCombat)
        // ------------------------------------------------------------------

        private Gasoline.Combat.CarBoost _boostMeter;
        private bool _openRoad;

        private bool WantsBoost(float throttle, float angle)
        {
            if (_boostMeter == null) _boostMeter = GetComponent<Gasoline.Combat.CarBoost>();
            if (_boostMeter == null || !_boostMeter.AIMayBoost) return false;
            if (!_openRoad || throttle < 1f || Mathf.Abs(angle) > 10f) return false;
            // depois de começar, gasta até o fim da reta
            return _boostMeter.Active || _boostMeter.Meter >= _boostMeter.Config.aiUseMeter;
        }

        // ------------------------------------------------------------------
        // Caminho: o traçado ativo, ou o trecho antigo que a IA já não consegue evitar
        // ------------------------------------------------------------------

        private List<TrackNode> _committed;
        private int _committedEnd;

        /// <summary>
        /// Segue um traçado copiado antes de uma rota fechar, até o nó <paramref name="endIndex"/>
        /// dele. Para quem já passou da bifurcação (ou vai passar antes da queda) não dar meia-volta.
        /// </summary>
        public void CommitToPath(List<TrackNode> path, int endIndex)
        {
            if (path == null || path.Count == 0) return;
            _committed = path;
            _committedEnd = endIndex;
            _nodeHint = 0;
            float best = float.MaxValue;
            for (int i = 0; i < path.Count; i++)
            {
                float d = (path[i].position - Body.position).sqrMagnitude;
                if (d < best) { best = d; _nodeHint = i; }
            }
        }

        public bool IsCommitted { get { return _committed != null; } }

        private int PathWrap(int index)
        {
            if (_committed == null) return track.WrapIndex(index);
            int n = _committed.Count;
            return ((index % n) + n) % n;
        }

        private TrackNode PathNode(int index)
        {
            return _committed == null ? track.GetActiveNode(index) : _committed[PathWrap(index)];
        }

        private int PathClosest()
        {
            if (_committed == null) return track.ClosestActiveNode(Body.position, _nodeHint);

            int best = _nodeHint;
            float bestDist = float.MaxValue;
            for (int offset = -6; offset <= 24; offset++)
            {
                int idx = PathWrap(_nodeHint + offset);
                float d = (_committed[idx].position - Body.position).sqrMagnitude;
                if (d < bestDist) { bestDist = d; best = idx; }
            }
            int past = PathWrap(best - _committedEnd);
            if (past < _committed.Count / 2)
            {
                _committed = null;
                best = track.ClosestActiveNodeFull(Body.position);
                _nodeHint = best;
            }
            return best;
        }

        private float _avoidSide = 1f;

        private Vector3 ComputeAim(float lookAhead)
        {
            int idx = PathClosest();
            _nodeHint = idx;

            float walked = 0f;
            int cursor = idx;
            while (walked < lookAhead)
            {
                int next = PathWrap(cursor + 1);
                if (next == cursor) break;   // fim de um traçado de ponto a ponto
                walked += Vector3.Distance(PathNode(cursor).position,
                                           PathNode(next).position);
                cursor = next;
                if (walked > lookAhead + 200f) break;
            }

            TrackNode node = PathNode(cursor);
            float clamped = Mathf.Clamp(_lateralOffset, -0.75f, 0.75f);
            return node.PointAt(clamped);
        }

        private float SampleCurvatureAhead(float distance)
        {
            int idx = PathClosest();
            float walked = 0f;
            int cursor = idx;
            float worst = 0f;
            int guard = 0;

            while (walked < distance * 1.6f && guard++ < 64)
            {
                TrackNode n = PathNode(cursor);
                if (n.curvature > worst) worst = n.curvature;

                int next = PathWrap(cursor + 1);
                walked += Vector3.Distance(n.position, PathNode(next).position);
                cursor = next;
            }

            return worst;
        }

        // Velocidade de regime em curva (m/s) por raio (m), medida em play mode com o
        // Hatchback (MaxSpeed 70). Ver Assets/Docs/METRICAS_CARRO.md. Escala com MaxSpeed.
        private static readonly float[] RadiusTable = { 0f, 8f, 13f, 20f, 30f, 55f, 90f, 320f, 600f };
        private static readonly float[] SpeedTable = { 16f, 20f, 29f, 37f, 44f, 52f, 55f, 58f, 60f };

        private float CornerSpeedForRadius(float radius)
        {
            float scale = car != null ? car.MaxSpeed / 70f : 1f;
            if (radius >= RadiusTable[RadiusTable.Length - 1]) return SpeedTable[SpeedTable.Length - 1] * scale;
            for (int i = 1; i < RadiusTable.Length; i++)
            {
                if (radius <= RadiusTable[i])
                {
                    float t = Mathf.InverseLerp(RadiusTable[i - 1], RadiusTable[i], radius);
                    return Mathf.Lerp(SpeedTable[i - 1], SpeedTable[i], t) * scale;
                }
            }
            return SpeedTable[SpeedTable.Length - 1] * scale;
        }

        // Freada (m/s²) com que a IA planeja a entrada das curvas. Fica abaixo do que o carro
        // consegue (CarPhysics.brakeDecel x 0,8), para sobrar margem.
        private const float PlannedBraking = 24f;

        /// <summary>
        /// Velocidade máxima agora para ainda conseguir frear até a velocidade de cada curva
        /// à frente: v² = vCurva² + 2·a·distância.
        /// </summary>
        private float SpeedLimitAhead(float cornerScale, float boost)
        {
            float limit = float.MaxValue;
            float walked = 0f;
            int cursor = PathClosest();
            int guard = 0;

            while (walked < 140f && guard++ < 80)
            {
                float radius = RadiusAt(cursor);
                float corner = CornerSpeedForRadius(radius) * cornerScale;
                if (radius > 90f) corner *= boost;
                limit = Mathf.Min(limit, Mathf.Sqrt(corner * corner + 2f * PlannedBraking * walked));

                int next = PathWrap(cursor + 1);
                walked += Vector3.Distance(PathNode(cursor).position, PathNode(next).position);
                cursor = next;
            }
            return limit;
        }

        /// <summary>Raio (m) do traçado num nó, pela circunferência que passa por 3 pontos.</summary>
        private float RadiusAt(int index)
        {
            Vector3 a = PathNode(index - 2).position;
            Vector3 b = PathNode(index).position;
            Vector3 c = PathNode(index + 2).position;
            a.y = b.y = c.y = 0f;

            float area2 = Vector3.Cross(b - a, c - a).magnitude; // 2x área
            if (area2 <= 0.001f) return 9999f;
            return Vector3.Distance(a, b) * Vector3.Distance(b, c) * Vector3.Distance(c, a) / (2f * area2);
        }

        /// <summary>Menor raio (m) do traçado ativo nos próximos metros, por circunferência de 3 pontos.</summary>
        private float SampleMinRadiusAhead(float distance)
        {
            int idx = PathClosest();
            float walked = 0f;
            float best = 9999f;
            int cursor = idx;
            int guard = 0;

            while (walked < distance && guard++ < 80)
            {
                best = Mathf.Min(best, RadiusAt(cursor));

                int next = PathWrap(cursor + 1);
                walked += Vector3.Distance(PathNode(cursor).position, PathNode(next).position);
                cursor = next;
            }
            return best;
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
                RaceParticipant other = hit.collider.GetComponentInParent<RaceParticipant>();
                if (other == participant) return false;
                // com boost de ataque o carro da frente vira alvo, não obstáculo
                if (other != null && _boostMeter != null && _boostMeter.Armed) return false;

                // desvia para o lado com mais espaço
                float side = Vector3.Dot(body.right, hit.point - origin);
                _avoidSide = side > 0f ? -1f : 1f;
                return true;
            }

            return false;
        }

        /// <summary>Já chegou numa pista sem voltas: freia antes do fim da rua.</summary>
        private bool AtFinishArea
        {
            get { return track != null && track.pointToPoint && participant != null && participant.finished; }
        }

        private bool DetectStuck(float dt)
        {
            if (AtFinishArea) return false;
            float speed = participant != null ? participant.SpeedKmh : 0f;
            if (speed < 4f) _stuckTimer += dt;
            else _stuckTimer = 0f;

            return _stuckTimer > 1.2f;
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
