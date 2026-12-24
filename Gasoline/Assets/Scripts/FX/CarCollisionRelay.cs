using UnityEngine;

namespace Gasoline.FX
{
    /// <summary>
    /// Repassa as colisões da esfera de física (SphereRB) para o CarFeelState.
    /// A Unity só entrega OnCollisionEnter no objeto do Rigidbody, e a esfera é um
    /// Rigidbody separado da carroceria. Só lê; não altera a física.
    /// O CarFeelState adiciona este componente sozinho se faltar.
    /// </summary>
    [DisallowMultipleComponent]
    public class CarCollisionRelay : MonoBehaviour
    {
        public CarFeelState state;

        private Rigidbody _rb;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (state != null) state.ReportCollision(collision, _rb);
        }
    }
}
