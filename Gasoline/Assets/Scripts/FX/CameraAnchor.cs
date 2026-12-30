using Cinemachine;
using UnityEngine;

namespace Gasoline.FX
{
    /// <summary>
    /// Ponto que a câmera segue no lugar do carro. O carro treme e muda de altura aos degraus (emenda de rampa,
    /// zebra, pouso); com a câmera presa nele o ângulo se corrigia aos trancos na vertical. Aqui a altura passa por
    /// uma mola sem repique e serve tanto para a posição quanto para a mira, então o ângulo não muda.
    /// Nos teletransportes (volta à pista) a câmera corta para trás do carro, sem varrer o cenário.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public class CameraAnchor : MonoBehaviour
    {
        /// <summary>Tempo (s) para a altura alcançar o carro e distância máxima (m) que ela fica para trás.</summary>
        public const float HeightTime = 0.13f, MaxLag = 1.1f;
        /// <summary>Andar mais que isto (m) além do que a velocidade explica é teletransporte.</summary>
        private const float Jump = 5f;

        private Transform _car;
        private Rigidbody _body;
        private CinemachineVirtualCamera _vcam;
        private float _height, _speed;
        private Vector3 _last;

        public static CameraAnchor Attach(CinemachineVirtualCamera vcam, Transform car)
        {
            CameraAnchor a = new GameObject("CameraAnchor").AddComponent<CameraAnchor>();
            a._vcam = vcam; a._car = car; a._body = car.GetComponent<Rigidbody>();
            a.Snap();
            vcam.Follow = a.transform; vcam.LookAt = a.transform;
            return a;
        }

        private void Snap()
        {
            _last = _car.position; _height = _last.y; _speed = 0f;
            transform.SetPositionAndRotation(_last, _car.rotation);
        }

        private void LateUpdate()
        {
            if (_car == null) { Destroy(gameObject); return; }
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Vector3 p = _car.position;
            float explained = _body != null ? _body.linearVelocity.magnitude * dt * 1.5f : 0f;
            if ((p - _last).magnitude > Jump + explained)
            {
                Snap();
                if (_vcam != null) _vcam.PreviousStateIsValid = false;
                return;
            }
            _last = p;
            _height = Mathf.SmoothDamp(_height, p.y, ref _speed, HeightTime, Mathf.Infinity, dt);
            // limite macio: numa queda longa o carro se adianta um pouco, mas nunca sai do quadro
            float lag = MaxLag * (float)System.Math.Tanh((_height - p.y) / MaxLag);
            transform.SetPositionAndRotation(new Vector3(p.x, p.y + lag, p.z), _car.rotation);
        }
    }
}
