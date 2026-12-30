using UnityEngine;
using Gasoline.Core;
using Gasoline.Track;

namespace Gasoline.Proposals
{
    /// <summary>
    /// Trechos inteiros de gelo, medidos em metros do traçado: o carro escorrega enquanto estiver neles.
    /// Pela distância, e não por gatilho, para o efeito nunca ficar preso no carro (bola de neve, reposicionamento).
    /// </summary>
    public class IceRoad : MonoBehaviour
    {
        public TrackDefinition track;
        [Tooltip("Começo e fim de cada trecho (m do traçado).")]
        public Vector2[] stretches = new Vector2[0];
        [Tooltip("Quanto escorrega: 0 nada, 1 óleo puro.")]
        [Range(0f, 1f)] public float slick = 0.8f;

        /// <summary>Parte do "slick" que vira perda de atrito: os trechos são longos, e com ele inteiro o carro saía da pista.</summary>
        private const float Share = 0.5f;

        private void FixedUpdate()
        {
            RaceDirector d = RaceDirector.Instance;
            if (d == null || track == null || !d.IsRacing) return;
            for (int i = 0; i < d.Participants.Count; i++)
            {
                RaceParticipant p = d.Participants[i];
                if (p == null || p.car == null || p.finished) continue;
                float s = (p.Progress - p.lap) * track.ActiveLength;
                foreach (Vector2 r in stretches) if (s > r.x && s < r.y) { Gasoline.FX.CarSlip.On(p, slick * Share, Gasoline.FX.CarSlip.Ice); break; }
            }
        }
    }
}
