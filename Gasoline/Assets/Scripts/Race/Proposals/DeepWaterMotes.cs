using UnityEngine;
using Gasoline.FX;

namespace Gasoline.Proposals
{
    /// <summary>Partículas soltas na água: nascem numa caixa à frente da câmera e ficam paradas no mundo, então passam pelo carro.</summary>
    [RequireComponent(typeof(ParticleSystem))]
    public class DeepWaterMotes : MonoBehaviour
    {
        public float ahead = 26f;
        public Vector3Int alive = new Vector3Int(30, 90, 160);
        private Transform _cam;

        private void Start()
        {
            ParticleSystem p = GetComponent<ParticleSystem>(); int n = FXQuality.Pick(alive.x, alive.y, alive.z);
            ParticleSystem.MainModule m = p.main; m.maxParticles = n; ParticleSystem.EmissionModule e = p.emission; e.rateOverTime = n / 2.2f; p.Play();
        }

        private void LateUpdate()
        {
            if (_cam == null) { if (Camera.main == null) return; _cam = Camera.main.transform; }
            transform.position = _cam.position + _cam.forward * ahead; transform.rotation = _cam.rotation;
        }
    }
}
