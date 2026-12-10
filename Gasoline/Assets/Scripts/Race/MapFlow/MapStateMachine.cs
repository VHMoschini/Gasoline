using System;
using System.Collections.Generic;
using UnityEngine;
using Gasoline.Core;
using Gasoline.Events;

namespace Gasoline.MapFlow
{
    public enum MapTransitionCondition
    {
        /// <summary>Transiciona assim que a fase anterior entra (encadeamento).</summary>
        Immediate = 0,
        /// <summary>Quando o jogador (ou líder) completa a volta indicada.</summary>
        LapCompleted = 1,
        /// <summary>X segundos depois da largada.</summary>
        RaceTime = 2,
        /// <summary>X segundos dentro desta fase.</summary>
        TimeInPhase = 3,
        /// <summary>Quando um evento com esse id dispara.</summary>
        TrackEvent = 4,
        /// <summary>Quando a corrida termina.</summary>
        RaceEnded = 5
    }

    [Serializable]
    public class MapTransition
    {
        public MapTransitionCondition condition = MapTransitionCondition.LapCompleted;
        public string toPhase = "Chaos";

        [Tooltip("LapCompleted: a volta em que transiciona (2 = ao entrar na segunda volta). " +
                 "RaceTime/TimeInPhase: segundos.")]
        public float value = 2f;

        [Tooltip("TrackEvent: id do evento esperado.")]
        public string eventId = "";
    }

    [Serializable]
    public class MapPhaseDefinition
    {
        public string id = "Clean";
        public string displayName = "Pista limpa";

        [TextArea(2, 3)]
        public string designerNotes;

        [Header("Ações ao entrar / sair")]
        public List<TrackAction> enterActions = new List<TrackAction>();
        public List<TrackAction> exitActions = new List<TrackAction>();

        [Header("Objetos")]
        public List<GameObject> activateOnEnter = new List<GameObject>();
        public List<GameObject> deactivateOnEnter = new List<GameObject>();

        [Header("Condições de pista nesta fase")]
        [Tooltip("Aderência global dos carros. 1 = seco, 0.7 = pista molhada.")]
        [Range(0.3f, 1.2f)] public float gripMultiplier = 1f;

        [Header("Transições")]
        public List<MapTransition> transitions = new List<MapTransition>();
    }

    /// <summary>
    /// Máquina de estados DO MAPA (não da corrida).
    ///
    /// Um mapa passa por fases — "Pista limpa", "Caos", "Pós-destruição", "Chuva" —
    /// e cada fase liga/desliga objetos, muda a aderência e dispara ações.
    /// É aqui que mora o roteiro do espetáculo: na volta 2 o Colosso chega, derruba a
    /// ponte, o desvio abre e a pista nunca mais é a mesma.
    ///
    /// Novas fases são dados, não código: adicione uma entrada em <see cref="phases"/>.
    /// </summary>
    public class MapStateMachine : MonoBehaviour
    {
        [Header("Roteiro do mapa")]
        public List<MapPhaseDefinition> phases = new List<MapPhaseDefinition>();

        [Tooltip("Fase inicial. Vazio = a primeira da lista.")]
        public string initialPhase = "";

        [Header("Debug")]
        [SerializeField] private string currentPhase;

        private StateMachine<MapStateMachine> _machine;
        private readonly HashSet<string> _firedEvents = new HashSet<string>();
        private bool _raceEnded;

        public string CurrentPhase { get { return _machine != null ? _machine.CurrentId : null; } }

        private void Awake()
        {
            _machine = new StateMachine<MapStateMachine>(this);

            for (int i = 0; i < phases.Count; i++)
            {
                MapPhaseDefinition phase = phases[i];
                if (phase == null || string.IsNullOrEmpty(phase.id)) continue;

                MapPhaseDefinition captured = phase;
                _machine.Register(new DelegateState<MapStateMachine>(
                    captured.id,
                    enter: ctx => ctx.EnterPhase(captured),
                    tick: (ctx, dt) => ctx.EvaluateTransitions(captured),
                    exit: ctx => ctx.ExitPhase(captured)));
            }

            _machine.OnStateChanged += (from, to) =>
            {
                currentPhase = to;
                RaceSignals.RaiseMapPhaseChanged(to);
            };
        }

        private void OnEnable()
        {
            RaceSignals.TrackEventFired += OnTrackEventFired;
            RaceSignals.RaceEnded += OnRaceEnded;
        }

        private void OnDisable()
        {
            RaceSignals.TrackEventFired -= OnTrackEventFired;
            RaceSignals.RaceEnded -= OnRaceEnded;
        }

        private void Start()
        {
            string first = !string.IsNullOrEmpty(initialPhase)
                ? initialPhase
                : (phases.Count > 0 ? phases[0].id : null);

            if (first != null) _machine.Change(first);
        }

        private void Update()
        {
            if (_machine != null) _machine.Tick(Time.deltaTime);
        }

        private void OnTrackEventFired(string id, string message)
        {
            if (!string.IsNullOrEmpty(id)) _firedEvents.Add(id);
        }

        private void OnRaceEnded()
        {
            _raceEnded = true;
        }

        // ------------------------------------------------------------------

        private void EnterPhase(MapPhaseDefinition phase)
        {
            for (int i = 0; i < phase.activateOnEnter.Count; i++)
                if (phase.activateOnEnter[i] != null) phase.activateOnEnter[i].SetActive(true);

            for (int i = 0; i < phase.deactivateOnEnter.Count; i++)
                if (phase.deactivateOnEnter[i] != null) phase.deactivateOnEnter[i].SetActive(false);

            for (int i = 0; i < phase.enterActions.Count; i++)
                if (phase.enterActions[i] != null) phase.enterActions[i].Fire();

            ApplyGrip(phase.gripMultiplier);
        }

        private void ExitPhase(MapPhaseDefinition phase)
        {
            for (int i = 0; i < phase.exitActions.Count; i++)
                if (phase.exitActions[i] != null) phase.exitActions[i].Fire();
        }

        private void ApplyGrip(float grip)
        {
            RaceDirector director = RaceDirector.Instance;
            if (director == null) return;

            IReadOnlyList<RaceParticipant> all = director.Participants;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] == null || all[i].car == null) continue;
                all[i].car.gripMultiplier = grip;
            }
        }

        private void EvaluateTransitions(MapPhaseDefinition phase)
        {
            RaceDirector director = RaceDirector.Instance;

            for (int i = 0; i < phase.transitions.Count; i++)
            {
                MapTransition t = phase.transitions[i];
                if (t == null || string.IsNullOrEmpty(t.toPhase)) continue;
                if (!_machine.Has(t.toPhase)) continue;

                bool ok = false;
                switch (t.condition)
                {
                    case MapTransitionCondition.Immediate:
                        ok = true;
                        break;

                    case MapTransitionCondition.LapCompleted:
                        if (director != null)
                        {
                            RaceParticipant reference = director.LocalPlayer;
                            if (reference != null) ok = reference.lap >= Mathf.RoundToInt(t.value);
                        }
                        break;

                    case MapTransitionCondition.RaceTime:
                        ok = director != null && director.IsRacing && director.RaceTime >= t.value;
                        break;

                    case MapTransitionCondition.TimeInPhase:
                        ok = _machine.TimeInState >= t.value;
                        break;

                    case MapTransitionCondition.TrackEvent:
                        ok = !string.IsNullOrEmpty(t.eventId) && _firedEvents.Contains(t.eventId);
                        break;

                    case MapTransitionCondition.RaceEnded:
                        ok = _raceEnded;
                        break;
                }

                if (ok)
                {
                    _machine.Change(t.toPhase);
                    return;
                }
            }
        }

        /// <summary>Força uma fase (debug, Timeline, cutscene).</summary>
        public void GoTo(string phaseId)
        {
            if (_machine != null) _machine.Change(phaseId);
        }
    }
}
