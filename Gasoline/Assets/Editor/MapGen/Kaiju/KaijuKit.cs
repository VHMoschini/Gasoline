using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gasoline.EditorTools
{
    /// <summary>Materiais, peças soltas e malhas pequenas do mapa Neon Kaiju (fonte: ArtSource/TokyoKaiju).</summary>
    public static class KaijuKit
    {
        public const string Dir = "Assets/Art/TokyoKaiju/";
        public const string Fbx = Dir + "KaijuKit.fbx";
        private const string Atlas = Dir + "KJ_Atlas.png";

        public static readonly Rect White = Px(0, 0), Dark = Px(3, 0), Cream = Px(6, 0);
        public static readonly Rect Pink = Px(0, 1), Cyan = Px(1, 1), Amber = Px(2, 1), NeonWhite = Px(6, 1);
        public static readonly Rect Arrow = Px(5, 6, 3f), Hazard = Px(4, 6, 3f);

        /// <summary>Quadrado de 128 px do atlas de 1024, coluna e linha a partir do canto de cima.</summary>
        private static Rect Px(int col, int row, float inset = 20f)
        {
            return new Rect((col * 128 + inset) / 1024f, 1f - (row * 128 + 128 - inset) / 1024f, (128 - 2 * inset) / 1024f, (128 - 2 * inset) / 1024f);
        }

        /// <summary>Mesmas opções de importação do kit de Tóquio.</summary>
        public static void EnsureImport()
        {
            Import(Fbx);
            Import(KaijuModel.Fbx);
            TextureImporter ti = AssetImporter.GetAtPath(Atlas) as TextureImporter;
            if (ti != null && ti.alphaIsTransparency) { ti.alphaIsTransparency = false; ti.SaveAndReimport(); }
        }

        private static void Import(string fbx)
        {
            ModelImporter mi = AssetImporter.GetAtPath(fbx) as ModelImporter;
            if (mi == null) { Debug.LogError("[Kaiju] Falta " + fbx); return; }
            if (!mi.isReadable || mi.materialImportMode != ModelImporterMaterialImportMode.None || mi.importAnimation)
            {
                mi.isReadable = true;
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
                mi.importAnimation = false;
                mi.animationType = ModelImporterAnimationType.None;
                mi.SaveAndReimport();
            }
        }

        /// <summary>range 2 = malha combinada pelo batcher; 1 = malha original.</summary>
        public static Material Neon(string name, float range, float baseLight)
        {
            string path = Dir + name + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Gasoline/NeonCity"));
                AssetDatabase.CreateAsset(m, path);
                m.SetFloat("_Emission", 1.35f);
                m.SetFloat("_Base", baseLight);
                m.SetFloat("_MaskScale", 1f);
                m.SetFloat("_VertexRange", range);
            }
            m.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Atlas);
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material Batched { get { return Neon("KJ_Neon", 2f, 0.8f); } }
        public static Material LooseMat { get { return Neon("KJ_NeonLoose", 1f, 0.95f); } }

        private static Dictionary<string, Mesh> _meshes;

        public static Mesh Mesh(string name)
        {
            if (_meshes == null || !_meshes.ContainsKey(name) || _meshes[name] == null)
            {
                _meshes = new Dictionary<string, Mesh>();
                foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(Fbx)) if (o is Mesh) _meshes[o.name] = (Mesh)o;
            }
            Mesh m;
            if (!_meshes.TryGetValue(name, out m)) Debug.LogError("[Kaiju] Peça não encontrada: " + name);
            return m;
        }

        public static GameObject Loose(string mesh, Vector3 pos, Quaternion rot, float scale, Transform parent, Material mat = null)
        {
            GameObject go = Object(mesh, Mesh(mesh), mat != null ? mat : LooseMat, parent);
            go.transform.SetPositionAndRotation(pos, rot);
            go.transform.localScale = Vector3.one * scale;
            return go;
        }

        public static GameObject Object(string name, Mesh mesh, Material mat, Transform parent)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go;
        }

        /// <summary>Malha pequena feita de quadriláteros, para o que o evento liga, some ou estica.</summary>
        public class Quads
        {
            private readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            private readonly List<Vector2> uv = new List<Vector2>();
            private readonly List<Color> c = new List<Color>();
            private readonly List<int> t = new List<int>();

            /// <summary>a = baixo-esq, b = cima-esq, c = cima-dir, d = baixo-dir, visto de frente.</summary>
            public void Add(Vector3 a, Vector3 b, Vector3 c2, Vector3 d, Rect r, Color col)
            {
                int s = v.Count;
                Vector3 no = Vector3.Cross(b - a, d - a).normalized;
                v.Add(a); v.Add(b); v.Add(c2); v.Add(d);
                uv.Add(new Vector2(r.xMin, r.yMin)); uv.Add(new Vector2(r.xMin, r.yMax)); uv.Add(new Vector2(r.xMax, r.yMax)); uv.Add(new Vector2(r.xMax, r.yMin));
                for (int i = 0; i < 4; i++) { n.Add(no); c.Add(col); }
                t.Add(s); t.Add(s + 1); t.Add(s + 2); t.Add(s); t.Add(s + 2); t.Add(s + 3);
            }

            public void Both(Vector3 a, Vector3 b, Vector3 c2, Vector3 d, Rect r, Color col) { Add(a, b, c2, d, r, col); Add(d, c2, b, a, r, col); }

            public Mesh Save(string mapId, string name)
            {
                Mesh m = new Mesh();
                m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetColors(c); m.SetTriangles(t, 0);
                m.RecalculateBounds();
                return MapAssets.SaveMesh(m, mapId, name);
            }
        }
    }
}
