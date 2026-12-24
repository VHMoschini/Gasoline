using UnityEngine;

namespace Gasoline.FX
{
    /// <summary>
    /// Faíscas de batida e raspada (P2.7). Usa um pool por cena de
    /// FX_Impact_Sparks_Flat_01 (4 instâncias para todos os carros), sem Instantiate.
    /// Tremor da câmera fica com o SpeedCameraFX (só o carro local).
    ///
    /// Perfil Baixo: só o carro do jogador e 8 partículas. Carros a mais de
    /// maxDistance da câmera não soltam faísca.
    /// Som: o campo impactSound fica pronto, mas o projeto não tem o arquivo
    /// (ver lista de sons que faltam no relatório).
    /// </summary>
    public class CarImpactFX : MonoBehaviour
    {
        public CarFeelState state;
        public GameObject sparksPrefab;
        public int poolSize = 4;
        public float maxDistance = 90f;
        [Tooltip("Variação de velocidade (m/s) para faísca cheia.")]
        public float fullImpactDeltaV = 18f;

        [Header("Som (sem arquivo no projeto ainda)")]
        public AudioSource impactSound;
        public AudioClip[] impactClips = new AudioClip[0];

        private static Transform _cam;

        private void Awake()
        {
            if (state == null) state = GetComponentInParent<CarFeelState>();
        }

        private void Start()
        {
            if (sparksPrefab != null) FXPool.Prewarm(sparksPrefab, poolSize);
        }

        private void OnEnable()
        {
            if (state != null) state.Impact += OnImpact;
        }

        private void OnDisable()
        {
            if (state != null) state.Impact -= OnImpact;
        }

        private void OnImpact(Vector3 point, Vector3 normal, float dv)
        {
            bool local = state.IsLocalPlayer;
            if (FXQuality.IsLow && !local) return;

            if (_cam == null && Camera.main != null) _cam = Camera.main.transform;
            if (_cam != null && (point - _cam.position).sqrMagnitude > maxDistance * maxDistance) return;

            float k = Mathf.Clamp01(dv / fullImpactDeltaV);
            int max = FXQuality.Pick(8, Mathf.RoundToInt(Mathf.Lerp(16f, 40f, k)), Mathf.RoundToInt(Mathf.Lerp(24f, 70f, k)));
            Quaternion rot = Quaternion.FromToRotation(Vector3.up, normal);
            FXPool.Spawn(sparksPrefab, point, rot, poolSize, max);

            if (impactSound != null && impactClips.Length > 0)
            {
                AudioClip clip = impactClips[Random.Range(0, impactClips.Length)];
                if (clip != null) impactSound.PlayOneShot(clip, Mathf.Lerp(0.3f, 1f, k));
            }
        }
    }
}
