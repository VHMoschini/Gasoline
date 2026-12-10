using System.Collections.Generic;
using UnityEngine;
using Gasoline.Core;

namespace Gasoline.Track
{
    /// <summary>
    /// Área que muda o comportamento do carro enquanto ele estiver dentro:
    /// grama que segura, óleo que faz escorregar, poça que reduz aderência.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class SurfaceZone : MonoBehaviour
    {
        [Header("Efeito")]
        [Tooltip("1 = normal. Menor = escorrega mais (óleo). Maior = agarra mais.")]
        [Range(0.1f, 1.5f)] public float gripMultiplier = 0.45f;

        [Tooltip("1 = normal. Menor = pista lenta (grama, areia).")]
        [Range(0.2f, 1.5f)] public float speedMultiplier = 1f;

        private readonly Dictionary<RaceParticipant, float[]> _saved = new Dictionary<RaceParticipant, float[]>();

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            RaceParticipant p = other.GetComponentInParent<RaceParticipant>();
            if (p == null || p.car == null || _saved.ContainsKey(p)) return;

            _saved[p] = new float[] { p.car.gripMultiplier, p.car.speedBoostMultiplier };
            p.car.gripMultiplier = gripMultiplier;
            p.car.speedBoostMultiplier = speedMultiplier;
        }

        private void OnTriggerExit(Collider other)
        {
            RaceParticipant p = other.GetComponentInParent<RaceParticipant>();
            if (p == null || p.car == null) return;

            float[] saved;
            if (_saved.TryGetValue(p, out saved))
            {
                p.car.gripMultiplier = saved[0];
                p.car.speedBoostMultiplier = saved[1];
                _saved.Remove(p);
            }
        }
    }
}
