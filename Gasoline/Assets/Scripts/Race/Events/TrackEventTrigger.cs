using System.Collections.Generic;
using UnityEngine;
using Gasoline.Core;
using Gasoline.Track;

namespace Gasoline.Events
{
    /// <summary>
    /// Como um <see cref="TrackEventTrigger"/> decide QUANDO disparar.
    /// Referência completa: <c>Assets/Docs/EVENTOS_DE_PISTA.md</c>.
    /// </summary>
    public enum TrackTriggerMode
    {
        /// <summary>Quando o líder (ou o jogador) começa uma volta específica (<see cref="TrackEventTrigger.lap"/>).</summary>
        OnLap = 0,
        /// <summary>X segundos depois da largada (<see cref="TrackEventTrigger.raceTime"/>).</summary>
        OnRaceTime = 1,
        /// <summary>Quando um carro entra no collider (isTrigger) deste objeto.</summary>
        OnZoneEnter = 2,
        /// <summary>Quando a máquina de estados do mapa entra numa fase (<see cref="TrackEventTrigger.mapPhaseId"/>).</summary>
        OnMapPhase = 3,
        /// <summary>Só por código / Timeline / outro evento (chame <see cref="TrackEventTrigger.Fire"/>).</summary>
        Manual = 4,
        /// <summary>
        /// Quando o carro-alvo (<see cref="TrackEventTrigger.target"/>) chega a uma distância do
        /// traçado ANTES do nó do evento (<see cref="TrackEventTrigger.eventPoint"/>), na volta
        /// <see cref="TrackEventTrigger.lap"/>. É o modo recomendado para eventos grandes: o
        /// evento acontece à frente do carro, com tempo de reação conhecido, sem caixa física.
        /// </summary>
        OnTrackDistance = 5
    }

    /// <summary>Quem o gatilho acompanha nos modos <see cref="TrackTriggerMode.OnTrackDistance"/>.</summary>
    public enum TrackTriggerTarget
    {
        /// <summary>
        /// O líder da corrida (maior progresso entre quem ainda corre). Padrão: no multiplayer
        /// todos veem o evento no mesmo momento e o líder o vê de frente.
        /// </summary>
        Leader = 0,
        /// <summary>O jogador local. Bom para single player e demos; no multiplayer cada cliente dispararia numa hora diferente.</summary>
        LocalPlayer = 1
    }

    /// <summary>
    /// Decide QUANDO um conjunto de ações acontece. O que acontece fica nas
    /// <see cref="actions"/> (e nas fases do <c>MapStateMachine</c> que escutam o
    /// <see cref="eventId"/> com uma transição <c>TrackEvent</c>). Essa separação deixa
    /// remontar o espetáculo inteiro de um mapa pelo Inspector, sem código.
    ///
    /// Ao disparar: executa cada ação da lista (respeitando o <c>delay</c> de cada uma) e
    /// publica <c>RaceSignals.TrackEventFired(eventId, hudMessage)</c>.
    ///
    /// Documentação: <c>Assets/Docs/EVENTOS_DE_PISTA.md</c>.
    /// </summary>
    public class TrackEventTrigger : MonoBehaviour
    {
        [Header("Identidade")]
        [Tooltip("Id publicado em RaceSignals.TrackEventFired. Fases do mapa com transição TrackEvent escutam este id.")]
        public string eventId = "event";

        [Tooltip("Texto exibido no HUD quando o evento dispara. Vazio = nada no HUD.")]
        public string hudMessage = "";

        [Header("Gatilho")]
        [Tooltip("Como o gatilho decide a hora. Para eventos grandes, prefira OnTrackDistance.")]
        public TrackTriggerMode mode = TrackTriggerMode.OnLap;

        [Tooltip("OnLap: a volta em que dispara (2 = quando o piloto entra na segunda volta).\n" +
                 "OnTrackDistance: a volta em que o carro-alvo passa pelo nó do evento. Se a distância " +
                 "de antecedência cruzar a linha de chegada, o gatilho dispara no fim da volta anterior.")]
        public int lap = 2;

        [Tooltip("OnLap: considerar a volta do jogador em vez da do líder.")]
        public bool followPlayerLap = true;

        [Tooltip("OnRaceTime: segundos depois da largada.")]
        public float raceTime = 30f;

        [Tooltip("OnZoneEnter: só dispara se for o jogador.")]
        public bool zoneRequiresPlayer = false;

        [Tooltip("OnMapPhase: id da fase do mapa.")]
        public string mapPhaseId = "Chaos";

        [Header("OnTrackDistance")]
        [Tooltip("Quem o gatilho acompanha. Padrão: Leader (certo para o multiplayer). LocalPlayer para demo/single player.")]
        public TrackTriggerTarget target = TrackTriggerTarget.Leader;

        [Tooltip("Ponto do evento no mundo. O gatilho usa o nó ATIVO do traçado mais próximo dele " +
                 "(recalculado quando uma rota abre/fecha). Vazio = a posição deste objeto.")]
        public Transform eventPoint;

        [Tooltip("Dispara quando o alvo está a esta distância (m, ao longo do traçado) antes do nó do evento.")]
        [Min(0f)] public float distanceBeforeEvent = 200f;

        [Tooltip("Opcional (0 = desligado). Antecedência em segundos pela velocidade ATUAL do alvo. " +
                 "O gatilho usa o maior entre distanceBeforeEvent e velocidade × secondsBeforeEvent, " +
                 "então um carro mais rápido que o medido não chega antes do evento.")]
        [Min(0f)] public float secondsBeforeEvent = 0f;

        [Header("Ações")]
        [Tooltip("Ações executadas no disparo (cada uma com seu próprio delay).")]
        public List<TrackAction> actions = new List<TrackAction>();

        [Header("Opções")]
        [Tooltip("Dispara uma vez só. Desligue para avisos repetidos (ex.: 'SALTO!' toda volta).")]
        public bool oneShot = true;

        [Header("Debug (somente leitura)")]
        [Tooltip("OnTrackDistance: metros do alvo até o nó do evento, no último quadro avaliado.")]
        [SerializeField] private float debugDistanceToEvent = -1f;
        [Tooltip("OnTrackDistance: nome do carro-alvo no último quadro avaliado.")]
        [SerializeField] private string debugTargetName = "";

        private bool _fired;
        private int _eventNode = -1;

        /// <summary>Já disparou (e é oneShot)?</summary>
        public bool HasFired { get { return _fired; } }

        /// <summary>OnTrackDistance: distância (m) do alvo até o nó do evento no último quadro; -1 se ainda não avaliou.</summary>
        public float DistanceToEvent { get { return debugDistanceToEvent; } }

        /// <summary>Posição do evento usada pelo modo OnTrackDistance (eventPoint ou este objeto).</summary>
        public Vector3 EventPosition { get { return eventPoint != null ? eventPoint.position : transform.position; } }

        private void OnEnable()
        {
            RaceSignals.LapCompleted += OnLapCompleted;
            RaceSignals.MapPhaseChanged += OnMapPhaseChanged;
            RaceSignals.RouteStateChanged += OnRouteStateChanged;
            _eventNode = -1;
        }

        private void OnDisable()
        {
            RaceSignals.LapCompleted -= OnLapCompleted;
            RaceSignals.MapPhaseChanged -= OnMapPhaseChanged;
            RaceSignals.RouteStateChanged -= OnRouteStateChanged;
        }

        private void Update()
        {
            if (_fired && oneShot) return;

            if (mode == TrackTriggerMode.OnRaceTime)
            {
                RaceDirector director = RaceDirector.Instance;
                if (director != null && director.IsRacing && director.RaceTime >= raceTime)
                    Fire();
            }
            else if (mode == TrackTriggerMode.OnTrackDistance)
            {
                EvaluateTrackDistance();
            }
        }

        // ------------------------------------------------------------------
        // OnTrackDistance
        // ------------------------------------------------------------------

        /// <summary>
        /// Progresso absoluto (volta + fração, a mesma escala de <see cref="RaceParticipant.Progress"/>)
        /// em que o alvo cruza o nó do evento na volta configurada.
        /// </summary>
        private void EvaluateTrackDistance()
        {
            RaceDirector director = RaceDirector.Instance;
            if (director == null || !director.IsRacing) return;

            TrackDefinition track = director.track;
            if (track == null || track.ActiveNodeCount == 0) return;

            RaceParticipant who = target == TrackTriggerTarget.LocalPlayer ? director.LocalPlayer : director.Leader;
            if (who == null) return;

            if (_eventNode < 0 || _eventNode >= track.ActiveNodeCount)
                _eventNode = track.ClosestActiveNodeFull(EventPosition);

            float length = track.ActiveLength;
            float eventProgress = lap + track.ActiveNodeFraction(_eventNode);
            float lead = distanceBeforeEvent;
            if (secondsBeforeEvent > 0f) lead = Mathf.Max(lead, SpeedOf(who) * secondsBeforeEvent);

            float remaining = (eventProgress - who.Progress) * length;
            debugDistanceToEvent = remaining;
            debugTargetName = who.displayName;

            // Passou do ponto de disparo (ou até do evento: entrou atrasado, respawn,
            // rota trocada) -> dispara mesmo assim. A consequência na pista (rota,
            // barreiras) precisa acontecer de qualquer jeito.
            if (remaining <= lead) Fire();
        }

        private static float SpeedOf(RaceParticipant p)
        {
            Rigidbody r = p.bodyRigidbody != null ? p.bodyRigidbody : p.sphereRigidbody;
            return r != null ? r.linearVelocity.magnitude : 0f;
        }

        private void OnRouteStateChanged(string routeId, bool open)
        {
            // o caminho ativo mudou: o nó do evento pode ser outro (ex.: agora no desvio)
            _eventNode = -1;
        }

        // ------------------------------------------------------------------
        // Outros modos
        // ------------------------------------------------------------------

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

        /// <summary>Rearma o gatilho e as ações dele (debug, reinício de corrida).</summary>
        public void ResetTrigger()
        {
            _fired = false;
            for (int i = 0; i < actions.Count; i++)
                if (actions[i] != null) actions[i].ResetAction();
        }

        private void OnDrawGizmosSelected()
        {
            if (mode != TrackTriggerMode.OnTrackDistance) return;
            Gizmos.color = new Color(1f, 0.3f, 0.1f, 0.9f);
            Gizmos.DrawWireSphere(EventPosition, 6f);
            Gizmos.DrawLine(transform.position, EventPosition);
        }
    }
}
