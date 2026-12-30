using UnityEngine;
using Gasoline.AI;
using Gasoline.Core;

namespace Gasoline.Proposals
{
    /// <summary>
    /// Pêndulo na boca de um atalho. Balança sempre no mesmo ritmo, então dá para ler de longe: passa quem chega com ele
    /// na ponta. Não tem colisor sólido: quem erra leva um tranco para o lado e perde embalo. Os rivais acertam o tempo sempre.
    /// O pivô é este objeto; o X local é o lado para onde balança e o +Z, o sentido de quem entra.
    /// </summary>
    public class SwingGate : MonoBehaviour
    {
        public Transform arm;
        public float length = 15f, degrees = 38f, seconds = 2.8f, phase;
        public float bobRadius = 2.6f, depth = 2.4f, push = 11f, keep = 0.35f;
        private readonly SceneryHit _hit = new SceneryHit();
        public int Hits { get { return _hit.Count; } }

        /// <summary>Ângulo agora (graus). Seno: demora nas pontas e passa rápido no meio.</summary>
        private float Angle(float t) { return degrees * Mathf.Sin((t / seconds + phase) * 2f * Mathf.PI); }

        private void Update() { arm.localRotation = Quaternion.Euler(0f, 0f, Angle(Time.time)); }

        private void FixedUpdate()
        {
            var cars = SceneryHit.Cars;
            float a = Angle(Time.fixedTime) * Mathf.Deg2Rad, x = Mathf.Sin(a) * length, way = Mathf.Cos((Time.fixedTime / seconds + phase) * 2f * Mathf.PI);
            if (length * (1f - Mathf.Cos(a)) > 2.6f) return;     // na ponta ele passa por cima
            for (int i = 0; i < cars.Count; i++)
            {
                RaceParticipant p = cars[i];
                if (p == null || p.bodyRigidbody == null) continue;
                Vector3 l = transform.InverseTransformPoint(p.bodyRigidbody.position);
                if (Mathf.Abs(l.z) > depth + 2f || l.y < -length - 5f || l.y > 0f || Mathf.Abs(l.x - x) > bobRadius + 1.6f || !_hit.Ready(p)) continue;
                AIDriver ai = p.GetComponent<AIDriver>();
                if (ai != null && ai.enabled) continue;
                _hit.Push(p, transform.right * (Mathf.Sign(way) * push) - transform.forward * 5f + Vector3.up * 3.5f, keep, 1.2f, 0.8f);
                Gasoline.FX.CarCartoon.Of(p).Kick(-5f);
            }
        }
    }
}
