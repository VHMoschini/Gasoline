using System.Collections.Generic;
using UnityEngine;
using Gasoline.Track;

namespace Gasoline.Core
{
    /// <summary>
    /// Identidade e progresso de um competidor na corrida. Fica no root do carro.
    /// Não sabe se é jogador, IA ou player remoto — isso é só o campo <see cref="kind"/>,
    /// o que mantém o resto do sistema (voltas, posição, HUD, eventos) idêntico para todos.
    /// </summary>
    [DisallowMultipleComponent]
    public class RaceParticipant : MonoBehaviour
    {
        [Header("Identidade")]
        public string displayName = "Driver";
        public ParticipantKind kind = ParticipantKind.AI;
        public int gridSlot;
        public Color liveryColor = Color.white;

        [Header("Referências (resolvidas sozinhas se vazias)")]
        public CarPhysics car;
        public Rigidbody bodyRigidbody;
        public Rigidbody sphereRigidbody;

        [Header("Progresso (somente leitura em runtime)")]
        public int lap;
        public int lastCheckpointOrder = -1;
        public int checkpointsThisLap;
        public bool finished;
        public int finishPlace;
        public int racePosition = 1;

        public float currentLapTime;
        public float totalTime;
        public float bestLapTime = float.MaxValue;
        public readonly List<float> lapTimes = new List<float>();

        /// <summary>Progresso monotônico usado para ordenar as posições: volta + fração do traçado.</summary>
        public float Progress { get; private set; }

        /// <summary>Último nó ativo do traçado mais próximo. Reaproveitado como dica de busca.</summary>
        public int NodeHint { get; private set; }

        /// <summary>Pose segura para respawn (último checkpoint válido).</summary>
        public Vector3 respawnPosition;
        public Quaternion respawnRotation = Quaternion.identity;

        /// <summary>Última posição com as rodas no traçado. O reset devolve o carro perto daqui.</summary>
        [System.NonSerialized] public Vector3 lastTrackPosition;

        /// <summary>
        /// Até este Time.time o RaceDirector não devolve o carro à pista por travado/fora do traçado
        /// (carro explodido, ou passando pelo trecho que um evento acabou de fechar).
        /// </summary>
        [System.NonSerialized] public float safetyGraceUntil;

        /// <summary>Voando com o turbo ligado (o CarBoost escreve).</summary>
        [System.NonSerialized] public bool airBoosting;

        private TrackDefinition _track;
        private IVehicleInputProvider _input;

        public IVehicleInputProvider Input { get { return _input; } }
        public bool IsLocalPlayer { get { return kind == ParticipantKind.LocalPlayer; } }

        private void Awake()
        {
            if (car == null) car = GetComponentInChildren<CarPhysics>();
            if (car != null)
            {
                if (bodyRigidbody == null) bodyRigidbody = car.carBody;
                if (sphereRigidbody == null) sphereRigidbody = car.rb;
            }
            if (bodyRigidbody == null) bodyRigidbody = GetComponent<Rigidbody>();
            _input = GetComponent<IVehicleInputProvider>();

            respawnPosition = transform.position;
            respawnRotation = transform.rotation;
            lastTrackPosition = transform.position;
        }

        private void OnEnable()
        {
            RaceDirector director = RaceDirector.Instance;
            if (director != null) director.Register(this);
        }

        private void OnDisable()
        {
            RaceDirector director = RaceDirector.Instance;
            if (director != null) director.Unregister(this);
        }

        public void Bind(TrackDefinition track)
        {
            _track = track;
            if (_track != null)
                NodeHint = _track.ClosestActiveNode(transform.position, 0);
        }

        public void SetInputProvider(IVehicleInputProvider provider)
        {
            _input = provider;
        }

        /// <summary>Velocidade em km/h, para HUD e lógica de IA.</summary>
        public float SpeedKmh
        {
            get
            {
                Rigidbody r = bodyRigidbody != null ? bodyRigidbody : sphereRigidbody;
                return r != null ? r.linearVelocity.magnitude * 3.6f : 0f;
            }
        }

        public void TickTimers(float dt)
        {
            if (finished) return;
            currentLapTime += dt;
            totalTime += dt;
        }

        public void RefreshProgress()
        {
            if (_track == null || _track.ActiveNodeCount == 0) return;

            int hint = NodeHint;
            float fraction = _track.EvaluateProgress(transform.position, ref hint);
            NodeHint = hint;

            // Logo depois de cruzar a linha a volta já subiu, mas o nó mais próximo ainda pode
            // ser o último do traçado (a linha fica um pouco à frente do nó 0): fraction ~0,99
            // daria Progress = volta + 0,99, quase uma volta inteira a mais. Isso trocava o
            // líder na largada e disparava gatilhos OnTrackDistance da volta seguinte.
            // Sem nenhum checkpoint nesta volta, o carro não pode estar na segunda metade dela.
            if (lap >= 1 && checkpointsThisLap == 0 && fraction > 0.5f) fraction -= 1f;

            Progress = lap + fraction;
        }

        public void RegisterCheckpoint(Checkpoint checkpoint, int enabledCheckpointCount)
        {
            if (checkpoint == null || finished) return;

            // Linha de chegada: fecha a volta se o piloto passou pela maior parte do traçado.
            if (checkpoint.isStartLine)
            {
                bool enoughProgress = enabledCheckpointCount <= 1 ||
                                      checkpointsThisLap >= Mathf.CeilToInt(enabledCheckpointCount * 0.6f);
                if (enoughProgress || lap == 0)
                    CompleteLap();
                else
                {
                    // volta que não valeu: recomeça a conta, senão as ordens altas já tocadas
                    // fariam ignorar todos os checkpoints das voltas seguintes, para sempre
                    checkpointsThisLap = 0;
                    lastCheckpointOrder = -1;
                }
                return;
            }

            if (checkpoint.order <= lastCheckpointOrder) return; // já passou / está voltando

            // salto de mais de meia volta: carro jogado para a outra pista num cruzamento, não vale
            if (checkpoint.order - Mathf.Max(0, lastCheckpointOrder) > Mathf.CeilToInt(enabledCheckpointCount * 0.5f)) return;

            lastCheckpointOrder = checkpoint.order;
            checkpointsThisLap++;
            respawnPosition = checkpoint.RespawnPoint;
            respawnRotation = checkpoint.RespawnRotation;
            RaceSignals.RaiseCheckpointPassed(this, checkpoint.order);
        }

        private void CompleteLap()
        {
            if (lap > 0 || checkpointsThisLap > 0)
            {
                lapTimes.Add(currentLapTime);
                if (currentLapTime < bestLapTime) bestLapTime = currentLapTime;
            }

            lap++;
            currentLapTime = 0f;
            checkpointsThisLap = 0;
            lastCheckpointOrder = -1;
            RaceSignals.RaiseLapCompleted(this, lap);
        }

        public void MarkFinished(int place)
        {
            if (finished) return;
            finished = true;
            finishPlace = place;
            RaceSignals.RaiseParticipantFinished(this, place);
        }

        public void SetMovementEnabled(bool enabled)
        {
            if (car != null) car.SetCanMove(enabled);

            LocalPlayerInputProvider local = _input as LocalPlayerInputProvider;
            if (local != null) local.inputEnabled = enabled;

            ScriptedInputProvider scripted = _input as ScriptedInputProvider;
            if (scripted != null && !enabled) scripted.Reset();
        }

        /// <summary>Volta à pista perto de onde saiu. Sem corrida em andamento, volta ao checkpoint.</summary>
        public void Respawn()
        {
            RaceDirector director = RaceDirector.Instance;
            if (director != null && director.IsRacing && !finished) director.ResetToTrack(this);
            else RespawnAtCheckpoint();
        }

        /// <summary>Teleporta o carro para o último checkpoint válido e zera a inércia.</summary>
        public void RespawnAtCheckpoint()
        {
            Vector3 target = respawnPosition;
            Quaternion rotation = respawnRotation;

            // O último checkpoint pode ter ficado numa rota que fechou (viaduto que caiu, atalho):
            // renascer lá era cair ou "sair da pista" de novo, sem fim. Usa o traçado ativo.
            if (_track != null && _track.ActiveNodeCount > 0)
            {
                int index = _track.ClosestActiveNodeFull(target);
                TrackNode node = _track.GetActiveNode(index);
                Vector3 delta = target - node.position;
                float drop = Mathf.Abs(delta.y);
                delta.y = 0f;
                if (drop > 4f || delta.magnitude > node.width * 0.5f + 3f)
                {
                    target = node.position + Vector3.up;
                    Vector3 ahead = _track.GetActiveNode(index + 1).position - node.position;
                    ahead.y = 0f;
                    if (ahead.sqrMagnitude > 0.01f) rotation = Quaternion.LookRotation(ahead);
                }
            }

            PlaceAt(target, rotation);
        }

        /// <summary>Teleporta o carro para um ponto da pista e zera a inércia.</summary>
        public void PlaceAt(Vector3 target, Quaternion rotation)
        {
            // A esfera é presa à carroceria por uma dobradiça no eixo das rodas: precisa girar junto. Girando só a
            // carroceria, a junta torcia o carro de volta e ele renascia virado para trás ou para o muro.
            Vector3 center = target + Vector3.up;
            Vector3 bodyAt = center;
            Quaternion ball = Quaternion.identity;
            if (sphereRigidbody != null && bodyRigidbody != null)
            {
                ball = rotation * Quaternion.Inverse(bodyRigidbody.rotation) * sphereRigidbody.rotation;
                HingeJoint axle = sphereRigidbody.GetComponent<HingeJoint>();
                if (axle != null) bodyAt -= rotation * Vector3.Scale(axle.connectedAnchor, bodyRigidbody.transform.lossyScale);
            }

            if (bodyRigidbody != null)
            {
                bodyRigidbody.linearVelocity = Vector3.zero;
                bodyRigidbody.angularVelocity = Vector3.zero;
                bodyRigidbody.position = bodyAt;
                bodyRigidbody.rotation = rotation;
            }

            transform.SetPositionAndRotation(bodyAt, rotation);

            // depois da raiz: a esfera é filha dela
            if (sphereRigidbody != null)
            {
                sphereRigidbody.linearVelocity = Vector3.zero;
                sphereRigidbody.angularVelocity = Vector3.zero;
                sphereRigidbody.position = center;
                sphereRigidbody.rotation = ball;
                sphereRigidbody.transform.SetPositionAndRotation(center, ball);
            }

            // Sem isto a dica ficava no ponto da queda. Com pista sobre pista (espiral) o carro
            // renascia "5 m abaixo do traçado" e entrava em respawn infinito.
            if (_track != null) NodeHint = _track.ClosestActiveNodeFull(target);
            lastTrackPosition = target;
            RaceSignals.RaiseParticipantRespawned(this);
        }
    }
}
