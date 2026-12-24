using System;

namespace Gasoline.Core
{
    /// <summary>
    /// Barramento de eventos da corrida. Qualquer sistema (HUD, IA, eventos de mapa,
    /// áudio, rede) escuta aqui sem precisar conhecer o RaceDirector.
    /// Sempre faça unsubscribe em OnDisable/OnDestroy.
    /// </summary>
    public static class RaceSignals
    {
        // ---- Ciclo da corrida ----
        public static event Action<string, string> PhaseChanged;            // (de, para)
        public static event Action<int> CountdownTick;                      // 3, 2, 1, 0
        public static event Action RaceStarted;
        public static event Action RaceEnded;

        // ---- Participantes ----
        public static event Action<RaceParticipant> ParticipantRegistered;
        public static event Action<RaceParticipant> ParticipantUnregistered;
        public static event Action<RaceParticipant, int> LapCompleted;
        public static event Action<RaceParticipant, int> CheckpointPassed;
        public static event Action<RaceParticipant, int> ParticipantFinished;
        public static event Action<RaceParticipant> ParticipantRespawned;

        /// <summary>(vítima, autor ou null, causa: "batida" / "letreiro")</summary>
        public static event Action<RaceParticipant, RaceParticipant, string> ParticipantExploded;

        // ---- Mapa / espetáculo ----
        public static event Action<string> MapPhaseChanged;
        public static event Action<string, string> TrackEventFired;         // (id, mensagem HUD)
        public static event Action<float, float> CameraShakeRequested;      // (força, duração)
        public static event Action<string, bool> RouteStateChanged;         // (id da rota, aberta?)

        public static void RaisePhaseChanged(string from, string to) { if (PhaseChanged != null) PhaseChanged(from, to); }
        public static void RaiseCountdownTick(int value) { if (CountdownTick != null) CountdownTick(value); }
        public static void RaiseRaceStarted() { if (RaceStarted != null) RaceStarted(); }
        public static void RaiseRaceEnded() { if (RaceEnded != null) RaceEnded(); }

        public static void RaiseParticipantRegistered(RaceParticipant p) { if (ParticipantRegistered != null) ParticipantRegistered(p); }
        public static void RaiseParticipantUnregistered(RaceParticipant p) { if (ParticipantUnregistered != null) ParticipantUnregistered(p); }
        public static void RaiseLapCompleted(RaceParticipant p, int lap) { if (LapCompleted != null) LapCompleted(p, lap); }
        public static void RaiseCheckpointPassed(RaceParticipant p, int idx) { if (CheckpointPassed != null) CheckpointPassed(p, idx); }
        public static void RaiseParticipantFinished(RaceParticipant p, int place) { if (ParticipantFinished != null) ParticipantFinished(p, place); }
        public static void RaiseParticipantRespawned(RaceParticipant p) { if (ParticipantRespawned != null) ParticipantRespawned(p); }

        public static void RaiseParticipantExploded(RaceParticipant victim, RaceParticipant by, string cause) { if (ParticipantExploded != null) ParticipantExploded(victim, by, cause); }

        public static void RaiseMapPhaseChanged(string id) { if (MapPhaseChanged != null) MapPhaseChanged(id); }
        public static void RaiseTrackEventFired(string id, string message) { if (TrackEventFired != null) TrackEventFired(id, message); }
        public static void RaiseCameraShake(float strength, float duration) { if (CameraShakeRequested != null) CameraShakeRequested(strength, duration); }
        public static void RaiseRouteStateChanged(string routeId, bool open) { if (RouteStateChanged != null) RouteStateChanged(routeId, open); }

        /// <summary>
        /// Limpa todos os assinantes. Chamado automaticamente antes de cada cena carregar,
        /// evitando handlers órfãos quando o domain reload está desligado no Editor.
        /// </summary>
        public static void ResetAll()
        {
            PhaseChanged = null;
            CountdownTick = null;
            RaceStarted = null;
            RaceEnded = null;
            ParticipantRegistered = null;
            ParticipantUnregistered = null;
            LapCompleted = null;
            CheckpointPassed = null;
            ParticipantFinished = null;
            ParticipantRespawned = null;
            ParticipantExploded = null;
            MapPhaseChanged = null;
            TrackEventFired = null;
            CameraShakeRequested = null;
            RouteStateChanged = null;
        }

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void AutoReset()
        {
            ResetAll();
        }
    }
}
