using System.Collections.Generic;
using UnityEngine;
using Gasoline.Core;

namespace Gasoline.FX
{
    /// <summary>
    /// Integra o carro ao mapa durante a corrida:
    ///  - troca os materiais do carro pela versão ToonCar (só em jogo; a garagem não muda) e passa a
    ///    ela a luz dos letreiros em volta;
    ///  - sombra de contato, luz de baixo e farol no asfalto, num quad só;
    ///  - pinta cada rival de uma cor;
    ///  - fuligem por alguns segundos em quem acabou de explodir.
    /// Só lê o CarFeelState e o CityGlow. Roda depois do CarAttachments montar as peças.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public class CarLook : MonoBehaviour
    {
        public CarFeelState state;
        [Tooltip("Renderer da pintura (o mesmo que a garagem troca).")]
        public MeshRenderer paint;
        [Tooltip("Pinturas dos rivais, por posição no grid.")]
        public Material[] rivalPaints = new Material[0];
        public Color[] rivalGlow = new Color[0];
        public Color playerGlow = new Color(1f, 0.16f, 0.62f);

        [Header("Materiais")]
        public Material toonTemplate;
        public Material groundMaterial;
        public Mesh groundMesh;
        [Tooltip("Altura do chão no espaço do carro.")]
        public float groundY = -1f;

        [Header("Forças")]
        public float underGlow = 0.5f;
        public float headlight = 0.42f;
        public float sootSeconds = 5f;

        /// <summary>Luz média da rua sobre o carro agora (para tingir a fumaça).</summary>
        public Color Ambient { get; private set; }
        /// <summary>1 = acabou de voltar de uma explosão, 0 = limpo.</summary>
        public float Soot { get; private set; }
        public Color GlowColor { get; private set; }

        private static readonly Dictionary<Material, Material> Cache = new Dictionary<Material, Material>();
        private static readonly int NeonL = Shader.PropertyToID("_NeonL"), NeonR = Shader.PropertyToID("_NeonR"),
            NeonUp = Shader.PropertyToID("_NeonUp"), RightId = Shader.PropertyToID("_Right"),
            Under = Shader.PropertyToID("_Under"), Head = Shader.PropertyToID("_Head");

        private readonly List<Renderer> _renderers = new List<Renderer>();
        private MaterialPropertyBlock _mpb, _groundMpb;
        private Transform _ground;
        private MeshRenderer _groundRenderer;
        private Color _l, _r, _u, _tl, _tr, _tu;
        private Vector3 _side = Vector3.right, _tside = Vector3.right;
        private float _travel, _next;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() { Cache.Clear(); }

        private void Start()
        {
            if (state == null) state = GetComponentInParent<CarFeelState>();
            RaceParticipant p = state != null ? state.Participant : null;
            // fora da corrida (garagem, menu) o carro continua com o material original
            if (p == null || toonTemplate == null) { enabled = false; return; }

            GlowColor = playerGlow;
            if (!p.IsLocalPlayer && rivalPaints.Length > 0)
            {
                int k = Mathf.Abs(p.gridSlot) % rivalPaints.Length;
                if (paint != null && rivalPaints[k] != null) paint.sharedMaterial = rivalPaints[k];
                if (rivalGlow.Length > 0) GlowColor = rivalGlow[k % rivalGlow.Length];
            }

            foreach (MeshRenderer r in GetComponentsInChildren<MeshRenderer>(true))
            {
                Material[] mats = r.sharedMaterials;
                bool any = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null || !mats[i].shader.name.StartsWith("Standard") || mats[i].renderQueue >= 2450) continue;
                    mats[i] = Toon(mats[i]);
                    any = true;
                }
                if (!any) continue;
                r.sharedMaterials = mats;
                _renderers.Add(r);
            }
            _mpb = new MaterialPropertyBlock();
            _groundMpb = new MaterialPropertyBlock();
            BuildGround();
            _next = Random.value * 0.1f;
        }

        private Material Toon(Material src)
        {
            Material m;
            if (Cache.TryGetValue(src, out m) && m != null) return m;
            m = new Material(toonTemplate);
            m.name = src.name + " (Toon)";
            m.mainTexture = src.mainTexture;
            m.color = src.color;
            if (src.IsKeywordEnabled("_EMISSION")) m.SetTexture("_EmissionMap", src.GetTexture("_EmissionMap"));
            m.enableInstancing = true;
            Cache[src] = m;
            return m;
        }

        private void BuildGround()
        {
            if (groundMaterial == null || groundMesh == null || FXQuality.IsLow && !state.IsLocalPlayer) return;
            GameObject go = new GameObject("CarGround");
            _ground = go.transform;
            _ground.SetParent(state.Body != null ? state.Body.transform : transform, false);
            _ground.localPosition = new Vector3(0f, groundY + 0.06f, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = groundMesh;
            _groundRenderer = go.AddComponent<MeshRenderer>();
            _groundRenderer.sharedMaterial = groundMaterial;
            _groundRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _groundRenderer.receiveShadows = false;
        }

        /// <summary>Suja o carro de fuligem (volta de explosão).</summary>
        public void MakeSooty() { Soot = 1f; }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            Transform body = state.Body != null ? state.Body.transform : transform;
            CityGlow city = CityGlow.Instance;

            _next -= dt;
            if (_next <= 0f)
            {
                _next = 0.08f;
                if (city == null || !city.Sample(body.position, out _tl, out _tr, out _tu, out _tside))
                    _tl = _tr = _tu = Color.clear;
            }
            float k = 1f - Mathf.Exp(-12f * dt);
            _l = Color.Lerp(_l, _tl, k);
            _r = Color.Lerp(_r, _tr, k);
            _u = Color.Lerp(_u, _tu, k);
            _side = Vector3.Slerp(_side, _tside, k);
            _travel = Mathf.Repeat(_travel + Vector3.Dot(state.WorldVelocity, Vector3.Cross(_side, Vector3.up)) * dt, 1300f);
            Ambient = (_l + _r) * 0.5f;
            if (Soot > 0f) Soot = Mathf.Max(0f, Soot - dt / Mathf.Max(0.1f, sootSeconds));

            _mpb.SetVector(NeonL, _l);
            _mpb.SetVector(NeonR, _r);
            _mpb.SetVector(NeonUp, new Vector4(_u.r, _u.g, _u.b, _travel));
            _mpb.SetVector(RightId, new Vector4(_side.x, _side.y, _side.z, Soot));
            for (int i = 0; i < _renderers.Count; i++)
                if (_renderers[i] != null) _renderers[i].SetPropertyBlock(_mpb);

            if (_ground == null) return;
            bool night = city != null;
            float air = state.IsGrounded ? 1f : Mathf.Clamp01(1f - state.AirTime * 3f);
            float glow = night ? underGlow * air * (state.IsBoosting ? 1.7f : 1f) * (1f - Soot * 0.8f) : 0f;
            _groundMpb.SetVector(Under, (Vector4)(GlowColor * glow));
            _groundMpb.SetVector(Head, night ? (Vector4)(new Color(1f, 0.93f, 0.72f) * headlight * air) : Vector4.zero);
            _groundRenderer.SetPropertyBlock(_groundMpb);
            _ground.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, air);
        }
    }
}
