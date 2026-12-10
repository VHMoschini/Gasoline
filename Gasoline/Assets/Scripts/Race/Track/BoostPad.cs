using System.Collections;
using UnityEngine;
using Gasoline.Core;

namespace Gasoline.Track
{
    /// <summary>
    /// Rampa de impulso no estilo kart: pisou, voou. Funciona igual para o jogador
    /// e para a IA porque age no CarPhysics, não no input.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class BoostPad : MonoBehaviour
    {
        [Header("Impulso")]
        [Tooltip("Multiplicador da velocidade máxima enquanto o boost dura.")]
        [Range(1f, 3f)] public float speedMultiplier = 1.6f;

        [Min(0.1f)] public float duration = 1.6f;

        [Tooltip("Empurrão instantâneo na direção da placa (m/s).")]
        public float instantPush = 12f;

        [Header("Cooldown por carro")]
        public float cooldown = 2f;

        [Header("Apresentação")]
        public ParticleSystem vfx;
        public AudioSource sfx;

        private void Awake()
        {
            GetComponent<BoxCollider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            RaceParticipant participant = other.GetComponentInParent<RaceParticipant>();
            if (participant == null || participant.car == null) return;

            StartCoroutine(Apply(participant));
        }

        private IEnumerator Apply(RaceParticipant participant)
        {
            CarPhysics car = participant.car;

            // Ignora se já está sob efeito de boost.
            if (car.speedBoostMultiplier > 1.01f) yield break;

            if (instantPush > 0f && participant.sphereRigidbody != null)
                participant.sphereRigidbody.AddForce(transform.forward * instantPush, ForceMode.VelocityChange);

            if (vfx != null) vfx.Play();
            if (sfx != null) sfx.Play();

            car.speedBoostMultiplier = speedMultiplier;
            yield return new WaitForSeconds(duration);

            // volta suave para não dar freada
            float t = 0f;
            float from = car.speedBoostMultiplier;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.6f;
                car.speedBoostMultiplier = Mathf.Lerp(from, 1f, t);
                yield return null;
            }
            car.speedBoostMultiplier = 1f;
        }

        private void OnDrawGizmos()
        {
            BoxCollider box = GetComponent<BoxCollider>();
            if (box == null) return;
            Gizmos.color = new Color(0.2f, 1f, 0.9f, 0.3f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(box.center, box.size);
            Gizmos.color = Color.cyan;
            Gizmos.DrawRay(box.center, Vector3.forward * 4f);
        }
    }
}
