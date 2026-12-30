using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Malha única da pista dos mapas novos: traçado principal, rotas e bocas de rota se encaixam sem sobra nem degrau.
    /// Toda faixa sabe a que distância um ponto está da sua linha (Lane.Off) e as malhas são cortadas exatamente nessa medida:
    /// na boca, a zebra e a mureta da principal param onde começa o asfalto da rota, e vice-versa. A rota copia a altura da
    /// principal enquanto as duas se tocam. Textura: 0-0,5 pista; 0,5-0,75 mureta; 0,75-0,875 zebra; 0,875-1 lateral; V a cada 12 m.
    /// </summary>
    public class RoadWeb
    {
        public const float Inner = 0.86f;                       // daqui para fora a principal cede o asfalto para a rota
        public const float GlueStart = 22.5f, GlueLength = 60f;  // iguais às de tracks5.py (cola): distância em que solta, e metros até soltar de todo
        public class Lane
        {
            public string name; public bool closed, main;
            public List<Vector3> pts, tans, right = new List<Vector3>(); public List<float> dist = new List<float>(), free = new List<float>();
            public float half, sh, drop;
            public float Edge { get { return half + sh; } }
            public int Segs { get { return closed ? pts.Count : pts.Count - 1; } }
            public int Next(int i) { return (i + 1) % pts.Count; }
            public Vector3 Flat(int i, float f, float lat) { int j = Next(i); return Vector3.Lerp(pts[i] + right[i] * lat, pts[j] + right[j] * lat, f); }
            public Vector3 Out(int i, float f) { return Vector3.Lerp(right[i], right[Next(i)], f).normalized; }
            public void Ready()
            {
                float s = 0f;
                for (int i = 0; i < pts.Count; i++)
                {
                    right.Add(Vector3.Cross(Vector3.up, tans[i]).normalized);
                    if (i > 0) s += main ? 6f : Vector3.Distance(pts[i], pts[i - 1]);
                    dist.Add(s);
                }
            }

            /// <summary>Distância lateral até a linha, com sinal; grande se está em outro andar. y = altura da linha ali.</summary>
            public float Off(Vector3 p, out float y, float floor = 4f)
            {
                float best = 9999f, sign = 1f; y = 0f;
                for (int i = 0; i < Segs; i++)
                {
                    Vector3 a = pts[i], b = pts[Next(i)]; float mx = p.x - (a.x + b.x) * 0.5f, mz = p.z - (a.z + b.z) * 0.5f;
                    if (mx * mx + mz * mz > 3600f) continue;
                    float f = Solve(i, p); int j = Next(i);
                    Vector3 c = Vector3.Lerp(a, b, f), r = Vector3.Lerp(right[i], right[j], f), d = p - c;
                    if (Mathf.Abs(d.y) > floor) continue;
                    d.y = 0f; float lat = (d.x * r.x + d.z * r.z) / (r.x * r.x + r.z * r.z), over = (d - r * lat).magnitude, all = Mathf.Sqrt(lat * lat + over * over);
                    if (all < best) { best = all; sign = lat < 0f ? -1f : 1f; y = c.y; }
                }
                return best * sign;
            }

            private float Solve(int i, Vector3 p)
            {
                // f em que o ponto cai exatamente na régua lateral do trecho
                int j = Next(i); float lo = 0f, hi = 1f;
                Func<float, float> side = f => { Vector3 c = Vector3.Lerp(pts[i], pts[j], f), r = Vector3.Lerp(right[i], right[j], f); return (p.x - c.x) * -r.z + (p.z - c.z) * r.x; };
                float s0 = side(0f), s1 = side(1f);
                if (s0 <= 0f) return 0f;
                if (s1 >= 0f) return 1f;
                for (int k = 0; k < 14; k++) { float m = (lo + hi) * 0.5f; if (side(m) > 0f) lo = m; else hi = m; }
                return (lo + hi) * 0.5f;
            }
        }

        /// <summary>Um pedaço contínuo de beirada. cut = a ponta foi cortada numa boca (e não emenda em outro pedaço).</summary>
        public struct Run { public Lane lane; public int i; public float f0, f1, side; public Vector3 a, b, ra, rb; public bool cutA, cutB; }

        private readonly MapBuildContext ctx;
        public readonly Lane main;
        public readonly List<Lane> side = new List<Lane>();
        public readonly List<GameObject> made = new List<GameObject>();
        public Vector3[] profile = { new Vector3(0f, -0.3f, 0f), new Vector3(0.05f, 0.25f, 0.2f), new Vector3(0.22f, 0.95f, 0.42f), new Vector3(0.68f, 0.95f, 0.58f), new Vector3(0.85f, 0.25f, 0.8f), new Vector3(0.9f, -0.4f, 1f) };

        public RoadWeb(MapBuildContext c)
        {
            ctx = c; MapBlueprint bp = c.blueprint;
            main = new Lane { name = "Main", main = true, closed = !bp.pointToPoint, pts = c.points, tans = c.tangents, half = c.HalfWidth, sh = bp.shoulderWidth, drop = bp.shoulderDrop }; main.Ready();
        }

        public Lane Add(string name, List<Vector3> pts, List<Vector3> tans, float width)
        {
            Lane l = new Lane { name = name, pts = pts, tans = tans, half = width * 0.5f, sh = main.sh, drop = main.drop };
            l.Ready();
            // a rota larga a altura da principal aos poucos, depois que as duas se separam em cada ponta
            int a = 0, b = pts.Count - 1; float y;
            while (a < b && Mathf.Abs(main.Off(pts[a], out y, 9999f)) < GlueStart) a++;
            while (b > a && Mathf.Abs(main.Off(pts[b], out y, 9999f)) < GlueStart) b--;
            bool tail = b < pts.Count - 1;
            for (int i = 0; i < pts.Count; i++) l.free.Add(Mathf.Min(Mathf.SmoothStep(0f, 1f, (l.dist[i] - l.dist[a]) / GlueLength), tail ? Mathf.SmoothStep(0f, 1f, (l.dist[b] - l.dist[i]) / GlueLength) : 1f));
            side.Add(l); return l;
        }

        // ---------- medidas ----------

        /// <summary>Quanto falta para entrar no asfalto da rota mais próxima (negativo = dentro).</summary>
        public float ToSide(Vector3 p)
        {
            float best = 9999f, y; foreach (Lane l in side) best = Mathf.Min(best, Mathf.Abs(l.Off(p, out y)) - l.half);
            return best;
        }

        public float ToMain(Vector3 p) { float y; return Mathf.Abs(main.Off(p, out y)) - main.half; }

        /// <summary>Beirada livre: positivo onde a mureta desta faixa existe.</summary>
        public float Free(Lane l, Vector3 p) { return l.main ? ToSide(p) - main.sh : ToMain(p) - main.sh; }

        /// <summary>Ponto da superfície pronta. A rota copia a principal enquanto encosta nela e se solta aos poucos.</summary>
        public Vector3 At(Lane l, int i, float f, float lat)
        {
            Vector3 p = l.Flat(i, f, lat); float own = l.drop * Mathf.Clamp01((Mathf.Abs(lat) - l.half) / l.sh);
            if (l.main) { p.y -= own; return p; }
            float y, w = Mathf.Lerp(l.free[i], l.free[i + 1], f);
            if (w >= 1f) { p.y -= own; return p; }
            float q = Mathf.Abs(main.Off(p, out y, 9999f));
            float to = y - main.drop * Mathf.Clamp01((q - main.half) / main.sh);
            
            // o que a linha da rota já subiu ou desceu em relação à principal vale para a largura toda (zero onde encostam)
            float at; main.Off(l.Flat(i, f, 0f), out at, 9999f);
            // longe da principal o ponto mais próximo pula de um trecho para outro (outra altura): ali a rota só segue a própria linha
            float near = Mathf.Clamp01((main.half + 24f - q) / 12f);
            p.y = Mathf.Lerp(to, p.y - own * w + (1f - w) * near * (to - at), Mathf.SmoothStep(0f, 1f, w * 12f)); return p;
        }

        /// <summary>Percorre as duas beiradas a "at" metros da linha, só onde keep é positivo, cortando no ponto exato.</summary>
        public IEnumerable<Run> Runs(Lane l, float at, Func<Vector3, float> keep, int fine = 2)
        {
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < l.Segs; i++)
                {
                    int cuts = (l.main ? ToSide(l.pts[i]) : ToMain(l.pts[i])) < 40f ? fine : 1;
                    for (int c = 0; c < cuts; c++)
                    {
                        float f0 = c / (float)cuts, f1 = (c + 1) / (float)cuts, lat = at * s;
                        bool a = keep(At(l, i, f0, lat)) > 0f, b = keep(At(l, i, f1, lat)) > 0f;
                        if (!a && !b) continue;
                        Run r = new Run { lane = l, i = i, side = s, cutA = !a, cutB = !b };
                        if (a != b)
                        {
                            float lo = f0, hi = f1;
                            for (int k = 0; k < 16; k++) { float m = (lo + hi) * 0.5f; if (keep(At(l, i, m, lat)) > 0f == a) lo = m; else hi = m; }
                            if (a) f1 = lo; else f0 = hi;
                        }
                        if (!l.closed && i == 0 && c == 0) r.cutA = true;
                        if (!l.closed && i == l.Segs - 1 && c == cuts - 1) r.cutB = true;
                        if (f1 - f0 < 1e-4f) continue;
                        r.f0 = f0; r.f1 = f1; r.a = At(l, i, f0, lat); r.b = At(l, i, f1, lat); r.ra = l.Out(i, f0) * s; r.rb = l.Out(i, f1) * s;
                        yield return r;
                    }
                }
        }

        // ---------- malhas ----------

        private struct Vert { public Vector3 p; public Vector2 uv; }

        private class Build
        {
            public readonly List<Vector3> v = new List<Vector3>(); public readonly List<Vector2> uv = new List<Vector2>(); public readonly List<int> t = new List<int>();
            private readonly Dictionary<string, int> _at = new Dictionary<string, int>();
            private int Index(Vert q)
            {
                string k = Mathf.RoundToInt(q.p.x * 500f) + "," + Mathf.RoundToInt(q.p.y * 500f) + "," + Mathf.RoundToInt(q.p.z * 500f) + "," + Mathf.RoundToInt(q.uv.x * 2000f) + "," + Mathf.RoundToInt(q.uv.y * 500f);
                int i; if (_at.TryGetValue(k, out i)) return i;
                i = v.Count; v.Add(q.p); uv.Add(q.uv); _at[k] = i; return i;
            }
            public void Tri(Vert a, Vert b, Vert c) { int i = Index(a), j = Index(b), k = Index(c); if (i == j || j == k || i == k) return; t.Add(i); t.Add(j); t.Add(k); }
            public void Clip(Vert a, Vert b, Vert c, Func<Vector3, float> keep)
            {
                if (keep == null) { Tri(a, b, c); return; }
                Vert[] q = { a, b, c }; float[] f = { keep(a.p), keep(b.p), keep(c.p) };
                if (f[0] <= 0f && f[1] <= 0f && f[2] <= 0f) return;
                if (f[0] > 0f && f[1] > 0f && f[2] > 0f) { Tri(a, b, c); return; }
                List<Vert> o = new List<Vert>();
                for (int i = 0; i < 3; i++)
                {
                    int j = (i + 1) % 3;
                    if (f[i] > 0f) o.Add(q[i]);
                    if (f[i] > 0f == f[j] > 0f) continue;
                    float x = Mathf.Clamp01(f[i] / (f[i] - f[j]));
                    o.Add(new Vert { p = Vector3.Lerp(q[i].p, q[j].p, x), uv = Vector2.Lerp(q[i].uv, q[j].uv, x) });
                }
                for (int i = 2; i < o.Count; i++) Tri(o[0], o[i - 1], o[i]);
            }
        }

        private void Surface(Build o, Lane l, int from, int to, int sub, bool solid)
        {
            float h = l.half, e = l.Edge;
            // colunas: posição, u, e a regra de corte da célula seguinte (0 livre, 1 asfalto de fora, 2 zebra, -1 emenda)
            List<Vector3> col = new List<Vector3>();
            Action<float, float, int> add = (x, u, rule) => col.Add(new Vector3(x, u, rule));
            add(-e, 0.755f, 2); add(-h, 0.870f, -1);
            int lanes = Mathf.Max(4, Mathf.RoundToInt(l.half * 2f * Inner / 2.2f));
            Func<float, float> u01 = x => Mathf.Lerp(0.002f, 0.498f, (x + h) / (2f * h));
            add(-h, u01(-h), 1);
            for (int i = 0; i <= lanes; i++) { float x = Mathf.Lerp(-h * Inner, h * Inner, i / (float)lanes); add(x, u01(x), i == lanes ? 1 : 0); }
            add(h, u01(h), -1); add(h, 0.870f, 2); add(e, 0.755f, -1);

            for (int i = from; i < to; i++)
            {
                // perto das bocas a fita é mais fina, para o corte sair liso
                Vector3 c = l.pts[i]; bool near = l.main ? ToSide(c) < 40f : ToMain(c) < 40f; int n = near ? 4 : sub;
                float s0 = l.dist[i], s1 = l.main ? s0 + 6f : l.dist[i + 1];
                for (int k = 0; k < n; k++)
                {
                    float f0 = k / (float)n, f1 = (k + 1) / (float)n;
                    for (int x = 0; x < col.Count - 1; x++)
                    {
                        int rule = (int)col[x].z; if (rule < 0) continue;
                        Vert[] q = new Vert[4];
                        for (int w = 0; w < 4; w++)
                        {
                            Vector3 cc = col[x + (w >> 1)]; float f = (w & 1) == 0 ? f0 : f1;
                            q[w].p = At(l, i, f, cc.x); q[w].uv = new Vector2(cc.y, Mathf.Lerp(s0, s1, f) / ToyTrack.Tile);
                        }
                        Func<Vector3, float> keep = null;
                        if (near)
                        {
                            if (l.main) { if (rule == 1 || rule == 2) keep = ToSide; }
                            else if (rule <= 1) { if (solid) keep = v => ToMain(v) + main.half * 0.4f; else keep = v => ToMain(v) + main.half * (1f - Inner); }
                            else keep = v => ToMain(v) - main.sh;
                        }
                        o.Clip(q[0], q[1], q[3], keep); o.Clip(q[0], q[3], q[2], keep);
                    }
                }
            }
        }

        private void Wall(Build o, Run r)
        {
            float v0 = (r.lane.dist[r.i] + r.f0 * 6f) / ToyTrack.Tile, v1 = (r.lane.dist[r.i] + r.f1 * 6f) / ToyTrack.Tile;
            Func<Vector3, Vector3, Vector3, float, Vert> at = (b, d, q, v) => new Vert { p = b + d * q.x + Vector3.up * q.y, uv = new Vector2(Mathf.Lerp(0.505f, 0.745f, q.z), v) };
            for (int k = 0; k < profile.Length - 1; k++)
            {
                Vert a = at(r.a, r.ra, profile[k], v0), b = at(r.b, r.rb, profile[k], v1), c = at(r.b, r.rb, profile[k + 1], v1), d = at(r.a, r.ra, profile[k + 1], v0);
                if (r.side < 0f) { o.Tri(a, c, b); o.Tri(a, d, c); } else { o.Tri(a, b, c); o.Tri(a, c, d); }
            }
            foreach (bool end in new[] { false, true })
            {
                if (end ? !r.cutB : !r.cutA) continue;
                List<Vert> cap = new List<Vert>();
                foreach (Vector3 q in profile) { Vert w = at(end ? r.b : r.a, end ? r.rb : r.ra, q, end ? v1 : v0); w.uv = new Vector2(0.62f, w.uv.y + q.x * 0.05f + 0.01f); cap.Add(w); }
                for (int k = 2; k < cap.Count; k++) if (end == r.side > 0f) o.Tri(cap[0], cap[k - 1], cap[k]); else o.Tri(cap[0], cap[k], cap[k - 1]);
            }
        }

        /// <summary>Desenho de tudo, no material do mapa, em pedaços que a câmera pode descartar.</summary>
        public void Draw(Material mat, int parts)
        {
            for (int k = 0; k < parts; k++)
            {
                Build o = new Build(); Surface(o, main, k * main.Segs / parts, (k + 1) * main.Segs / parts, 2, false);
                foreach (Run r in Runs(main, main.Edge, v => Free(main, v))) if (r.i >= k * main.Segs / parts && r.i < (k + 1) * main.Segs / parts) Wall(o, r);
                Save("RoadVisual_" + k, o, mat);
            }
            foreach (Lane l in side)
            {
                Build o = new Build(); Surface(o, l, 0, l.Segs, 2, false);
                Lane own = l; foreach (Run r in Runs(l, l.Edge, v => Free(own, v))) Wall(o, r);
                Save("Branch_" + l.name, o, mat);
            }
        }

        private void Save(string name, Build o, Material mat)
        {
            Mesh m = Make(o); Color32[] c = new Color32[o.v.Count]; for (int i = 0; i < c.Length; i++) c[i] = new Color32(255, 255, 255, 255); m.colors32 = c;
            made.Add(ToyBatcher.Renderer(name, MapAssets.SaveMesh(m, ctx.blueprint.trackId, name), mat, ctx.trackRoot, true));
        }

        private static Mesh Make(Build o)
        {
            Mesh m = new Mesh(); if (o.v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(o.v); m.SetUVs(0, o.uv); m.SetTriangles(o.t, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }

        /// <summary>Colisão com o mesmo encaixe do desenho: troca o piso das rotas e todas as paredes do gerador.</summary>
        public void Solid()
        {
            foreach (MeshCollider mc in ctx.trackRoot.GetComponentsInChildren<MeshCollider>(true))
                if (mc.name == "Walls" || mc.name.EndsWith("_Walls") || (mc.name == "Surface" && mc.transform.parent.name.StartsWith("Detour_"))) UnityEngine.Object.DestroyImmediate(mc.gameObject);
            Transform root = ctx.PlaceEmpty("Solid", Vector3.zero, Quaternion.identity, ctx.trackRoot).transform;
            foreach (Lane l in side) { Build o = new Build(); Surface(o, l, 0, l.Segs, 2, true); Collider("Surface_" + l.name, o, root); }
            List<Lane> all = new List<Lane> { main }; all.AddRange(side); Build w = new Build(); float h = ctx.blueprint.wallHeight;
            foreach (Lane l in all)
            {
                Lane own = l;
                foreach (Run r in Runs(l, l.Edge, v => Free(own, v)))
                {
                    Vert a = new Vert { p = r.a + Vector3.down * 0.3f }, b = new Vert { p = r.b + Vector3.down * 0.3f }, c = new Vert { p = r.b + Vector3.up * h }, d = new Vert { p = r.a + Vector3.up * h };
                    if (r.side < 0f) { w.Tri(a, d, c); w.Tri(a, c, b); } else { w.Tri(a, b, c); w.Tri(a, c, d); }
                }
            }
            Collider("Road_Walls", w, root);
        }

        private void Collider(string name, Build o, Transform root)
        {
            GameObject go = ctx.PlaceEmpty(name, Vector3.zero, Quaternion.identity, root);
            go.AddComponent<MeshCollider>().sharedMesh = MapAssets.SaveMesh(Make(o), ctx.blueprint.trackId, "Solid_" + name); go.isStatic = true;
        }

        /// <summary>Bicos: onde a mureta da principal e a da rota se encontram em ponta. (ponta, para onde a ponta abre)</summary>
        public List<KeyValuePair<Vector3, Vector3>> Noses()
        {
            List<KeyValuePair<Vector3, Vector3>> o = new List<KeyValuePair<Vector3, Vector3>>();
            List<Run> cut = new List<Run>(); foreach (Run r in Runs(main, main.Edge, v => Free(main, v))) if (r.cutA || r.cutB) cut.Add(r);
            foreach (Lane l in side)
            {
                Lane own = l;
                foreach (Run r in Runs(l, l.Edge, v => Free(own, v)))
                    foreach (Run m in cut)
                    {
                        if (!r.cutA && !r.cutB) continue;
                        Vector3 p = r.cutA ? r.a : r.b, q = m.cutA ? m.a : m.b; if (Vector3.Distance(p, q) > 1.5f) continue;
                        Vector3 d = (r.cutA ? r.b - r.a : r.a - r.b).normalized, e = (m.cutA ? m.b - m.a : m.a - m.b).normalized;
                        if (Vector3.Dot(d, e) > 0.3f) o.Add(new KeyValuePair<Vector3, Vector3>(p, (d + e).normalized));
                    }
            }
            return o;
        }
    }
}
