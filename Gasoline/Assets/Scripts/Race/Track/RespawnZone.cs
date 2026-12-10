using UnityEngine;
using Gasoline.Core;

namespace Gasoline.Track
{
    /// <summary>
    /// Volume que devolve o carro ao último checkpoint. Usado embaixo de pontes
    /// destruídas, em quedas na água e em atalhos inválidos — sem isso o carro
    /// que cai do viaduto continua rodando pelo chão do cenário.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class RespawnZone : MonoBehaviour
    {
        [Tooltip("Mensagem opcional no HUD quando alguém cai aqui.")]
        public string hudMessage = "";

        [Tooltip("Atraso antes de devolver o carro (deixa a queda ser vista).")]
        public float delay = 0.6f;

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            RaceParticipant participant = other.GetComponentInParent<RaceParticipant>();
            if (participant == null) return;

            if (delay <= 0f) Respawn(participant);
            else StartCoroutine(RespawnLater(participant));
        }

        private System.Collections.IEnumerator RespawnLater(RaceParticipant participant)
        {
            yield return new WaitForSeconds(delay);
            Respawn(participant);
        }

        private void Respawn(RaceParticipant participant)
        {
            if (participant == null) return;
            participant.Respawn();

            if (!string.IsNullOrEmpty(hudMessage) && participant.IsLocalPlayer)
                RaceSignals.RaiseTrackEventFired("respawn", hudMessage);
        }

        private void OnDrawGizmosSelected()
        {
            Collider c = GetComponent<Collider>();
            if (c == null) return;
            Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.25f);
            Gizmos.DrawCube(c.bounds.center, c.bounds.size);
        }
    }
}
