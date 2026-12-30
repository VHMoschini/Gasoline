using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Gasoline.Proposals;
using K = Gasoline.EditorTools.ProposalKit;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Cenário do Ferro-Velho em 8: pilhas de carros batidos, contêineres, montes de sucata, oficina, prensa e o
    /// vira-lata que acompanha a corrida. Só visual, sem colisão. Peças: ArtSource/FerroVelho/kit.py.
    /// </summary>
    public class JunkyardDresser
    {
        public const string Dir = "Assets/Art/FerroVelho/";
        private const float Floor = -0.15f, X0 = -190f, X1 = 190f, Z0 = -170f, Z1 = 170f;
        private readonly MapBuildContext ctx;
        private readonly ToyBatcher kit;
        private readonly string id;
        private readonly Vector3 crane;
        private readonly List<Vector3> _used = new List<Vector3>();
        private Transform root;
        private readonly ToyNight night;
        private static readonly Color Amber = new Color(1f, 0.62f, 0.22f), Cyan = new Color(0.16f, 0.88f, 1f), Pink = new Color(1f, 0.22f, 0.52f), Lime = new Color(0.62f, 1f, 0.25f), Warm = new Color(1f, 0.78f, 0.46f);
        private readonly List<Vector3> _fires = new List<Vector3>();

        private static readonly string[] Cars = { "A", "B", "C", "D", "E", "F", "G", "H" };

        public JunkyardDresser(MapBuildContext c, Vector3 craneFoot)
        {
            ctx = c; id = c.blueprint.trackId; crane = craneFoot;
            night = new ToyNight(c);
            kit = new ToyBatcher(Dir, "FerroVelhoKit.fbx", "FV_", "FV_Kit", 58f, "Gasoline/ToyFine");
        }

        private static Quaternion Yaw(float y) { return Quaternion.Euler(0f, y, 0f); }

        public void Dress()
        {
            root = ctx.PlaceEmpty("Junkyard", Vector3.zero, Quaternion.identity, ctx.decorRoot).transform;
            ToyBatcher.Fine(Dir, "FV_Kit", 0.30f, 0.42f);
            kit.material.SetColor("_EnvHigh", new Color(1f, 0.52f, 0.40f)); kit.material.SetColor("_EnvLow", new Color(0.20f, 0.15f, 0.30f)); kit.material.SetFloat("_Rim", 0.42f);
            Transform ground = ctx.root.Find("Ground");
            if (ground != null) ground.GetComponent<Renderer>().enabled = false;

            Material sky = ToyBatcher.Mat(Dir, "FV_Sky", "Gasoline/AlpineSky");
            sky.SetColor("_Top", new Color(0.10f, 0.08f, 0.26f)); sky.SetColor("_Mid", new Color(0.58f, 0.20f, 0.38f)); sky.SetColor("_Horizon", new Color(1f, 0.50f, 0.27f));
            sky.SetColor("_Snow", new Color(0.46f, 0.20f, 0.32f)); sky.SetColor("_Rock", new Color(0.24f, 0.13f, 0.30f)); sky.SetVector("_SunDir", -ctx.sun.transform.forward);
            RenderSettings.skybox = sky; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = ctx.blueprint.ambientColor;
            ctx.mainCamera.clearFlags = CameraClearFlags.Skybox;
            ctx.sun.shadowStrength = 0.65f;

            // ---- pista e muro de chapa ----
            Material road = ToyBatcher.Mat(Dir, "FV_Road", "Gasoline/ToyRoad");
            road.mainTexture = ToyBake.Texture(Dir + "FV_Road.png"); road.SetFloat("_Gloss", 0.25f); road.SetFloat("_Sheen", 0.22f);
            ToyTrack track = new ToyTrack(ctx, road);
            List<Mesh> walls = track.HideOriginal(ctx.trackRoot);
            track.Main(8, 3, 0.9f);
            Vector3[] sheet = { new Vector3(0f, -0.05f, 0.503f), new Vector3(0f, 1f, 0.747f), new Vector3(0f, 1f, 0.747f), new Vector3(0.45f, 1f, 0.71f), new Vector3(0.45f, 1f, 0.747f), new Vector3(0.45f, -0.1f, 0.503f) };
            for (int i = 0; i < walls.Count; i++) track.Walls("Sheet_" + i, walls[i], ctx.blueprint.wallHeight, sheet, 60);
            Crossing();
            Tubes(); Fires();

            Fixed();
            Curves();
            Rows();
            Fence();

            // ---- luz ----
            ToyBake bake = new ToyBake { toSun = -ctx.sun.transform.forward, skyReach = 34f, skyRays = 14, sunRays = 4, sunSoft = 0.03f };
            ToyBake.Plane floor = bake.MakePlane(Dir, id, "Floor", new Vector3(X0 - 60f, Floor, Z0 - 60f), Vector3.right * (X1 - X0 + 120f), Vector3.forward * (Z1 - Z0 + 120f), "FV_Ground.png", 26f, 26f, 2.4f, root, 0.05f, 0.18f);
            List<GameObject> set = kit.Flush(id, root);
            foreach (GameObject g in set) bake.Cast(g);
            foreach (GameObject g in track.made) bake.Cast(g);
            bake.Bake(floor);
            bake.Vertices(set, 0.55f); bake.Vertices(track.made, 0.5f);
            bake.Done();
            night.Tint(set); night.Tint(track.made);
            Debug.Log("[FerroVelho] " + set.Count + " malhas, " + kit.Triangles + " triângulos de cenário. " + kit.Heaviest(14));
        }

        /// <summary>As duas pistas se cruzam no mesmo nível: um remendo por cima esconde a sobreposição.</summary>
        private void Crossing()
        {
            Material mat = ToyBatcher.Mat(Dir, "FV_Cross", "Gasoline/ToyRoad");
            mat.mainTexture = ToyBake.Texture(Dir + "FV_Cross.png"); mat.SetFloat("_Gloss", 0.25f); mat.SetFloat("_Sheen", 0.22f);
            const float h = 12.5f, y = 0.05f; Mesh m = new Mesh();
            m.vertices = new[] { new Vector3(-h, y, -h), new Vector3(-h, y, h), new Vector3(h, y, h), new Vector3(h, y, -h) };
            m.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right }; m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            m.colors32 = new[] { new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255) };
            m.RecalculateNormals(); m.RecalculateBounds();
            ToyBatcher.Renderer("CrossingMark", MapAssets.SaveMesh(m, id, "CrossingMark"), mat, ctx.trackRoot, true);
        }

        // ---------- onde cabe ----------

        private void Use(Vector3 p, float r) { _used.Add(new Vector3(p.x, r, p.z)); }

        private bool Free(Vector3 p, float r)
        {
            if (p.x < X0 + r || p.x > X1 - r || p.z < Z0 + r || p.z > Z1 - r || ctx.MinDistanceToRoads(p) < 14f + r) return false;
            foreach (Vector3 u in _used) { float dx = u.x - p.x, dz = u.z - p.z, q = u.y + r; if (dx * dx + dz * dz < q * q) return false; }
            return true;
        }

        private bool Put(string piece, float x, float z, float yaw, float r, float scale = 1f, float y = Floor)
        {
            Vector3 p = new Vector3(x, y, z);
            if (ctx.MinDistanceToRoads(p) < 13.4f + r) { Debug.LogWarning("[FerroVelho] " + piece + " em cima da pista: " + p); return false; }
            kit.Add(piece, p, Yaw(yaw), scale); Use(p, r); return true;
        }

        /// <summary>Placa de frente para quem vem pela pista mais próxima, um pouco virada para dentro.</summary>
        private void Sign(string piece, float x, float z, Color c)
        {
            Vector3 p = new Vector3(x, Floor, z); int i = ctx.NodeNear(p); Vector3 f = K.Flat(ctx.NodeFwd(i)), to = K.Flat(ctx.NodePos(i) - p);
            // encosta na mureta do lado em que foi pedida
            float side = Mathf.Sign(Vector3.Dot(p - ctx.NodePos(i), ctx.NodeRight(i))); p = ctx.SidePoint(i, side * 17f); p.y = Floor;
            Vector3 look = K.Flat(-f + to * 0.35f);
            if (Put(piece, p.x, p.z, Quaternion.LookRotation(look).eulerAngles.y, 1.5f)) night.Neon(p + Vector3.up * 6.6f + look * 0.4f, look, 6f, 5f, c, 13f);
        }

        private float Face(Vector3 p) { return Quaternion.LookRotation(K.Flat(ctx.NodePos(ctx.NodeNear(p)) - p)).eulerAngles.y; }

        // ---------- peças com lugar certo ----------

        private void Fixed()
        {
            kit.Add("StartArch", ctx.NodePos(0) + Vector3.up * Floor, Quaternion.LookRotation(-K.Flat(ctx.NodeFwd(0))), 1f);
            Use(ctx.SidePoint(0, 15.4f), 3f); Use(ctx.SidePoint(0, -15.4f), 3f);

            // cantos do cruzamento: pneus na ponta dos muros e semáforos que ninguém respeita
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    Vector3 c = new Vector3(sx * 14.2f, Floor, sz * 14.2f);
                    kit.Add("TyreStack", c, Yaw(sx * 40f), 1f); kit.Add("TyreStack", c + new Vector3(sx * 2.2f, 0f, 0.2f * sz), Yaw(70f), new Vector3(1f, 0.6f, 1f)); kit.Add("TyreStack", c + new Vector3(0.2f * sx, 0f, sz * 2.2f), Yaw(20f), new Vector3(1f, 0.8f, 1f));
                    kit.Add("Cone", c + new Vector3(sx * 2.4f, 0f, sz * 2.3f), Yaw(15f), 1f);
                    if (sx == sz) kit.Add("TrafficLight", c + new Vector3(sx * 1.8f, 0f, sz * 1.8f), Yaw(sx > 0 ? 180f : 0f), 1f);
                    Use(c, 4.5f);
                }

            Use(crane, 9.5f);
            kit.Add("CraneBase", crane + Vector3.up * Floor, Yaw(45f), 1f);

            Put("Shack", -30f, -52f, 90f, 8.5f, 1.15f); Put("Press", 36f, 38f, 215f, 8f);
            Put("WaterTower", -148f, -62f, 150f, 7f, 1.25f); Put("WaterTower", 140f, 118f, 200f, 7f, 1.3f);
            Put("Cont_A", -27f, 27f, 128f, 7f);              // o cachorro fica em cima
            Put("Tanker", 74f, 117f, 90f, 7.5f); Put("Tanker", -58f, -112f, 90f, 7.5f);
            Put("Bus", 140f, 40f, 24f, 9f); Put("Bus", 52f, 60f, 100f, 9f, 0.95f);
            Sign("Neon_Pneu", -50f, 17.2f, Cyan); Sign("Neon_Ima", 17.4f, 46f, Pink); Sign("Neon_Raio", 60f, -18f, Lime); Sign("Neon_Pata", -17.4f, 44f, Amber);
            Sign("Neon_Ima", 120f, -86f, Pink); Sign("Neon_Pneu", 104f, 112f, Cyan); Sign("Neon_Raio", -112f, -92f, Lime); Sign("Neon_Pneu", -108f, 20f, Cyan);

            // carros inteiros, de perto, onde o jogador passa olhando
            float[,] near = { { 30f, 21f, 60f }, { -44f, -20f, 20f }, { 21f, -58f, 100f }, { -21f, 62f, 75f }, { 78f, -19f, 10f }, { 122f, 60f, 200f }, { 30f, 114f, 95f }, { 88f, 62f, 40f }, { -76f, -70f, 60f }, { -104f, 20f, 10f }, { 24f, -84f, 140f }, { -20f, -30f, 200f } };
            for (int i = 0; i < near.GetLength(0); i++)
            {
                Vector3 p = new Vector3(near[i, 0], Floor, near[i, 1]);
                if (!Free(p, 3.4f)) continue;
                kit.Add(i == 4 ? "CarOpen" : "Car_" + Cars[i % 8], p, Yaw(near[i, 2]), 1f); Use(p, 5f);
            }
            Poles();
        }

        private void Poles()
        {
            Vector3 last = Vector3.zero; bool has = false; float next = 24f;
            for (int i = 0; i < ctx.NodeCount; i++)
            {
                if (ctx.MetersAt(i) < next) continue;
                Vector3 p = ctx.SidePoint(i, 16.2f); p.y = Floor;
                if (p.magnitude < 28f || !Free(p, 0.8f)) { continue; }
                next = ctx.MetersAt(i) + 42f;
                Quaternion q = Quaternion.LookRotation(K.Flat(ctx.NodePos(i) - p));
                kit.Add("Pole", p, q, 1f); Use(p, 1.2f); night.Lantern(p + q * new Vector3(0f, 10.9f, 2.5f), Warm, 13f);
                Vector3 top = p + Vector3.up * 13f;
                if (has && (top - last).magnitude < 85f)
                    for (int s = 0; s < 7; s++)
                    {
                        System.Func<float, Vector3> at = f => Vector3.Lerp(last, top, f) + Vector3.down * (1f - Mathf.Pow(2f * f - 1f, 2f)) * 2.4f;
                        Vector3 a = at(s / 7f), b = at((s + 1) / 7f);
                        kit.Box((a + b) * 0.5f, new Vector3(0.10f, 0.10f, (b - a).magnitude), Quaternion.LookRotation(b - a), new Color(0.16f, 0.14f, 0.18f));
                    }
                last = top; has = true;
            }
        }

        /// <summary>Tubos fluorescentes presos por dentro do muro, aos pares de cor, como as faixas dos mapas do Japão.</summary>
        private void Tubes()
        {
            float next = 6f; int k = 0; float half = ctx.HalfWidth + ctx.blueprint.shoulderWidth - 0.16f, top = 0.62f;
            for (int i = 0; i < ctx.NodeCount; i++)
            {
                if (ctx.MetersAt(i) < next) continue;
                next = ctx.MetersAt(i) + 17f; k++;
                Color c = (k / 4) % 3 == 0 ? Cyan : (k / 4) % 3 == 1 ? Amber : Pink;
                for (int s = -1; s <= 1; s += 2)
                {
                    int j = (i + 1) % ctx.NodeCount;
                    Vector3 a = ctx.SidePoint(i, s * half), b = ctx.SidePoint(j, s * half); if (a.magnitude < 24f || b.magnitude < 24f) continue;
                    a.y = b.y = 0f; Vector3 inward = K.Flat(ctx.NodePos(i) - a), h = Vector3.up * 0.16f, y = Vector3.up * top * 2f; a = Vector3.Lerp(a, b, 0.12f); b = Vector3.Lerp(a, b, 0.86f);
                    if (s < 0) kit.Quad(a + y, a + y + h, b + y + h, b + y, Color.Lerp(c, Color.white, 0.35f), 1f); else kit.Quad(b + y, b + y + h, a + y + h, a + y, Color.Lerp(c, Color.white, 0.35f), 1f);
                    Vector3 mid = (a + b) * 0.5f + y;
                    night.Neon(mid + inward * 0.1f, inward, (b - a).magnitude, 0.25f, c * 0.8f, 40f, false); night.Spark(mid + inward * 0.2f, c * 0.8f);
                    night.Pool(mid + inward * 1.4f, c, 5.2f, 0.55f); night.Light(mid + inward * 1.2f, c, 7f, 0.8f);
                }
            }
        }

        /// <summary>Tambores com fogo perto do muro.</summary>
        private void Fires()
        {
            float next = 40f;
            for (int i = 0; i < ctx.NodeCount && _fires.Count < 7; i++)
            {
                if (ctx.MetersAt(i) < next) continue;
                Vector3 p = ctx.SidePoint(i, (_fires.Count % 2 == 0 ? 1f : -1f) * 15.6f); p.y = Floor; if (!Free(p, 1.2f)) continue;
                next = ctx.MetersAt(i) + 95f; kit.Add("Barrel_A", p, Yaw(i * 37f), 1.25f); Use(p, 1.8f); _fires.Add(p + Vector3.up * 3.1f);
                Color fire = new Color(1f, 0.42f, 0.12f); night.Light(p + Vector3.up * 5f, fire, 20f, 1.4f); night.Pool(p, fire, 12f); night.Spark(p + Vector3.up * 3.6f, fire);
            }
        }

        /// <summary>Tudo que brilha ou se mexe: depois do cenário pronto e dos eventos.</summary>
        public void Glow()
        {
            Vector3 f0 = K.Flat(ctx.NodeFwd(0)), arch = ctx.NodePos(0) + Vector3.up * 13.2f;
            for (int s = -1; s <= 1; s += 2) night.Neon(arch + f0 * (s * 1.9f), f0 * s, 23f, 3.4f, new Color(1f, 0.55f, 0.25f), 14f);
            Vector3 shack = new Vector3(-30f, Floor, -52f), front = Yaw(90f) * Vector3.forward; night.Neon(shack + front * 9f + Vector3.up * 9f, front, 10f, 3f, Warm, 20f);
            night.Lantern(crane + new Vector3(0f, 26f, 0f), Pink, 16f);
            night.Install(Dir, "FV_Pool");
            night.Dust(Dir, "FV", new Color(0.96f, 0.56f, 0.42f, 0.62f), new Color(1f, 0.72f, 0.42f, 0.9f), new Vector3(5.5f, 0.2f, 2.4f));

            Material flame = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/FX/TireSmoke_Mobile.mat");
            for (int i = 0; flame != null && i < _fires.Count; i++)
            {
                GameObject go = ctx.PlaceEmpty("Fire_" + i, _fires[i], Quaternion.Euler(-90f, 0f, 0f), ctx.eventsRoot);
                ParticleSystem ps = go.AddComponent<ParticleSystem>(); ParticleSystem.MainModule m = ps.main;
                m.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f); m.startSpeed = new ParticleSystem.MinMaxCurve(4f, 6.5f); m.startSize = new ParticleSystem.MinMaxCurve(1.1f, 2.3f); m.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
                m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.34f, 0.08f), new Color(1f, 0.80f, 0.25f)); m.maxParticles = 14; m.simulationSpace = ParticleSystemSimulationSpace.World;
                ParticleSystem.EmissionModule e = ps.emission; e.rateOverTime = 15f; ParticleSystem.ShapeModule sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 7f; sh.radius = 0.55f;
                ParticleSystem.SizeOverLifetimeModule z = ps.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.05f));
                go.GetComponent<ParticleSystemRenderer>().sharedMaterial = flame;
            }
        }

        private void Curves()
        {
            float arrow = -99f, tyres = -99f;
            for (int i = 2; i < ctx.NodeCount - 2; i++)
            {
                float turn = Vector3.SignedAngle(K.Flat(ctx.NodeFwd(i - 2)), K.Flat(ctx.NodeFwd(i + 2)), Vector3.up), m = ctx.MetersAt(i), side = -Mathf.Sign(turn);
                if (Mathf.Abs(turn) < 12f) continue;
                if (m - arrow > 30f)
                {
                    Vector3 p = ctx.SidePoint(i, side * 15.6f); p.y = Floor + 1.4f;
                    if (Free(p, 0.6f)) { kit.Add("Arrow", p, Quaternion.LookRotation(-K.Flat(ctx.NodeFwd(i - 2))), new Vector3(turn > 0f ? 1f : -1f, 1f, 1f)); arrow = m; Use(p, 2.4f); }
                }
                if (m - tyres > 11f)
                {
                    Vector3 p = ctx.SidePoint(i, side * 15.4f); p.y = Floor;
                    if (Free(p, 0.9f)) { kit.Add("TyreWall", p, Quaternion.LookRotation(K.Flat(ctx.NodePos(i) - p)), new Vector3(1.1f, 1.45f, 1.1f)); tyres = m; Use(p, 3.6f); }
                }
            }
        }

        // ---------- fileiras de sucata ----------

        private void Stack(Vector3 p, float yaw, int levels)
        {
            for (int l = 0; l < levels; l++)
            {
                bool flip = ctx.Chance(0.12f) && l == levels - 1;
                Quaternion q = Quaternion.Euler(ctx.Range(-2.5f, 2.5f), yaw + ctx.Range(-7f, 7f) + (ctx.Chance(0.3f) ? 180f : 0f), ctx.Range(-2.5f, 2.5f) + (flip ? 180f : 0f));
                kit.Add("CarL_" + Cars[ctx.RangeInt(0, 8)], p + new Vector3(ctx.Range(-0.35f, 0.35f), l * 2.45f + (flip ? 3f : -0.1f), ctx.Range(-0.4f, 0.4f)), q, new Vector3(1f, l < levels - 1 ? 0.78f : 0.95f, 1f), ctx.Range(0.88f, 1.08f));
            }
        }

        private void Rows()
        {
            string[] small = { "Barrel_A", "Barrel_B", "BarrelDown", "Washer", "OldFridge", "Toilet", "OldTV", "Engine", "Tyre", "TyreStack", "Barrel_A", "Washer" };
            string[] boxes = { "Cont_A", "Cont_B", "Cont_C" };
            // de dentro para fora: tralha baixa, pilhas, contêineres e montes
            float[] lat = { 17.2f, 22.5f, 30f, 41f, 56f };
            for (int row = 0; row < lat.Length; row++)
                for (int side = -1; side <= 1; side += 2)
                    for (int i = 0; i < ctx.NodeCount; i += row >= 3 ? 2 : 1)
                    {
                        Vector3 p = ctx.SidePoint(i, side * (lat[row] + ctx.Range(-1f, 1f))); p.y = Floor;
                        if (ctx.MinDistanceToRoads(p) < lat[row] - 2.5f) continue;
                        float yaw = Quaternion.LookRotation(K.Flat(ctx.NodeFwd(i))).eulerAngles.y, open = p.magnitude;
                        if (row == 0)
                        {
                            if (ctx.Chance(0.45f) || !Free(p, 1.3f)) continue;
                            string n = small[ctx.RangeInt(0, small.Length)];
                            kit.Add(n, p, Yaw(Face(p) + ctx.Range(-35f, 35f)), ctx.Range(1f, 1.15f), ctx.Range(0.9f, 1.05f)); Use(p, 1.6f); continue;
                        }
                        // perto do cruzamento tudo é baixo, para ver quem vem da outra pista
                        int max = open < 46f ? 1 : row == 1 ? 3 : 4;
                        float pick = ctx.Range(0f, 1f);
                        if (row >= 4 && pick < 0.35f) { if (Free(p, 12f)) { kit.Add("Heap_C", p, Yaw(ctx.Range(0f, 360f)), ctx.Range(0.8f, 1.15f)); Use(p, 13f); } continue; }
                        if (row >= 2 && pick < 0.20f && open > 46f)
                        {
                            if (!Free(p, 6.6f)) continue;
                            int n = ctx.RangeInt(1, row >= 3 ? 4 : 2);
                            for (int l = 0; l < n; l++) kit.Add(boxes[ctx.RangeInt(0, 3)], p + Vector3.up * l * 5.45f, Yaw(yaw + (l > 0 ? ctx.Range(-9f, 9f) : 0f)), 1f, ctx.Range(0.9f, 1.05f));
                            Use(p, 6.6f); continue;
                        }
                        if (row >= 2 && pick < 0.34f) { bool big = ctx.Chance(0.6f); if (Free(p, big ? 6.5f : 4.6f)) { kit.Add(big ? "Heap_A" : "Heap_B", p, Yaw(ctx.Range(0f, 360f)), ctx.Range(0.85f, 1.15f)); Use(p, big ? 6.2f : 4.4f); } continue; }
                        if (pick < 0.50f)
                        {
                            if (!Free(p, 2.6f)) continue;
                            int n = ctx.RangeInt(1, max + 1);
                            for (int l = 0; l < n; l++) kit.Add((row == 1 ? "Bale_" : "BaleL_") + "ABC"[ctx.RangeInt(0, 3)], p + Vector3.up * l * 2.95f, Yaw(yaw + ctx.Range(-9f, 9f) + 90f * ctx.RangeInt(0, 4)), 1f, ctx.Range(0.88f, 1.08f));
                            Use(p, 2.7f); continue;
                        }
                        if (pick < 0.56f) { if (Free(p, 3.6f)) { kit.Add("Pipes", p, Yaw(yaw), 1f); Use(p, 3.8f); } continue; }
                        if (!Free(p, 3.1f)) continue;
                        Stack(p, yaw + (row % 2 == 0 ? 90f : 0f), ctx.RangeInt(row >= 3 ? 2 : 1, max + 1)); Use(p, row % 2 == 0 ? 3.1f : 3.4f);
                    }
        }

        private void Fence()
        {
            const float step = 19f;
            for (int s = 0; s < 4; s++)
            {
                bool alongX = s < 2; float len = alongX ? X1 - X0 : Z1 - Z0; int n = Mathf.CeilToInt(len / step);
                for (int i = 0; i < n; i++)
                {
                    float at = -len * 0.5f + (i + 0.5f) * len / n, o = (alongX ? Z1 : X1) * (s % 2 == 0 ? 1f : -1f);
                    Vector3 p = alongX ? new Vector3(at, Floor, o) : new Vector3(o, Floor, at);
                    kit.Add(ctx.Chance(0.5f) ? "Fence_A" : "Fence_B", p, Quaternion.LookRotation(-K.Flat(alongX ? new Vector3(0f, 0f, o) : new Vector3(o, 0f, 0f))), new Vector3(1.38f, 1.5f, 1.38f), ctx.Range(0.85f, 1.05f));
                    if (i % 2 == 0) kit.Add("Heap_Far", p + K.Flat(p) * ctx.Range(20f, 34f) + Vector3.down * 1.5f, Yaw(ctx.Range(0f, 360f)), new Vector3(1.7f, ctx.Range(1.3f, 2.2f), 1.7f), 0.92f);
                }
            }
        }

        // ---------- o que se mexe ----------

        /// <summary>Guindaste: cabine que gira, lança de treliça e disco do ímã.</summary>
        public void Crane(JunkMagnet m, Transform parent, Transform head)
        {
            m.turret = kit.Loose("CraneTurret", crane + Vector3.up * 2.8f, Quaternion.identity, 1f, parent, "Turret").transform;
            m.boom = kit.Loose("CraneBoom", m.mastTop.position, Quaternion.identity, 1f, parent, "Boom").transform;
            GameObject disc = kit.Loose("Magnet", head.position, Quaternion.identity, 1f, head, "Disc");
            disc.transform.localPosition = Vector3.zero;
            foreach (MeshRenderer r in parent.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = ShadowCastingMode.On;
        }

        /// <summary>O vira-lata em cima do contêiner: segue o líder com a cabeça.</summary>
        public void Dog(Transform parent)
        {
            Vector3 at = new Vector3(-26f, Floor + 5.25f, 26f);
            Transform dog = ctx.PlaceEmpty("DOG", at, Quaternion.LookRotation(K.Flat(-at)), parent).transform;
            KitchenLife life = dog.gameObject.AddComponent<KitchenLife>();
            kit.Loose("DogBody", at, dog.rotation, 1f, dog);
            GameObject h = kit.Loose("DogHead", dog.TransformPoint(new Vector3(0f, 9.1f, 0.5f)), dog.rotation, 1f, dog);
            life.catHead = h.transform; life.headTurn = 85f; life.headSpeed = 5f; life.pupilTravel = 0.24f;
            life.catPupils = kit.Loose("DogPupil", h.transform.position, h.transform.rotation, 1f, h.transform).transform;
            life.catTail = kit.Loose("DogTail", dog.TransformPoint(new Vector3(0f, 0.7f, -3.2f)), dog.rotation, 1f, dog).transform;
        }

        /// <summary>Poça de nitro com borda clara, rente ao asfalto.</summary>
        public void Puddles(List<Vector3> at, List<Vector3> fwd)
        {
            Material m = ToyBatcher.Fine(Dir, "FV_Nitro", 0.10f, 0.35f, 1.7f); m.SetFloat("_Rim", 0.5f); m.SetFloat("_Brush", 0f); m.SetColor("_EnvHigh", new Color(1f, 0.9f, 0.75f)); m.SetColor("_EnvLow", new Color(0.1f, 0.5f, 0.5f));
            float[] ring = { 0f, 0.45f, 0.78f, 0.93f, 1f, 1.05f }; const int n = 56;
            Color[] tone = { new Color(0.01f, 0.30f, 0.34f), new Color(0.02f, 0.42f, 0.44f), new Color(0.03f, 0.58f, 0.55f), new Color(0.20f, 0.85f, 0.75f), new Color(0.55f, 0.95f, 0.85f), new Color(0.14f, 0.20f, 0.20f) };
            for (int k = 0; k < at.Count; k++)
            {
                for (int g = -1; g <= 1; g++) night.Pool(at[k] + fwd[k] * g * 7f, new Color(0.2f, 1f, 0.9f), 7f, 0.3f);
                List<Vector3> v = new List<Vector3>(), nn = new List<Vector3>(); List<Vector2> uv = new List<Vector2>(); List<Color> c = new List<Color>(); List<int> t = new List<int>(); Vector3 r = Vector3.Cross(Vector3.up, fwd[k]).normalized;
                for (int e = 0; e < ring.Length; e++)
                    for (int i = 0; i <= n; i++)
                    {
                        float a = i * Mathf.PI * 2f / n, x = Mathf.Cos(a), z = Mathf.Sin(a), wob = 1f + 0.34f * (Mathf.PerlinNoise(x * 1.7f + 5f + k * 7f, z * 3.4f + 5f) - 0.5f);
                        v.Add(at[k] + r * (x * 2.6f * ring[e] * wob) + fwd[k] * (z * 11.5f * ring[e] * wob) + Vector3.up * (e > 3 ? 0.055f : 0.075f)); nn.Add((Vector3.up + (r * x + fwd[k] * z) * (e == 3 ? 0.5f : 0f)).normalized); uv.Add(new Vector2(e == 5 ? 0.2f : 1f, 0f)); c.Add(tone[e]);
                    }
                for (int e = 0; e < ring.Length - 1; e++) for (int i = 0; i < n; i++) { int a = e * (n + 1) + i, b = a + n + 1; t.AddRange(new[] { a, b + 1, b, a, a + 1, b + 1 }); }
                Mesh q = new Mesh(); q.SetVertices(v); q.SetNormals(nn); q.SetUVs(0, uv); q.SetColors(c); q.SetTriangles(t, 0); q.RecalculateBounds();
                ToyBatcher.Renderer("Nitro_" + k, MapAssets.SaveMesh(q, id, "Nitro_" + k), m, ctx.trackRoot);
            }
        }
    }
}
