using UnityEngine;
using Gasoline.FX;

namespace Gasoline.Proposals
{
    /// <summary>
    /// Liga a lente suja (shader SunLens) ao lugar da pista: o quanto o sol aparece em cada nó foi medido no Editor, então o
    /// clarão some atrás de um prédio ou dentro do túnel sem nenhum raycast na corrida. No perfil Baixo a lente fica desligada.
    /// </summary>
    [RequireComponent(typeof(MeshRenderer))]
    public class SunLens : MonoBehaviour
    {
        public Vector3[] nodes = new Vector3[0];
        [Tooltip("0 a 1: quanto do sol chega em cada nó.")]
        public float[] seen = new float[0];
        public float fade = 5f;

        private static readonly int VisId = Shader.PropertyToID("_Vis");
        private MeshRenderer _r;
        private MaterialPropertyBlock _b;
        private Camera _cam;
        private int _near;
        private float _vis;

        private void Awake() { _r = GetComponent<MeshRenderer>(); _b = new MaterialPropertyBlock(); }

        private void LateUpdate()
        {
            bool on = !FXQuality.IsLow;
            if (_r.enabled != on) _r.enabled = on;
            if (!on || nodes.Length == 0) return;
            if (_cam == null) { _cam = Camera.main; if (_cam == null) return; }
            Vector3 c = _cam.transform.position;
            // anda a partir do último nó; se o carro saltou longe (volta à pista, atalho), procura em tudo
            float best = (nodes[_near] - c).sqrMagnitude;
            for (int s = -3; s <= 3; s++) Try((_near + s + nodes.Length) % nodes.Length, c, ref best);
            if (best > 900f) for (int i = 0; i < nodes.Length; i++) Try(i, c, ref best);
            _vis = Mathf.Lerp(_vis, seen[_near], 1f - Mathf.Exp(-fade * Time.deltaTime));
            _b.SetFloat(VisId, _vis); _r.SetPropertyBlock(_b);
        }

        private void Try(int i, Vector3 c, ref float best) { float d = (nodes[i] - c).sqrMagnitude; if (d < best) { best = d; _near = i; } }
    }
}
