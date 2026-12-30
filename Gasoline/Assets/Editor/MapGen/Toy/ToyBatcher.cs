using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Junta as peças de um kit sem textura (Cozinha, Avalanche) numa malha por célula do mapa.
    /// Mesma ideia do IslandBatcher, com pasta, prefixo e material por mapa.
    /// </summary>
    public class ToyBatcher
    {
        private class Bucket
        {
            public List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            public List<Vector2> uv = new List<Vector2>(), u2 = new List<Vector2>();
            public List<Color32> c = new List<Color32>();
            public List<int> t = new List<int>();
        }

        private readonly Dictionary<string, Bucket> _buckets = new Dictionary<string, Bucket>(), _sources = new Dictionary<string, Bucket>();
        private readonly Dictionary<string, Mesh> _meshes = new Dictionary<string, Mesh>();
        private readonly HashSet<string> _missing = new HashSet<string>();
        private readonly string _dir, _prefix;
        private readonly float _cell;
        public readonly Material material;
        public int Triangles;
        /// <summary>Triângulos por peça, para saber onde cortar.</summary>
        public readonly Dictionary<string, int> Used = new Dictionary<string, int>();
        public string Heaviest(int n) { List<KeyValuePair<string, int>> l = new List<KeyValuePair<string, int>>(Used); l.Sort((a, b) => b.Value.CompareTo(a.Value)); string t = ""; for (int i = 0; i < Mathf.Min(n, l.Count); i++) t += l[i].Key + " " + l[i].Value / 1000 + "k  "; return t; }
        /// <summary>Fase do pulo da torcida para as próximas peças (uv2.x). Só o material com _Hop usa.</summary>
        public float phase;

        public ToyBatcher(string dir, string fbx, string prefix, string matName, float cell, string shader = "Gasoline/ToyKit")
        {
            _dir = dir; _prefix = prefix; _cell = cell;
            material = Mat(dir, matName, shader);
            ModelImporter mi = AssetImporter.GetAtPath(dir + fbx) as ModelImporter;
            if (mi != null && (!mi.isReadable || mi.importAnimation || mi.materialImportMode != ModelImporterMaterialImportMode.None))
            {
                mi.isReadable = true; mi.importAnimation = false; mi.animationType = ModelImporterAnimationType.None;
                mi.materialImportMode = ModelImporterMaterialImportMode.None; mi.SaveAndReimport();
            }
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(dir + fbx))
            {
                Mesh m = o as Mesh;
                if (m == null) continue;
                _meshes[m.name] = m;
                Bucket s = new Bucket();
                m.GetVertices(s.v); m.GetNormals(s.n); m.GetUVs(0, s.uv); m.GetColors(s.c);
                s.t.AddRange(m.triangles);
                while (s.uv.Count < s.v.Count) s.uv.Add(Vector2.zero);
                while (s.c.Count < s.v.Count) s.c.Add(new Color32(255, 255, 255, 255));
                _sources[m.name] = s;
            }
            if (_meshes.Count == 0) Debug.LogError("[Toy] Kit não importado: " + dir + fbx);
        }

        public static Material Mat(string dir, string name, string shader)
        {
            string path = dir + name + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
            else if (m.shader.name != shader) m.shader = Shader.Find(shader);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Material com grão, reflexo e luz por pixel (Gasoline/ToyFine).</summary>
        public static Material Fine(string dir, string name, float grain = 0.22f, float wear = 0.25f, float gloss = 1f, float wind = 0f)
        {
            Material m = Mat(dir, name, "Gasoline/ToyFine");
            m.SetTexture("_Detail", ToyBake.Texture("Assets/Art/Toy/Toy_Detail.png"));
            m.SetFloat("_Grain", grain); m.SetFloat("_Wear", wear); m.SetFloat("_Gloss", gloss); m.SetFloat("_Wind", wind);
            return m;
        }

        public Mesh MeshOf(string name)
        {
            Mesh m;
            if (_meshes.TryGetValue(_prefix + name, out m)) return m;
            if (_missing.Add(name)) Debug.LogWarning("[Toy] Peça não encontrada: " + name);
            return null;
        }

        private Bucket Get(Vector3 p, int extra)
        {
            string id = Mathf.FloorToInt(p.x / _cell) + "_" + Mathf.FloorToInt(p.z / _cell);
            Bucket b; int part = 0;
            while (_buckets.TryGetValue(id + "_" + part, out b) && b.v.Count + extra > 65000) part++;
            if (b == null) _buckets[id + "_" + part] = b = new Bucket();
            return b;
        }

        public void Add(string name, Vector3 pos, Quaternion rot, Vector3 scale, float tint = 1f)
        {
            if (MeshOf(name) == null) return;
            Bucket s = _sources[_prefix + name], b = Get(pos, s.v.Count);
            Matrix4x4 m = Matrix4x4.TRS(pos, rot, scale), nm = m.inverse.transpose;
            int start = b.v.Count;
            for (int i = 0; i < s.v.Count; i++)
            {
                b.v.Add(m.MultiplyPoint3x4(s.v[i]));
                b.n.Add(nm.MultiplyVector(s.n[i]).normalized);
                b.uv.Add(s.uv[i]); b.u2.Add(new Vector2(phase, 0f));
                Color32 c = s.c[i];
                b.c.Add(new Color32((byte)Mathf.Min(255f, c.r * tint), (byte)Mathf.Min(255f, c.g * tint), (byte)Mathf.Min(255f, c.b * tint), 255));
            }
            bool flip = scale.x * scale.y * scale.z < 0f;
            for (int i = 0; i < s.t.Count; i += 3)
            {
                b.t.Add(start + s.t[i]); b.t.Add(start + s.t[flip ? i + 2 : i + 1]); b.t.Add(start + s.t[flip ? i + 1 : i + 2]);
            }
            Triangles += s.t.Count / 3;
            int had; Used.TryGetValue(name, out had); Used[name] = had + s.t.Count / 3;
        }

        public void Add(string name, Vector3 pos, Quaternion rot, float scale = 1f, float tint = 1f) { Add(name, pos, rot, Vector3.one * scale, tint); }

        /// <summary>Quadrilátero solto. glow = luz própria, gloss = brilho.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color, float glow = 0f, float gloss = 0f)
        {
            Bucket k = Get((a + c) * 0.5f, 4);
            int s = k.v.Count;
            Vector3 n = Vector3.Cross(b - a, d - a).normalized;
            foreach (Vector3 p in new[] { a, b, c, d }) { k.v.Add(p); k.n.Add(n); k.uv.Add(new Vector2(gloss, glow)); k.u2.Add(Vector2.zero); k.c.Add(color); }
            foreach (int i in new[] { 0, 1, 2, 0, 2, 3 }) k.t.Add(s + i);
            Triangles += 2;
        }

        /// <summary>Caixa lisa, para o que é grande e reto (armários, estrado).</summary>
        public void Box(Vector3 c, Vector3 size, Quaternion q, Color color, float gloss = 0f)
        {
            Vector3 h = size * 0.5f; Vector3[] p = new Vector3[8];
            for (int i = 0; i < 8; i++) p[i] = c + q * new Vector3((i & 1) == 0 ? -h.x : h.x, (i & 2) == 0 ? -h.y : h.y, (i & 4) == 0 ? -h.z : h.z);
            Quad(p[2], p[6], p[7], p[3], color, 0f, gloss); Quad(p[0], p[1], p[5], p[4], color * 0.7f, 0f, gloss);
            Quad(p[0], p[2], p[3], p[1], color, 0f, gloss); Quad(p[5], p[7], p[6], p[4], color, 0f, gloss);
            Quad(p[4], p[6], p[2], p[0], color, 0f, gloss); Quad(p[1], p[3], p[7], p[5], color, 0f, gloss);
        }

        /// <summary>Superfície dividida, para a luz assada ter onde aparecer. Normal = v x u.</summary>
        public void Grid(Vector3 o, Vector3 u, Vector3 v, float step, Color color, float gloss = 0f, float glow = 0f)
        {
            int nu = Mathf.Max(1, Mathf.CeilToInt(u.magnitude / step)), nv = Mathf.Max(1, Mathf.CeilToInt(v.magnitude / step));
            Bucket k = Get(o + (u + v) * 0.5f, (nu + 1) * (nv + 1)); int s = k.v.Count; Vector3 n = Vector3.Cross(v, u).normalized;
            for (int j = 0; j <= nv; j++) for (int i = 0; i <= nu; i++) { k.v.Add(o + u * (i / (float)nu) + v * (j / (float)nv)); k.n.Add(n); k.uv.Add(new Vector2(gloss, glow)); k.u2.Add(Vector2.zero); k.c.Add(color); }
            for (int j = 0; j < nv; j++) for (int i = 0; i < nu; i++) { int a = s + j * (nu + 1) + i; foreach (int d in new[] { 0, nu + 1, nu + 2, 0, nu + 2, 1 }) k.t.Add(a + d); }
            Triangles += nu * nv * 2;
        }

        /// <summary>Poça: mancha irregular de borda mais clara, rente ao chão.</summary>
        public void Puddle(Vector3 c, Vector3 fwd, float rx, float rz, Color color, Color edge, float gloss, int seed)
        {
            Vector3 r = Vector3.Cross(Vector3.up, fwd).normalized; const int n = 28;
            Bucket k = Get(c, n * 2 + 1); int s = k.v.Count;
            for (int ring = 0; ring < 3; ring++)
                for (int i = 0; i < (ring == 0 ? 1 : n); i++)
                {
                    float a = i * Mathf.PI * 2f / n, q = ring == 0 ? 0f : (ring == 1 ? 0.86f : 1f) * (1f + 0.16f * Mathf.Sin(a * 3f + seed) + 0.08f * Mathf.Sin(a * 7f + seed * 2f));
                    k.v.Add(c + r * (Mathf.Cos(a) * rx * q) + fwd * (Mathf.Sin(a) * rz * q) + Vector3.up * (ring == 2 ? 0f : 0.03f));
                    k.n.Add(Vector3.up); k.uv.Add(new Vector2(gloss, 0f)); k.u2.Add(Vector2.zero); k.c.Add(ring == 2 ? edge : color);
                }
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n, a = s + 1 + i, b = s + 1 + j;
                foreach (int x in new[] { s, b, a, a, b, b + n, a, b + n, a + n }) k.t.Add(x);
            }
        }

        public List<GameObject> Flush(string mapId, Transform parent, string group = "Set", Material mat = null)
        {
            List<GameObject> made = new List<GameObject>();
            foreach (KeyValuePair<string, Bucket> e in _buckets)
            {
                Bucket b = e.Value; Mesh m = new Mesh();
                m.SetVertices(b.v); m.SetNormals(b.n); m.SetUVs(0, b.uv); if (mat != null) m.SetUVs(1, b.u2); m.SetColors(b.c); m.SetTriangles(b.t, 0); m.RecalculateBounds();
                m = MapAssets.SaveMesh(m, mapId, group + "_" + e.Key);
                made.Add(Renderer(group + "_" + e.Key, m, mat ?? material, parent));
            }
            _buckets.Clear();
            return made;
        }

        public static GameObject Renderer(string name, Mesh mesh, Material mat, Transform parent, bool receive = false)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = receive;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            go.isStatic = true;
            return go;
        }

        /// <summary>Peça solta, para o que se mexe.</summary>
        public GameObject Loose(string name, Vector3 pos, Quaternion rot, float scale, Transform parent, string goName = null)
        {
            GameObject go = Renderer(goName ?? name, MeshOf(name), material, parent);
            go.isStatic = false;
            go.transform.SetPositionAndRotation(pos, rot);
            go.transform.localScale = Vector3.one * scale;
            return go;
        }
    }
}
