using UnityEngine;

namespace Gasoline.FX
{
    /// <summary>
    /// Luz da cidade à noite, uma por cena. Duas funções:
    ///  - diz para cada carro que cor chega dos letreiros à esquerda, à direita e de cima
    ///    (amostras assadas ao longo da pista pelo NightGlowSetup; nenhuma luz em tempo real);
    ///  - passa a velocidade da câmera ao shader NeonGlow, que estica as luzes em rastro.
    /// Mapa sem este componente é tratado como "de dia": sem luz de baixo, farol nem rastro de placa.
    /// </summary>
    [DefaultExecutionOrder(20000)]   // depois do Cinemachine mover a câmera
    public class CityGlow : MonoBehaviour
    {
        public static CityGlow Instance { get; private set; }

        [Tooltip("Tempo de exposição do rastro (s). 0 = luzes paradas.")]
        [Range(0f, 0.2f)] public float shutter = 0.075f;
        [Tooltip("Comprimento máximo do rastro (m).")]
        public float maxStreak = 6.5f;

        [Header("Amostras ao longo da pista (assadas)")]
        public Vector3[] points = new Vector3[0];
        public Vector3[] rights = new Vector3[0];
        public Color[] left = new Color[0];
        public Color[] right = new Color[0];
        public Color[] up = new Color[0];

        private static readonly int StreakId = Shader.PropertyToID("_GasStreak");
        private Transform _cam;
        private Vector3 _last, _vel;

        private void OnEnable() { Instance = this; }

        private void OnDisable()
        {
            if (Instance == this) Instance = null;
            Shader.SetGlobalVector(StreakId, Vector4.zero);
        }

        private void LateUpdate()
        {
            if (_cam == null)
            {
                if (Camera.main == null) return;
                _cam = Camera.main.transform;
                _last = _cam.position;
            }
            float dt = Time.deltaTime;
            if (dt < 1e-5f) return;   // pausado: mantém o último rastro
            Vector3 move = _cam.position - _last;
            _last = _cam.position;
            // corte de câmera ou respawn não vira rastro
            Vector3 v = move.sqrMagnitude > 100f ? Vector3.zero : move / dt;
            _vel = Vector3.Lerp(_vel, v, 1f - Mathf.Exp(-14f * dt));
            Shader.SetGlobalVector(StreakId, Vector3.ClampMagnitude(_vel * shutter * FXQuality.Motion, maxStreak));
        }

        /// <summary>Luz da rua no ponto. Devolve false se não há amostra a menos de 30 m.</summary>
        public bool Sample(Vector3 p, out Color l, out Color r, out Color u, out Vector3 side)
        {
            int best = -1;
            float bd = 900f;
            for (int i = 0; i < points.Length; i++)
            {
                float d = (points[i] - p).sqrMagnitude;
                if (d < bd) { bd = d; best = i; }
            }
            if (best < 0) { l = r = u = Color.clear; side = Vector3.right; return false; }
            l = left[best]; r = right[best]; u = up[best]; side = rights[best];
            return true;
        }
    }
}
