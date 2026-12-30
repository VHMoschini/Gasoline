using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Gasoline.Proposals;
using K = Gasoline.EditorTools.ProposalKit;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Cenário da Avalanche na Serra: encosta com sombra assada num mapa visto de cima, barrancos de neve no
    /// lugar dos muros, valas de snowboard, gelo, floresta, vilas, teleférico e plateia. Só visual, sem colisão.
    /// Peças: ArtSource/Avalanche/kit.py (AV_, uv.x = vento) e neve.py (SN_, uv.x = brilho).
    /// </summary>
    public class AvalancheDresser
    {
        public const string Dir = "Assets/Art/Avalanche/";
        private const float Cell = 9f, Reach = 170f;
        private readonly MapBuildContext ctx;
        private readonly ToyBatcher kit, crowd, gear;
        private readonly float start, runOut;
        private readonly string id;
        private readonly List<Vector3> _used = new List<Vector3>();
        private Transform root;
        private Vector3 _lo;
        private float[,] _h, _near;
        private int _nx, _nz;

        public AvalancheDresser(MapBuildContext c, float startMeters, float runOutMeters)
        {
            ctx = c; id = c.blueprint.trackId; start = startMeters; runOut = runOutMeters;
            kit = new ToyBatcher(Dir, "AvalancheKit.fbx", "AV_", "AV_Kit", 150f, "Gasoline/ToyFine");
            crowd = new ToyBatcher(Dir, "NeveKit.fbx", "SN_", "AV_Gear", 220f, "Gasoline/ToyFine");
            gear = new ToyBatcher(Dir, "NeveKit.fbx", "SN_", "AV_Gear", 150f, "Gasoline/ToyFine");
        }

        private static Quaternion Yaw(float y) { return Quaternion.Euler(0f, y, 0f); }

        public void Dress()
        {
            root = ctx.PlaceEmpty("Alps", Vector3.zero, Quaternion.identity, ctx.decorRoot).transform;
            Cold(ToyBatcher.Fine(Dir, "AV_Kit", 0.10f, 0.06f, 0f, 0.8f)); Cold(ToyBatcher.Fine(Dir, "AV_Gear", 0.05f, 0f, 1f));
            Transform ground = ctx.root.Find("Ground");
            if (ground != null) ground.GetComponent<Renderer>().enabled = false;

            Material sky = ToyBatcher.Mat(Dir, "AV_Sky", "Gasoline/AlpineSky");
            sky.SetColor("_Horizon", ctx.blueprint.fogColor); sky.SetVector("_SunDir", -ctx.sun.transform.forward);
            RenderSettings.skybox = sky; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = ctx.blueprint.ambientColor;
            ctx.mainCamera.clearFlags = CameraClearFlags.Skybox;
            ctx.sun.shadowStrength = 0.6f;

            Heights();
            Room();

            // ---- pista, zebra coberta de neve e barrancos ----
            Material road = ToyBatcher.Mat(Dir, "AV_Road", "Gasoline/ToyRoad");
            road.mainTexture = ToyBake.Texture(Dir + "AV_Road.png"); road.SetFloat("_Gloss", 0.45f); road.SetFloat("_Sheen", 0.35f);
            ToyTrack track = new ToyTrack(ctx, road);
            List<Mesh> walls = track.HideOriginal(ctx.trackRoot);
            track.Main(12, 2, 1.2f);
            Vector3[] bank = { new Vector3(0f, -0.1f, 0.503f), new Vector3(0.3f, 0.5f, 0.60f), new Vector3(1.0f, 0.92f, 0.70f), new Vector3(2.0f, 1f, 0.747f), new Vector3(3.2f, 0.62f, 0.68f), new Vector3(4.6f, -0.25f, 0.56f) };
            Material snowbank = ToyBatcher.Mat(Dir, "AV_Bank", "Gasoline/ToyRoad"); snowbank.mainTexture = road.mainTexture; snowbank.SetFloat("_Gloss", 0.2f); snowbank.SetFloat("_Sheen", 0.25f);
            for (int i = 0; i < walls.Count; i++) track.Walls("Bank_" + i, walls[i], ctx.blueprint.wallHeight, bank, 94, snowbank);

            List<GameObject> terrain = Terrain();
            List<GameObject> pipes = Pipes(terrain[0].GetComponent<Renderer>().sharedMaterial);
            Landmarks();
            Curves();
            Park();
            GameObject[] ice = IceRoads();
            Forest();

            // ---- luz ----
            ToyBake bake = new ToyBake { toSun = -ctx.sun.transform.forward, skyReach = 30f, skyRays = 10, sunRays = 3, sunSoft = 0.018f };
            List<GameObject> set = kit.Flush(id, root), people = crowd.Flush(id, root, "Crowd", CrowdMat());
            set.AddRange(gear.Flush(id, root, "Park"));
            foreach (GameObject g in set) bake.Cast(g);
            foreach (GameObject g in people) bake.Cast(g);
            foreach (GameObject g in terrain) bake.Cast(g);
            foreach (GameObject g in pipes) bake.Cast(g);
            foreach (GameObject g in track.made) if (g.name.StartsWith("Bank")) bake.Cast(g);
            TopMap(bake, road, terrain);
            if (ice.Length > 0) { Material im = ice[0].GetComponent<Renderer>().sharedMaterial; im.SetTexture("_Map", road.GetTexture("_Map")); im.SetVector("_Rect", road.GetVector("_Rect")); }
            bake.skyRays = 12; bake.Vertices(set, 0.32f); bake.Vertices(people, 0.3f);
            bake.sunRays = 2; bake.skyRays = 8; bake.Vertices(track.made.FindAll(g => g.name.StartsWith("Bank")), 0.3f);
            bake.Done();
            Debug.Log("[Avalanche] " + set.Count + " malhas, " + (kit.Triangles + crowd.Triangles + gear.Triangles) + " triângulos de cenário." + " " + kit.Heaviest(12) + "| " + crowd.Heaviest(5));
        }

        private Material CrowdMat()
        {
            Material m = ToyBatcher.Fine(Dir, "AV_Crowd", 0.05f, 0f, 1f); Cold(m);
            m.SetFloat("_Hop", 0.7f);
            return m;
        }

        private static void Cold(Material m) { m.SetColor("_EnvHigh", new Color(0.92f, 0.97f, 1f)); m.SetColor("_EnvLow", new Color(0.52f, 0.62f, 0.78f)); m.SetFloat("_Rim", 0.24f); m.SetFloat("_Brush", 0f); }

        // ---------- valas ----------

        /// <summary>Quanto de vala cabe em cada nó, de 0 a 1: esquerda [0] e direita [1].</summary>
        private float[][] _pipe;

        private void Room()
        {
            int n = ctx.NodeCount; float total = ctx.MetersAt(n - 1), end = total - runOut; _pipe = new[] { new float[n], new float[n] };
            // vilas, largada e chegada ficam com os chalés
            Vector2[] keep = { new Vector2(0f, start + 105f), new Vector2(735f, 875f), new Vector2(1475f, 1615f), new Vector2(2255f, 2405f), new Vector2(end - 175f, total) };
            for (int k = 0; k < 2; k++)
            {
                float side = k == 0 ? -1f : 1f; bool[] ok = new bool[n]; float metres = 0f;
                for (int i = 0; i < n; i++)
                {
                    float m = ctx.MetersAt(i); ok[i] = true;
                    foreach (Vector2 v in keep) if (m > v.x && m < v.y) ok[i] = false;
                    foreach (float lat in new[] { 24f, 36f, 47f }) if (ok[i] && ctx.MinDistanceToRoads(ctx.SidePoint(i, side * lat)) < lat - 2.5f) ok[i] = false;
                }
                for (int i = 0; i < n; i++)
                {
                    if (!ok[i]) continue;
                    int j = i; while (j + 1 < n && ok[j + 1]) j++;
                    float a = ctx.MetersAt(i), b = ctx.MetersAt(j);
                    if (b - a >= 105f) { metres += b - a; for (int q = i; q <= j; q++) _pipe[k][q] = Mathf.SmoothStep(0f, 1f, Mathf.Min(ctx.MetersAt(q) - a, b - ctx.MetersAt(q)) / 34f); }
                    i = j;
                }
                Debug.Log("[Avalanche] vala " + (k == 0 ? "esquerda" : "direita") + ": " + Mathf.RoundToInt(metres) + " m de " + Mathf.RoundToInt(total));
            }
            // o terreno desce embaixo da vala; quem aparece é a malha dela
            _flat = (float[,])_h.Clone();
            for (int x = 0; x <= _nx; x++)
                for (int z = 0; z <= _nz; z++)
                {
                    if (_near[x, z] < 20.5f || _near[x, z] > 46.5f) continue;
                    float lat, w = PipeAt(new Vector3(_lo.x + x * Cell, 0f, _lo.z + z * Cell), out lat); int node = _hit;
                    if (w <= 0f) continue;
                    float top = Mathf.Lerp(_flat[x, z], ctx.NodePos(node).y + SnowPark.Profile(Mathf.Abs(lat)), w);
                    _h[x, z] = Mathf.Min(_h[x, z], top - 5f * Mathf.Clamp01(w * 3f));
                }
        }

        private float[,] _flat;
        private int _hit;

        private float PipeAt(Vector3 p, out float lat)
        {
            _hit = ctx.NodeNear(p); Vector3 d = p - ctx.NodePos(_hit); d.y = 0f; float s = Mathf.Sign(Vector3.Dot(d, ctx.NodeRight(_hit))); lat = d.magnitude * s;
            return Mathf.Abs(lat) > 52f || Mathf.Abs(lat) < 16f ? 0f : _pipe[s < 0f ? 0 : 1][_hit];
        }

        /// <summary>Altura do que se vê: vala quando há, encosta no resto.</summary>
        private float Top(Vector3 p)
        {
            float lat, w = PipeAt(p, out lat), g = Sample(_flat, p.x, p.z);
            return w <= 0f ? Sample(_h, p.x, p.z) : Mathf.Lerp(g, ctx.NodePos(_hit).y + SnowPark.Profile(Mathf.Abs(lat)), w);
        }

        private List<GameObject> Pipes(Material snow)
        {
            Vector2[] sec = SnowPark.Section; int m = sec.Length; List<GameObject> made = new List<GameObject>();
            Color white = new Color(0.98f, 0.99f, 1f), blue = new Color(0.74f, 0.88f, 1f), dye = new Color(0.22f, 0.55f, 0.95f);
            for (int k = 0; k < 2; k++)
                for (int i = 0; i < ctx.NodeCount - 1; i++)
                {
                    if (_pipe[k][i] <= 0f && _pipe[k][i + 1] <= 0f) continue;
                    int j = i; while (j < ctx.NodeCount - 1 && j - i < 40 && (_pipe[k][j] > 0f || _pipe[k][j + 1] > 0f)) j++;
                    List<Vector3> v = new List<Vector3>(); List<Color> c = new List<Color>(); List<int> t = new List<int>(); float side = k == 0 ? -1f : 1f;
                    for (int q = 0; q <= (j - i) * 2; q++)
                    {
                        int a = i + q / 2, b = Mathf.Min(a + 1, ctx.NodeCount - 1); float f = (q % 2) * 0.5f, w = Mathf.Lerp(_pipe[k][a], _pipe[k][b], f), y = Mathf.Lerp(ctx.NodePos(a).y, ctx.NodePos(b).y, f), met = Mathf.Lerp(ctx.MetersAt(a), ctx.MetersAt(b), f);
                        for (int s = 0; s < m; s++)
                        {
                            Vector3 p = Vector3.Lerp(ctx.SidePoint(a, side * sec[s].x), ctx.SidePoint(b, side * sec[s].x), f);
                            float wob = s > 0 && s != SnowPark.LipIn && s < SnowPark.LipOut ? (Mathf.PerlinNoise(met * 0.11f + s * 3f, k * 9f) - 0.5f) * 0.28f : 0f;
                            float g = s == m - 1 ? Sample(_h, p.x, p.z) - 0.6f : Mathf.Max(Sample(_h, p.x, p.z) + 0.03f, Sample(_flat, p.x, p.z) - 0.1f);
                            p.y = s == m - 1 ? g : Mathf.Lerp(g, y + sec[s].y + wob, w); v.Add(p);
                            bool lip = s == SnowPark.LipIn || s == SnowPark.LipOut; float deep = Mathf.InverseLerp(3f, -0.4f, sec[s].y) * (s > SnowPark.LipIn && s < SnowPark.LipOut ? 1f : 0f);
                            c.Add(Color.Lerp(white, lip ? dye : Color.Lerp(white, blue, deep), w));
                        }
                    }
                    for (int q = 0; q < (j - i) * 2; q++)
                        for (int s = 0; s < m - 1; s++)
                        {
                            int a = q * m + s, b = a + m;
                            t.AddRange(side > 0f ? new[] { a, b, b + 1, a, b + 1, a + 1 } : new[] { a, b + 1, b, a, a + 1, b + 1 });
                        }
                    Mesh mesh = new Mesh(); mesh.SetVertices(v); mesh.SetColors(c); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
                    string name = "Pipe_" + k + "_" + i; made.Add(ToyBatcher.Renderer(name, MapAssets.SaveMesh(mesh, id, name), snow, root)); i = j - 1;
                }
            return made;
        }

        /// <summary>Bandeiras, portões, pranchas e plateia nas bordas das valas.</summary>
        private void Park()
        {
            string[] fans = { "Fan_A", "Fan_B", "Fan_C", "Fan_D" };
            for (int k = 0; k < 2; k++)
            {
                float side = k == 0 ? -1f : 1f, flag = -99f, gate = -99f, group = -99f; int n = 0;
                for (int i = 0; i < ctx.NodeCount; i++)
                {
                    if (_pipe[k][i] < 0.98f) continue;
                    float m = ctx.MetersAt(i); Quaternion down = Quaternion.LookRotation(-K.Flat(ctx.NodeFwd(i))), road = Quaternion.LookRotation(K.Flat(ctx.NodeRight(i)) * -side);
                    if (m - flag > 25f) { gear.Add("Flag", ctx.SidePoint(i, side * 37.6f, SnowPark.Profile(37.6f)), down, 1.1f); flag = m; }
                    if (m - gate > 31f) { gear.Add(n++ % 2 == 0 ? "Gate_R" : "Gate_B", ctx.SidePoint(i, side * 18.5f, SnowPark.Profile(18.5f)), down, 1f); gate = m; }
                    if (m - group > 58f)
                    {
                        group = m;
                        if (ctx.Chance(0.35f)) gear.Add("Boards", ctx.SidePoint(i, side * 39.6f, 8.8f), road, 1f);
                        for (int q = 0; q < 4; q++)
                            if (ctx.Chance(0.75f)) { crowd.phase = ctx.Range(0f, 1f); float lat = ctx.Range(38f, 40.6f); float at = m + 6f + q * 2.6f; int a = i; while (a < ctx.NodeCount - 2 && ctx.MetersAt(a + 1) < at) a++; crowd.Add(fans[ctx.RangeInt(0, 4)], Vector3.Lerp(ctx.SidePoint(a, side * lat, SnowPark.Profile(lat)), ctx.SidePoint(a + 1, side * lat, SnowPark.Profile(lat)), Mathf.InverseLerp(ctx.MetersAt(a), ctx.MetersAt(a + 1), at)) + Vector3.down * 0.1f, road * Yaw(ctx.Range(-25f, 25f)), ctx.Range(0.95f, 1.1f)); }
                    }
                }
            }
        }

        // ---------- gelo ----------

        /// <summary>Trechos de pista inteira congelada (m do traçado).</summary>
        public Vector2[] iceStretches = new Vector2[0];

        private GameObject[] IceRoads()
        {
            Material mat = ToyBatcher.Mat(Dir, "AV_IceRoad", "Gasoline/ToyRoad"); mat.mainTexture = ToyBake.Texture(Dir + "AV_IceRoad.png"); mat.SetFloat("_Gloss", 1.5f); mat.SetFloat("_Sheen", 0.85f);
            List<GameObject> made = new List<GameObject>(); float half = ctx.HalfWidth + ctx.blueprint.shoulderWidth - 0.1f;
            foreach (Vector2 r in iceStretches)
            {
                List<Vector3> v = new List<Vector3>(), nn = new List<Vector3>(); List<Vector2> uv = new List<Vector2>(); List<Color32> c = new List<Color32>(); List<int> t = new List<int>();
                // linhas mais juntas nas pontas, para a entrada do gelo sair redonda
                const float tip = 15f; const int fine = 16; List<float> line = new List<float>();
                for (int q = 0; q < fine; q++) line.Add(r.x + tip * (1f - Mathf.Cos(q * Mathf.PI * 0.5f / fine)));
                int mid = Mathf.CeilToInt((r.y - r.x - 2f * tip) / 2f); for (int q = 0; q <= mid; q++) line.Add(Mathf.Lerp(r.x + tip, r.y - tip, q / (float)mid));
                for (int q = fine - 1; q >= 0; q--) line.Add(r.y - tip * (1f - Mathf.Cos(q * Mathf.PI * 0.5f / fine)));
                int rows = line.Count - 1; float[] at = { -1f, -0.94f, -0.5f, 0f, 0.5f, 0.94f, 1f };
                for (int q = 0; q <= rows; q++)
                {
                    float m = line[q], edge = Mathf.Min(m - r.x, r.y - m);
                    int a = 0; while (a < ctx.NodeCount - 2 && ctx.MetersAt(a + 1) < m) a++;
                    float f = Mathf.InverseLerp(ctx.MetersAt(a), ctx.MetersAt(a + 1), m), near = 1f - Mathf.Clamp01(edge / tip), round = Mathf.Sqrt(1f - near * near);
                    for (int e = 0; e < at.Length; e++)
                    {
                        float wob = 1f - 0.10f * Mathf.PerlinNoise(m * 0.16f, at[e] < 0f ? 3f : 8f) * (edge < 24f ? 2.4f : 1f), lat = at[e] * half * round * Mathf.Min(1f, wob + 0.06f);
                        v.Add(Vector3.Lerp(ctx.SidePoint(a, lat), ctx.SidePoint(a + 1, lat), f) + Vector3.up * (Mathf.Abs(at[e]) > 0.99f ? 0.035f : 0.06f)); nn.Add(Vector3.up);
                        // a borda usa a faixa de neve da textura
                        uv.Add(new Vector2(e == 0 || e == at.Length - 1 ? 0.97f : e == 1 || e == at.Length - 2 ? 0.93f : (lat / 26f + 0.5f) * 0.9f, m / 24f)); c.Add(new Color32(255, 255, 255, 255));
                        if (e == 1 || e == at.Length - 2) { v.Add(v[v.Count - 1]); nn.Add(Vector3.up); c.Add(new Color32(255, 255, 255, 255)); Vector2 rim = uv[uv.Count - 1], inner = new Vector2((lat / 26f + 0.5f) * 0.9f, m / 24f); if (e == 1) uv.Add(inner); else { uv[uv.Count - 1] = inner; uv.Add(rim); } }
                    }
                }
                int w = at.Length + 2;
                for (int q = 0; q < rows; q++) for (int e = 0; e < w - 1; e++) { if (e == 1 || e == w - 3) continue; int a = q * w + e, b = a + w; t.AddRange(new[] { a, b, b + 1, a, b + 1, a + 1 }); }
                Mesh mesh = new Mesh(); mesh.SetVertices(v); mesh.SetNormals(nn); mesh.SetUVs(0, uv); mesh.SetColors(c); mesh.SetTriangles(t, 0); mesh.RecalculateBounds();
                string name = "IceRoad_" + Mathf.RoundToInt(r.x); made.Add(ToyBatcher.Renderer(name, MapAssets.SaveMesh(mesh, id, name), mat, ctx.trackRoot, true));

                // cristais na beira, marcando onde escorrega
                for (float m = r.x - 6f; m < r.y + 4f; m += 9f)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        if (ctx.Chance(0.22f)) continue;
                        int i = ctx.NodeAtMeters(m); Vector3 p = Drop(ctx.SidePoint(i, s * ctx.Range(16.6f, 18.2f)), 0.1f);
                        if (!Free(p, 1.2f, 13f)) continue;
                        gear.Add(ctx.Chance(0.5f) ? "Ice_A" : "Ice_B", p, Yaw(ctx.Range(0f, 360f)), ctx.Range(0.8f, 1.35f)); Use(p, 1.4f);
                    }
            }
            return made.ToArray();
        }

        // ---------- encosta ----------

        /// <summary>Calha: plana junto da pista, subindo dos dois lados. Nunca fica acima do asfalto de nenhum trecho.</summary>
        private float Height(Vector3 p, out float near)
        {
            float best = 9999f; near = 9999f; List<Vector3> road = ctx.points;
            for (int i = 0; i < road.Count; i++)
            {
                float dx = road[i].x - p.x, dz = road[i].z - p.z, d = dx * dx + dz * dz;
                if (d > 48400f) continue;
                d = Mathf.Sqrt(d); if (d < near) near = d;
                float rise = d < 26f ? 0f : 0.42f * (d - 26f) + 0.0016f * (d - 26f) * (d - 26f);
                best = Mathf.Min(best, road[i].y - 0.7f + rise);
            }
            float rough = Mathf.Clamp01((near - 28f) / 30f);
            return best + ((Mathf.PerlinNoise(p.x * 0.031f + 40f, p.z * 0.031f + 90f) - 0.35f) * 13f + (Mathf.PerlinNoise(p.x * 0.085f, p.z * 0.085f) - 0.4f) * 4f) * rough;
        }

        private void Heights()
        {
            Vector3 lo = ctx.points[0], hi = lo;
            foreach (Vector3 p in ctx.points) { lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); }
            _lo = new Vector3(lo.x - Reach, 0f, lo.z - Reach);
            _nx = Mathf.CeilToInt((hi.x + Reach - _lo.x) / Cell); _nz = Mathf.CeilToInt((hi.z + Reach - _lo.z) / Cell);
            _h = new float[_nx + 1, _nz + 1]; _near = new float[_nx + 1, _nz + 1];
            for (int x = 0; x <= _nx; x++) for (int z = 0; z <= _nz; z++) { float n; _h[x, z] = Height(new Vector3(_lo.x + x * Cell, 0f, _lo.z + z * Cell), out n); _near[x, z] = n; }
        }

        private float Ground(float x, float z) { return Top(new Vector3(x, 0f, z)); }

        private float Sample(float[,] h, float x, float z)
        {
            float fx = Mathf.Clamp((x - _lo.x) / Cell, 0f, _nx - 0.001f), fz = Mathf.Clamp((z - _lo.z) / Cell, 0f, _nz - 0.001f); int i = (int)fx, j = (int)fz; fx -= i; fz -= j;
            return Mathf.Lerp(Mathf.Lerp(h[i, j], h[i + 1, j], fx), Mathf.Lerp(h[i, j + 1], h[i + 1, j + 1], fx), fz);
        }

        private bool Inside(int x, int z) { return _near[x, z] < Reach - 4f; }

        private List<GameObject> Terrain()
        {
            Material mat = ToyBatcher.Mat(Dir, "AV_Snow", "Gasoline/ToySnow"); mat.mainTexture = ToyBake.Texture(Dir + "AV_Snow.png");
            Color snow = new Color(0.97f, 0.985f, 1f), rock = new Color(0.50f, 0.56f, 0.70f);
            List<GameObject> made = new List<GameObject>(); const int block = 34;
            for (int bx = 0; bx < _nx; bx += block)
                for (int bz = 0; bz < _nz; bz += block)
                {
                    List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); List<Color> c = new List<Color>(); List<int> t = new List<int>();
                    Dictionary<int, int> seen = new Dictionary<int, int>();
                    System.Func<int, int, int> at = (x, z) =>
                    {
                        int key = x * 10000 + z, k; if (seen.TryGetValue(key, out k)) return k;
                        int x0 = Mathf.Max(0, x - 1), x1 = Mathf.Min(_nx, x + 1), z0 = Mathf.Max(0, z - 1), z1 = Mathf.Min(_nz, z + 1);
                        Vector3 nn = Inside(x0, z) && Inside(x1, z) && Inside(x, z0) && Inside(x, z1) ? new Vector3(-(_h[x1, z] - _h[x0, z]) / ((x1 - x0) * Cell), 1f, -(_h[x, z1] - _h[x, z0]) / ((z1 - z0) * Cell)).normalized : Vector3.up;
                        v.Add(new Vector3(_lo.x + x * Cell, _h[x, z], _lo.z + z * Cell)); n.Add(nn);
                        float steep = Mathf.InverseLerp(0.72f, 0.60f, nn.y + (Mathf.PerlinNoise(x * 0.4f, z * 0.4f) - 0.5f) * 0.12f);
                        c.Add(Color.Lerp(snow, rock, steep)); seen[key] = v.Count - 1; return v.Count - 1;
                    };
                    for (int x = bx; x < Mathf.Min(_nx, bx + block); x++)
                        for (int z = bz; z < Mathf.Min(_nz, bz + block); z++)
                        {
                            if (!Inside(x, z) || !Inside(x + 1, z) || !Inside(x, z + 1) || !Inside(x + 1, z + 1)) continue;
                            int a = at(x, z), b = at(x, z + 1), d = at(x + 1, z + 1), e = at(x + 1, z);
                            t.AddRange(new[] { a, b, d, a, d, e });
                        }
                    if (t.Count == 0) continue;
                    Mesh m = new Mesh(); m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds();
                    string name = "Snow_" + bx + "_" + bz;
                    made.Add(ToyBatcher.Renderer(name, MapAssets.SaveMesh(m, id, name), mat, root));
                }
            return made;
        }

        /// <summary>Uma textura só, vista de cima, com a sombra de tudo: encosta e pista usam a mesma.</summary>
        private void TopMap(ToyBake bake, Material road, List<GameObject> terrain)
        {
            float w = _nx * Cell, l = _nz * Cell, px = Mathf.Min(2048f / w, 2048f / l);
            int W = Mathf.RoundToInt(w * px / 4f) * 4, H = Mathf.RoundToInt(l * px / 4f) * 4;
            float[] sky = new float[W * H], sun = new float[W * H];
            List<Vector3> p = new List<Vector3>(), n = new List<Vector3>(); List<int> where = new List<int>();
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float gx = (x + 0.5f) / W * w, gz = (y + 0.5f) / H * l; int i = y * W + x; sky[i] = sun[i] = 1f;
                    if (_near[Mathf.Min(_nx, (int)(gx / Cell)), Mathf.Min(_nz, (int)(gz / Cell))] > Reach) continue;
                    p.Add(new Vector3(_lo.x + gx, Ground(_lo.x + gx, _lo.z + gz) + 0.95f, _lo.z + gz)); n.Add(Vector3.up); where.Add(i);
                }
            float[] a = new float[p.Count], b = new float[p.Count];
            bake.Sample(p, n, a, b);
            for (int i = 0; i < a.Length; i++) { sky[where[i]] = Mathf.Clamp01(a[i] * 1.15f); sun[where[i]] = b[i]; }
            Texture2D map = ToyBake.SaveLight(Dir + "Light_Top.png", ToyBake.Blur(sky, W, H), sun, W, H);
            Vector4 rect = new Vector4(_lo.x, _lo.z, 1f / w, 1f / l);
            road.SetTexture("_Map", map); road.SetVector("_Rect", rect);
            Material snow = terrain[0].GetComponent<Renderer>().sharedMaterial; snow.SetTexture("_Map", map); snow.SetVector("_Rect", rect);
            UnityEditor.EditorUtility.SetDirty(road); UnityEditor.EditorUtility.SetDirty(snow);
        }

        // ---------- peças ----------

        private void Use(Vector3 p, float r) { _used.Add(new Vector3(p.x, r, p.z)); }

        private bool Free(Vector3 p, float r, float fromRoad)
        {
            if (ctx.MinDistanceToRoads(p) < fromRoad + r) return false;
            foreach (Vector3 u in _used) { float dx = u.x - p.x, dz = u.z - p.z, q = u.y + r; if (dx * dx + dz * dz < q * q) return false; }
            return true;
        }

        private Vector3 Drop(Vector3 p, float sink = 0f) { p.y = Ground(p.x, p.z) - sink; return p; }

        /// <summary>Peça ao lado da pista, virada para quem vem descendo. turn = quanto vira para a pista (0 = de frente para o carro).</summary>
        private bool Side(ToyBatcher to, string piece, float meters, float lateral, float turn, float scale, float r, float sink = 0.2f)
        {
            int i = Mathf.Clamp(ctx.NodeAtMeters(meters), 2, ctx.NodeCount - 3);
            Vector3 p = Drop(ctx.SidePoint(i, lateral), sink);
            if (!Free(p, r, 13.5f)) return false;
            float pl; if (Mathf.Abs(lateral) > 20f && PipeAt(p, out pl) > 0f) return false;
            Quaternion q = Quaternion.LookRotation(-K.Flat(ctx.NodeFwd(i))) * Yaw(Mathf.Sign(lateral) * turn);
            if (sink < -1f) kit.Add("Mound", p + Vector3.down * 1.75f, q, 1f);      // montinho de neve: aparece por cima do barranco
            to.phase = ctx.Range(0f, 1f); to.Add(piece, p, q, scale); Use(p, r); return true;
        }

        private void Landmarks()
        {
            float total = ctx.MetersAt(ctx.NodeCount - 1), end = total - runOut;
            int si = ctx.NodeAtMeters(start), fi = ctx.NodeCount - 1 - ctx.NodeAtMeters(runOut);
            kit.Add("StartArch", ctx.NodePos(si) + Vector3.down * 0.4f, Quaternion.LookRotation(-K.Flat(ctx.NodeFwd(si))), 1f);
            kit.Add("FinishArch", ctx.NodePos(fi) + Vector3.down * 0.4f, Quaternion.LookRotation(-K.Flat(ctx.NodeFwd(fi))), 1f);
            for (int k = -1; k <= 1; k++) kit.Add("Fence", ctx.SidePoint(ctx.NodeCount - 1, k * 10f), Quaternion.LookRotation(-K.Flat(ctx.NodeFwd(ctx.NodeCount - 1))), 1.1f);
            foreach (int i in new[] { si, fi }) { Use(ctx.SidePoint(i, 15f), 4f); Use(ctx.SidePoint(i, -15f), 4f); }

            // vilas: chalés dos dois lados, virados para a pista
            string[] house = { "Chalet_A", "Chalet_B", "Chalet_C" }; int h = 0;
            foreach (float m in new[] { start - 50f, start + 25f, start + 70f, 760f, 800f, 850f, 1500f, 1545f, 1590f, 2280f, 2330f, 2380f, end - 130f, end - 80f, end - 35f, end + 25f })
                for (int s = -1; s <= 1; s += 2)
                    if (Side(kit, house[h++ % 3], m + s * 9f, s * (26f + (h % 3) * 3f), 74f, 1.15f, 8.5f, 0.8f)) { }

            // torcida na largada, nas vilas e na chegada
            string[] who = { "Fan_A", "Fan_B", "Fan_C", "Fan_D" };
            foreach (Vector3 z in new[] { new Vector3(start - 40f, start + 95f, 6.5f), new Vector3(740f, 870f, 10f), new Vector3(1490f, 1610f, 10f), new Vector3(2260f, 2400f, 10f), new Vector3(end - 170f, end + 60f, 7.5f) })
                for (float m = z.x; m < z.y; m += z.z)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        if (ctx.Chance(0.15f)) continue;
                        Side(crowd, who[ctx.RangeInt(0, who.Length)], m + ctx.Range(-2f, 2f), s * ctx.Range(17.6f, 20f), ctx.Range(35f, 75f), ctx.Range(0.95f, 1.1f), 1.5f, -1.7f);
                    }

            // piadas pelo caminho
            Side(kit, "Sign_Silencio", start + 130f, 18.5f, 12f, 1.1f, 4f); Side(kit, "Sign_Dias", start + 185f, -18.5f, 12f, 1.1f, 4f);
            Side(kit, "Sign_Bola", 520f, 18.5f, 12f, 1.1f, 4f); Side(kit, "Sign_Multa", 1130f, -18.5f, 12f, 1.1f, 4f); Side(kit, "Sign_Bola", 1840f, -18.5f, 12f, 1.1f, 4f); Side(kit, "Sign_Silencio", 2550f, 18.5f, 12f, 1.1f, 4f);
            foreach (float m in new[] { 930f, 1690f, 2470f }) Side(kit, "Goat", m, ctx.Chance(0.5f) ? 18f : -18f, 80f, 1f, 2f, -1.7f);
            for (float m = 230f; m < end - 180f; m += 21f)
                for (int s = -1; s <= 1; s += 2)
                    if (ctx.Chance(0.6f)) Side(gear, ctx.Chance(0.5f) ? "Drift_A" : "Drift_B", m, s * ctx.Range(19f, 23f), 90f, ctx.Range(0.8f, 1.2f), 2.6f, 0.3f);

            // bandeirinhas atravessando as vilas
            foreach (float m in new[] { start + 45f, 780f, 830f, 1520f, 1570f, 2300f, 2355f, end - 105f, end - 55f })
            {
                int i = ctx.NodeAtMeters(m); Quaternion q = Quaternion.LookRotation(-K.Flat(ctx.NodeFwd(i)));
                kit.Add("Banners", ctx.NodePos(i) + Vector3.up * 11f, q, 1f);
                for (int s = -1; s <= 1; s += 2) kit.Box(ctx.SidePoint(i, s * 16f, 4.6f), new Vector3(0.4f, 13.4f, 0.4f), q, new Color(0.40f, 0.25f, 0.14f));
            }
        }

        private void Curves()
        {
            float last = -99f;
            for (int i = 6; i < ctx.NodeCount - 6; i++)
            {
                float turn = Vector3.SignedAngle(K.Flat(ctx.NodeFwd(i - 2)), K.Flat(ctx.NodeFwd(i + 2)), Vector3.up), m = ctx.MetersAt(i);
                if (Mathf.Abs(turn) < 17f || m - last < 17f) continue;
                Vector3 p = Drop(ctx.SidePoint(i, -Mathf.Sign(turn) * 17.6f), -1.0f);
                if (!Free(p, 1.5f, 13.5f)) continue;
                last = m; Use(p, 3.4f);
                kit.Add("Arrow", p, Quaternion.LookRotation(-K.Flat(ctx.NodeFwd(i - 2))), new Vector3(turn > 0f ? 1.25f : -1.25f, 1.25f, 1.25f));
            }
        }

        private void Forest()
        {
            string[] pine = { "Pine_A", "Pine_B", "Pine_C", "Pine_A" }, rock = { "Rock_A", "Rock_B", "Rock_C" };
            for (int i = 0; i < ctx.NodeCount; i++)
                for (int side = -1; side <= 1; side += 2)
                    for (int k = 0; k < 3; k++)
                    {
                        // fila da frente rala, miolo cheio, fundo ralo
                        float lat = k == 0 ? ctx.Range(20f, 27f) : k == 1 ? ctx.Range(28f, 52f) : ctx.Range(52f, 105f);
                        if (ctx.Chance(k == 0 ? 0.55f : k == 1 ? 0.25f : 0.45f)) continue;
                        Vector3 p = Drop(ctx.SidePoint(i, side * lat) + new Vector3(ctx.Range(-3f, 3f), 0f, ctx.Range(-3f, 3f)), 0.5f);
                        float pl; if (PipeAt(p, out pl) > 0f && Mathf.Abs(pl) < 50f) continue;
                        if (ctx.MinDistanceToRoads(p) < Mathf.Min(lat, 40f) - 4f) continue;      // o lado de dentro da curva não dobra a floresta
                        if (ctx.Chance(0.09f)) { if (Free(p, 3f, 17f)) { kit.Add(rock[ctx.RangeInt(0, 3)], p, Yaw(ctx.Range(0f, 360f)), ctx.Range(0.8f, 1.7f)); Use(p, 3.5f); } continue; }
                        bool small = k == 0 && ctx.Chance(0.4f); float s = ctx.Range(0.85f, 1.3f);
                        if (!Free(p, small ? 1.4f : 2.6f, 17.5f)) continue;
                        kit.Add(small ? "Pine_S" : lat > 38f ? "Pine_Far" : pine[ctx.RangeInt(0, 4)], p, Yaw(ctx.Range(0f, 360f)), s, ctx.Range(0.9f, 1.06f)); Use(p, small ? 1.2f : 2f);
                    }
        }

        // ---------- o que se mexe (precisa da bola pronta) ----------

        public void Movers(Snowball ball)
        {
            AvalancheLife life = root.gameObject.AddComponent<AvalancheLife>();
            // fora do decorRoot: lá tudo vira Batching Static e para de se mexer
            Transform movers = ctx.PlaceEmpty("AlpsMovers", Vector3.zero, Quaternion.identity, ctx.eventsRoot).transform;
            SnowPark park = movers.gameObject.AddComponent<SnowPark>();
            park.track = ctx.track; park.finishMargin = runOut + 25f; park.left = _pipe[0]; park.right = _pipe[1];
            park.ahead = new[] { 30f, 41f, 54f, 66f, 80f, 96f }; park.riders = new SkinnedMeshRenderer[park.ahead.Length];
            string[] who = { "Rider_A", "Rider_B", "Rider_C", "Rider_D" };
            for (int i = 0; i < park.riders.Length; i++)
            {
                GameObject g = new GameObject("Rider_" + i); g.transform.SetParent(movers, false); g.transform.localScale = Vector3.one * 1.12f;
                g.transform.position = ctx.SidePoint(ctx.NodeAtMeters(start + park.ahead[i]), i % 2 == 0 ? 14.6f : -14.6f, 3.1f);
                SkinnedMeshRenderer r = g.AddComponent<SkinnedMeshRenderer>(); r.sharedMesh = gear.MeshOf(who[i % 4]); r.sharedMaterial = gear.material; r.localBounds = new Bounds(Vector3.up * 1.8f, Vector3.one * 6f);
                r.shadowCastingMode = ShadowCastingMode.On; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                if (r.sharedMesh.blendShapeCount < 2) Debug.LogError("[Avalanche] poses do snowboarder não vieram no FBX");
                park.riders[i] = r;
            }
            Material smoke = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/FX/TireSmoke_Mobile.mat");
            if (smoke != null)
            {
                ParticleSystem ps = ctx.PlaceEmpty("SnowSpray", Vector3.zero, Quaternion.identity, movers).AddComponent<ParticleSystem>();
                ParticleSystem.MainModule main = ps.main; main.startLifetime = 0.7f; main.startSpeed = 0f; main.startSize = new ParticleSystem.MinMaxCurve(0.8f, 2f); main.startColor = new Color(1f, 1f, 1f, 0.7f);
                main.maxParticles = 90; main.simulationSpace = ParticleSystemSimulationSpace.World; main.gravityModifier = 0.7f;
                ParticleSystem.EmissionModule e = ps.emission; e.rateOverTime = 0f; ParticleSystem.ShapeModule sh = ps.shape; sh.enabled = false;
                ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = smoke; park.spray = ps;
            }
            Lift(life, movers);
        }

        private void Lift(AvalancheLife life, Transform movers)
        {
            // reta entre dois pontos altos da encosta, cruzando por cima da pista
            int a = ctx.NodeAtMeters(1180f), b = ctx.NodeAtMeters(1480f);
            Vector3 p0 = Drop(ctx.SidePoint(a, 44f)), p1 = Drop(ctx.SidePoint(b, -44f)); Vector3 along = p1 - p0; Quaternion q = Quaternion.LookRotation(K.Flat(along));
            float top0 = p0.y + 20f, top1 = p1.y + 20f;
            for (int i = 0; i < 2; i++) { Vector3 p = i == 0 ? p0 : p1; kit.Loose("Pylon", p + Vector3.up * 3.6f, q, 1f, root, "Pylon_" + i).isStatic = true; }
            life.liftFrom = new Vector3(p0.x, top0, p0.z); life.liftTo = new Vector3(p1.x, top1, p1.z);
            Vector3 r = q * Vector3.right * 4f; ToyBatcher cable = new ToyBatcher(Dir, "AvalancheKit.fbx", "AV_", "AV_Kit", 9999f);
            for (int s = -1; s <= 1; s += 2) cable.Box((life.liftFrom + life.liftTo) * 0.5f + r * s, new Vector3(0.14f, 0.14f, (life.liftTo - life.liftFrom).magnitude), Quaternion.LookRotation(life.liftTo - life.liftFrom), new Color(0.2f, 0.2f, 0.28f));
            cable.Flush(id, root, "Cable");
            life.chairs = new Transform[6];
            for (int i = 0; i < life.chairs.Length; i++)
            {
                GameObject c = kit.Loose("Chair", life.liftFrom, q, 1f, movers, "LiftChair_" + i); life.chairs[i] = c.transform;
                if (i % 2 == 0) { GameObject g = gear.Loose("Sit", c.transform.position, c.transform.rotation, 1f, c.transform); g.transform.localPosition = new Vector3(0f, -4.5f, 0.1f); }
            }
        }

        /// <summary>A bola do kit (raio 5) dentro do objeto que rola e cresce (diâmetro 1).</summary>
        public GameObject Ball(Transform parent)
        {
            GameObject ball = new GameObject("Ball"); ball.transform.SetParent(parent, false);
            GameObject skin = gear.Loose("Ball", Vector3.zero, Quaternion.identity, 0.1f, ball.transform, "Skin");
            Material m = ToyBatcher.Fine(Dir, "AV_Ball", 0.16f, 0.05f, 1f); Cold(m); m.SetFloat("_Tile", 3.2f); m.SetFloat("_Rim", 0.34f);
            skin.transform.localPosition = Vector3.zero; skin.GetComponent<MeshRenderer>().sharedMaterial = m;
            skin.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            return ball;
        }

        /// <summary>Neve empurrada na base da bola (malha de raio 1).</summary>
        public Transform Wake(Transform parent) { return gear.Loose("Wake", ctx.NodePos(1), Quaternion.identity, 5f, parent).transform; }
    }
}
