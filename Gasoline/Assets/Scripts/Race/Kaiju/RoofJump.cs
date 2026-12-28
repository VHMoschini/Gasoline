using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Gasoline.Core;

namespace Gasoline.Kaiju
{
    /// <summary>
    /// Salto do telhado. A gravidade do carro no ar é forte demais para um voo longo, então aqui o voo
    /// segue uma parábola calculada: qualquer velocidade de entrada chega ao pouso, com o mesmo tempo.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class RoofJump : MonoBehaviour
    {
        [Tooltip("Ponto do pouso, na altura do asfalto. O +Z dele é o sentido da pista.")]
        public Transform landing;
        public float flightSeconds = 1.85f;
        public float flightGravity = 19f;
        [Tooltip("Quanto da posição lateral do carro vale no pouso.")]
        [Range(0f, 1f)] public float keepLateral = 0.5f;
        public float minSpeed = 8f;
        public string message = "ATALHO SECRETO!";

        private readonly HashSet<RaceParticipant> _flying = new HashSet<RaceParticipant>();

        private void Awake() { GetComponent<BoxCollider>().isTrigger = true; }

        private void OnTriggerEnter(Collider other)
        {
            RaceParticipant p = other.GetComponentInParent<RaceParticipant>();
            if (p == null || p.car == null || p.sphereRigidbody == null || p.bodyRigidbody == null) return;
            if (_flying.Contains(p) || Vector3.Dot(p.sphereRigidbody.linearVelocity, transform.forward) < minSpeed) return;
            StartCoroutine(Fly(p));
        }

        private IEnumerator Fly(RaceParticipant p)
        {
            _flying.Add(p);
            Rigidbody sphere = p.sphereRigidbody, body = p.bodyRigidbody;
            float gravity = p.car.gravity;
            p.car.gravity = 0f;
            p.safetyGraceUntil = Mathf.Max(p.safetyGraceUntil, Time.time + flightSeconds + 1f);
            if (p.IsLocalPlayer)
            {
                RaceSignals.RaiseTrackEventFired("roof_jump", message);
                RaceSignals.RaiseCameraShake(0.6f, 0.4f);
            }

            SphereCollider ball = sphere.GetComponent<SphereCollider>();
            float rest = ball != null ? ball.radius * sphere.transform.lossyScale.y : 0.5f;
            Vector3 from = sphere.position;
            float side = Vector3.Dot(from - transform.position, transform.right) * keepLateral;
            Vector3 to = landing.position + landing.right * side + Vector3.up * rest;
            Vector3 v = (to - from) / flightSeconds + Vector3.up * (0.5f * flightGravity * flightSeconds);
            Vector3 flat = new Vector3(v.x, 0f, v.z);

            WaitForFixedUpdate step = new WaitForFixedUpdate();
            for (float t = 0f; t < flightSeconds + 0.4f; t += Time.fixedDeltaTime)
            {
                // explodiu ou foi devolvido à pista no meio do voo
                if (p == null || sphere.isKinematic || (sphere.position - from).sqrMagnitude > 200f * 200f) break;
                Vector3 now = v + Vector3.down * (flightGravity * t);
                // só descendo: num pouso mais alto que a saída, o carro ainda está abaixo dele na subida
                if (t > 0.3f && now.y < 0f && sphere.position.y < to.y + 0.25f) break;

                // amortece os últimos metros: o carro encosta em vez de quicar
                float above = sphere.position.y - to.y;
                if (t > flightSeconds * 0.5f) now.y = Mathf.Max(now.y, -Mathf.Max(2.5f, above * 7f));
                sphere.linearVelocity = now;
                body.linearVelocity = now;
                body.angularVelocity = Vector3.zero;
                Quaternion nose = Quaternion.LookRotation(Vector3.Lerp(flat, now, 0.45f));
                body.MoveRotation(Quaternion.Slerp(body.rotation, nose, 0.12f));
                yield return step;
            }

            if (p != null)
            {
                p.car.gravity = gravity;
                if (p.IsLocalPlayer) RaceSignals.RaiseCameraShake(0.8f, 0.4f);
            }
            _flying.Remove(p);
        }

        private void OnDrawGizmos()
        {
            if (landing == null) return;
            Gizmos.color = Color.yellow;
            Vector3 from = transform.position, a = from;
            Vector3 v = (landing.position - from) / flightSeconds + Vector3.up * (0.5f * flightGravity * flightSeconds);
            for (int i = 1; i <= 20; i++)
            {
                float t = flightSeconds * i / 20f;
                Vector3 b = from + v * t + Vector3.down * (0.5f * flightGravity * t * t);
                Gizmos.DrawLine(a, b);
                a = b;
            }
        }
    }
}
