using UnityEngine;
using Gasoline.Core;

namespace Gasoline.Util
{
    /// <summary>
    /// Tremor de câmera aditivo por TRAUMA. Roda depois do Cinemachine (execution
    /// order alto), então o offset não é sobrescrito pelo brain.
    ///
    /// Coloque na Main Camera. A API antiga continua valendo:
    /// RaceSignals.RaiseCameraShake(força, duração) soma trauma (força × traumaPerStrength).
    /// Novas entradas (só leitura de quem chama, sem referência à câmera):
    ///   CameraShaker.AddTrauma(0..1)                 tremor local (batida do próprio carro)
    ///   CameraShaker.ImpulseAt(origem, força, raio)  tremor atenuado pela distância
    ///
    /// Modelo: o deslocamento é trauma² (tremor pequeno fica sutil, grande fica
    /// violento), o trauma decai em tempo real (unscaledDeltaTime, não depende de
    /// timeScale) e tudo é multiplicado por FXQuality.shakeScale (opção de
    /// acessibilidade "reduzir tremor").
    /// </summary>
    [DefaultExecutionOrder(2000)]
    public class CameraShaker : MonoBehaviour
    {
        public static CameraShaker Instance { get; private set; }

        [Header("Ajustes")]
        [Tooltip("Deslocamento máximo em metros com trauma 1.")]
        public float positionAmount = 0.55f;

        [Tooltip("Rotação máxima em graus com trauma 1.")]
        public float rotationAmount = 3.2f;

        [Tooltip("Frequência do ruído.")]
        public float frequency = 22f;

        [Tooltip("Quanto trauma cada unidade de 'força' do RaceSignals.RaiseCameraShake soma.")]
        public float traumaPerStrength = 0.42f;

        [Tooltip("Decaimento mínimo do trauma por segundo.")]
        public float minDecayPerSecond = 0.8f;

        [Tooltip("Trauma de fundo em alta velocidade (vibração constante), escrito por SpeedCameraFX.")]
        [Range(0f, 0.3f)] public float baseline = 0f;

        public float Trauma { get { return _trauma; } }

        private float _trauma;
        private float _decay = 1f;
        private float _seed;
        private float _time;

        private void Awake()
        {
            _seed = Random.value * 1000f;
        }

        private void OnEnable()
        {
            Instance = this;
            RaceSignals.CameraShakeRequested += Shake;
        }

        private void OnDisable()
        {
            RaceSignals.CameraShakeRequested -= Shake;
            if (Instance == this) Instance = null;
        }

        /// <summary>API antiga (RaceSignals): força ~0.3..3, duração em segundos.</summary>
        public void Shake(float strength, float duration)
        {
            AddTraumaInternal(strength * traumaPerStrength, duration);
        }

        /// <summary>Soma trauma (0..1) na câmera ativa.</summary>
        public static void AddTrauma(float amount, float duration = 0.5f)
        {
            if (Instance != null) Instance.AddTraumaInternal(amount, duration);
        }

        /// <summary>Tremor vindo de um ponto do mundo, atenuado por 1 - distância/raio.</summary>
        public static void ImpulseAt(Vector3 origin, float amount, float radius, float duration = 0.8f)
        {
            if (Instance == null || radius <= 0f) return;
            float d = Vector3.Distance(Instance.transform.position, origin);
            float k = 1f - Mathf.Clamp01(d / radius);
            if (k <= 0f) return;
            Instance.AddTraumaInternal(amount * k, duration);
        }

        private void AddTraumaInternal(float amount, float duration)
        {
            if (amount <= 0f) return;
            if (duration <= 0.01f) duration = 0.3f;
            _trauma = Mathf.Clamp01(_trauma + amount);
            // o trauma atual some em ~duração (nunca mais devagar que o mínimo)
            _decay = Mathf.Max(minDecayPerSecond, _trauma / duration);
        }

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            _time += dt;

            float t = Mathf.Max(_trauma, baseline);
            if (t <= 0.0001f) return;

            float shake = t * t * Mathf.Clamp01(FXQuality_ShakeScale());
            float f = _time * frequency;
            float nx = (Mathf.PerlinNoise(_seed, f) - 0.5f) * 2f;
            float ny = (Mathf.PerlinNoise(_seed + 11f, f) - 0.5f) * 2f;
            float nz = (Mathf.PerlinNoise(_seed + 23f, f) - 0.5f) * 2f;

            transform.position += transform.rotation * new Vector3(nx, ny, 0f) * (shake * positionAmount);
            transform.rotation *= Quaternion.Euler(ny * shake * rotationAmount,
                                                   nx * shake * rotationAmount,
                                                   nz * shake * rotationAmount * 0.6f);

            _trauma = Mathf.Max(0f, _trauma - _decay * dt);
        }

        // Gasoline.FX.FXQuality fica no mesmo assembly; acesso direto, sem custo.
        private static float FXQuality_ShakeScale() { return Gasoline.FX.FXQuality.Shake; }
    }
}
