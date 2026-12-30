using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Junta as peças do kit de Tóquio em malhas grandes por célula do mapa.
    ///
    /// Os mapas antigos instanciam um prefab por peça e o cenário sozinho passa do orçamento
    /// de draw calls. Aqui tudo usa o mesmo atlas, então cada célula de ~140 m vira UMA malha
    /// por material: a câmera descarta a célula inteira e o resto sai em poucas chamadas.
    /// </summary>
    public class TokyoBatcher
    {
        public const string ArtDir = "Assets/Art/Tokyo/";
        private const float Cell = 140f;

        private class Bucket
        {
            public string materialKey;
            public List<Vector3> v = new List<Vector3>();
            public List<Vector3> n = new List<Vector3>();
            public List<Vector2> uv = new List<Vector2>();
            public List<Color> c = new List<Color>();
            public List<int> t = new List<int>();
        }

        private class Source
        {
            public Vector3[] v, n; public Vector2[] uv; public Color[] c; public int[] t; public Bounds bounds;
        }

        private readonly Dictionary<string, Bucket> _buckets = new Dictionary<string, Bucket>();
        private readonly Dictionary<string, Source> _sources = new Dictionary<string, Source>();
        private readonly Dictionary<string, Material> _materials = new Dictionary<string, Material>();

        public int Triangles { get; private set; }

        /// <summary>Andar em construção: o que entra agora vai para malhas próprias, que o UpperFloors esconde. Vazio = cidade.</summary>
        public string floor = "";

        public TokyoBatcher()
        {
            _materials["kit"] = Material("TK_Neon", "TokyoAtlas.png", 1.35f, 0.8f, 1f);
            LoadSources(ArtDir + "TokyoKit.fbx");
            string[] solo = { "TK_Sakura", "TK_SakuraLow", "TK_Yatai", "TK_Pagoda" };
            for (int i = 0; i < solo.Length; i++) LoadSources(ArtDir + solo[i] + ".fbx");
            _materials["sakura"] = Material("TK_SakuraMat", "TK_Sakura.png", 1f, 1.15f, 0f);
            _materials["yatai"] = Material("TK_YataiMat", "TK_Yatai.png", 1f, 1.7f, 0f);
            _materials["pagoda"] = Material("TK_PagodaMat", "TK_Pagoda.png", 1f, 1.6f, 0f);
        }

        /// <summary>Acrescenta as peças de outro kit, com material próprio (use a chave em Add).</summary>
        public void LoadKit(string fbx, string key, Material material)
        {
            LoadSources(fbx);
            _materials[key] = material;
        }

        public Material KitMaterial { get { return _materials["kit"]; } }

        private static Material Material(string name, string texture, float emission, float baseLight, float mask)
        {
            string path = ArtDir + name + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Gasoline/NeonCity"));
                AssetDatabase.CreateAsset(m, path);
                m.SetFloat("_Emission", emission);
                m.SetFloat("_Base", baseLight);
                m.SetFloat("_MaskScale", mask);
            }
            m.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtDir + texture);
            EditorUtility.SetDirty(m);
            return m;
        }

        private void LoadSources(string path)
        {
            Object[] all = AssetDatabase.LoadAllAssetsAtPath(path);
            for (int i = 0; i < all.Length; i++)
            {
                Mesh m = all[i] as Mesh;
                if (m == null) continue;
                Source s = new Source();
                s.v = m.vertices; s.n = m.normals; s.uv = m.uv; s.t = m.triangles; s.bounds = m.bounds;
                s.c = m.colors;
                if (s.c == null || s.c.Length != s.v.Length)
                {
                    s.c = new Color[s.v.Length];
                    for (int k = 0; k < s.c.Length; k++) s.c[k] = Color.white;
                }
                _sources[m.name] = s;
            }
        }

        public bool Has(string mesh) { return _sources.ContainsKey(mesh); }

        public Bounds BoundsOf(string mesh)
        {
            return Has(mesh) ? _sources[mesh].bounds : new Bounds(Vector3.zero, Vector3.one * 10f);
        }

        private Bucket Get(string key, Vector3 p, int extra)
        {
            string id = floor != "" ? floor + "_" + key : key + "_" + Mathf.FloorToInt(p.x / Cell) + "_" + Mathf.FloorToInt(p.z / Cell);
            Bucket b;
            int part = 0;
            // 16 bits por índice: célula cheia abre outra malha
            while (_buckets.TryGetValue(id + "_" + part, out b) && b.v.Count + extra > 65000) part++;
            if (b == null)
            {
                b = new Bucket();
                b.materialKey = key;
                _buckets[id + "_" + part] = b;
            }
            return b;
        }

        public void Add(string mesh, Vector3 pos, Quaternion rot, Vector3 scale, Color tint, string material = "kit")
        {
            Source s;
            if (!_sources.TryGetValue(mesh, out s)) { Debug.LogWarning("[Tokyo] Peça não encontrada: " + mesh); return; }
            Bucket b = Get(material, pos, s.v.Length);
            Matrix4x4 m = Matrix4x4.TRS(pos, rot, scale);
            int start = b.v.Count;
            for (int i = 0; i < s.v.Length; i++)
            {
                b.v.Add(m.MultiplyPoint3x4(s.v[i]));
                b.n.Add((rot * s.n[i]).normalized);
                b.uv.Add(s.uv[i]);
                b.c.Add(s.c[i] * tint);
            }
            bool mirrored = scale.x * scale.y * scale.z < 0f;   // peça espelhada: inverte a ordem para não virar do avesso
            for (int i = 0; i < s.t.Length; i += 3)
            {
                b.t.Add(start + s.t[i]);
                b.t.Add(start + s.t[mirrored ? i + 2 : i + 1]);
                b.t.Add(start + s.t[mirrored ? i + 1 : i + 2]);
            }
            Triangles += s.t.Length / 3;
        }

        public void Add(string mesh, Vector3 pos, Quaternion rot, float scale = 1f, string material = "kit")
        {
            Add(mesh, pos, rot, Vector3.one * scale, Color.white, material);
        }

        /// <summary>Retângulo do atlas em pixels (origem em cima à esquerda) -> UV.</summary>
        public static Rect Px(float x, float y, float w, float h, float inset = 6f)
        {
            return new Rect((x + inset) / 2048f, 1f - (y + h - inset) / 2048f, (w - inset * 2f) / 2048f, (h - inset * 2f) / 2048f);
        }

        public static Rect Solid(int column, int row) { return Px(1024 + column * 128, 1536 + row * 128, 128, 128, 10f); }

        /// <summary>Quadrilátero: a = baixo-esq, b = cima-esq, c = cima-dir, d = baixo-dir, visto de frente.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Rect uv, Color color)
        {
            Quad(a, b, c, d, uv, color, color, color, color);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Rect uv, Color ca, Color cb, Color cc, Color cd)
        {
            Bucket k = Get("kit", (a + c) * 0.5f, 4);
            int s = k.v.Count;
            Vector3 n = Vector3.Cross(b - a, d - a).normalized;
            k.v.Add(a); k.v.Add(b); k.v.Add(c); k.v.Add(d);
            for (int i = 0; i < 4; i++) k.n.Add(n);
            k.uv.Add(new Vector2(uv.xMin, uv.yMin)); k.uv.Add(new Vector2(uv.xMin, uv.yMax));
            k.uv.Add(new Vector2(uv.xMax, uv.yMax)); k.uv.Add(new Vector2(uv.xMax, uv.yMin));
            k.c.Add(ca); k.c.Add(cb); k.c.Add(cc); k.c.Add(cd);
            k.t.Add(s); k.t.Add(s + 1); k.t.Add(s + 2); k.t.Add(s); k.t.Add(s + 2); k.t.Add(s + 3);
            Triangles += 2;
        }

        public void Box(Vector3 center, Vector3 size, Quaternion rot, Rect uv, Color color)
        {
            Vector3 x = rot * Vector3.right * size.x * 0.5f, y = rot * Vector3.up * size.y * 0.5f, z = rot * Vector3.forward * size.z * 0.5f;
            Vector3[] ax = { z, -z, x, -x };
            for (int i = 0; i < 4; i++)
            {
                Vector3 f = ax[i], r = Vector3.Cross(f.normalized, y.normalized);
                r *= i < 2 ? size.x * 0.5f : size.z * 0.5f;
                Vector3 o = center + f;
                Quad(o - r - y, o - r + y, o + r + y, o + r - y, uv, color);
            }
            Quad(center + y - x - z, center + y - x + z, center + y + x + z, center + y + x - z, uv, color * 1.1f);
        }

        public int Flush(MapBuildContext ctx, Transform parent)
        {
            int count = 0;
            foreach (KeyValuePair<string, Bucket> e in _buckets)
            {
                Bucket b = e.Value;
                if (b.t.Count == 0) continue;
                Mesh m = new Mesh();
                m.indexFormat = b.v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                m.SetVertices(b.v); m.SetNormals(b.n); m.SetUVs(0, b.uv);
                Color32[] c = new Color32[b.c.Count];
                for (int i = 0; i < c.Length; i++) { Color h = b.c[i] * 0.5f; h.a = 1f; c[i] = h; }   // guarda até 2x: o shader desfaz
                m.SetColors(c);
                m.SetTriangles(b.t, 0);
                m.RecalculateBounds();
                m = MapAssets.SaveMesh(m, ctx.blueprint.trackId, "City_" + e.Key);

                GameObject go = new GameObject("City_" + e.Key);
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = m;
                MeshRenderer r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = _materials[b.materialKey];
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                go.isStatic = true;
                count++;
            }
            _buckets.Clear();
            return count;
        }

        /// <summary>Uma peça solta (a que o evento derruba), com o mesmo material do kit.</summary>
        public GameObject Loose(string mesh, Vector3 pos, Quaternion rot, float scale, Transform parent, string name)
        {
            Mesh found = null;
            Object[] all = AssetDatabase.LoadAllAssetsAtPath(ArtDir + "TokyoKit.fbx");
            for (int i = 0; i < all.Length; i++) if (all[i] is Mesh && all[i].name == mesh) found = (Mesh)all[i];
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, rot);
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<MeshFilter>().sharedMesh = found;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            Material loose = Material("TK_NeonLoose", "TokyoAtlas.png", 1.35f, 0.8f, 1f);
            loose.SetFloat("_VertexRange", 1f);   // malha original, sem a meia faixa das combinadas
            r.sharedMaterial = loose;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }
    }
}
