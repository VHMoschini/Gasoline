using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;
using Gasoline.Proposals;

namespace Gasoline.EditorTools
{
    /// <summary>Luz e câmera dos mapas novos: lente suja contra o sol, fachos no ar e um acabamento de cor só deste mapa.</summary>
    public static class NovosLight
    {
        public struct Beam { public Vector3 foot, axis; public float length, width, phase; }
        private const string Mats = "Assets/Generated/Maps/Materials/";

        public static void Beams(NovosKit k, List<Beam> all, Color color, float power, float speed, float reach)
        {
            List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); List<Vector2> a = new List<Vector2>(), b = new List<Vector2>(); List<int> t = new List<int>();
            foreach (Beam e in all)
            {
                int o = v.Count;
                foreach (float y in new[] { 0f, 1f }) foreach (float x in new[] { -1f, 1f }) { v.Add(e.foot + e.axis * e.length * y); n.Add(e.axis); a.Add(new Vector2(x, y)); b.Add(new Vector2(e.width, e.phase)); }
                foreach (int i in new[] { 0, 2, 3, 0, 3, 1 }) t.Add(o + i);
            }
            Mesh m = new Mesh(); m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, a); m.SetUVs(1, b); m.SetTriangles(t, 0); m.RecalculateBounds(); Bounds g = m.bounds; g.Expand(12f); m.bounds = g;
            Material mat = ToyBatcher.Mat(Mats, "NV_" + k.id + "_Beam", "Gasoline/LightBeam"); mat.SetColor("_Color", color); mat.SetFloat("_Power", power); mat.SetFloat("_Speed", speed); mat.SetFloat("_Reach", reach);
            GameObject go = ToyBatcher.Renderer("Beams", MapAssets.SaveMesh(m, k.id, "Beams"), mat, k.root); GameObjectUtility.SetStaticEditorFlags(go, 0);
        }

        /// <summary>Malha que cobre a tela em qualquer câmera (o shader ignora posição).</summary>
        public static GameObject Screen(NovosKit k, string name, Material mat)
        {
            Mesh m = new Mesh { vertices = new[] { new Vector3(-1f, -1f), new Vector3(-1f, 1f), new Vector3(1f, 1f), new Vector3(1f, -1f) }, triangles = new[] { 0, 1, 2, 0, 2, 3 } }; m.bounds = new Bounds(Vector3.zero, Vector3.one * 20000f);
            GameObject go = ToyBatcher.Renderer(name, MapAssets.SaveMesh(m, k.id, name), mat, k.root); GameObjectUtility.SetStaticEditorFlags(go, 0); return go;
        }

        /// <summary>Lente suja. Mede em cada nó da pista quanto do sol passa entre as peças do cenário.</summary>
        public static void Lens(NovosKit k, Color color, float rays, float glow, float dust)
        {
            Vector3 sun = -(Quaternion.Euler(k.ctx.blueprint.sunEuler) * Vector3.forward);
            Material mat = ToyBatcher.Mat(Mats, "NV_" + k.id + "_Lens", "Gasoline/SunLens"); mat.SetColor("_Color", color); mat.SetVector("_Sun", sun); mat.SetFloat("_Rays", rays); mat.SetFloat("_Glow", glow); mat.SetFloat("_Dust", dust);
            mat.SetTexture("_Dirt", ToyBake.Texture("Assets/Art/Novos/NV_Lens.png")); mat.SetTexture("_Noise", Paint.Noise());
            SunLens lens = Screen(k, "SunLens", mat).AddComponent<SunLens>();
            List<MeshCollider> own = new List<MeshCollider>();
            foreach (MeshFilter f in k.root.GetComponentsInChildren<MeshFilter>())
            {
                if (f.sharedMesh == null || f.name == "SunLens" || f.name == "Beams" || f.name == "Sea" || f.GetComponent<Collider>() != null) continue;
                MeshCollider mc = f.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = f.sharedMesh; own.Add(mc);
            }
            Physics.SyncTransforms();
            HashSet<Collider> set = new HashSet<Collider>(own); int n = k.ctx.NodeCount; lens.nodes = new Vector3[n]; lens.seen = new float[n]; float sum = 0f;
            for (int i = 0; i < n; i++)
            {
                lens.nodes[i] = k.ctx.NodePos(i) + Vector3.up * 3f; int clear = 0;
                for (int j = 0; j < 9; j++)
                {
                    Vector3 o = k.ctx.SidePoint(i, (j % 3 - 1) * 5f) + Vector3.up * (2.5f + j / 3 * 1.5f); bool hit = false;
                    foreach (RaycastHit h in Physics.RaycastAll(o, sun, 700f)) if (set.Contains(h.collider)) { hit = true; break; }
                    if (!hit) clear++;
                }
                lens.seen[i] = clear / 9f; sum += clear / 9f;
            }
            foreach (MeshCollider mc in own) Object.DestroyImmediate(mc);
            Debug.Log("[Novos] " + k.id + ": sol visível em " + (sum / n * 100f).ToString("0") + "% da pista");
        }

        /// <summary>Cor de filme só deste mapa: um volume por cima do perfil comum (que os outros mapas usam).</summary>
        public static PostProcessProfile Grade(NovosKit k, float temperature, float saturation, float contrast, float bloomFrom, float tint = 0f)
        {
            string path = "Assets/Generated/Maps/Materials/NV_" + k.id + "_Post.asset";
            PostProcessProfile p = AssetDatabase.LoadAssetAtPath<PostProcessProfile>(path);
            if (p == null) { p = ScriptableObject.CreateInstance<PostProcessProfile>(); AssetDatabase.CreateAsset(p, path); }
            ColorGrading g = Get<ColorGrading>(p); g.temperature.Override(temperature); g.tint.Override(tint); g.saturation.Override(saturation); g.contrast.Override(contrast);
            Bloom b = Get<Bloom>(p); b.threshold.Override(bloomFrom);
            EditorUtility.SetDirty(p);
            GameObject go = new GameObject("MapGrade"); go.transform.SetParent(k.root, false);
            PostProcessVolume vol = go.AddComponent<PostProcessVolume>(); vol.isGlobal = true; vol.priority = 1f; vol.sharedProfile = p; return p;
        }

        public static T Get<T>(PostProcessProfile p) where T : PostProcessEffectSettings
        {
            T s; if (p.TryGetSettings(out s)) return s;
            s = p.AddSettings<T>(); s.name = typeof(T).Name; s.enabled.Override(true); AssetDatabase.AddObjectToAsset(s, p); return s;
        }
    }
}
