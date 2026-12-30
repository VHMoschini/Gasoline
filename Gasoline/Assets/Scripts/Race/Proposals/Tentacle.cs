using UnityEngine;

namespace Gasoline.Proposals
{
    /// <summary>
    /// Tentáculo de verdade: uma malha só, dobrada por muitas juntas. Uma onda corre sempre da base para a ponta; ao armar,
    /// ele recua e enrola a ponta; ao bater, a base vai na frente e a ponta chega por último, como um chicote.
    /// </summary>
    public class Tentacle : MonoBehaviour
    {
        [Tooltip("Da base para a ponta, cada uma filha da anterior. O +Z aponta para a ponta.")]
        public Transform[] joints = new Transform[0];
        [Tooltip("0 = armado, 1 = deitado.")]
        [Range(0f, 1f)] public float pose = 0.35f;
        [Tooltip("Quanto está preparando a batida: enrola a ponta e para de balançar.")]
        [Range(0f, 1f)] public float tense;
        public float raised = -74f, sway = 9f, speed = 1.5f, lag = 0.45f, flatRoot = -10f;
        public int seed;

        private float _pose, _vel, _slap;

        private void Start() { _pose = pose; }

        private void Update()
        {
            if (joints.Length == 0) return;
            float before = _pose;
            _pose = pose > _pose ? Mathf.MoveTowards(_pose, pose, Time.deltaTime * 9f) : Mathf.SmoothDamp(_pose, pose, ref _vel, 0.18f);
            if (before < 0.985f && _pose >= 0.985f) _slap = 1f;
            _slap = Mathf.MoveTowards(_slap, 0f, Time.deltaTime / 0.7f);
            int n = joints.Length;
            float t = Time.time * speed + seed * 1.7f, per = 14f / n;
            for (int j = 0; j < n; j++)
            {
                float u = j / (n - 1f);
                // a batida corre da base para a ponta
                float p = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_pose * (1f + lag) - lag * u));
                float free = 1f - p, amp = sway * per * (0.35f + 1.1f * u) * free * (1f - 0.55f * tense);
                float wave = Mathf.Sin(t * 1.35f - u * 5.2f), side = Mathf.Sin(t - u * 4.1f + 1.1f);
                // em pé: sobe da base, faz um S e enrola a ponta
                float up = j == 0 ? raised : Mathf.Lerp(-3f, 21f, u * u) * per + tense * (u > 0.35f ? -16f * per * (u - 0.35f) : 0f);
                float curl = u > 0.6f ? (u - 0.6f) * per * (28f + 14f * Mathf.Sin(t * 0.8f)) : 0f;
                float flat = j == 0 ? flatRoot : j == 1 ? -flatRoot * 0.75f : j == 2 ? -flatRoot * 0.25f : 0f;
                float ripple = _slap * _slap * Mathf.Sin(u * 14f - (1f - _slap) * 22f) * 7f * per * u;
                float x = Mathf.Lerp(up + curl, flat, p) + wave * amp - Mathf.Abs(ripple);
                float y = side * amp * 0.9f + p * Mathf.Sin(u * 6f + seed) * 2.2f * per * u;
                joints[j].localRotation = Quaternion.Euler(x, y, side * amp * 0.25f);
            }
        }
    }
}
