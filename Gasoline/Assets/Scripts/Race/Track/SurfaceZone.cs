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

        /// <summary>De quanta aderência para baixo o piso conta como liso (gelo, óleo) e em quanta ele é liso de vez.</summary>
        private const float SlickFrom = 0.95f, SlickFull = 0.5f;

        /// <summary>
        /// Quanto as manchas (óleo, café, água, gordura) tiram do atrito e quanto tempo o pneu fica liso depois delas.
        /// O gelo tem o próprio ajuste no IceRoad.
        /// </summary>
        public const float StainSlick = 0.75f, StainLinger = 0.4f;

        private readonly Dictionary<RaceParticipant, float> _slowed = new Dictionary<RaceParticipant, float>();
        private Color _spray;

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
            _spray = Gasoline.FX.CarSlip.ColorOf(name);
        }

        // a cada passo, e não na entrada e na saída: assim o efeito nunca fica preso no carro nem acaba antes da hora
        private void OnTriggerStay(Collider other)
        {
            RaceParticipant p = other.GetComponentInParent<RaceParticipant>();
            if (p == null || p.car == null) return;
            Gasoline.FX.CarSlip.On(p, Mathf.InverseLerp(SlickFrom, SlickFull, gripMultiplier) * StainSlick, _spray, StainLinger);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (Mathf.Approximately(speedMultiplier, 1f)) return;
            RaceParticipant p = other.GetComponentInParent<RaceParticipant>();
            if (p == null || p.car == null || _slowed.ContainsKey(p)) return;
            _slowed[p] = p.car.speedBoostMultiplier;
            p.car.speedBoostMultiplier = speedMultiplier;
        }

        private void OnTriggerExit(Collider other)
        {
            RaceParticipant p = other.GetComponentInParent<RaceParticipant>();
            float before;
            if (p == null || p.car == null || !_slowed.TryGetValue(p, out before)) return;
            p.car.speedBoostMultiplier = before;
            _slowed.Remove(p);
        }
    }
}
