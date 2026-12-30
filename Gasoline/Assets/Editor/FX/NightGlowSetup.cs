using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Gasoline.FX;
using Gasoline.Track;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Acende o Neon Touge: acha letreiros, vitrines, placas de curva e postes nas malhas prontas da
    /// cidade (pelo pedaço do atlas que cada face usa), cria um halo para cada um e assa ao longo da
    /// pista a luz que os carros recebem. O gerador chama no fim; o menu aplica na cena aberta sem
    /// gerar o mapa de novo. Pode rodar várias vezes.
    /// </summary>
    public static class NightGlowSetup
    {
        private const string RootName = "CITY GLOW";
        private const string MatPath = GasolineFXSetup.MatDir + "/NeonGlow.mat";
        private const float Reach = 48f;      // só o que está perto da pista ganha halo

        internal class Sign { public Vector3 c, n, x, y; public float w, h; public Color col; public bool point, lamp; public float road; }
        internal class Buf
        {
            public List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            public List<Color> c = new List<Color>(); public List<Vector2> uv = new List<Vector2>();
            public List<Vector4> d = new List<Vector4>(); public List<int> t = new List<int>();
        }

        [MenuItem("Gasoline/FX/Acender letreiros (Neon Touge aberto)", false, 102)]
        public static void InstallInOpenScene()
        {
            TrackDefinition track = Object.FindFirstObjectByType<TrackDefinition>();
            if (track == null || track.trackId != "neontouge") { Debug.LogError("[Glow] Abra a cena GS_Map_04_NeonTouge antes."); return; }
            Debug.Log(Install(track.transform.root));
            EditorSceneManager.MarkSceneDirty(track.gameObject.scene);
        }

        public static string Install(Transform root)
        {
            Transform old = root.Find(RootName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            Transform oldTower = null;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) if (t.name == "TowerGlow") oldTower = t;
            if (oldTower != null) Object.DestroyImmediate(oldTower.gameObject);

            TrackDefinition track = root.GetComponentInChildren<TrackDefinition>(true);
            List<Vector3> pts = new List<Vector3>(), rights = new List<Vector3>();
            Resample(track.nodes, true, pts, rights);
            foreach (TrackBranch b in track.branches) Resample(new List<TrackNode>(b.nodes), false, pts, rights);

            GameObject go = new GameObject(RootName);
            go.transform.SetParent(root, false);
            CityGlow glow = go.AddComponent<CityGlow>();
            Material mat = GlowMaterial();
            Color[] atlas = ReadAtlas();

            List<Sign> all = new List<Sign>();
            int cards = 0, meshes = 0;
            foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                MeshRenderer r = mf.GetComponent<MeshRenderer>();
                if (r == null || mf.sharedMesh == null || r.sharedMaterial == null) continue;
                bool tower = r.sharedMaterial.name == "TK_NeonLoose" && mf.name == "SignTower";
                if (!tower && (r.sharedMaterial.name != "TK_Neon" || !mf.name.StartsWith("City_"))) continue;
                List<Sign> signs = Find(mf, atlas, pts);
                if (signs.Count == 0) continue;
                if (!tower) all.AddRange(signs);
                Buf b = new Buf();
                Matrix4x4 toLocal = tower ? mf.transform.worldToLocalMatrix : Matrix4x4.identity;
                foreach (Sign s in signs) cards += Card(b, s, toLocal);
                Mesh m = new Mesh();
                m.indexFormat = b.v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                m.SetVertices(b.v); m.SetNormals(b.n); m.SetColors(b.c); m.SetUVs(0, b.uv); m.SetUVs(1, b.d); m.SetTriangles(b.t, 0);
                m.RecalculateBounds();
                Bounds bo = m.bounds; bo.Expand(12f); m.bounds = bo;   // o rastro sai da caixa original
                m = MapAssets.SaveMesh(m, track.trackId, tower ? "Glow_Tower" : "Glow_" + mf.name.Substring(5));
                GameObject g = new GameObject(tower ? "TowerGlow" : m.name);
                g.transform.SetParent(tower ? mf.transform : go.transform, false);
                g.AddComponent<MeshFilter>().sharedMesh = m;
                MeshRenderer gr = g.AddComponent<MeshRenderer>();
                gr.sharedMaterial = mat;
                gr.shadowCastingMode = ShadowCastingMode.Off;
                gr.receiveShadows = false;
                gr.lightProbeUsage = LightProbeUsage.Off;
                gr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                meshes++;
            }
            Bake(glow, all, pts, rights);
            PostFXQuality post = Object.FindFirstObjectByType<PostFXQuality>();
            if (post != null) GasolineFXSetup.UseNightLook(post);
            AssetDatabase.SaveAssets();
            return "[Glow] " + all.Count + " luzes, " + cards + " cartões em " + meshes + " malhas, " + pts.Count + " amostras na pista.";
        }

        internal static void Resample(List<TrackNode> nodes, bool closed, List<Vector3> pts, List<Vector3> rights)
        {
            float left = 0f;
            for (int i = 0; i < nodes.Count - (closed ? 0 : 1); i++)
            {
                TrackNode a = nodes[i], b = nodes[(i + 1) % nodes.Count];
                float len = Vector3.Distance(a.position, b.position);
                for (; left < len; left += 4f)
                {
                    pts.Add(Vector3.Lerp(a.position, b.position, left / len));
                    Vector3 r = Vector3.Slerp(a.Right, b.Right, left / len); r.y = 0f;
                    rights.Add(r.normalized);
                }
                left -= len;
            }
        }

        internal static Material GlowMaterial()
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
            if (m == null) { m = new Material(Shader.Find("Gasoline/NeonGlow")); AssetDatabase.CreateAsset(m, MatPath); }
            return m;
        }

        private const int A = 512;
        private static Color[] ReadAtlas()
        {
            Texture2D atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(TokyoBatcher.ArtDir + "TokyoAtlas.png");
            RenderTexture rt = RenderTexture.GetTemporary(A, A, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            Graphics.Blit(atlas, rt);
            RenderTexture old = RenderTexture.active;
            RenderTexture.active = rt;
            Texture2D t = new Texture2D(A, A, TextureFormat.RGBA32, false, true);
            t.ReadPixels(new Rect(0, 0, A, A), 0, 0);
            RenderTexture.active = old;
            RenderTexture.ReleaseTemporary(rt);
            Color[] c = t.GetPixels();
            Object.DestroyImmediate(t);
            return c;
        }

        // ------------------------------------------------------------------

        /// <summary>Cada face do kit é uma ilha de vértices. As que usam neon do atlas viram luz.</summary>
        private static List<Sign> Find(MeshFilter mf, Color[] atlas, List<Vector3> road)
        {
            Mesh m = mf.sharedMesh;
            Vector3[] v = m.vertices; Vector2[] uv = m.uv; int[] t = m.triangles;
            int[] p = new int[v.Length];
            for (int i = 0; i < p.Length; i++) p[i] = i;
            for (int i = 0; i < t.Length; i += 3) { Join(p, t[i], t[i + 1]); Join(p, t[i], t[i + 2]); }
            Dictionary<int, List<int>> tris = new Dictionary<int, List<int>>();
            for (int i = 0; i < t.Length; i += 3)
            {
                int k = Root(p, t[i]);
                List<int> l;
                if (!tris.TryGetValue(k, out l)) tris[k] = l = new List<int>();
                l.Add(t[i]); l.Add(t[i + 1]); l.Add(t[i + 2]);
            }

            List<Sign> big = new List<Sign>(), lamps = new List<Sign>();
            Dictionary<Vector3Int, Sign> small = new Dictionary<Vector3Int, Sign>();
            Matrix4x4 w = mf.transform.localToWorldMatrix;
            foreach (List<int> l in tris.Values)
            {
                Vector2 lo = uv[l[0]], hi = lo;
                Vector3 c = Vector3.zero;
                foreach (int i in l) { lo = Vector2.Min(lo, uv[i]); hi = Vector2.Max(hi, uv[i]); c += v[i]; }
                float top = (1f - hi.y) * 2048f;
                if (top < 525f) continue;                                   // janelas: já são luz bastante
                Color col;
                if (!Neon(atlas, lo, hi, out col)) continue;
                c = w.MultiplyPoint3x4(c / l.Count);
                float d = Distance(road, c);
                if (d > Reach) continue;

                Vector3 n = Vector3.Cross(w.MultiplyVector(v[l[1]] - v[l[0]]), w.MultiplyVector(v[l[2]] - v[l[0]])).normalized;
                if (n.y < -0.8f && c.y > 4f && d < 20f)                     // fundo aceso de poste: facho até o chão
                    lamps.Add(new Sign { c = c, n = Vector3.down, x = Vector3.right, y = Vector3.forward, col = col, lamp = true, point = true, road = d });
                if (Mathf.Abs(n.y) > 0.8f) continue;                        // topo e fundo de caixa
                Vector3 x = Vector3.Cross(Vector3.up, n).normalized, y = Vector3.Cross(n, x);
                float x0 = 1e9f, x1 = -1e9f, y0 = 1e9f, y1 = -1e9f;
                foreach (int i in l)
                {
                    Vector3 q = w.MultiplyPoint3x4(v[i]) - c;
                    float a = Vector3.Dot(q, x), b = Vector3.Dot(q, y);
                    x0 = Mathf.Min(x0, a); x1 = Mathf.Max(x1, a); y0 = Mathf.Min(y0, b); y1 = Mathf.Max(y1, b);
                }
                Sign s = new Sign { n = n, x = x, y = y, w = x1 - x0, h = y1 - y0, col = col, road = d };
                s.c = c + x * (x0 + x1) * 0.5f + y * (y0 + y1) * 0.5f;
                if (Mathf.Max(s.w, s.h) < 0.25f) continue;
                if (s.w * s.h > 1.6f) { big.Add(s); continue; }

                // miudeza (lanterna, luminária, filete): junta por vizinhança num ponto só
                Vector3Int cell = Vector3Int.RoundToInt(s.c / 3f);
                Sign o;
                if (!small.TryGetValue(cell, out o)) { s.point = true; small[cell] = s; }
                else { o.c = Vector3.Lerp(o.c, s.c, 0.3f); o.w = Mathf.Max(o.w, s.w); o.h = Mathf.Max(o.h, s.h); }
            }
            big.AddRange(small.Values);
            big.AddRange(lamps);
            return big;
        }

        private static int Root(int[] p, int i) { while (p[i] != i) i = p[i] = p[p[i]]; return i; }
        private static void Join(int[] p, int a, int b) { a = Root(p, a); b = Root(p, b); if (a != b) p[b] = a; }

        private static float Distance(List<Vector3> road, Vector3 p)
        {
            float best = float.MaxValue;
            for (int i = 0; i < road.Count; i++)
            {
                Vector3 d = road[i] - p; d.y *= 0.5f;
                best = Mathf.Min(best, d.sqrMagnitude);
            }
            return Mathf.Sqrt(best);
        }

        /// <summary>Cor média do que brilha naquele pedaço do atlas, puxada para a cor pura.</summary>
        private static bool Neon(Color[] atlas, Vector2 lo, Vector2 hi, out Color col)
        {
            Vector3 sum = Vector3.zero; float w = 0f; int count = 0;
            const int N = 7;
            for (int a = 0; a < N; a++)
                for (int b = 0; b < N; b++)
                {
                    float u = Mathf.Lerp(lo.x, hi.x, (a + 0.5f) / N), v = Mathf.Lerp(lo.y, hi.y, (b + 0.5f) / N);
                    Color c = atlas[Mathf.Clamp((int)(v * A), 0, A - 1) * A + Mathf.Clamp((int)(u * A), 0, A - 1)];
                    float max = Mathf.Max(c.r, Mathf.Max(c.g, c.b)), min = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
                    float k = c.a * (0.15f + max - min);   // o branco das letras pesa pouco: quem dá a cor é o tubo
                    sum += new Vector3(c.r, c.g, c.b) * k; w += k; if (c.a > 0.4f) count++;
                }
            col = Color.black;
            if (count < 4 || w < 0.2f) return false;
            sum /= w;
            float m = Mathf.Max(sum.x, Mathf.Max(sum.y, sum.z)), g = (sum.x + sum.y + sum.z) / 3f;
            sum = Vector3.Max(Vector3.zero, new Vector3(g, g, g) + (sum - new Vector3(g, g, g)) * 1.35f) / Mathf.Max(m, 0.2f);
            col = new Color(Mathf.Min(sum.x, 1f), Mathf.Min(sum.y, 1f), Mathf.Min(sum.z, 1f), 1f);
            return true;
        }

        // ------------------------------------------------------------------

        internal static int Card(Buf b, Sign s, Matrix4x4 local)
        {
            int cards = 0;
            if (s.lamp)
            {
                Beam(b, local, s.c, Vector3.down, 0.45f, 3.4f, 8.6f, s.col);
                return 1;
            }
            // letreiro grande derrama luz para a rua, em diagonal
            if (!s.point && s.w * s.h > 3f && s.road < 30f && local.isIdentity)   // a torre cai: sem facho
            {
                float hw = s.w * 0.5f;
                Beam(b, local, s.c - s.y * s.h * 0.3f, (s.n * 0.6f + Vector3.down * 0.8f).normalized,
                    hw * 0.85f, hw * 1.15f + 1.4f, Mathf.Clamp(4f + s.h * 0.7f, 5f, 10f), s.col * 0.6f);
                cards++;
            }
            if (!s.point)
            {
                float margin = Mathf.Clamp(0.9f + Mathf.Min(s.w, s.h) * 0.45f, 1f, 3.2f);
                float hw = s.w * 0.5f + margin, hh = s.h * 0.5f + margin;
                float power = Mathf.Clamp(0.6f + 0.4f * Mathf.InverseLerp(48f, 14f, s.road), 0f, 1f);
                Add(b, local, s, s.c + s.n * 0.3f, hw, hh, new Vector4(0f, 0f, s.w * 0.5f / hw, s.h * 0.5f / hh), s.col * power, true);
                cards++;
            }
            // só o que passa perto do carro vira rastro
            if (s.road < 27f && s.c.y > 0.5f)
            {
                float rad = s.point ? 0.55f : Mathf.Clamp(Mathf.Min(s.w, s.h) * 0.4f, 0.4f, 0.85f);
                Vector3 at = s.c + s.n * 0.4f - s.y * (s.point ? 0f : Mathf.Max(0f, s.h * 0.5f - rad));
                Add(b, local, s, at, rad, rad, new Vector4(rad, 1f, 0f, 0f), s.col, false);
                cards++;
            }
            return cards;
        }

        /// <summary>Facho de luz no ar (tipo 2 do shader NeonGlow).</summary>
        internal static void Beam(Buf b, Matrix4x4 local, Vector3 from, Vector3 axis, float r0, float r1, float length, Color col)
        {
            int k = b.v.Count;
            col.a = 1f;
            for (int i = 0; i < 4; i++)
            {
                b.v.Add(local.MultiplyPoint3x4(from));
                b.n.Add(local.MultiplyVector(axis).normalized);
                b.c.Add(col);
                b.uv.Add(new Vector2(i == 0 || i == 3 ? -1f : 1f, i < 2 ? -1f : 1f));
                b.d.Add(new Vector4(r1, 2f, r0, length));
            }
            b.t.Add(k); b.t.Add(k + 1); b.t.Add(k + 2); b.t.Add(k); b.t.Add(k + 2); b.t.Add(k + 3);
        }

        private static void Add(Buf b, Matrix4x4 local, Sign s, Vector3 c, float hw, float hh, Vector4 d, Color col, bool plane)
        {
            int k = b.v.Count;
            col.a = 1f;
            for (int i = 0; i < 4; i++)
            {
                float x = i == 0 || i == 3 ? -1f : 1f, y = i < 2 ? -1f : 1f;
                Vector3 p = plane ? c + s.x * x * hw + s.y * y * hh : c;
                b.v.Add(local.MultiplyPoint3x4(p));
                b.n.Add(local.MultiplyVector(s.n).normalized);
                b.c.Add(col); b.uv.Add(new Vector2(x, y)); b.d.Add(d);
            }
            b.t.Add(k); b.t.Add(k + 1); b.t.Add(k + 2); b.t.Add(k); b.t.Add(k + 2); b.t.Add(k + 3);
        }

        /// <summary>Luz que chega ao carro a cada 4 m de pista, separada por lado.</summary>
        internal static void Bake(CityGlow glow, List<Sign> signs, List<Vector3> pts, List<Vector3> rights)
        {
            int n = pts.Count;
            glow.points = pts.ToArray(); glow.rights = rights.ToArray();
            glow.left = new Color[n]; glow.right = new Color[n]; glow.up = new Color[n];
            for (int i = 0; i < n; i++)
            {
                Vector3 l = Vector3.zero, r = Vector3.zero, u = Vector3.zero;
                foreach (Sign s in signs)
                {
                    if (s.lamp) continue;   // as faces laterais da luminária já entram na conta
                    Vector3 d = s.c - pts[i];
                    float dist = d.magnitude;
                    if (dist > 30f || Mathf.Abs(d.y) > 14f) continue;
                    float k = 1f - dist / 30f;
                    k *= k * Mathf.Clamp(s.w * s.h / 9f, 0.12f, 1.2f);
                    Vector3 c = new Vector3(s.col.r, s.col.g, s.col.b) * k;
                    float side = Vector3.Dot(d.normalized, rights[i]);
                    l += c * Mathf.Clamp01(-side); r += c * Mathf.Clamp01(side);
                    if (d.y > 3f) u += c * (d.y / dist) * 2f;
                }
                glow.left[i] = Soft(l * 1.5f); glow.right[i] = Soft(r * 1.5f); glow.up[i] = Soft(u + (l + r) * 0.25f);
            }
            EditorUtility.SetDirty(glow);
        }

        private static Color Soft(Vector3 v)
        {
            float m = Mathf.Max(v.x, Mathf.Max(v.y, v.z));
            if (m > 1f) v /= m;
            return new Color(v.x, v.y, v.z, 1f);
        }
    }
}
