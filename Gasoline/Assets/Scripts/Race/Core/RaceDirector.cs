using System.Collections.Generic;
using UnityEngine;
using Gasoline.Track;

namespace Gasoline.Core
{
    /// <summary>
    /// Cérebro da corrida. Dono da máquina de estados do ciclo (Intro > Contagem >
    /// Correndo > Terminado > Resultado), do registro de participantes, das voltas e
    /// das posições.
    ///
    /// Tudo que acontece é publicado em <see cref="RaceSignals"/>, então HUD, IA,
    /// eventos de mapa, áudio e (no futuro) rede plugam sem acoplamento.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class RaceDirector : MonoBehaviour
    {
        public static RaceDirector Instance { get; private set; }

        [Header("Referências do mapa")]
        public TrackDefinition track;
        public RaceConfig config;

        [Header("Opções")]
        [Tooltip("Começa a corrida sozinho ao carregar a cena.")]
        public bool autoStart = true;

        [Tooltip("Aplica as escolhas feitas no menu (RaceSession) por cima do RaceConfig.")]
        public bool applySessionOverrides = true;

        [Header("Estado (somente leitura)")]
        [SerializeField] private string currentPhase;
        [SerializeField] private int currentLapOfLeader;
        [SerializeField] private float raceTime;

        private readonly List<RaceParticipant> _participants = new List<RaceParticipant>();
        private readonly List<RaceParticipant> _sortBuffer = new List<RaceParticipant>();
        private readonly Dictionary<RaceParticipant, float> _stuckTimers = new Dictionary<RaceParticipant, float>();

        private StateMachine<RaceDirector> _machine;
        private int _finishedCount;
        private int _countdownShown = -1;

        public IReadOnlyList<RaceParticipant> Participants { get { return _participants; } }
        public string Phase { get { return _machine != null ? _machine.CurrentId : RacePhase.Loading; } }
        public bool IsRacing { get { return Phase == RacePhase.Racing; } }
        public float RaceTime { get { return raceTime; } }
        public int TotalLaps { get; private set; }

        private RaceParticipant _localPlayer;

        /// <summary>
        /// Jogador local. Resolvido sob demanda porque o spawner define o "kind" do
        /// participante depois do registro inicial.
        /// </summary>
        public RaceParticipant LocalPlayer
        {
            get
            {
                if (_localPlayer == null)
                {
                    for (int i = 0; i < _participants.Count; i++)
                    {
                        if (_participants[i] != null && _participants[i].IsLocalPlayer)
                        {
                            _localPlayer = _participants[i];
                            break;
                        }
                    }
                }
                return _localPlayer;
            }
        }

        // ------------------------------------------------------------------
        // Ciclo de vida
        // ------------------------------------------------------------------

        private void Awake()
        {
            Instance = this;

            if (track == null) track = FindFirstObjectByType<TrackDefinition>();

            TotalLaps = config != null ? config.laps : 3;
            if (applySessionOverrides && RaceSession.LapsOverride > 0)
                TotalLaps = RaceSession.LapsOverride;

            BuildStateMachine();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            // Participantes criados pelo spawner já se registraram em OnEnable.
            CollectExistingParticipants();

            if (autoStart)
                _machine.Change(config != null && config.introSeconds > 0f ? RacePhase.Intro : RacePhase.Countdown);
            else
                _machine.Change(RacePhase.Loading);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _machine.Tick(dt);
            currentPhase = _machine.CurrentId;

            if (IsRacing)
            {
                raceTime += dt;
                for (int i = 0; i < _participants.Count; i++)
                {
                    RaceParticipant p = _participants[i];
                    if (p == null) continue;
                    p.TickTimers(dt);
                    p.RefreshProgress();
                }

                UpdatePositions();
                CheckSafety(dt);
            }
        }

        private void BuildStateMachine()
        {
            _machine = new StateMachine<RaceDirector>(this);

            _machine.Register(new DelegateState<RaceDirector>(RacePhase.Loading,
                enter: ctx => ctx.FreezeAll()));

            _machine.Register(new DelegateState<RaceDirector>(RacePhase.Intro,
                enter: ctx => ctx.FreezeAll(),
                tick: (ctx, dt) =>
                {
                    float limit = ctx.config != null ? ctx.config.introSeconds : 0f;
                    if (ctx._machine.TimeInState >= limit) ctx._machine.Change(RacePhase.Countdown);
                }));

            _machine.Register(new DelegateState<RaceDirector>(RacePhase.Countdown,
                enter: ctx =>
                {
                    ctx.FreezeAll();
                    ctx._countdownShown = -1;
                },
                tick: (ctx, dt) =>
                {
                    float total = ctx.config != null ? ctx.config.countdownSeconds : 3f;
                    float remaining = total - ctx._machine.TimeInState;
                    int shown = Mathf.Max(0, Mathf.CeilToInt(remaining));

                    if (shown != ctx._countdownShown)
                    {
                        ctx._countdownShown = shown;
                        RaceSignals.RaiseCountdownTick(shown);
                    }

                    if (remaining <= 0f) ctx._machine.Change(RacePhase.Racing);
                }));

            _machine.Register(new DelegateState<RaceDirector>(RacePhase.Racing,
                enter: ctx =>
                {
                    ctx.raceTime = 0f;
                    ctx.UnfreezeAll();
                    RaceSignals.RaiseRaceStarted();
                }));

            _machine.Register(new DelegateState<RaceDirector>(RacePhase.Finished,
                enter: ctx =>
                {
                    RaceSignals.RaiseRaceEnded();
                    ctx.BuildResults();
                },
                tick: (ctx, dt) =>
                {
                    float delay = ctx.config != null ? ctx.config.resultsDelay : 1.5f;
                    if (ctx._machine.TimeInState >= delay) ctx._machine.Change(RacePhase.Results);
                }));

            _machine.Register(new DelegateState<RaceDirector>(RacePhase.Results,
                enter: ctx => ctx.FreezeAll()));

            _machine.OnStateChanged += (from, to) => RaceSignals.RaisePhaseChanged(from, to);
        }

        // ------------------------------------------------------------------
        // Participantes
        // ------------------------------------------------------------------

        public void Register(RaceParticipant participant)
        {
            if (participant == null || _participants.Contains(participant)) return;

            _participants.Add(participant);
            participant.Bind(track);
            _stuckTimers[participant] = 0f;

            if (participant.IsLocalPlayer) _localPlayer = participant;

            // Quem entra depois da largada já sai liberado.
            participant.SetMovementEnabled(IsRacing);

            RaceSignals.RaiseParticipantRegistered(participant);
        }

        public void Unregister(RaceParticipant participant)
        {
            if (participant == null) return;
            if (_participants.Remove(participant))
            {
                _stuckTimers.Remove(participant);
                if (_localPlayer == participant) _localPlayer = null;
                RaceSignals.RaiseParticipantUnregistered(participant);
            }
        }

        private void CollectExistingParticipants()
        {
            RaceParticipant[] found = FindObjectsByType<RaceParticipant>(FindObjectsSortMode.None);
            for (int i = 0; i < found.Length; i++)
                Register(found[i]);
        }

        // ------------------------------------------------------------------
        // Voltas, checkpoints e posições
        // ------------------------------------------------------------------

        public void NotifyCheckpoint(RaceParticipant participant, Checkpoint checkpoint)
        {
            if (participant == null || checkpoint == null) return;
            if (!IsRacing && !checkpoint.isStartLine) return;

            int before = participant.lap;
            participant.RegisterCheckpoint(checkpoint, track != null ? track.EnabledCheckpointCount : 0);

            if (participant.lap > before)
            {
                if (participant.lap > currentLapOfLeader)
                    currentLapOfLeader = participant.lap;

                if (participant.lap > TotalLaps)
                    HandleFinish(participant);
            }
        }

        private void HandleFinish(RaceParticipant participant)
        {
            if (participant.finished) return;

            _finishedCount++;
            participant.MarkFinished(_finishedCount);
            participant.SetMovementEnabled(participant.IsLocalPlayer ? false : true);

            bool playerDone = participant.IsLocalPlayer &&
                              (config == null || config.endRaceWhenPlayerFinishes);

            if (playerDone || _finishedCount >= _participants.Count)
                _machine.Change(RacePhase.Finished);
        }

        private void UpdatePositions()
        {
            _sortBuffer.Clear();
            for (int i = 0; i < _participants.Count; i++)
                if (_participants[i] != null) _sortBuffer.Add(_participants[i]);

            _sortBuffer.Sort(CompareProgress);

            for (int i = 0; i < _sortBuffer.Count; i++)
                _sortBuffer[i].racePosition = i + 1;
        }

        private static int CompareProgress(RaceParticipant a, RaceParticipant b)
        {
            if (a.finished != b.finished) return a.finished ? -1 : 1;
            if (a.finished && b.finished) return a.finishPlace.CompareTo(b.finishPlace);
            return b.Progress.CompareTo(a.Progress);
        }

        // ------------------------------------------------------------------
        // Segurança: queda do mapa e carro travado
        // ------------------------------------------------------------------

        private void CheckSafety(float dt)
        {
            if (config != null && !config.autoRespawn) return;

            float stuckLimit = config != null ? config.stuckSeconds : 4f;
            float killY = track != null ? track.killPlaneY : -25f;

            for (int i = 0; i < _participants.Count; i++)
            {
                RaceParticipant p = _participants[i];
                if (p == null || p.finished) continue;

                if (p.transform.position.y < killY)
                {
                    p.Respawn();
                    _stuckTimers[p] = 0f;
                    continue;
                }

                float timer;
                _stuckTimers.TryGetValue(p, out timer);

                if (p.SpeedKmh < 3f) timer += dt;
                else timer = 0f;

                if (timer >= stuckLimit)
                {
                    p.Respawn();
                    timer = 0f;
                }

                _stuckTimers[p] = timer;
            }
        }

        // ------------------------------------------------------------------
        // Controle externo
        // ------------------------------------------------------------------

        public void StartRace()
        {
            if (Phase == RacePhase.Loading || Phase == RacePhase.Intro)
                _machine.Change(RacePhase.Countdown);
        }

        public void ForceFinish()
        {
            _machine.Change(RacePhase.Finished);
        }

        private void FreezeAll()
        {
            for (int i = 0; i < _participants.Count; i++)
                if (_participants[i] != null) _participants[i].SetMovementEnabled(false);
        }

        private void UnfreezeAll()
        {
            for (int i = 0; i < _participants.Count; i++)
                if (_participants[i] != null) _participants[i].SetMovementEnabled(true);
        }

        private void BuildResults()
        {
            UpdatePositions();

            RaceResults results = new RaceResults();
            results.trackId = track != null ? track.trackId : "unknown";
            results.rows = new RaceResultRow[_sortBuffer.Count];

            for (int i = 0; i < _sortBuffer.Count; i++)
            {
                RaceParticipant p = _sortBuffer[i];
                RaceResultRow row = new RaceResultRow();
                row.displayName = p.displayName;
                row.place = i + 1;
                row.laps = p.lap;
                row.totalTime = p.totalTime;
                row.bestLap = p.bestLapTime == float.MaxValue ? 0f : p.bestLapTime;
                row.isPlayer = p.IsLocalPlayer;
                results.rows[i] = row;

                if (row.isPlayer) results.playerPlace = row.place;
            }

            RaceSession.LastResults = results;
        }
    }
}
