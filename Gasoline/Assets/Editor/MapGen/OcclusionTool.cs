using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Gasoline.Track;
using Object = UnityEngine.Object;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Occlusion culling das fases. Só tampa a visão o que é opaco, parado e não pertence a nenhum script
    /// (evento, andar que some, peça móvel); o resto continua podendo ser escondido, nunca escondendo.
    /// Unity -batchmode -quit -projectPath . -executeMethod Gasoline.EditorTools.OcclusionTool.Batch -scenes GS_Map_10_SaoPaulo:45,GS_Map_04_NeonTouge
    /// O número é o tamanho em metros em que os blocos do cenário são divididos; sem ele, só o occlusion.
    /// Rodar sempre numa cena recém-gerada: gerar o mapa de novo apaga os dois. Conferir depois com o OcclusionProbe.
    /// </summary>
    public static class OcclusionTool
    {
        private const StaticEditorFlags Hides = StaticEditorFlags.OccluderStatic, Hidden = StaticEditorFlags.OccludeeStatic;

        private static string Arg(string name, string other)
        {
            string[] a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, name);
            return i >= 0 ? a[i + 1] : other;
        }

        public static void Batch()
        {
            foreach (string entry in Arg("-scenes", "").Split(','))
            {
                string s = entry.Split(':')[0];
                var scene = EditorSceneManager.OpenScene("Assets/Scenes/" + s + ".unity");
                float cell = float.Parse(entry.Contains(":") ? entry.Split(':')[1] : "0", System.Globalization.CultureInfo.InvariantCulture);
                string cut = cell > 0f ? Split(cell, s) : "";
                string flags = cut + Flag();
                System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew();
                StaticOcclusionCulling.smallestOccluder = 6f; StaticOcclusionCulling.smallestHole = 0.5f; StaticOcclusionCulling.backfaceThreshold = 100f;
                bool ok = StaticOcclusionCulling.Compute();
                EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
                Debug.Log("[Occ] " + s + " ok " + ok + " " + (int)w.Elapsed.TotalSeconds + " s, dados " + StaticOcclusionCulling.umbraDataSize / 1024 + " KB; " + flags);
                Measure(s);
            }
        }

        /// <summary>Tudo que algum script segura: evento, andar que some, peça móvel.</summary>
        private static HashSet<Transform> Owned()
        {
            HashSet<Transform> owned = new HashSet<Transform>();
            foreach (MonoBehaviour b in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (b == null || b is SeenMark) continue;
                SerializedProperty p = new SerializedObject(b).GetIterator();
                while (p.Next(true))
                {
                    if (p.propertyType != SerializedPropertyType.ObjectReference || p.propertyPath.StartsWith("m_GameObject")) continue;
                    Object o = p.objectReferenceValue;
                    if (o is GameObject g) owned.Add(g.transform); else if (o is Component c && c != null) owned.Add(c.transform);
                }
                if (b.GetComponent<TrackDefinition>() == null) owned.Add(b.transform);
            }
            return owned;
        }

        private static bool IsOwned(Transform r, HashSet<Transform> owned)
        {
            for (Transform t = r; t != null; t = t.parent) if (owned.Contains(t) && t.GetComponentsInChildren<MeshRenderer>(true).Length < 40) return true;
            return false;
        }

        /// <summary>Divide os blocos grandes do cenário em quadrados de cell metros: pedaço fora da tela ou tampado deixa de ser desenhado.</summary>
        private static string Split(float cell, string scene)
        {
            HashSet<Transform> owned = Owned(); int from = 0, to = 0;
            string dir = "Assets/Generated/Blocos/" + scene;
            AssetDatabase.DeleteAsset(dir); MapAssets.EnsureFolder(dir);
            foreach (MeshFilter f in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                Mesh m = f.sharedMesh; MeshRenderer r = f.GetComponent<MeshRenderer>();
                if (m == null || r == null || !r.enabled || m.subMeshCount != 1 || m.GetIndexCount(0) < 6000 || PrefabUtility.IsPartOfPrefabInstance(f)) continue;
                if ((GameObjectUtility.GetStaticEditorFlags(f.gameObject) & StaticEditorFlags.BatchingStatic) == 0 || IsOwned(f.transform, owned) || f.GetComponents<Component>().Length != 3 || f.transform.childCount > 0) continue;
                if (Mathf.Max(r.bounds.size.x, r.bounds.size.z) < cell * 1.4f) continue;
                Vector3[] v = m.vertices, n = m.normals; Vector4[] g = m.tangents; Color[] c = m.colors; int[] t = m.triangles;
                List<Vector4>[] uv = new List<Vector4>[4]; int[] dim = new int[4];
                for (int k = 0; k < 4; k++)
                {
                    uv[k] = new List<Vector4>(); m.GetUVs(k, uv[k]);
                    dim[k] = m.GetVertexAttributeDimension((UnityEngine.Rendering.VertexAttribute)((int)UnityEngine.Rendering.VertexAttribute.TexCoord0 + k));
                }
                Dictionary<Vector2Int, List<int>> parts = new Dictionary<Vector2Int, List<int>>();
                for (int i = 0; i < t.Length; i += 3)
                {
                    Vector3 mid = f.transform.TransformPoint((v[t[i]] + v[t[i + 1]] + v[t[i + 2]]) / 3f);
                    Vector2Int key = new Vector2Int(Mathf.FloorToInt(mid.x / cell), Mathf.FloorToInt(mid.z / cell));
                    if (!parts.TryGetValue(key, out List<int> l)) parts[key] = l = new List<int>();
                    l.Add(t[i]); l.Add(t[i + 1]); l.Add(t[i + 2]);
                }
                if (parts.Count < 2) continue;
                int at = 0; string path = dir + "/" + f.name + "_" + from++ + ".asset";
                foreach (List<int> l in parts.Values)
                {
                    Dictionary<int, int> map = new Dictionary<int, int>(); List<int> old = new List<int>(), tri = new List<int>(l.Count);
                    foreach (int i in l) { if (!map.TryGetValue(i, out int j)) { map[i] = j = old.Count; old.Add(i); } tri.Add(j); }
                    Mesh q = new Mesh { name = f.name + "_" + at };
                    if (old.Count > 65535) q.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                    q.SetVertices(old.ConvertAll(i => v[i])); if (n.Length > 0) q.SetNormals(old.ConvertAll(i => n[i])); if (g.Length > 0) q.SetTangents(old.ConvertAll(i => g[i])); if (c.Length > 0) q.SetColors(old.ConvertAll(i => c[i]));
                    for (int k = 0; k < 4; k++)
                    {
                        if (uv[k].Count == 0) continue;
                        if (dim[k] == 2) q.SetUVs(k, old.ConvertAll(i => (Vector2)uv[k][i])); else if (dim[k] == 3) q.SetUVs(k, old.ConvertAll(i => (Vector3)uv[k][i])); else q.SetUVs(k, old.ConvertAll(i => uv[k][i]));
                    }
                    q.SetTriangles(tri, 0); q.RecalculateBounds();
                    if (at == 0) AssetDatabase.CreateAsset(q, path); else AssetDatabase.AddObjectToAsset(q, path);
                    GameObject o = Object.Instantiate(f.gameObject, f.transform.parent); o.name = q.name; o.GetComponent<MeshFilter>().sharedMesh = q;
                    GameObjectUtility.SetStaticEditorFlags(o, GameObjectUtility.GetStaticEditorFlags(f.gameObject));
                    at++; to++;
                }
                Object.DestroyImmediate(f.gameObject);
            }
            AssetDatabase.SaveAssets();
            return "blocos " + from + " -> " + to + "; ";
        }

        private static string Flag()
        {
            HashSet<Transform> owned = Owned();
            int hides = 0, hidden = 0; List<string> kept = new List<string>(), refused = new List<string>();
            foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                StaticEditorFlags f = GameObjectUtility.GetStaticEditorFlags(r.gameObject), want = f & ~(Hides | Hidden);
                bool still = (f & StaticEditorFlags.BatchingStatic) != 0, mine = IsOwned(r.transform, owned);
                bool solid = r.enabled && r.gameObject.activeInHierarchy && r.sharedMaterials.All(m => m != null && m.renderQueue < 2450 && !(m.HasProperty("_Cutoff") && m.IsKeywordEnabled("_ALPHATEST_ON")));
                if (still && !mine)
                {
                    want |= Hidden; hidden++;
                    Vector3 z = r.bounds.size;
                    if (solid && Mathf.Max(z.x, z.z) > 6f && z.y > 1.5f) { want |= Hides; hides++; kept.Add(r.name); }
                }
                if (still && (want & Hides) == 0) refused.Add(r.name + (mine ? "*" : "") + (solid ? "" : "~"));
                if (want != f) GameObjectUtility.SetStaticEditorFlags(r.gameObject, want);
            }
            return "tampam " + hides + ", escondíveis " + hidden + "\n  TAMPAM " + string.Join(" ", kept.Distinct()) + "\n  NAO " + string.Join(" ", refused.Distinct());
        }

        private static void Measure(string name)
        {
            foreach (MeshFilter m in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                if (m.sharedMesh == null || m.GetComponent<MeshRenderer>() == null) continue;
                SeenMark k = m.gameObject.AddComponent<SeenMark>(); for (int s = 0; s < m.sharedMesh.subMeshCount; s++) k.n += (int)(m.sharedMesh.GetIndexCount(s) / 3);
            }
            TrackDefinition t = Object.FindFirstObjectByType<TrackDefinition>(); Camera main = Camera.main;
            t.RebuildActivePath();
            GameObject g = new GameObject("tmp"); Camera c = g.AddComponent<Camera>(); c.farClipPlane = main.farClipPlane; c.nearClipPlane = 0.3f; c.fieldOfView = 68f; c.clearFlags = main.clearFlags; c.backgroundColor = main.backgroundColor; c.cullingMask = main.cullingMask; c.enabled = false;
            RenderTexture rt = new RenderTexture(640, 288, 24); c.targetTexture = rt; SeenMark.cam = c;
            Texture2D tex = new Texture2D(640, 288, TextureFormat.RGB24, false);
            long[] sum = new long[2], top = new long[2]; int[] calls = new int[2]; int n = 0, bad = 0; float next = 0f; StringBuilder where = new StringBuilder();
            string shots = Arg("-shots", "");
            for (int i = 0; i < t.ActiveNodeCount; i++)
            {
                TrackNode node = t.GetActiveNode(i); if (node.distance < next) continue; next = node.distance + 25f;
                g.transform.position = node.position - node.forward * 9f + Vector3.up * 4.5f; g.transform.rotation = Quaternion.LookRotation(node.forward + Vector3.down * 0.12f);
                Color32[][] px = new Color32[2][]; byte[][] png = new byte[2][];
                for (int on = 0; on < 2; on++)
                {
                    c.useOcclusionCulling = on == 1; SeenMark.tris = 0; SeenMark.count = 0; c.Render();
                    sum[on] += SeenMark.tris; top[on] = Math.Max(top[on], SeenMark.tris); calls[on] += SeenMark.count;
                    RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 640, 288), 0, 0); px[on] = tex.GetPixels32(); png[on] = tex.EncodeToPNG();
                }
                int diff = 0; for (int k = 0; k < px[0].Length; k++) if (Mathf.Abs(px[0][k].r - px[1][k].r) + Mathf.Abs(px[0][k].g - px[1][k].g) + Mathf.Abs(px[0][k].b - px[1][k].b) > 24) diff++;
                n++; if (diff > 20) { bad++; where.Append(" " + (int)node.distance + "m:" + diff); if (shots != "" && bad <= 6) { File.WriteAllBytes(shots + "/" + name + "_" + (int)node.distance + "_sem.png", png[0]); File.WriteAllBytes(shots + "/" + name + "_" + (int)node.distance + "_com.png", png[1]); } }
            }
            Debug.Log("[Occ] " + name + " MEDIDA pontos " + n + "; triângulos média " + sum[0] / n / 1000 + "k -> " + sum[1] / n / 1000 + "k; pico " + top[0] / 1000 + "k -> " + top[1] / 1000 + "k; malhas " + calls[0] / n + " -> " + calls[1] / n + "; fotos diferentes " + bad + where);
        }
    }
}
