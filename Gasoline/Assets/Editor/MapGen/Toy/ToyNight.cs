using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Gasoline.FX;
using Gasoline.Track;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Luz de anoitecer para os mapas de kit, com a mesma receita dos mapas do Japão: halo em cada lâmpada, facho no ar,
    /// rastro de velocidade, carro que recebe a cor da rua (CityGlow) e bloom. Aqui a cor de cada lâmpada também é assada
    /// nas peças vizinhas e no chão. Nenhuma luz em tempo real.
    /// </summary>
    public class ToyNight
    {
        private struct Lamp { public Vector3 p; public Color c; public float r, k; }
        private readonly MapBuildContext ctx;
        private readonly List<NightGlowSetup.Sign> _signs = new List<NightGlowSetup.Sign>();
        private readonly List<Lamp> _lamps = new List<Lamp>();
        private readonly Dictionary<Vector2Int, List<Vector4>> _pools = new Dictionary<Vector2Int, List<Vector4>>();
        private readonly Dictionary<Vector2Int, List<Color>> _poolColors = new Dictionary<Vector2Int, List<Color>>();

        public ToyNight(MapBuildContext c) { ctx = c; }

        /// <summary>Ilumina as peças em volta (assado).</summary>
        public void Light(Vector3 p, Color c, float reach, float power = 1f) { _lamps.Add(new Lamp { p = p, c = c, r = reach, k = power }); }

        /// <summary>Mancha de luz no chão.</summary>
        public void Pool(Vector3 p, Color c, float radius, float power = 1f, float ground = 0f)
        {
            Vector2Int cell = new Vector2Int(Mathf.FloorToInt(p.x / 90f), Mathf.FloorToInt(p.z / 90f));
            List<Vector4> l; if (!_pools.TryGetValue(cell, out l)) { _pools[cell] = l = new List<Vector4>(); _poolColors[cell] = new List<Color>(); }
            l.Add(new Vector4(p.x, ground + 0.075f + 0.0006f * l.Count, p.z, radius)); c.a = Mathf.Clamp01(power); _poolColors[cell].Add(c);
        }

        /// <summary>Luminária de poste: facho até o chão, ponto que risca e mancha embaixo.</summary>
        public void Lantern(Vector3 p, Color c, float radius = 11f, float ground = 0f)
        {
            _signs.Add(new NightGlowSetup.Sign { c = p, n = Vector3.down, x = Vector3.right, y = Vector3.forward, col = c, lamp = true, point = true, road = 10f });
            _signs.Add(new NightGlowSetup.Sign { c = p, n = Vector3.forward, x = Vector3.right, y = Vector3.up, w = 1.4f, h = 0.8f, col = c, point = true, road = 10f });
            Pool(p, c, radius, 1f, ground); Light(p + Vector3.down * 3f, c, 24f, 1.1f);
        }

        /// <summary>Letreiro ou tubo aceso: halo no plano, facho para a frente e rastro.</summary>
        public void Neon(Vector3 p, Vector3 normal, float w, float h, Color c, float road = 12f, bool pool = true)
        {
            Vector3 n = normal.normalized, x = Vector3.Cross(Vector3.up, n).normalized;
            _signs.Add(new NightGlowSetup.Sign { c = p, n = n, x = x, y = Vector3.Cross(n, x), w = w, h = h, col = c, road = road });
            if (!pool) return;
            Pool(p + n * 5f, c, 8f + w * 0.4f, 0.75f); Light(p + n * 2.5f, c, 17f);
        }

        public void Spark(Vector3 p, Color c) { _signs.Add(new NightGlowSetup.Sign { c = p, n = Vector3.forward, x = Vector3.right, y = Vector3.up, w = 0.6f, h = 0.6f, col = c, point = true, road = 12f }); }

        /// <summary>Soma a cor das lâmpadas às peças já assadas: a face virada para a lâmpada acende na cor dela.</summary>
        public void Tint(IEnumerable<GameObject> set)
        {
            foreach (GameObject go in set)
            {
                Mesh m = go.GetComponent<MeshFilter>().sharedMesh; Bounds b = m.bounds;
                List<Lamp> near = _lamps.FindAll(l => b.SqrDistance(l.p) < l.r * l.r); if (near.Count == 0) continue;
                List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); List<Color> c = new List<Color>();
                m.GetVertices(v); m.GetNormals(n); m.GetColors(c);
                for (int i = 0; i < v.Count; i++)
                {
                    Vector3 sum = Vector3.zero;
                    foreach (Lamp l in near)
                    {
                        Vector3 d = l.p - v[i]; float q = d.magnitude; if (q > l.r) continue;
                        float f = 1f - q / l.r, k = f * f * l.k * Mathf.Clamp01(Vector3.Dot(d / Mathf.Max(q, 0.01f), n[i]) * 0.75f + 0.25f);
                        sum += new Vector3(l.c.r, l.c.g, l.c.b) * k;
                    }
                    sum *= 2.4f; Color o = c[i];
                    float max = Mathf.Max(o.r, Mathf.Max(o.g, o.b)), lift = 0.05f;   // um pouco de luz até no que é quase preto
                    o.r = Mathf.Min(1f, o.r * (1f + sum.x) + lift * sum.x * (1f - max)); o.g = Mathf.Min(1f, o.g * (1f + sum.y) + lift * sum.y * (1f - max)); o.b = Mathf.Min(1f, o.b * (1f + sum.z) + lift * sum.z * (1f - max));
                    c[i] = o;
                }
                m.SetColors(c); EditorUtility.SetDirty(m);
            }
        }

        public void Install(string dir, string matName, float shutter = 0.06f)
        {
            string id = ctx.blueprint.trackId;
            GameObject go = new GameObject("CITY GLOW"); go.transform.SetParent(ctx.root, false);
            CityGlow glow = go.AddComponent<CityGlow>(); glow.shutter = shutter;
            // halos por célula, para o que está fora do quadro não custar nada
            Dictionary<Vector2Int, NightGlowSetup.Buf> cells = new Dictionary<Vector2Int, NightGlowSetup.Buf>();
            foreach (NightGlowSetup.Sign s in _signs)
            {
                Vector2Int cell = new Vector2Int(Mathf.FloorToInt(s.c.x / 90f), Mathf.FloorToInt(s.c.z / 90f)); NightGlowSetup.Buf b;
                if (!cells.TryGetValue(cell, out b)) cells[cell] = b = new NightGlowSetup.Buf();
                NightGlowSetup.Card(b, s, Matrix4x4.identity);
            }
            int k = 0;
            foreach (NightGlowSetup.Buf b in cells.Values)
            {
                Mesh m = new Mesh(); m.SetVertices(b.v); m.SetNormals(b.n); m.SetColors(b.c); m.SetUVs(0, b.uv); m.SetUVs(1, b.d); m.SetTriangles(b.t, 0); m.RecalculateBounds();
                Bounds bo = m.bounds; bo.Expand(12f); m.bounds = bo; k++;
                ToyBatcher.Renderer("Glow_" + k, MapAssets.SaveMesh(m, id, "Glow_" + k), NightGlowSetup.GlowMaterial(), go.transform);
            }
            Material pm = ToyBatcher.Mat(dir, matName, "Gasoline/ToyPool"); k = 0;
            foreach (KeyValuePair<Vector2Int, List<Vector4>> e in _pools)
            {
                List<Vector3> v = new List<Vector3>(); List<Vector2> uv = new List<Vector2>(); List<Color> c = new List<Color>(); List<int> t = new List<int>();
                for (int i = 0; i < e.Value.Count; i++)
                {
                    Vector4 p = e.Value[i]; int a = v.Count;
                    for (int q = 0; q < 4; q++) { Vector2 u = new Vector2(q == 0 || q == 3 ? -1f : 1f, q < 2 ? -1f : 1f); uv.Add(u); v.Add(new Vector3(p.x + u.x * p.w, p.y, p.z + u.y * p.w)); c.Add(_poolColors[e.Key][i]); }
                    t.AddRange(new[] { a, a + 2, a + 1, a, a + 3, a + 2 });
                }
                Mesh m = new Mesh(); m.SetVertices(v); m.SetUVs(0, uv); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds(); k++;
                ToyBatcher.Renderer("Pool_" + k, MapAssets.SaveMesh(m, id, "Pool_" + k), pm, go.transform);
            }
            List<Vector3> pts = new List<Vector3>(), rights = new List<Vector3>();
            NightGlowSetup.Resample(ctx.track.nodes, true, pts, rights);
            foreach (TrackBranch b in ctx.track.branches) NightGlowSetup.Resample(new List<TrackNode>(b.nodes), false, pts, rights);
            NightGlowSetup.Bake(glow, _signs, pts, rights);
            PostFXQuality post = Object.FindFirstObjectByType<PostFXQuality>();
            if (post != null) GasolineFXSetup.UseNightLook(post);
            Debug.Log("[ToyNight] " + _signs.Count + " luzes em " + cells.Count + " malhas, " + _lamps.Count + " assadas nas peças.");
        }

        public void Dust(string dir, string name, Color cloud, Color grain, Vector3 wind)
        {
            GameObject go = ctx.PlaceEmpty("DUST", Vector3.zero, Quaternion.identity, ctx.eventsRoot);
            DustHaze h = go.AddComponent<DustHaze>();
            h.cloud = ToyBatcher.Mat(dir, name + "_Dust", "Gasoline/ToyDust"); h.cloud.SetTexture("_Detail", ToyBake.Texture("Assets/Art/Toy/Toy_Detail.png"));
            h.grain = ToyBatcher.Mat(dir, name + "_Grain", "Gasoline/ToyDust"); h.grain.SetFloat("_Near", 3f); h.grain.SetFloat("_Rag", 0f); h.grain.SetFloat("_Low", 4f); h.grain.SetFloat("_Follow", 0f);
            h.cloudColor = cloud; h.grainColor = grain; h.wind = wind;
        }
    }
}
