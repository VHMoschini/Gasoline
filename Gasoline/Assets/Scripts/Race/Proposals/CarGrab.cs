using UnityEngine;
using Gasoline.Core;

namespace Gasoline.Proposals
{
    /// <summary>
    /// Segura um carro no ar (bola de neve, ímã) e devolve à pista já andando. Enquanto segura, a física
    /// do carro fica desligada e quem chama posiciona com <see cref="Move"/>.
    /// </summary>
    public static class CarGrab
    {
        public static bool CanGrab(RaceParticipant p)
        {
            return p != null && !p.finished && p.car != null && p.car.enabled && p.car.canMove &&
                   p.sphereRigidbody != null && p.bodyRigidbody != null && !p.sphereRigidbody.isKinematic;
        }

        public static void Hold(RaceParticipant p, float seconds)
        {
            p.safetyGraceUntil = Mathf.Max(p.safetyGraceUntil, Time.time + seconds + 1f);
            p.SetMovementEnabled(false);
            p.car.enabled = false;
            Solid(p.sphereRigidbody, false);
            Solid(p.bodyRigidbody, false);
        }

        public static void Move(RaceParticipant p, Vector3 position, Quaternion rotation)
        {
            p.sphereRigidbody.position = position;
            p.bodyRigidbody.position = position;
            p.bodyRigidbody.rotation = rotation;
            p.bodyRigidbody.transform.SetPositionAndRotation(position, rotation);
        }

        public static void Release(RaceParticipant p, Vector3 position, Quaternion rotation, float speed)
        {
            Solid(p.sphereRigidbody, true);
            Solid(p.bodyRigidbody, true);
            p.car.enabled = true;
            // se foi pego dentro de gelo ou óleo, o aviso de saída da zona não chega
            p.car.gripMultiplier = 1f;
            p.car.DrySlick();
            p.car.speedBoostMultiplier = 1f;
            p.PlaceAt(position, rotation);
            Vector3 v = rotation * Vector3.forward * speed;
            p.sphereRigidbody.linearVelocity = v;
            p.bodyRigidbody.linearVelocity = v;
            RaceDirector d = RaceDirector.Instance;
            if (d != null && d.IsRacing && !p.finished) p.SetMovementEnabled(true);
        }

        private static void Solid(Rigidbody rb, bool solid)
        {
            if (!solid)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            rb.isKinematic = !solid;
            Collider[] cols = rb.GetComponents<Collider>();
            for (int i = 0; i < cols.Length; i++) cols[i].enabled = solid;
        }
    }
}
