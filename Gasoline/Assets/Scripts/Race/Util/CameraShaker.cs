using UnityEngine;
using Gasoline.Core;

namespace Gasoline.Util
{
    /// <summary>
    /// Tremor de câmera aditivo. Roda depois do Cinemachine (execution order alto),
    /// então o offset não é sobrescrito pelo brain.
    ///
    /// Coloque na Main Camera. Qualquer sistema pede tremor por
    /// RaceSignals.RaiseCameraShake(força, duração) — nada precisa de referência
    /// direta para a câmera.
    /// </summary>
    [DefaultExecutionOrder(2000)]
    public class CameraShaker : MonoBehaviour
    {
        [Header("Ajustes")]
        [Tooltip("Deslocamento máximo em metros por unidade de força.")]
        public float positionAmount = 0.35f;

        [Tooltip("Rotação máxima em graus por unidade de força.")]
        public float rotationAmount = 1.6f;

        [Tooltip("Frequência do ruído.")]
        public float frequency = 18f;

        private float _strength;
        private float _decay;
        private float _seed;

        private void Awake()
        {
            _seed = Random.value * 1000f;
        }

        private void OnEnable()
        {
            RaceSignals.CameraShakeRequested += Shake;
        }

        private void OnDisable()
        {
            RaceSignals.CameraShakeRequested -= Shake;
        }

        public void Shake(float strength, float duration)
        {
            if (duration <= 0.01f) duration = 0.3f;

            // tremores somam, mas o mais forte manda
            _strength = Mathf.Max(_strength, strength);
            _decay = _strength / duration;
        }

        private void LateUpdate()
        {
            if (_strength <= 0.0001f) return;

            float t = Time.time * frequency;
            float nx = (Mathf.PerlinNoise(_seed, t) - 0.5f) * 2f;
            float ny = (Mathf.PerlinNoise(_seed + 11f, t) - 0.5f) * 2f;
            float nz = (Mathf.PerlinNoise(_seed + 23f, t) - 0.5f) * 2f;

            transform.position += transform.rotation * new Vector3(nx, ny, 0f) * (_strength * positionAmount);
            transform.rotation *= Quaternion.Euler(ny * _strength * rotationAmount,
                                                   nx * _strength * rotationAmount,
                                                   nz * _strength * rotationAmount);

            _strength = Mathf.Max(0f, _strength - _decay * Time.deltaTime);
        }
    }
}
