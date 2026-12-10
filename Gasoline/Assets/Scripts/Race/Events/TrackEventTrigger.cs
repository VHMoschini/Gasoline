using System.Collections.Generic;
using UnityEngine;
using Gasoline.Core;

namespace Gasoline.Events
{
    public enum TrackTriggerMode
    {
        /// <summary>Quando o líder (ou o jogador) começa uma volta específica.</summary>
        OnLap = 0,
        /// <summary>X segundos depois da largada.</summary>
        OnRaceTime = 1,
        /// <summary>Quando alguém entra no collider deste objeto.</summary>
        OnZoneEnter = 2,
        /// <summary>Quando a máquina de estados do mapa entra numa fase.</summary>
        OnMapPhase = 3,
        /// <summary>Só por código / Timeline / outro evento.</summary>
        Manual = 4
    }

    /// <summary>
    /// Decide QUANDO um conjunto de ações acontece. O que acontece fica nas
    /// <see cref="actions"/>. Essa separação deixa você remontar o espetáculo
    /// inteiro de um mapa pelo Inspector, sem código.
    /// </summary>
    public class TrackEventTrigger : MonoBehaviour
    {
        [Header("Identidade")]
        public string eventId = "event";

        [Tooltip("Texto exibido no HUD quando o evento dispara. Vazio = nada no HUD.")]
        public string hudMessage = "";

        [Header("Gatilho")]
        public TrackTriggerMode mode = TrackTriggerMode.OnLap;

        [Tooltip("OnLap: a volta em que dispara. 2 = quando o piloto entra na segunda volta.")]
        public int lap = 2;

        [Tooltip("OnLap: considerar a volta do jogador em vez da do líder.")]
        public bool followPlayerLap = true;

        [Tooltip("OnRaceTime: segundos depois da largada.")]
        public float raceTime = 30f;

        [Tooltip("OnZoneEnter: só dispara se for o jogador.")]
        public bool zoneRequiresPlayer = false;

        [Tooltip("OnMapPhase: id da fase do mapa.")]
        public string mapPhaseId = "Chaos";

        [Header("Ações")]
        public List<TrackAction> actions = new List<TrackAction>();

        [Header("Opções")]
        public bool oneShot = true;

        private bool _fired;

        private void OnEnable()
        {
            RaceSignals.LapCompleted += OnLapCompleted;
            RaceSignals.MapPhaseChanged += OnMapPhaseChanged;
        }

        private void OnDisable()
        {
            RaceSignals.LapCompleted -= OnLapCompleted;
            RaceSignals.MapPhaseChanged -= OnMapPhaseChanged;
        }

        private void Update()
        {
            if (mode != TrackTriggerMode.OnRaceTime || (_fired && oneShot)) return;

            RaceDirector director = RaceDirector.Instance;
            if (director != null && director.IsRacing && director.RaceTime >= raceTime)
                Fire();
        }

        private void OnLapCompleted(RaceParticipant participant, int currentLap)
        {
            if (mode != TrackTriggerMode.OnLap) return;
            if (followPlayerLap && !participant.IsLocalPlayer) return;

            // O sinal traz a volta em que o piloto ACABOU DE ENTRAR: cruzar a linha
            // na largada já coloca todo mundo na volta 1.
            if (currentLap >= lap) Fire();
        }

        private void OnMapPhaseChanged(string phaseId)
        {
            if (mode != TrackTriggerMode.OnMapPhase) return;
            if (phaseId == mapPhaseId) Fire();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (mode != TrackTriggerMode.OnZoneEnter) return;

            RaceParticipant participant = other.GetComponentInParent<RaceParticipant>();
            if (participant == null) return;
            if (zoneRequiresPlayer && !participant.IsLocalPlayer) return;

            Fire();
        }

        /// <summary>Dispara o evento. Pode ser chamado por Timeline, UnityEvent ou outro script.</summary>
        public void Fire()
        {
            if (_fired && oneShot) return;
            _fired = true;

            for (int i = 0; i < actions.Count; i++)
                if (actions[i] != null) actions[i].Fire();

            RaceSignals.RaiseTrackEventFired(eventId, hudMessage);
        }

        public void ResetTrigger()
        {
            _fired = false;
            for (int i = 0; i < actions.Count; i++)
                if (actions[i] != null) actions[i].ResetAction();
        }
    }
}
