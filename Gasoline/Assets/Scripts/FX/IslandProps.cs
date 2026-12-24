using UnityEngine;

namespace Gasoline.FX
{
    /// <summary>
    /// Vida do cenário da ilha: balões e nuvens flutuam, garras do caranguejo estalam.
    /// Um componente só para todas as peças (sem Animator). Não mexe em corrida nem física.
    /// </summary>
    public class IslandProps : MonoBehaviour
    {
        public static readonly int AshId = Shader.PropertyToID("_IslandAsh");

        [Tooltip("Sobem e descem devagar.")]
        public Transform[] floaters = new Transform[0];
        public float floatHeight = 2.2f;

        [Tooltip("Garras: balançam e, de tempos em tempos, batem.")]
        public Transform[] claws = new Transform[0];
        public float clawSway = 5f;
        public float clawSnap = 16f;

        private Vector3[] _floatBase;
        private Quaternion[] _clawBase;

        private void Awake()
        {
            Shader.SetGlobalFloat(AshId, 0f);   // o céu de cinza da corrida anterior não pode sobrar
            _floatBase = new Vector3[floaters.Length];
            for (int i = 0; i < floaters.Length; i++) if (floaters[i] != null) _floatBase[i] = floaters[i].localPosition;
            _clawBase = new Quaternion[claws.Length];
            for (int i = 0; i < claws.Length; i++) if (claws[i] != null) _clawBase[i] = claws[i].localRotation;
        }

        private void OnDestroy() { Shader.SetGlobalFloat(AshId, 0f); }

        private void Update()
        {
            float t = Time.time;
            for (int i = 0; i < floaters.Length; i++)
                if (floaters[i] != null)
                    floaters[i].localPosition = _floatBase[i] + Vector3.up * (Mathf.Sin(t * 0.5f + i * 1.7f) * floatHeight);

            for (int i = 0; i < claws.Length; i++)
            {
                if (claws[i] == null) continue;
                float beat = Mathf.Repeat(t * 0.45f + i * 0.5f, 1f);
                float snap = beat > 0.82f ? Mathf.Sin((beat - 0.82f) / 0.18f * Mathf.PI) : 0f;
                float pitch = Mathf.Sin(t * 1.1f + i * 2.1f) * clawSway - snap * clawSnap;
                claws[i].localRotation = _clawBase[i] * Quaternion.Euler(pitch, 0f, 0f);
            }
        }
    }
}
