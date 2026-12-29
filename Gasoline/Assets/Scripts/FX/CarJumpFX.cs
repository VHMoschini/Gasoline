using UnityEngine;

namespace Gasoline.FX
{
    /// <summary>
    /// Fumaça do pulo: um anel que se abre no chão e um jato embaixo do carro na subida.
    /// As partículas herdam parte da velocidade: a 200 km/h um tufo parado sumiria da tela na hora.
    /// </summary>
    public class CarJumpFX : MonoBehaviour
    {
        public CarFeelState state;
        public ParticleSystem ring, jet;

        private void OnEnable() { if (state != null) state.Jumped += OnJumped; }
        private void OnDisable() { if (state != null) state.Jumped -= OnJumped; }

        private void OnJumped()
        {
            ring.Play(false);
            if (!FXQuality.IsLow) jet.Play(false);
        }
    }
}
