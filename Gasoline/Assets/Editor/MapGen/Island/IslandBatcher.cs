using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Junta as peças do IslandKit em uma malha por célula do mapa (mesma ideia do TokyoBatcher).
    /// O kit não usa textura: um material só, então cada célula é uma chamada de desenho.
    /// </summary>
    public class IslandBatcher
    {
        public const string ArtDir = "Assets/Art/Island/";
        private const float Cell = 130f;

        private class Bucket
        {
            public List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            public List<Vector2> uv = new List<Vector2>();
            public List<Color32> c = new List<Color32>();
            public List<int> t = new List<int>();
        }

        private readonly Dictionary<string, Bucket> _buckets = new Dictionary<string, Bucket>();
        private readonly Dictionary<string, Mesh> _meshes = new Dictionary<string, Mesh>();
        private readonly Dictionary<string, Bucket> _sources = new Dictionary<string, Bucket>();
        private readonly HashSet<string> _missing = new HashSet<string>();
        public readonly Material material;
        public int Triangles;

        public IslandBatcher()
        {
            material = Mat("IS_Kit", "Gasoline/IslandKit");
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(ArtDir + "IslandKit.fbx"))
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
            if (_meshes.Count == 0) Debug.LogError("[Ilha] IslandKit.fbx não foi importado (rode ArtSource/Island/kit.py).");
        }

        public static Material Mat(string name, string shader)
        {
            string path = ArtDir + name + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
            else if (m.shader.name != shader) m.shader = Shader.Find(shader);
            EditorUtility.SetDirty(m);
            return m;
        }

        public Mesh MeshOf(string name)
        {
            Mesh m;
            if (_meshes.TryGetValue("IS_" + name, out m)) return m;
            if (_missing.Add(name)) Debug.LogWarning("[Ilha] Peça não encontrada: " + name);
            return null;
        }

        private Bucket Get(Vector3 p, int extra)
        {
            string id = Mathf.FloorToInt(p.x / Cell) + "_" + Mathf.FloorToInt(p.z / Cell);
            Bucket b;
            int part = 0;
            while (_buckets.TryGetValue(id + "_" + part, out b) && b.v.Count + extra > 65000) part++;
            if (b == null) _buckets[id + "_" + part] = b = new Bucket();
            return b;
        }

        public void Add(string name, Vector3 pos, Quaternion rot, Vector3 scale, float tint = 1f)
        {
            if (MeshOf(name) == null) return;
            Bucket s = _sources["IS_" + name], b = Get(pos, s.v.Count);
            Matrix4x4 m = Matrix4x4.TRS(pos, rot, scale), nm = m.inverse.transpose;
            int start = b.v.Count;
            for (int i = 0; i < s.v.Count; i++)
            {
                b.v.Add(m.MultiplyPoint3x4(s.v[i]));
                b.n.Add(nm.MultiplyVector(s.n[i]).normalized);
                b.uv.Add(s.uv[i]);
                Color32 c = s.c[i];
                b.c.Add(new Color32((byte)Mathf.Min(255f, c.r * tint), (byte)Mathf.Min(255f, c.g * tint), (byte)Mathf.Min(255f, c.b * tint), 255));
            }
            bool flip = scale.x * scale.y * scale.z < 0f;
            for (int i = 0; i < s.t.Count; i += 3)
            {
                b.t.Add(start + s.t[i]); b.t.Add(start + s.t[flip ? i + 2 : i + 1]); b.t.Add(start + s.t[flip ? i + 1 : i + 2]);
            }
            Triangles += s.t.Count / 3;
        }

        public void Add(string name, Vector3 pos, Quaternion rot, float scale = 1f, float tint = 1f)
        {
            Add(name, pos, rot, Vector3.one * scale, tint);
        }

        /// <summary>Quadrilátero solto, visto dos dois lados. glow = brilho próprio (0..1).</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ca, Color cb, Color cc, Color cd, float glow = 0f)
        {
            Bucket k = Get((a + c) * 0.5f, 4);
            int s = k.v.Count;
            Vector3 n = Vector3.Cross(b - a, d - a).normalized;
            k.v.Add(a); k.v.Add(b); k.v.Add(c); k.v.Add(d);
            for (int i = 0; i < 4; i++) { k.n.Add(n); k.uv.Add(new Vector2(0f, glow)); }
            k.c.Add(ca); k.c.Add(cb); k.c.Add(cc); k.c.Add(cd);
            k.t.Add(s); k.t.Add(s + 1); k.t.Add(s + 2); k.t.Add(s); k.t.Add(s + 2); k.t.Add(s + 3);
            Triangles += 2;
        }

        public List<GameObject> Flush(MapBuildContext ctx, Transform parent)
        {
            List<GameObject> made = new List<GameObject>();
            foreach (KeyValuePair<string, Bucket> e in _buckets)
            {
                Bucket b = e.Value;
                Mesh m = new Mesh();
                m.SetVertices(b.v); m.SetNormals(b.n); m.SetUVs(0, b.uv); m.SetColors(b.c); m.SetTriangles(b.t, 0);
                m.RecalculateBounds();
                m = MapAssets.SaveMesh(m, ctx.blueprint.trackId, "Set_" + e.Key);
                made.Add(Renderer("Set_" + e.Key, m, material, parent));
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
