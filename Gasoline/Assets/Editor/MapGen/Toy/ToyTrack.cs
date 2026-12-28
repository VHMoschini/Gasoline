using System.Collections.Generic;
using UnityEngine;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Visual da pista dos mapas com kit: fita de asfalto com zebra e muro com espessura, numa textura só
    /// (0-0,5 pista; 0,5-0,75 muro; 0,75-0,875 zebra; 0,875-1 madeira; V repete a cada 12 m).
    /// A colisão continua sendo a do MapBuilder.
    /// </summary>
    public class ToyTrack
    {
        public const float Tile = 12f;
        private readonly MapBuildContext ctx;
        private readonly Material mat;
        public readonly List<GameObject> made = new List<GameObject>();

        public ToyTrack(MapBuildContext c, Material m) { ctx = c; mat = m; }

        /// <summary>Desliga o desenho original de pista e muro. Devolve as malhas de muro que estavam visíveis.</summary>
        public List<Mesh> HideOriginal(Transform root)
        {
            List<Mesh> walls = new List<Mesh>();
            foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                Material[] m = r.sharedMaterials;
                if (System.Array.IndexOf(m, ctx.wallMaterial) >= 0) { if (r.enabled && r.name.Contains("Walls")) walls.Add(r.GetComponent<MeshFilter>().sharedMesh); r.enabled = false; }
                else if (System.Array.IndexOf(m, ctx.roadMaterial) >= 0 || System.Array.IndexOf(m, ctx.shoulderMaterial) >= 0) r.enabled = false;
            }
            return walls;
        }

        public void Main(int parts, int sub, float skirt)
        {
            int n = ctx.NodeCount, last = ctx.blueprint.pointToPoint ? n - 1 : n;
            for (int k = 0; k < parts; k++)
            {
                List<Vector3> p = new List<Vector3>(), t = new List<Vector3>(); List<float> s = new List<float>();
                for (int i = k * last / parts; i <= (k + 1) * last / parts; i++) { p.Add(ctx.NodePos(i)); t.Add(ctx.NodeFwd(i)); s.Add(i * 6f); }
                Ribbon("RoadVisual_" + k, p, t, s, ctx.blueprint.roadWidth, sub, skirt, false, false);
            }
        }

        public void Ribbon(string name, List<Vector3> pts, List<Vector3> tans, List<float> dist, float width, int sub, float skirt, bool wood, bool under)
        {
            float half = width * 0.5f, sh = ctx.blueprint.shoulderWidth, drop = ctx.blueprint.shoulderDrop;
            List<float> lat = new List<float>(), us = new List<float>(); List<int> seam = new List<int>();
            System.Action<float, float> col = (x, u) => { lat.Add(x); us.Add(u); };
            float r0 = wood ? 0.878f : 0.002f, r1 = wood ? 0.997f : 0.498f;
            col(-half - sh, 0.99f); col(-half - sh, 0.88f); seam.Add(1);
            col(-half - sh, 0.755f); col(-half, 0.870f); seam.Add(3);
            int lanes = Mathf.Max(4, Mathf.RoundToInt(width / 2.2f));
            for (int i = 0; i <= lanes; i++) col(Mathf.Lerp(-half, half, i / (float)lanes), Mathf.Lerp(r0, r1, i / (float)lanes));
            seam.Add(lat.Count - 1);
            col(half, 0.870f); col(half + sh, 0.755f); seam.Add(lat.Count - 1);
            col(half + sh, 0.88f); col(half + sh, 0.99f);
            int cols = lat.Count;
            List<Vector3> v = new List<Vector3>(); List<Vector2> uv = new List<Vector2>(); List<int> t = new List<int>();
            for (int i = 0; i < pts.Count; i++)
                for (int k = 0; k < (i == pts.Count - 1 ? 1 : sub); k++)
                {
                    float f = k / (float)sub; int i1 = Mathf.Min(i + 1, pts.Count - 1);
                    Vector3 a = Vector3.Cross(Vector3.up, tans[i]).normalized, b = Vector3.Cross(Vector3.up, tans[i1]).normalized;
                    float s = Mathf.Lerp(dist[i], dist[i1], f);
                    for (int x = 0; x < cols; x++)
                    {
                        Vector3 p = Vector3.Lerp(pts[i] + a * lat[x], pts[i1] + b * lat[x], f);
                        if (Mathf.Abs(lat[x]) > half + 0.01f) p.y -= drop;
                        if (under) p.y -= UnderMain(p);
                        if (x == 0 || x == cols - 1) p.y -= skirt;
                        v.Add(p); uv.Add(new Vector2(us[x], s / Tile));
                    }
                }
            int rows = v.Count / cols;
            for (int i = 0; i < rows - 1; i++)
                for (int x = 0; x < cols - 1; x++)
                {
                    if (seam.Contains(x)) continue;
                    int a = i * cols + x, b = a + cols;
                    t.Add(a); t.Add(b); t.Add(b + 1); t.Add(a); t.Add(b + 1); t.Add(a + 1);
                }
            Save(name, v, uv, t);
        }

        /// <summary>O desvio cede alguns centímetros onde está por cima da pista principal: as duas fitas não brigam.</summary>
        private float UnderMain(Vector3 p)
        {
            float best = 9999f;
            for (int i = 0; i < ctx.NodeCount; i++)
            {
                Vector3 a = ctx.NodePos(i), b = ctx.NodePos(i + 1), ab = b - a;
                float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(0.01f, ab.sqrMagnitude)); Vector3 q = a + ab * t;
                if (Mathf.Abs(q.y - p.y) > 2f) continue;
                q.y = p.y; best = Mathf.Min(best, Vector3.Distance(p, q));
            }
            return 0.07f * Mathf.InverseLerp(ctx.HalfWidth + ctx.blueprint.shoulderWidth + 4f, ctx.HalfWidth + ctx.blueprint.shoulderWidth, best);
        }

        /// <summary>
        /// Muro com espessura a partir da malha de colisão (4 vértices por nó). profile = pontos (para fora, altura, u),
        /// do pé de dentro até o pé de fora; altura 1 = altura do muro.
        /// </summary>
        public void Walls(string name, Mesh source, float height, Vector3[] profile, int perPiece = 400, Material wall = null)
        {
            Vector3[] sv = source.vertices; int[] st = source.triangles; int nodes = sv.Length / 4;
            // quais segmentos existem, por lado
            HashSet<int>[] on = { new HashSet<int>(), new HashSet<int>() };
            for (int i = 0; i < st.Length; i += 6)
            {
                int lo = Mathf.Min(st[i], Mathf.Min(st[i + 1], st[i + 2])), hi = Mathf.Max(st[i], Mathf.Max(st[i + 1], st[i + 2]));
                bool wrap = hi / 4 - lo / 4 > 1;
                on[(st[i] % 4) / 2].Add(wrap ? hi / 4 : lo / 4);
            }
            int pl = profile.Length; bool twoFaces = (profile[pl - 3] - profile[pl - 2]).magnitude < 0.5f && profile[pl - 3].x == profile[pl - 2].x;
            for (int side = 0; side < 2; side++)
            {
                float sign = side == 0 ? -1f : 1f;
                for (int from = 0; from < nodes; from += perPiece)
                {
                    List<Vector3> v = new List<Vector3>(); List<Vector2> uv = new List<Vector2>(); List<int> t = new List<int>();
                    for (int i = from; i < Mathf.Min(nodes, from + perPiece); i++)
                    {
                        if (!on[side].Contains(i)) continue;
                        int j = (i + 1) % nodes;
                        const int cut = 3;
                        for (int c = 0; c < cut; c++)
                        {
                            int s = v.Count;
                            for (int e = 0; e < 2; e++)
                            {
                                float f = (c + e) / (float)cut;
                                Vector3 p = Vector3.Lerp(sv[i * 4 + side * 2], sv[j * 4 + side * 2], f);
                                Vector3 r = Vector3.Lerp(sv[i * 4 + 2] - sv[i * 4], sv[j * 4 + 2] - sv[j * 4], f); r.y = 0f; r = r.normalized * sign;
                                for (int k = 0; k < profile.Length; k++)
                                {
                                    // números legíveis dos dois lados: a face de fora e o muro da direita invertem o V
                                    Vector3 q = profile[k]; float dir = (side == 0 ? 1f : -1f) * (twoFaces && k >= pl - 2 ? -1f : 1f);
                                    v.Add(p + r * q.x + Vector3.up * (q.y * height)); uv.Add(new Vector2(q.z, dir * (i + f) * 6f / Tile));
                                }
                            }
                            int m = profile.Length;
                            for (int k = 0; k < m - 1; k++)
                            {
                                if ((profile[k] - profile[k + 1]).sqrMagnitude < 1e-6f || (Mathf.Abs(profile[k].x - profile[k + 1].x) < 1e-4f && Mathf.Abs(profile[k].y - profile[k + 1].y) < 1e-4f)) continue;
                                int a = s + k, b = s + m + k;
                                int[] w = side == 0 ? new[] { a, b + 1, b, a, a + 1, b + 1 } : new[] { a, b, b + 1, a, b + 1, a + 1 };
                                t.AddRange(w);
                            }
                        }
                    }
                    if (t.Count > 0) Save(name + "_" + side + "_" + from, v, uv, t, wall);
                }
            }
        }

        private void Save(string name, List<Vector3> v, List<Vector2> uv, List<int> t, Material own = null)
        {
            Mesh m = new Mesh();
            if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            Color32[] c = new Color32[v.Count]; for (int i = 0; i < c.Length; i++) c[i] = new Color32(255, 255, 255, 255);
            m.colors32 = c; m.RecalculateNormals(); m.RecalculateBounds();
            made.Add(ToyBatcher.Renderer(name, MapAssets.SaveMesh(m, ctx.blueprint.trackId, name), own ?? mat, ctx.trackRoot, true));
        }
    }
}
