using UnityEngine;
using Gasoline.Util;

namespace Gasoline.Events
{
    /// <summary>
    /// Tremor de câmera vindo de um ponto do mapa, atenuado pela distância
    /// (1 - distância/raio). Substitui o tremor global para explosões e quedas:
    /// quem está longe sente pouco ou nada.
    /// Quando o Ian expuser RaceSignals.CameraImpulse (item 0.4), troque a chamada
    /// por esse sinal; o resultado é o mesmo.
    /// </summary>
    public class CameraImpulseAction : TrackAction
    {
        public Transform origin;
        [Range(0f, 1f)] public float trauma = 0.9f;
        public float radius = 300f;
        public float duration = 1.2f;

        protected override void Execute()
        {
            Vector3 p = origin != null ? origin.position : transform.position;
            CameraShaker.ImpulseAt(p, trauma, radius, duration);
        }
    }
}
