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
                return;
            }

            if (checkpoint.order <= lastCheckpointOrder) return; // já passou / está voltando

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

        /// <summary>Teleporta o carro para o último checkpoint válido e zera a inércia.</summary>
        public void Respawn()
        {
            Vector3 target = respawnPosition;

            if (sphereRigidbody != null)
            {
                sphereRigidbody.linearVelocity = Vector3.zero;
                sphereRigidbody.angularVelocity = Vector3.zero;
                sphereRigidbody.position = target + Vector3.up * 1.0f;
            }

            if (bodyRigidbody != null)
            {
                bodyRigidbody.linearVelocity = Vector3.zero;
                bodyRigidbody.angularVelocity = Vector3.zero;
                bodyRigidbody.position = target + Vector3.up * 1.0f;
                bodyRigidbody.rotation = respawnRotation;
            }

            transform.SetPositionAndRotation(target + Vector3.up * 1.0f, respawnRotation);
            RaceSignals.RaiseParticipantRespawned(this);
        }
    }
}
