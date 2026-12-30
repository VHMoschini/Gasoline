using System.Collections.Generic;
using UnityEngine;
using Gasoline.Core;

namespace Gasoline.Track
{
    /// <summary>
    /// Prédio de vários andares com a pista dentro: os andares acima do carro do jogador somem em pontilhado
    /// enquanto ele passa por baixo e voltam quando ele sobe ou sai. Só o desenho some, a colisão continua.
    /// O trecho de pista que o jogador ainda vai percorrer logo à frente nunca some.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public class UpperFloors : MonoBehaviour
    {
        [System.Serializable]
        public class Piece
        {
            public string name;
            [Tooltip("Altura do piso deste pedaço (m).")] public float y;
            [Tooltip("Metros no caminho de dentro do prédio; -1 = não é pista, só a altura conta.")] public float from = -1f, to = -1f;
            public Renderer[] parts = new Renderer[0];
            [System.NonSerialized] public float shown = 1f;
            [System.NonSerialized] public bool hide;
            [System.NonSerialized] public Material[] solid;
        }

        [Tooltip("Caminho da pista dentro do prédio, na ordem de corrida.")]
        public Vector3[] path = new Vector3[0];
        public Piece[] pieces = new Piece[0];
        [Tooltip("Quanto acima do carro um piso precisa estar para sumir (m).")] public float headroom = 4.2f;
        [Tooltip("Pista até esta distância à frente não some (m).")] public float keepAhead = 105f;
        public float fadeSeconds = 0.28f;
        [Tooltip("Distância lateral até o caminho em que o carro ainda conta como dentro (m).")] public float reach = 17f;

        private static readonly int FadeId = Shader.PropertyToID("_Fade");
        private readonly Dictionary<Material, Material> _dotted = new Dictionary<Material, Material>();
        private readonly Dictionary<RaceParticipant, Renderer[]> _cars = new Dictionary<RaceParticipant, Renderer[]>();
        private MaterialPropertyBlock _block;
        private float[] _along;

        /// <summary>Quantos pedaços estão escondidos agora (para os testes).</summary>
        public int Hidden { get { int n = 0; foreach (Piece p in pieces) if (p.shown <= 0f) n++; return n; } }

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            _along = new float[path.Length];
            for (int i = 1; i < path.Length; i++) _along[i] = _along[i - 1] + Vector3.Distance(path[i - 1], path[i]);
            foreach (Piece p in pieces)
            {
                p.solid = new Material[p.parts.Length];
                for (int i = 0; i < p.parts.Length; i++) if (p.parts[i] != null) p.solid[i] = p.parts[i].sharedMaterial;
            }
        }

        private void OnDestroy() { foreach (Material m in _dotted.Values) Destroy(m); }

        private bool Find(Vector3 at, out float metres)
        {
            int best = -1; float near = reach * reach; metres = 0f;
            for (int i = 0; i < path.Length; i++)
            {
                Vector3 d = path[i] - at;
                if (Mathf.Abs(d.y) > 3.5f) continue;
                d.y = 0f;
                if (d.sqrMagnitude < near) { near = d.sqrMagnitude; best = i; }
            }
            if (best < 0) return false;
            metres = _along[best];
            return true;
        }

        private void LateUpdate()
        {
            RaceDirector d = RaceDirector.Instance;
            RaceParticipant me = d != null ? d.LocalPlayer : null;
            float metres = 0f;
            bool inside = me != null && Find(me.transform.position, out metres);
            float y = me != null ? me.transform.position.y : 0f;

            float step = Time.deltaTime / Mathf.Max(0.01f, fadeSeconds);
            for (int i = 0; i < pieces.Length; i++)
            {
                Piece p = pieces[i];
                // folga menor para voltar do que para sumir: sem piscar na rampa
                bool above = inside && p.y > y + headroom - (p.hide ? 0.7f : 0f);
                if (above && p.from >= 0f && p.to > metres && p.from < metres + keepAhead + (p.hide ? 0f : 12f)) above = false;
                p.hide = above;
                float want = above ? 0f : 1f;
                if (Mathf.Approximately(want, p.shown)) continue;
                p.shown = Mathf.MoveTowards(p.shown, want, step);
                Show(p);
            }

            if (d == null) return;
            for (int i = 0; i < d.Participants.Count; i++)
            {
                RaceParticipant c = d.Participants[i];
                if (c == null || c == me) continue;
                float at;
                bool gone = inside && c.transform.position.y > y + headroom && Find(c.transform.position, out at) && at > metres + keepAhead;
                Renderer[] all;
                if (!_cars.TryGetValue(c, out all)) { if (!gone) continue; all = c.GetComponentsInChildren<Renderer>(true); _cars[c] = all; }
                for (int k = 0; k < all.Length; k++) if (all[k] != null && all[k].forceRenderingOff != gone) all[k].forceRenderingOff = gone;
            }
        }

        private void Show(Piece p)
        {
            for (int i = 0; i < p.parts.Length; i++)
            {
                Renderer r = p.parts[i];
                Material m = p.solid[i];
                if (r == null || m == null) continue;
                if (!m.HasProperty(FadeId)) { r.forceRenderingOff = p.shown < 0.5f; continue; }   // halo de neon: apaga junto
                r.forceRenderingOff = p.shown <= 0f;
                if (p.shown >= 1f) { r.sharedMaterial = m; r.SetPropertyBlock(null); continue; }
                if (r.forceRenderingOff) continue;
                Material dots;
                if (!_dotted.TryGetValue(m, out dots)) { dots = new Material(m); dots.EnableKeyword("_FADE"); _dotted[m] = dots; }
                r.sharedMaterial = dots;
                _block.SetFloat(FadeId, p.shown);
                r.SetPropertyBlock(_block);
            }
        }
    }
}
