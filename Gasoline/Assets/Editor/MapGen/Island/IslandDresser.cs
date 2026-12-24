using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using D = Gasoline.EditorTools.IslandTrackData;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Cenário da Ilha do Vulcão: terreno, mar, mapa de cor com sombra assada, pista, caverna,
    /// píer, vegetação e marcos. Só visual: colisão de corrida continua sendo a do MapBuilder.
    /// </summary>
    public class IslandDresser
    {
        public const float SeaY = -2.5f;
        public static readonly Vector3 Volcano = new Vector3(155f, 0f, 319f);
        private const float VaultH = 13f;                 // altura do teto da caverna
        private const float MapSize = 768f;
        private const int MapPx = 1024;
        private const float GridStep = 4.8f;
        private const int GridN = 161;                    // 160 células
        private static readonly Vector2 MapOrigin = new Vector2(10f - MapSize * 0.5f, 195f - MapSize * 0.5f);

        private readonly MapBuildContext ctx;
        public readonly IslandBatcher kit;
        private readonly System.Random rng = new System.Random(4711);
        private readonly List<Vector3> open = new List<Vector3>();     // xz do asfalto a céu aberto, y = cota do terreno
        private readonly List<float> openHalf = new List<float>();
        private readonly List<Vector3> all = new List<Vector3>();      // todo asfalto visível, para afastar peças
        private readonly List<float> allHalf = new List<float>();
        private readonly List<Vector3> pier = new List<Vector3>();
        private readonly List<Vector3> reserved = new List<Vector3>(); // xz + raio em y
        private readonly float[,] H = new float[GridN, GridN];
        private Vector3 caveA, caveB, caveDir, caveRight;
        private float caveLen;
        private float[] baseY;
        public readonly List<Transform> floaters = new List<Transform>();
        public readonly List<Transform> claws = new List<Transform>();
        private Material roadMat, landMat, seaMat, lavaMat;

        public IslandDresser(MapBuildContext c) { ctx = c; kit = new IslandBatcher(); }

        public Vector3 CaveMouth { get { return caveA; } }
        public Vector3 CaveDir { get { return caveDir; } }
        public Material LavaMaterial { get { return lavaMat; } }

        // ---------- utilidades ----------

        private float R(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }
        private T Pick<T>(params T[] o) { return o[rng.Next(o.Length)]; }
        public int Node(float s) { return ctx.NodeAt(s / D.Total); }
        private float S(int node) { return node * D.Total / ctx.NodeCount; }
        private static bool In(float s, float a, float b) { return s >= a && s < b; }
        private bool OnPier(float s) { return In(s, D.S_pier - 6f, D.S_final + 8f); }

        private static float Noise(float x, float z, float f, float seed)
        {
            return Mathf.PerlinNoise(x * f + 100f + seed * 17.3f, z * f + 100f + seed * 9.1f);
        }

        private static float Smooth(float a, float b, float x) { return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x)); }

        public float Ground(float x, float z)
        {
            float gx = Mathf.Clamp((x - MapOrigin.x) / GridStep, 0f, GridN - 1.001f), gz = Mathf.Clamp((z - MapOrigin.y) / GridStep, 0f, GridN - 1.001f);
            int i = (int)gx, j = (int)gz;
            float u = gx - i, v = gz - j;
            // mesma diagonal dos triângulos da malha: a peça encosta no chão que se vê
            return u > v ? H[i, j] + u * (H[i + 1, j] - H[i, j]) + v * (H[i + 1, j + 1] - H[i + 1, j])
                         : H[i, j] + v * (H[i, j + 1] - H[i, j]) + u * (H[i + 1, j + 1] - H[i, j + 1]);
        }

        private float EdgeDistance(List<Vector3> pts, List<float> half, float x, float z)
        {
            float best = 9999f;
            for (int i = 0; i < pts.Count; i++)
            {
                float dx = pts[i].x - x, dz = pts[i].z - z, d = Mathf.Sqrt(dx * dx + dz * dz) - half[i];
                if (d < best) best = d;
            }
            return best;
        }

        public void Reserve(Vector3 p, float radius) { reserved.Add(new Vector3(p.x, radius, p.z)); }

        private bool Free(Vector3 p, float radius)
        {
            for (int i = 0; i < reserved.Count; i++)
            {
                float dx = reserved[i].x - p.x, dz = reserved[i].z - p.z, r = reserved[i].y + radius;
                if (dx * dx + dz * dz < r * r) return false;
            }
            return EdgeDistance(all, allHalf, p.x, p.z) > radius;
        }

        // ---------- montagem ----------

        public void Dress()
        {
            Prepare();
            Heights();
            Textures();
            Transform setRoot = ctx.PlaceEmpty("Island", Vector3.zero, Quaternion.identity, ctx.decorRoot).transform;
            List<GameObject> land = Terrain(setRoot);
            Cave();
            Landmarks();
            Pier();
            Vegetation();
            Lava(setRoot);
            PadChevrons();
            SinkDetourCollider();
            List<GameObject> set = kit.Flush(ctx, setRoot);
            RoadVisual();
            Sea(setRoot);
            BakeMap(land, set);
            Debug.Log("[Ilha] " + set.Count + " malhas de cenário, " + kit.Triangles + " triângulos; terreno em " + land.Count + " pedaços.");
        }

        private void Prepare()
        {
            int n = ctx.NodeCount;
            // cota do terreno sob a pista: ignora a rampa do salto (o terreno fica embaixo dela)
            baseY = new float[n];
            for (int i = 0; i < n; i++)
            {
                float s = S(i), y = ctx.NodePos(i).y;
                if (In(s, D.S_salto, D.S_labio + 45f)) y = Mathf.Min(y, Mathf.Lerp(12.9f, 10.4f, Mathf.InverseLerp(D.S_salto, D.S_labio + 20f, s)));
                baseY[i] = y;
            }
            float hw = ctx.HalfWidth + ctx.blueprint.shoulderWidth;
            for (int i = 0; i < n; i++)
            {
                Vector3 p = ctx.NodePos(i); p.y = baseY[i];
                all.Add(p); allHalf.Add(hw);
                if (OnPier(S(i))) { pier.Add(p); continue; }
                open.Add(p); openHalf.Add(hw);
            }

            // caverna: trecho reto do desvio
            MapBuildContext.Corridor c = ctx.detourCorridors[0];
            caveA = BlueprintIsland.CaveA; caveB = BlueprintIsland.CaveB;
            caveA.y = NearestY(c.points, caveA); caveB.y = NearestY(c.points, caveB);
            caveDir = caveB - caveA; caveDir.y = 0f; caveLen = caveDir.magnitude; caveDir /= caveLen;
            caveRight = Vector3.Cross(Vector3.up, caveDir);
            for (int i = 0; i < c.points.Count; i++)
            {
                float along, side; CaveSpace(c.points[i].x, c.points[i].z, out along, out side);
                if (along > 2f && along < caveLen - 2f && Mathf.Abs(side) < 8f) continue;
                open.Add(c.points[i]); openHalf.Add(c.halfWidth);
                all.Add(c.points[i]); allHalf.Add(c.halfWidth);
            }
        }

        private static float NearestY(List<Vector3> pts, Vector3 p) { float y; MapBuildContext.DistanceToPolyline(pts, p, out y); return y; }

        private void CaveSpace(float x, float z, out float along, out float side)
        {
            float dx = x - caveA.x, dz = z - caveA.z;
            along = dx * caveDir.x + dz * caveDir.z;
            side = dx * caveRight.x + dz * caveRight.z;
        }

        private float CaveY(float along) { return Mathf.Lerp(caveA.y, caveB.y, along / caveLen); }

        private static float Cone(float r)
        {
            if (r < 15f) return 62f;
            if (r < 20f) return Mathf.Lerp(62f, 72f, (r - 15f) / 5f);
            if (r > 86f) return -20f;
            return 3f + 69f * Mathf.Pow(1f - (r - 20f) / 66f, 1.45f);
        }

        private float HeightAt(float x, float z)
        {
            float best = 9999f, sw = 0f, sy = 0f;
            for (int i = 0; i < open.Count; i++)
            {
                float dx = open[i].x - x, dz = open[i].z - z, dd = dx * dx + dz * dz;
                float d = Mathf.Sqrt(dd) - openHalf[i];
                if (d < best) best = d;
                float w = 1f / ((dd + 4f) * (dd + 4f));
                sw += w; sy += w * open[i].y;
            }
            float yb = sy / sw;
            float pierD = 9999f;
            for (int i = 0; i < pier.Count; i++) pierD = Mathf.Min(pierD, Mathf.Sqrt((pier[i].x - x) * (pier[i].x - x) + (pier[i].z - z) * (pier[i].z - z)));

            float vr = Mathf.Sqrt((x - Volcano.x) * (x - Volcano.x) + (z - Volcano.z) * (z - Volcano.z));
            float beach = Smooth(70f, 20f, z);                        // sul: praia larga e baixa
            float width = Mathf.Lerp(34f, 52f, beach) + 30f * (Noise(x, z, 0.012f, 1f) - 0.35f);
            if (vr < 125f) width = Mathf.Max(width, 60f);             // o vulcão fica sempre em terra firme
            float hills = Smooth(3f, 24f, best) * (1f - beach) * (10f * Noise(x, z, 0.028f, 2f) - 1.5f);
            float top = yb - 0.55f - Smooth(0f, 6f, best) * 0.35f + hills;
            float fall = Smooth(width * 0.35f, width, best);
            float h = Mathf.Lerp(top, -7.5f, Mathf.Pow(fall, 1.25f));
            h = Mathf.Lerp(h, -7.5f, Smooth(34f, 15f, pierD) * Smooth(-2f, 14f, best));

            if (vr < 90f)
            {
                float cone = Cone(vr) + (vr > 21f ? 5f * (Noise(x, z, 0.05f, 3f) - 0.5f) : 0f);
                float cut = yb - 0.55f + Mathf.Max(0f, best - 1.2f) * 1.75f + Mathf.Pow(Mathf.Max(0f, best - 8f), 2f) * 0.045f;   // barranco subindo da beira da pista
                h = Mathf.Max(h, Mathf.Min(cone, cut));
                float along, side; CaveSpace(x, z, out along, out side);
                if (along > 4.5f && along < caveLen - 4.5f)
                {
                    float roof = CaveY(along) + VaultH + 7f + 3f * Noise(x, z, 0.09f, 4f);
                    h = Mathf.Max(h, Mathf.Lerp(roof, h, Smooth(21f, 34f, Mathf.Abs(side))));
                }
            }
            // nunca acima do asfalto
            if (best < 1.5f) h = Mathf.Min(h, yb - 0.55f);
            return h;
        }

        private void Heights()
        {
            for (int j = 0; j < GridN; j++)
                for (int i = 0; i < GridN; i++) H[i, j] = HeightAt(MapOrigin.x + i * GridStep, MapOrigin.y + j * GridStep);
            // o triângulo entre dois vértices não pode atravessar o asfalto
            List<float> hw = openHalf;
            for (int k = 0; k < open.Count; k++)
            {
                float rad = hw[k] + 1f;
                int i0 = Mathf.Max(0, Mathf.FloorToInt((open[k].x - rad - MapOrigin.x) / GridStep)), i1 = Mathf.Min(GridN - 1, Mathf.CeilToInt((open[k].x + rad - MapOrigin.x) / GridStep));
                int j0 = Mathf.Max(0, Mathf.FloorToInt((open[k].z - rad - MapOrigin.y) / GridStep)), j1 = Mathf.Min(GridN - 1, Mathf.CeilToInt((open[k].z + rad - MapOrigin.y) / GridStep));
                for (int j = j0; j <= j1; j++)
                    for (int i = i0; i <= i1; i++)
                    {
                        float dx = MapOrigin.x + i * GridStep - open[k].x, dz = MapOrigin.y + j * GridStep - open[k].z;
                        if (dx * dx + dz * dz < rad * rad) H[i, j] = Mathf.Min(H[i, j], open[k].y - 0.5f);
                    }
            }
        }

        // ---------- texturas e materiais ----------

        private static Texture2D SaveTexture(string file, Color32[] px, int w, bool srgb, bool clamp)
        {
            string path = IslandBatcher.ArtDir + file;
            Texture2D t = new Texture2D(w, w, TextureFormat.RGBA32, false);
            t.SetPixels32(px); t.Apply();
            File.WriteAllBytes(path, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path);
            TextureImporter ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.alphaIsTransparency = false; ti.sRGBTexture = srgb; ti.mipmapEnabled = true;
            ti.wrapMode = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            ti.maxTextureSize = 2048; ti.anisoLevel = clamp ? 1 : 4;
            ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static float TileNoise(float[,] g, int f, float u, float v)
        {
            float x = u * f, y = v * f; int i = (int)x, j = (int)y; float a = x - i, b = y - j; a = a * a * (3 - 2 * a); b = b * b * (3 - 2 * b);
            i %= f; j %= f; int i1 = (i + 1) % f, j1 = (j + 1) % f;
            return Mathf.Lerp(Mathf.Lerp(g[i, j], g[i1, j], a), Mathf.Lerp(g[i, j1], g[i1, j1], a), b);
        }

        private void Textures()
        {
            const int N = 256;
            System.Random r = new System.Random(5);
            int[] fr = { 5, 11, 23 };
            float[][,] g = new float[3][,];
            for (int o = 0; o < 3; o++) { g[o] = new float[fr[o], fr[o]]; for (int i = 0; i < fr[o]; i++) for (int j = 0; j < fr[o]; j++) g[o][i, j] = (float)r.NextDouble(); }
            Vector2[] cells = new Vector2[30];
            for (int i = 0; i < cells.Length; i++) cells[i] = new Vector2((i % 6 + 0.1f + 0.8f * (float)r.NextDouble()) / 6f, (i / 6 + 0.1f + 0.8f * (float)r.NextDouble()) / 5f);
            Color32[] px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = x / (float)N, v = y / (float)N;
                    float f = TileNoise(g[0], fr[0], u, v) * 0.5f + TileNoise(g[1], fr[1], u, v) * 0.3f + TileNoise(g[2], fr[2], u, v) * 0.2f;
                    float d1 = 9f, d2 = 9f;
                    for (int k = 0; k < cells.Length; k++)
                    {
                        float dx = Mathf.Abs(cells[k].x - u), dy = Mathf.Abs(cells[k].y - v); dx = Mathf.Min(dx, 1f - dx); dy = Mathf.Min(dy, 1f - dy);
                        float d = Mathf.Sqrt(dx * dx + dy * dy); if (d < d1) { d2 = d1; d1 = d; } else if (d < d2) d2 = d;
                    }
                    float c = 1f - Mathf.Clamp01((d2 - d1) * 9f);
                    px[y * N + x] = new Color(Mathf.Clamp01((f - 0.5f) * 1.6f + 0.5f), c, 0f, 1f);
                }
            Texture2D detail = SaveTexture("IS_Detail.png", px, N, false, false);

            string roadPath = IslandBatcher.ArtDir + "IS_Road.png";
            TextureImporter ti = (TextureImporter)AssetImporter.GetAtPath(roadPath);
            if (ti.anisoLevel != 8) { ti.anisoLevel = 8; ti.wrapMode = TextureWrapMode.Repeat; ti.mipmapEnabled = true; ti.SaveAndReimport(); }

            Vector4 rect = new Vector4(MapOrigin.x, MapOrigin.y, 1f / MapSize, 0f);
            roadMat = IslandBatcher.Mat("IS_RoadMat", "Gasoline/IslandRoad");
            landMat = IslandBatcher.Mat("IS_Land", "Gasoline/IslandLand");
            seaMat = IslandBatcher.Mat("IS_Sea", "Gasoline/IslandWater");
            lavaMat = IslandBatcher.Mat("IS_Lava", "Gasoline/IslandLava");
            roadMat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(roadPath);
            roadMat.SetVector("_Rect", rect); landMat.SetVector("_Rect", rect); seaMat.SetVector("_Rect", rect);
            landMat.SetTexture("_Detail", detail); seaMat.SetTexture("_Detail", detail); lavaMat.SetTexture("_Detail", detail);
        }

        private static Color Hex(int h) { return new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f); }

        private Color Albedo(float x, float z, float h)
        {
            float vr = Mathf.Sqrt((x - Volcano.x) * (x - Volcano.x) + (z - Volcano.z) * (z - Volcano.z));
            float n = Noise(x, z, 0.06f, 5f), n2 = Noise(x, z, 0.017f, 6f), n3 = Noise(x, z, 0.21f, 7f);
            if (h < SeaY)
            {
                float d = SeaY - h;
                Color c = Color.Lerp(Hex(0xA6F2DF), Hex(0x35D2D6), Mathf.Clamp01(d / 1.4f));
                return Color.Lerp(c, Hex(0x1493D0), Smooth(1.2f, 4.9f, d + (n2 - 0.5f)));
            }
            Color sand = Color.Lerp(Hex(0xF7DFA3), Hex(0xEBC684), n);
            Color grass = Color.Lerp(Hex(0x5FB83A), Hex(0x9AD548), Mathf.Clamp01(n2 * 1.5f - 0.25f));
            grass = Color.Lerp(grass, Hex(0x35963F), Smooth(0.55f, 0.75f, n) * 0.7f);
            if (n3 > 0.72f) grass = Color.Lerp(grass, Hex(0xC4E35A), 0.35f);
            float road = EdgeDistance(open, openHalf, x, z);
            float toGrass = Smooth(0.5f, 1.5f, h + (n - 0.5f) * 2.4f) * Smooth(1.6f, 4.2f, road + (n3 - 0.5f) * 3f);
            Color o = Color.Lerp(sand, grass, toGrass);
            if (h < SeaY + 0.9f) o = Color.Lerp(o, Hex(0xC9A268), 0.55f);   // areia molhada
            float volc = Smooth(100f, 80f, vr + (n - 0.5f) * 22f);
            Color ash = Color.Lerp(Hex(0x66505F), Hex(0x806268), n2);
            ash = Color.Lerp(ash, Hex(0x4C3B52), Smooth(30f, 66f, h) * 0.7f + Smooth(0.55f, 0.7f, n) * 0.3f);
            ash = Color.Lerp(ash, Hex(0xC65A34), Smooth(28f, 17f, vr) * 0.6f);
            return Color.Lerp(o, ash, volc);
        }

        // ---------- terreno ----------

        private List<GameObject> Terrain(Transform parent)
        {
            List<GameObject> made = new List<GameObject>();
            const int block = 32;
            for (int bj = 0; bj < GridN - 1; bj += block)
                for (int bi = 0; bi < GridN - 1; bi += block)
                {
                    List<Vector3> v = new List<Vector3>(), nn = new List<Vector3>(); List<Color32> c = new List<Color32>(); List<int> t = new List<int>();
                    Dictionary<int, int> map = new Dictionary<int, int>();
                    for (int j = bj; j < Mathf.Min(bj + block, GridN - 1); j++)
                        for (int i = bi; i < Mathf.Min(bi + block, GridN - 1); i++)
                        {
                            float a = H[i, j], b = H[i + 1, j], d = H[i, j + 1], e = H[i + 1, j + 1];
                            float hi = Mathf.Max(Mathf.Max(a, b), Mathf.Max(d, e)), lo = Mathf.Min(Mathf.Min(a, b), Mathf.Min(d, e));
                            if (hi < SeaY - 0.8f) continue;
                            if (CrossesMouth(i, j, hi, lo)) continue;
                            int p = V(i, j, v, nn, c, map), q = V(i + 1, j, v, nn, c, map), r = V(i, j + 1, v, nn, c, map), s = V(i + 1, j + 1, v, nn, c, map);
                            t.Add(p); t.Add(s); t.Add(q); t.Add(p); t.Add(r); t.Add(s);
                        }
                    if (t.Count == 0) continue;
                    Mesh m = new Mesh();
                    m.SetVertices(v); m.SetNormals(nn); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds();
                    string name = "Land_" + bi / block + "_" + bj / block;
                    m = MapAssets.SaveMesh(m, ctx.blueprint.trackId, name);
                    made.Add(IslandBatcher.Renderer(name, m, landMat, parent));
                }
            return made;
        }

        /// <summary>Quadrado do terreno que taparia a boca da caverna.</summary>
        private bool CrossesMouth(int i, int j, float hi, float lo)
        {
            float x = MapOrigin.x + (i + 0.5f) * GridStep, z = MapOrigin.y + (j + 0.5f) * GridStep, along, side;
            CaveSpace(x, z, out along, out side);
            if (Mathf.Abs(side) > 11.5f || along < -5f || along > caveLen + 5f) return false;
            float y = CaveY(Mathf.Clamp(along, 0f, caveLen));
            return hi > y + 0.4f && lo < y + VaultH;
        }

        private int V(int i, int j, List<Vector3> v, List<Vector3> n, List<Color32> c, Dictionary<int, int> map)
        {
            int key = j * GridN + i, at;
            if (map.TryGetValue(key, out at)) return at;
            int i0 = Mathf.Max(0, i - 1), i1 = Mathf.Min(GridN - 1, i + 1), j0 = Mathf.Max(0, j - 1), j1 = Mathf.Min(GridN - 1, j + 1);
            float x = MapOrigin.x + i * GridStep, z = MapOrigin.y + j * GridStep;
            v.Add(new Vector3(x, H[i, j], z));
            n.Add(new Vector3((H[i0, j] - H[i1, j]) / ((i1 - i0) * GridStep), 1f, (H[i, j0] - H[i, j1]) / ((j1 - j0) * GridStep)).normalized);
            float vr = Vector2.Distance(new Vector2(x, z), new Vector2(Volcano.x, Volcano.z));
            c.Add(Color.Lerp(Hex(0x7A5A70), Hex(0xC99A6B), Smooth(80f, 104f, vr)));
            map[key] = at = v.Count - 1;
            return at;
        }

        private void Sea(Transform parent)
        {
            const int n = 24; const float size = 1900f;
            List<Vector3> v = new List<Vector3>(); List<int> t = new List<int>();
            for (int j = 0; j <= n; j++) for (int i = 0; i <= n; i++) v.Add(new Vector3((i / (float)n - 0.5f) * size + 10f, SeaY, (j / (float)n - 0.5f) * size + 195f));
            for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) { int a = j * (n + 1) + i; t.Add(a); t.Add(a + n + 1); t.Add(a + n + 2); t.Add(a); t.Add(a + n + 2); t.Add(a + 1); }
            Mesh m = new Mesh(); m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            IslandBatcher.Renderer("Sea", MapAssets.SaveMesh(m, ctx.blueprint.trackId, "Sea"), seaMat, parent);
        }

        // ---------- caverna ----------

        private void Cave()
        {
            // abóbada: 9 pontos por anel, com lava nas canaletas dos dois lados
            const int seg = 9; const float step = 6f;
            int rings = Mathf.CeilToInt((caveLen + 6f) / step);
            Vector3[,] p = new Vector3[rings + 1, seg]; Color[,] c = new Color[rings + 1, seg];
            for (int r = 0; r <= rings; r++)
            {
                float along = -3f + r * (caveLen + 6f) / rings;
                Vector3 o = caveA + caveDir * along; o.y = CaveY(along) - 1.2f;
                for (int k = 0; k < seg; k++)
                {
                    float a = Mathf.PI * k / (seg - 1f);
                    float bump = r == 0 || r == rings ? 1f : R(0.96f, 1.12f);
                    p[r, k] = o + caveRight * (-Mathf.Cos(a) * 15.5f * bump) + Vector3.up * (Mathf.Pow(Mathf.Max(0f, Mathf.Sin(a)), 0.75f) * (VaultH + 1.2f) * bump);
                    float low = 1f - Mathf.Sin(a);
                    c[r, k] = Color.Lerp(Hex(0x5E4560), Hex(0xFF7A2E), low * low * 0.85f) * R(0.88f, 1.08f);
                }
            }
            for (int r = 0; r < rings; r++)
                for (int k = 0; k < seg - 1; k++)
                    kit.Quad(p[r, k], p[r, k + 1], p[r + 1, k + 1], p[r + 1, k], c[r, k], c[r, k + 1], c[r + 1, k + 1], c[r + 1, k], 0.72f);

            for (float s = 10f; s < caveLen - 6f; s += 11f)
                for (int k = -1; k <= 1; k += 2)
                {
                    Vector3 q = caveA + caveDir * (s + R(-3f, 3f)) + caveRight * (k * R(12.5f, 14f)); q.y = CaveY(s) - 0.6f;
                    kit.Add(Pick("Crystal_A", "Crystal_B"), q, Quaternion.Euler(0f, R(0f, 360f), k * R(5f, 18f)), R(0.8f, 1.35f));
                }
            Quaternion back = Quaternion.LookRotation(-caveDir, Vector3.up);
            kit.Add("VolcanoMouth", caveA + Vector3.down * 0.4f, back, 1f);
            kit.Add("VolcanoMouth", new Vector3(caveB.x, caveB.y - 0.4f, caveB.z), Quaternion.LookRotation(caveDir, Vector3.up), 1f);
            Reserve(caveA, 20f); Reserve(caveB, 20f);
        }

        private void Strip(List<Vector3> v, List<Vector2> uv, List<int> t, List<Vector3> left, List<Vector3> right)
        {
            float d = 0f; int s = v.Count;
            for (int i = 0; i < left.Count; i++)
            {
                if (i > 0) d += Vector3.Distance(left[i], left[i - 1]);
                v.Add(left[i]); v.Add(right[i]); uv.Add(new Vector2(0f, d)); uv.Add(new Vector2(Vector3.Distance(left[i], right[i]), d));
                if (i > 0) { int a = s + (i - 1) * 2; t.Add(a); t.Add(a + 2); t.Add(a + 1); t.Add(a + 1); t.Add(a + 2); t.Add(a + 3); }
            }
        }

        private void Lava(Transform parent)
        {
            List<Vector3> v = new List<Vector3>(); List<Vector2> uv = new List<Vector2>(); List<int> t = new List<int>();
            // cratera
            int c0 = v.Count; v.Add(new Vector3(Volcano.x, 66f, Volcano.z)); uv.Add(Vector2.zero);
            for (int i = 0; i <= 18; i++)
            {
                float a = i * Mathf.PI * 2f / 18f; Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 18.5f;
                v.Add(new Vector3(Volcano.x, 65.5f, Volcano.z) + d); uv.Add(new Vector2(d.x, d.z));
                if (i > 0) { t.Add(c0); t.Add(c0 + i + 1); t.Add(c0 + i); }
            }
            // escorridos no cone: param acima da pista e fora das bocas
            float[] ang = { 262f, 300f, 208f, 72f, 172f };
            for (int k = 0; k < ang.Length; k++)
            {
                List<Vector3> l = new List<Vector3>(), r = new List<Vector3>();
                float end = R(38f, 52f), a0 = ang[k] * Mathf.Deg2Rad;
                for (float rad = 16f; rad <= end; rad += 2.4f)
                {
                    float a = a0 + Mathf.Sin(rad * 0.16f + k) * 0.10f, w = Mathf.Lerp(4.2f, 1.1f, (rad - 16f) / (end - 16f)) + Mathf.Sin(rad * 0.7f) * 0.5f;
                    Vector3 o = Volcano + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * rad, side = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a));
                    Vector3 pl = o - side * w, pr = o + side * w;
                    float lift = 0.9f;
                    pl.y = Mathf.Max(Ground(pl.x, pl.z), Ground(o.x, o.z) - 0.6f) + lift; pr.y = Mathf.Max(Ground(pr.x, pr.z), Ground(o.x, o.z) - 0.6f) + lift;
                    l.Add(pl); r.Add(pr);
                }
                Strip(v, uv, t, l, r);
            }
            // rios dentro da caverna
            for (int k = -1; k <= 1; k += 2)
            {
                List<Vector3> l = new List<Vector3>(), r = new List<Vector3>();
                for (float s = 0f; s <= caveLen; s += 8f)
                {
                    Vector3 o = caveA + caveDir * s; o.y = CaveY(s) - 0.55f;
                    l.Add(o + caveRight * (k * 10f)); r.Add(o + caveRight * (k * 15.6f));
                }
                Strip(v, uv, t, l, r);
            }
            Mesh m = new Mesh(); m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            IslandBatcher.Renderer("Lava", MapAssets.SaveMesh(m, ctx.blueprint.trackId, "Lava"), lavaMat, parent);
        }

        // ---------- marcos ----------

        private Vector3 Side(int node, float lat, float sink = 0.15f)
        {
            Vector3 p = ctx.SidePoint(node, lat); p.y = Ground(p.x, p.z) - sink; return p;
        }

        private Quaternion FaceRoad(int node, float lat) { return Quaternion.LookRotation(-ctx.NodeRight(node) * Mathf.Sign(lat), Vector3.up); }
        private Quaternion FaceTraffic(int node) { return Quaternion.LookRotation(-ctx.NodeFwd(node), Vector3.up); }

        private void Put(string piece, int node, float lat, float scale, float radius, float yaw = 0f, bool traffic = false)
        {
            Vector3 p = Side(node, lat);
            kit.Add(piece, p, (traffic ? FaceTraffic(node) : FaceRoad(node, lat)) * Quaternion.Euler(0f, yaw, 0f), scale);
            Reserve(p, radius);
        }

        private void Landmarks()
        {
            float edge = ctx.HalfWidth + ctx.blueprint.shoulderWidth;
            // largada
            kit.Add("StartArch", ctx.NodePos(0) + Vector3.down * 0.3f, FaceTraffic(0), 1f);
            for (int s = -1; s <= 1; s += 2) Reserve(ctx.SidePoint(0, 17f * s), 5f);
            Put("TotemPole", Node(D.S_largada + 98f), 20f, 1.2f, 6f, 20f, true);
            Put("TotemPole", Node(D.S_largada + 98f), -20f, 1.2f, 6f, -20f, true);

            // plateia de pássaros e barracas na reta
            for (float s = -150f; s < 95f; s += 8.5f)
            {
                int n = ctx.Wrap(Node(Mathf.Repeat(s, D.Total)));
                for (int k = -1; k <= 1; k += 2)
                {
                    if (rng.NextDouble() < 0.35) continue;
                    float lat = k * R(edge + 2.2f, edge + 4.5f); Vector3 p = Side(n, lat);
                    if (!Free(p, 1.2f)) continue;
                    kit.Add(Pick("Bird_A", "Bird_B", "Bird_C"), p, FaceRoad(n, lat) * Quaternion.Euler(0f, R(-25f, 25f), 0f), R(0.9f, 1.25f)); Reserve(p, 1.4f);
                }
            }
            float[] huts = { -128f, -72f, 46f };
            for (int i = 0; i < huts.Length; i++) Put("Hut", Node(Mathf.Repeat(huts[i], D.Total)), (i % 2 == 0 ? 1f : -1f) * 26f, 1.15f, 9f);
            float[] bunt = { -110f, -58f, 38f, 74f };
            for (int i = 0; i < bunt.Length; i++) kit.Add("Bunting", ctx.NodePos(Node(Mathf.Repeat(bunt[i], D.Total))), FaceTraffic(Node(Mathf.Repeat(bunt[i], D.Total))), 1f);

            // concha gigante na curva 1, mirante de quem freia
            Put("Shell", Node(D.S_concha + 34f), 25f, 3.6f, 10f);
            Put("Starfish", Node(D.S_concha + 60f), 21f, 3f, 5f);

            // selva: tronco oco e totens
            int log = Node(D.S_selva + 112f);
            kit.Add("LogTunnel", ctx.NodePos(log) + Vector3.down * 0.5f, FaceTraffic(log), 1f);
            for (int s = -1; s <= 1; s += 2) for (int k = -1; k <= 1; k++) Reserve(ctx.SidePoint(ctx.Wrap(log + k * 2), 18f * s), 6f);
            Reserve(ctx.SidePoint(log, 26f), 7f); Reserve(ctx.SidePoint(log, -26f), 7f);
            Put("Totem_A", Node(D.S_selva + 48f), -22f, 1.2f, 7f, 25f);
            Put("Totem_B", Node(D.S_selva + 182f), 22f, 1.2f, 7f, -25f);
            Put("Totem_C", Node(D.S_subida - 4f), 23f, 1.3f, 6f, -40f);

            // vulcão: arco de pedra
            int arch = Node(D.S_vulcao + 140f);
            kit.Add("RockArch", ctx.NodePos(arch) + Vector3.down * 1f, FaceTraffic(arch), 1.05f);
            for (int s = -1; s <= 1; s += 2) Reserve(ctx.SidePoint(arch, 20f * s), 8f);

            // salto: totens na boca da rampa e nas laterais do pouso
            for (int s = -1; s <= 1; s += 2)
            {
                Put("Totem_A", Node(D.S_salto + 30f), 21f * s, 1.35f, 8f, 28f * s, true);
                Put("Totem_C", Node(D.S_labio + 62f), 21f * s, 1.2f, 6f, 28f * s, true);
                Put("Torch", Node(D.S_labio - 4f), 15.6f * s, 1.5f, 1.5f);
            }

            // caranguejo gigante na lagoa, com as garras por cima do píer
            int cn = Node(D.S_pier + 78f);
            Vector3 cp = ctx.SidePoint(cn, -33f); cp.y = SeaY - 0.6f;
            Quaternion cr = FaceRoad(cn, -1f);
            Transform crab = ctx.PlaceEmpty("Crab", cp, cr, ctx.decorRoot).transform;
            kit.Add("CrabBody", cp, cr, 1f); Reserve(cp, 20f);
            for (int s = -1; s <= 1; s += 2)
            {
                GameObject arm = kit.Loose("CrabArm", cp + cr * new Vector3(14f * s, 7.5f, 4f), cr * Quaternion.Euler(0f, -10f * s, 0f), 1f, crab, "CrabArm_" + (s < 0 ? "L" : "R"));
                arm.transform.localScale = new Vector3(s < 0 ? -1f : 1f, 1f, 1f);
                claws.Add(arm.transform);
            }

            // navio encalhado na lagoa
            Vector3 w = new Vector3(20f, SeaY - 1.5f, 112f);
            kit.Add("Wreck", w, Quaternion.Euler(6f, 215f, 14f), 1.35f); Reserve(w, 24f);

            // pilares no mar
            int put = 0;
            for (int i = 0; i < 400 && put < 26; i++)
            {
                Vector3 p = new Vector3(R(-420f, 440f), 0f, R(-190f, 560f));
                float e = EdgeDistance(all, allHalf, p.x, p.z);
                bool inMap = p.x > MapOrigin.x && p.x < MapOrigin.x + MapSize && p.z > MapOrigin.y && p.z < MapOrigin.y + MapSize;
                if (e < 24f || e > 210f || (inMap && Ground(p.x, p.z) > SeaY - 1.2f) || !Free(p, 14f)) continue;
                p.y = SeaY - 1.5f;
                kit.Add(Pick("SeaStack_A", "SeaStack_B", "SeaStack_C"), p, Quaternion.Euler(0f, R(0f, 360f), 0f), R(0.9f, 1.9f) * (e > 90f ? 1.5f : 1f));
                Reserve(p, 24f); put++;
            }

            // balões e nuvens (soltos: flutuam)
            Transform sky = ctx.PlaceEmpty("SkyProps", Vector3.zero, Quaternion.identity, ctx.decorRoot).transform;
            Vector3[] bal = { new Vector3(70f, 46f, 72f), new Vector3(-40f, 58f, 150f), new Vector3(-120f, 44f, 60f), new Vector3(262f, 60f, 60f), new Vector3(-30f, 52f, 385f), new Vector3(-250f, 56f, 230f), new Vector3(60f, 70f, -95f) };
            string[] kinds = { "Balloon_A", "Balloon_B", "Balloon_C" };
            for (int i = 0; i < bal.Length; i++) floaters.Add(kit.Loose(kinds[i % 3], bal[i], Quaternion.Euler(0f, i * 50f, 0f), 1.5f, sky).transform);
            for (int i = 0; i < 14; i++)
            {
                float a = i * Mathf.PI * 2f / 14f + R(-0.15f, 0.15f), rad = R(330f, 430f);
                kit.Add(Pick("Cloud_A", "Cloud_B", "Cloud_C"), new Vector3(10f + Mathf.Cos(a) * rad, R(85f, 150f), 195f + Mathf.Sin(a) * rad), Quaternion.Euler(0f, 90f - a * Mathf.Rad2Deg, 0f), R(1.3f, 2.1f));
            }

            Arrows();
        }

        private void Arrows()
        {
            // setas do lado de fora das curvas, viradas para quem chega
            float[,] turns = { { D.S_concha, D.S_selva }, { D.S_vulcao + 10f, D.S_vulcao + 90f }, { D.S_grampo1, D.S_ligacao }, { D.S_grampo2, D.S_praia2 }, { D.S_final, D.S_chegada } };
            for (int k = 0; k < turns.GetLength(0); k++)
                for (float s = turns[k, 0] + 6f; s < turns[k, 1] - 6f; s += 15f)
                {
                    int n = Node(s);
                    float turn = Vector3.SignedAngle(ctx.NodeFwd(n - 1), ctx.NodeFwd(n + 1), Vector3.up);
                    float outer = turn > 0f ? -1f : 1f;                       // curva à direita: fora = esquerda
                    Vector3 p = ctx.SidePoint(n, outer * 15.4f); p.y = OnPier(s) ? ctx.NodePos(n).y - 0.3f : Mathf.Max(Ground(p.x, p.z), ctx.NodePos(n).y - 1f) - 0.1f;
                    if (ctx.InsideDetour(p, 1f)) continue;
                    kit.Add("Arrow", p, FaceTraffic(n - 4), new Vector3(turn > 0f ? 1.25f : -1.25f, 1.25f, 1.25f), 1.35f);
                    Reserve(p, 2.6f);
                }
        }

        private void Pier()
        {
            float edge = ctx.HalfWidth + ctx.blueprint.shoulderWidth;
            int a = Node(D.S_pier - 6f), b = Node(D.S_final + 8f);
            for (int i = a; i <= b; i++)
            {
                Vector3 mid = (ctx.NodePos(i) + ctx.NodePos(i + 1)) * 0.5f;
                Vector3 f = ctx.NodePos(i + 1) - ctx.NodePos(i); f.y = 0f;
                Quaternion q = Quaternion.LookRotation(f.normalized, Vector3.up);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 e0 = ctx.SidePoint(i, edge * s), e1 = ctx.SidePoint(i + 1, edge * s);
                    kit.Add("PierSide", (e0 + e1) * 0.5f, q, new Vector3(-s, 1f, Vector3.Distance(e0, e1) / 6f));
                }
                if ((i - a) % 2 == 0) kit.Add("PierCross", mid + Vector3.down * 0.3f, q, 1f);
                if ((i - a) % 4 == 1) for (int s = -1; s <= 1; s += 2) kit.Add("Torch", ctx.SidePoint(i, (edge + 0.6f) * s, -0.2f), q, 1.1f);
            }
        }

        // ---------- vegetação ----------

        private void Scatter(string[] pieces, float s0, float s1, float step, float lat0, float lat1, float sc0, float sc1, float radius, float keep, float minY = SeaY + 0.5f, float maxSlope = 0.75f)
        {
            float edge = ctx.HalfWidth + ctx.blueprint.shoulderWidth;
            for (float s = s0; s < s1; s += step)
                for (int k = -1; k <= 1; k += 2)
                {
                    if (rng.NextDouble() > keep) continue;
                    float ss = Mathf.Repeat(s + R(-step, step) * 0.45f, D.Total);
                    if (OnPier(ss)) continue;
                    int n = Node(ss);
                    Vector3 p = ctx.SidePoint(n, k * (edge + R(lat0, lat1)));
                    p.y = Ground(p.x, p.z);
                    if (p.y < minY || !Free(p, radius)) continue;
                    float along, side; CaveSpace(p.x, p.z, out along, out side);
                    if (Mathf.Abs(side) < 13f && along > -10f && along < caveLen + 10f && p.y < CaveY(along) + VaultH) continue;
                    float slope = Mathf.Max(Mathf.Abs(Ground(p.x + 3f, p.z) - Ground(p.x - 3f, p.z)), Mathf.Abs(Ground(p.x, p.z + 3f) - Ground(p.x, p.z - 3f))) / 6f;
                    if (slope > maxSlope) continue;
                    kit.Add(pieces[rng.Next(pieces.Length)], p + Vector3.down * (0.15f + slope * radius), Quaternion.Euler(R(-4f, 4f), R(0f, 360f), R(-4f, 4f)), R(sc0, sc1), R(0.9f, 1.08f));
                    reserved.Add(new Vector3(p.x, radius, p.z));
                }
        }

        private void Vegetation()
        {
            string[] palms = { "Palm_A", "Palm_B", "Palm_C" }, trees = { "Tree_A", "Tree_B" };
            float loop = D.Total;
            // tochas marcando a beira
            for (float s = 0f; s < loop; s += 30f)
            {
                if (OnPier(s) || In(s, D.S_salto, D.S_labio + 30f)) continue;
                int n = Node(s);
                for (int k = -1; k <= 1; k += 2) { Vector3 p = Side(n, 14.8f * k); if (Free(p, 0.6f)) { kit.Add("Torch", p, Quaternion.identity, 1f); Reserve(p, 0.8f); } }
            }
            // praia
            Scatter(palms, D.S_chegada - 70f, loop + D.S_concha + 70f, 15f, 4f, 20f, 0.95f, 1.35f, 2.2f, 0.8f, -1.6f);
            Scatter(new[] { "Umbrella_A", "Umbrella_B", "Umbrella_C" }, D.S_chegada, loop + D.S_concha, 13f, 5f, 22f, 1.1f, 1.4f, 3f, 0.8f, -1.7f);
            Scatter(new[] { "Surfboards", "Barrels", "Shell", "Starfish", "Starfish" }, D.S_chegada, loop + D.S_concha, 16f, 3f, 14f, 0.9f, 1.3f, 2.2f, 0.7f, -1.9f);
            Scatter(new[] { "Bush", "Flower_A", "Grass" }, D.S_chegada - 80f, loop + D.S_selva, 9f, 1.8f, 9f, 0.8f, 1.2f, 1.5f, 0.75f);
            // selva fechada
            Scatter(trees, D.S_selva - 20f, D.S_vulcao + 20f, 9f, 6f, 16f, 1f, 1.45f, 3.4f, 0.9f);
            Scatter(palms, D.S_selva - 20f, D.S_vulcao + 20f, 13f, 4f, 14f, 0.95f, 1.3f, 2.2f, 0.8f);
            Scatter(new[] { "TreeLow", "TreeLow", "PalmLow" }, D.S_selva - 20f, D.S_vulcao + 30f, 6f, 17f, 42f, 1.05f, 1.6f, 4f, 0.95f);
            Scatter(new[] { "BigLeaf", "Flower_A", "Flower_B", "Flower_C", "Bush" }, D.S_selva, D.S_vulcao, 6f, 1.8f, 5.5f, 0.8f, 1.25f, 1.7f, 0.9f);
            // volta do vulcão
            Scatter(new[] { "Rock_A", "Rock_B", "Rock_A" }, D.S_vulcao, D.S_salto + 60f, 12f, 2.5f, 12f, 0.9f, 1.7f, 2.8f, 0.8f, SeaY, 2.5f);
            Scatter(new[] { "Crystal_A", "Crystal_B" }, D.S_vulcao, D.S_salto, 22f, 2f, 7f, 0.8f, 1.3f, 1.8f, 0.7f, SeaY, 2.5f);
            Scatter(new[] { "Palm_C", "Tree_B", "PalmLow" }, D.S_vulcao, D.S_salto + 20f, 11f, 9f, 34f, 1f, 1.5f, 3.4f, 0.8f, SeaY + 0.8f, 0.6f);
            Scatter(new[] { "Grass", "Bush", "Rock_C" }, D.S_vulcao, D.S_salto, 9f, 1.8f, 8f, 0.9f, 1.3f, 1.4f, 0.7f);
            // salto, grampos e descida: campos floridos com árvores rosa
            Scatter(new[] { "Tree_Pink", "Tree_Pink", "Tree_B" }, D.S_salto + 30f, D.S_pier - 10f, 13f, 5f, 18f, 1f, 1.5f, 3.4f, 0.8f);
            Scatter(new[] { "TreeLow", "PalmLow" }, D.S_salto + 30f, D.S_pier - 10f, 9f, 16f, 38f, 1f, 1.5f, 4f, 0.85f);
            Scatter(new[] { "Flower_A", "Flower_B", "Flower_C", "Grass", "Bush" }, D.S_salto + 30f, D.S_pier - 10f, 6.5f, 1.8f, 7f, 0.8f, 1.3f, 1.5f, 0.85f);
            Scatter(new[] { "Rock_A", "Rock_B", "Rock_C" }, 0f, loop, 26f, 3f, 25f, 0.8f, 1.6f, 2.8f, 0.7f, SeaY - 0.5f, 1.5f);
        }

        // ---------- pista ----------

        private void RoadVisual()
        {
            Renderer[] old = ctx.trackRoot.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < old.Length; i++)
                if (System.Array.IndexOf(old[i].sharedMaterials, ctx.roadMaterial) >= 0) old[i].enabled = false;

            // principal em 8 trechos (a câmera descarta o que não vê); desvio inteiro
            int n = ctx.NodeCount, parts = 8;
            for (int k = 0; k < parts; k++)
            {
                List<Vector3> p = new List<Vector3>(), t = new List<Vector3>(); List<float> s = new List<float>(), b = new List<float>();
                for (int i = k * n / parts; i <= (k + 1) * n / parts; i++) { p.Add(ctx.NodePos(i)); t.Add(ctx.NodeFwd(i)); s.Add(i * D.Total / n); b.Add(baseY[ctx.Wrap(i)]); }
                Ribbon("RoadVisual_" + k, p, t, s, b, ctx.blueprint.roadWidth, false);
            }
            Gasoline.Track.TrackNode[] nodes = ctx.track.branches[0].nodes;
            List<Vector3> dp = new List<Vector3>(), dt = new List<Vector3>(); List<float> ds = new List<float>(), db = new List<float>();
            for (int i = 0; i < nodes.Length; i++) { dp.Add(nodes[i].position); dt.Add(nodes[i].forward); ds.Add(i * 6f); db.Add(nodes[i].position.y); }
            Ribbon("RoadVisual_Cave", dp, dt, ds, db, nodes[0].width, true);
        }

        private void Ribbon(string name, List<Vector3> pts, List<Vector3> tans, List<float> dist, List<float> ground, float width, bool cave)
        {
            float half = width * 0.5f, sh = ctx.blueprint.shoulderWidth, drop = ctx.blueprint.shoulderDrop;
            // colunas: saia, zebra, pista (6), zebra, saia. Vértice repetido onde a textura muda.
            float[] lat = { -half - sh, -half - sh, -half - sh, -half, -half, -half * 0.5f, 0f, half * 0.5f, half, half, half + sh, half + sh, half + sh };
            int cols = lat.Length; const int sub = 3;
            List<Vector3> v = new List<Vector3>(); List<Vector2> uv = new List<Vector2>(); List<Color> c = new List<Color>(); List<int> t = new List<int>();
            for (int i = 0; i < pts.Count; i++)
                for (int k = 0; k < (i == pts.Count - 1 ? 1 : sub); k++)
                {
                    float f = k / (float)sub; int i1 = Mathf.Min(i + 1, pts.Count - 1);
                    Vector3 r0 = Vector3.Cross(Vector3.up, tans[i]).normalized, r1 = Vector3.Cross(Vector3.up, tans[i1]).normalized;
                    float s = Mathf.Lerp(dist[i], dist[i1], f), g = Mathf.Lerp(ground[i], ground[i1], f);
                    bool wood = !cave && (OnPier(s) || In(s, D.S_salto + 14f, D.S_labio + 4f));
                    for (int x = 0; x < cols; x++)
                    {
                        Vector3 p = Vector3.Lerp(pts[i] + r0 * lat[x], pts[i1] + r1 * lat[x], f);
                        if (cave) p.y = UnderMain(p) - 0.012f;
                        if (x <= 2 || x >= cols - 3) p.y -= drop;
                        if (x == 0 || x == cols - 1) p.y = Mathf.Min(p.y - 1.4f, g - 1.6f);
                        v.Add(p);
                        float u;
                        bool kerb = x == 2 || x == 3 || x == 9 || x == 10, skirt = x < 2 || x > 10;
                        if (wood) u = Mathf.Lerp(0.512f, 0.863f, (lat[x] + half + sh) / (width + sh * 2f));
                        else if (kerb) u = x == 2 || x == 10 ? 0.892f : 0.985f;
                        else if (skirt) u = 0.006f;
                        else u = Mathf.Lerp(0.004f, 0.496f, lat[x] / width + 0.5f);
                        uv.Add(new Vector2(u, s / 12f));
                        c.Add(Light(p, cave));
                    }
                }
            int rows = v.Count / cols;
            for (int i = 0; i < rows - 1; i++)
                for (int x = 0; x < cols - 1; x++)
                {
                    if (x == 1 || x == 3 || x == 8 || x == 10) continue;   // costuras
                    int a = i * cols + x, b = a + cols;
                    t.Add(a); t.Add(b); t.Add(b + 1); t.Add(a); t.Add(b + 1); t.Add(a + 1);
                }
            Mesh m = new Mesh();
            m.SetVertices(v); m.SetUVs(0, uv); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            IslandBatcher.Renderer(name, MapAssets.SaveMesh(m, ctx.blueprint.trackId, name), roadMat, ctx.trackRoot, true);
        }

        /// <summary>
        /// Onde o desvio passa por cima da pista principal ele cede 10 cm: a principal sobe em curva
        /// e as duas fitas não coincidem, o que deixava degrau no meio do asfalto.
        /// </summary>
        private float UnderMain(Vector3 p)
        {
            float bestD = 9999f, y = p.y;
            for (int i = 0; i < ctx.NodeCount; i++)
            {
                Vector3 a = ctx.NodePos(i), b = ctx.NodePos(i + 1);
                float ax = b.x - a.x, az = b.z - a.z, t = Mathf.Clamp01(((p.x - a.x) * ax + (p.z - a.z) * az) / (ax * ax + az * az));
                float dx = a.x + ax * t - p.x, dz = a.z + az * t - p.z, d = dx * dx + dz * dz;
                if (d < bestD) { bestD = d; y = Mathf.Lerp(a.y, b.y, t); }
            }
            float edge = Mathf.Sqrt(bestD) - ctx.HalfWidth - ctx.blueprint.shoulderWidth;
            return Mathf.Lerp(y - 0.10f, p.y, Smooth(0.5f, 9f, edge));
        }

        private void SinkDetourCollider()
        {
            foreach (MeshCollider mc in ctx.trackRoot.Find("Detours").GetComponentsInChildren<MeshCollider>(true))
            {
                if (mc.name != "Surface") continue;
                Mesh m = mc.sharedMesh; Vector3[] v = m.vertices;
                for (int i = 0; i < v.Length; i++) v[i].y = UnderMain(v[i]);
                m.vertices = v; m.RecalculateNormals(); m.RecalculateBounds();
                EditorUtility.SetDirty(m);
                mc.sharedMesh = null; mc.sharedMesh = m;
            }
        }

        /// <summary>Divisas acesas por cima da placa de impulso.</summary>
        private void PadChevrons()
        {
            Transform root = ctx.trackRoot.Find("BoostPads");
            Color hot = Hex(0xFFF27A), mid = Hex(0xFF9A2E);
            for (int i = 0; i < ctx.blueprint.boostPads.Count; i++)
            {
                Transform pad = root.Find("BoostPad_" + i);
                Vector3 r = pad.rotation * Vector3.right, f = pad.rotation * Vector3.forward, o = pad.position + Vector3.up * 0.1f;
                for (int k = 0; k < 3; k++)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector3 tip = o + f * (-1.2f + k * 2.1f), wing = tip + r * (4.4f * s) - f * 2.0f;
                        kit.Quad(tip, tip - f * 1.1f, wing - f * 1.1f, wing, hot, mid, mid, hot, 1f);
                    }
            }
        }

        private Color Light(Vector3 p, bool cave)
        {
            if (!cave) return new Color(0f, 0f, 0f, 1f);
            float along, side; CaveSpace(p.x, p.z, out along, out side);
            float inside = Smooth(-4f, 10f, along) * Smooth(caveLen + 4f, caveLen - 10f, along);
            float e = 0.25f + 0.75f * Mathf.Clamp01(Mathf.Abs(side) / 10f);
            return new Color(0.95f * e * inside, 0.42f * e * inside, 0.18f * e * inside, 1f - inside);
        }

        // ---------- mapa de cor + sombra ----------

        private void BakeMap(List<GameObject> land, List<GameObject> set)
        {
            List<MeshCollider> temp = new List<MeshCollider>();
            foreach (List<GameObject> group in new[] { land, set })
                foreach (GameObject go in group) { MeshCollider mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = go.GetComponent<MeshFilter>().sharedMesh; temp.Add(mc); }
            HashSet<Collider> cast = new HashSet<Collider>(temp.ToArray());
            Physics.SyncTransforms();

            Vector3 toSun = -ctx.sun.transform.forward;
            float cell = MapSize / MapPx;
            int count = MapPx * MapPx;
            // cota do asfalto por pixel: a sombra da pista sai na altura dela, não na do terreno embaixo
            float[] top = new float[count];
            for (int y = 0; y < MapPx; y++) for (int x = 0; x < MapPx; x++) top[y * MapPx + x] = Mathf.Max(SeaY, Ground(MapOrigin.x + (x + 0.5f) * cell, MapOrigin.y + (y + 0.5f) * cell));
            float hw = ctx.HalfWidth + ctx.blueprint.shoulderWidth;
            for (int i = 0; i < ctx.NodeCount; i++)
                for (float a = 0f; a < 1f; a += 0.1f)
                    for (float l = -hw; l <= hw; l += cell * 0.7f)
                    {
                        Vector3 p = Vector3.Lerp(ctx.SidePoint(i, l), ctx.SidePoint(i + 1, l), a);
                        int x = (int)((p.x - MapOrigin.x) / cell), y = (int)((p.z - MapOrigin.y) / cell);
                        if (x >= 0 && y >= 0 && x < MapPx && y < MapPx) top[y * MapPx + x] = p.y;
                    }

            Unity.Collections.NativeArray<RaycastCommand> cmd = new Unity.Collections.NativeArray<RaycastCommand>(count, Unity.Collections.Allocator.TempJob);
            Unity.Collections.NativeArray<RaycastHit> hit = new Unity.Collections.NativeArray<RaycastHit>(count, Unity.Collections.Allocator.TempJob);
            QueryParameters qp = QueryParameters.Default; qp.hitTriggers = QueryTriggerInteraction.Ignore; qp.hitBackfaces = true;
            for (int i = 0; i < count; i++)
            {
                Vector3 o = new Vector3(MapOrigin.x + (i % MapPx + 0.5f) * cell, top[i] + 0.35f, MapOrigin.y + (i / MapPx + 0.5f) * cell);
                cmd[i] = new RaycastCommand(o, toSun, qp, 260f);
            }
            // só o cenário entra no teste: o resto dos colisores sai de cena por um instante
            List<Collider> off = new List<Collider>();
            foreach (Collider c in ctx.root.GetComponentsInChildren<Collider>(false)) if (c.enabled && !cast.Contains(c)) { c.enabled = false; off.Add(c); }
            Physics.SyncTransforms();
            RaycastCommand.ScheduleBatch(cmd, hit, 512).Complete();
            float[] lit = new float[count];
            for (int i = 0; i < count; i++) lit[i] = hit[i].colliderInstanceID != 0 ? 0.28f : 1f;
            cmd.Dispose(); hit.Dispose();
            foreach (Collider c in off) c.enabled = true;
            foreach (MeshCollider mc in temp) Object.DestroyImmediate(mc);

            Color32[] px = new Color32[count];
            for (int y = 0; y < MapPx; y++)
                for (int x = 0; x < MapPx; x++)
                {
                    float s = 0f, w = 0f;
                    for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++)
                        { int xx = Mathf.Clamp(x + i, 0, MapPx - 1), yy = Mathf.Clamp(y + j, 0, MapPx - 1); float k = (i == 0 ? 2f : 1f) * (j == 0 ? 2f : 1f); s += lit[yy * MapPx + xx] * k; w += k; }
                    s /= w;
                    float wx = MapOrigin.x + (x + 0.5f) * cell, wz = MapOrigin.y + (y + 0.5f) * cell, h = Ground(wx, wz);
                    Color c = Albedo(wx, wz, h);
                    bool road = top[y * MapPx + x] > Mathf.Max(h, SeaY) + 0.1f;
                    if (h < SeaY && !road) { c *= Mathf.Lerp(0.62f, 1f, s); c.a = Mathf.Clamp01(1f - (SeaY - h) / 1.7f); }
                    else c.a = s;
                    px[y * MapPx + x] = c;
                }
            // longe da ilha a cor tem de emendar com o mar aberto
            seaMat.SetColor("_Deep", px[0]);
            Texture2D map = SaveTexture("IS_Map.png", px, MapPx, true, true);
            landMat.SetTexture("_Map", map); roadMat.SetTexture("_Map", map); seaMat.SetTexture("_Map", map);
            EditorUtility.SetDirty(landMat); EditorUtility.SetDirty(roadMat); EditorUtility.SetDirty(seaMat);
        }
    }
}
