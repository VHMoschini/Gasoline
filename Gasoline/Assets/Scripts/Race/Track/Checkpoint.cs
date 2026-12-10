using System.Collections.Generic;
using UnityEngine;
using Gasoline.Core;

namespace Gasoline.Track
{
    /// <summary>
    /// Porta de validação de volta. Gera os pontos de respawn e alimenta o contador
    /// de voltas. Checkpoints podem pertencer a uma rota (routeId) e são
    /// automaticamente desligados quando aquela rota é bloqueada por um evento.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class Checkpoint : MonoBehaviour
    {
        [Header("Identidade")]
        [Tooltip("Ordem no traçado. A linha de chegada é sempre 0.")]
        public int order;

        [Tooltip("Marcar apenas no portal de largada/chegada.")]
        public bool isStartLine;

        [Tooltip("Vazio = sempre ativo. Preenchido = segue o estado da rota com esse id.")]
        public string routeId = "";

        [Header("Respawn")]
        public Vector3 respawnOffset = Vector3.zero;

        private readonly Dictionary<RaceParticipant, float> _lastTouch = new Dictionary<RaceParticipant, float>();
        private const float TouchCooldown = 2f;

        /// <summary>
        /// Começa habilitado. Não é setado no Awake de propósito: o TrackDefinition
        /// pode desligar checkpoints de rota antes deste Awake rodar.
        /// </summary>
        public bool IsEnabled { get; private set; } = true;

        public Vector3 RespawnPoint { get { return transform.position + transform.TransformVector(respawnOffset); } }
        public Quaternion RespawnRotation { get { return transform.rotation; } }

        private void Awake()
        {
            BoxCollider box = GetComponent<BoxCollider>();
            box.isTrigger = true;
            box.enabled = IsEnabled;
        }

        public void SetEnabled(bool value)
        {
            IsEnabled = value;
            BoxCollider box = GetComponent<BoxCollider>();
            if (box != null) box.enabled = value;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!IsEnabled) return;

            RaceParticipant participant = other.GetComponentInParent<RaceParticipant>();
            if (participant == null) return;

            float last;
            if (_lastTouch.TryGetValue(participant, out last) && Time.time - last < TouchCooldown)
                return;

            _lastTouch[participant] = Time.time;

            RaceDirector director = RaceDirector.Instance;
            if (director != null)
                director.NotifyCheckpoint(participant, this);
        }

        private void OnDrawGizmos()
        {
            BoxCollider box = GetComponent<BoxCollider>();
            if (box == null) return;

            Gizmos.color = isStartLine
                ? new Color(1f, 0.85f, 0.1f, 0.35f)
                : new Color(0.1f, 0.8f, 1f, 0.22f);

            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(box.center, box.size);
            Gizmos.color = Color.white;
            Gizmos.DrawWireCube(box.center, box.size);
        }
    }
}
