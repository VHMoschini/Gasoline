using System.Collections.Generic;
using UnityEngine;
using Gasoline.Proposals;
using K = Gasoline.EditorTools.ProposalKit;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Cenário da Cozinha Gigante: piso, paredes, armários, janelão com sol de fim de tarde (luz assada pelo
    /// ToyBake), doces e luzinhas na beira da pista, o gato que caça os carros e a torradeira. Só visual, sem colisão.
    /// </summary>
    public class KitchenDresser
    {
        private const string Dir = "Assets/Art/Cozinha/";
        private const float Top = 13.78f, Floor = -0.12f, X0 = -214f, X1 = 212f, Z0 = -176f, Z1 = 130f, Ceil = 121f;
        private const float WX0 = -135f, WX1 = 15f, WY0 = 26f, WY1 = 102f;     // vão da janela
        private readonly MapBuildContext ctx;
        private readonly ToyBatcher kit, glow;
        private readonly Vector3 _grease, _greaseFwd;
        private readonly List<Vector3> _used = new List<Vector3>();
        private readonly string id;
        private Transform root, movers;
        private readonly ToyNight night;
        /// <summary>Onde o blueprint pôs as latas que apertam a boca dos atalhos.</summary>
        public List<Vector3> gates = new List<Vector3>();
        /// <summary>Onde balança a colher de cada atalho (no chão; +Z = sentido de quem entra).</summary>
        public Dictionary<string, Pose> swings = new Dictionary<string, Pose>();
        private static readonly Color Warm1 = new Color(1f, 0.70f, 0.34f), Warm2 = new Color(1f, 0.42f, 0.28f), Cool = new Color(0.40f, 0.82f, 1f);

        private static readonly Color Cream = Hex(0xFFF0D2), Mint = Hex(0x7FD0BA), TealD = Hex(0x1D6C68), Mus = Hex(0xF7B92C), Steel = Hex(0xBFCBD6), Wood = Hex(0xC98848), WoodD = Hex(0x7D4A26), Ink = Hex(0x2A2230), Tom = Hex(0xEC4A30);

        public KitchenDresser(MapBuildContext c, Vector3 grease, Vector3 greaseFwd)
        {
            ctx = c; id = c.blueprint.trackId; _grease = grease; _greaseFwd = greaseFwd;
            kit = new ToyBatcher(Dir, "CozinhaKit.fbx", "CZ_", "CZ_Kit", 75f, "Gasoline/ToyFine");
            night = new ToyNight(c);
            glow = new ToyBatcher(Dir, "CozinhaKit.fbx", "CZ_", "CZ_Kit", 999f, "Gasoline/ToyFine");
        }

        private static Color Hex(int h) { return new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f); }
        private static Quaternion Yaw(float y) { return Quaternion.Euler(0f, y, 0f); }

        public void Dress()
        {
            root = ctx.PlaceEmpty("Kitchen", Vector3.zero, Quaternion.identity, ctx.decorRoot).transform;
            ctx.mainCamera.clearFlags = CameraClearFlags.SolidColor;
            ctx.mainCamera.backgroundColor = ctx.blueprint.fogColor;
            ctx.sun.shadowStrength = 0.65f;
            Transform ground = ctx.root.Find("Ground");
            if (ground != null) ground.GetComponent<Renderer>().enabled = false;
            Warm(ToyBatcher.Fine(Dir, "CZ_Kit", 0.05f, 0f));

            // ---- pista e muros ----
            Material road = ToyBatcher.Mat(Dir, "CZ_Road", "Gasoline/ToyRoad");
            road.mainTexture = ToyBake.Texture(Dir + "CZ_Road.png"); road.SetFloat("_Gloss", 0.55f); road.SetFloat("_Sheen", 0.30f);
            ToyTrack track = new ToyTrack(ctx, road);
            List<Mesh> walls = track.HideOriginal(ctx.trackRoot);
            track.Main(8, 4, 0.9f);
            foreach (Gasoline.Track.TrackBranch b in ctx.track.branches)
            {
                bool shelf = b.routeId == "prateleira";
                List<Vector3> p = new List<Vector3>(), t = new List<Vector3>(); List<float> s = new List<float>();
                for (int i = shelf ? 8 : 0; i < b.nodes.Length; i++) { p.Add(b.nodes[i].position); t.Add(b.nodes[i].forward); s.Add(i * 6f); }
                track.Ribbon("RoadVisual_" + b.routeId, p, t, s, b.nodes[b.nodes.Length - 1].width, 4, 0.9f, shelf, !shelf);
            }
            // régua: face de dentro, topo de madeira, face de fora
            Vector3[] ruler = { new Vector3(0f, -0.05f, 0.503f), new Vector3(0f, 1f, 0.747f), new Vector3(0f, 1f, 0.90f), new Vector3(0.7f, 1f, 0.97f), new Vector3(0.7f, 1f, 0.747f), new Vector3(0.7f, -0.3f, 0.503f) };
            for (int i = 0; i < walls.Count; i++) track.Walls("Ruler_" + i, walls[i], walls[i].name.Contains("Shelf") ? 3.5f : ctx.blueprint.wallHeight, ruler, 50);

            Furniture();
            movers = ctx.PlaceEmpty("KitchenMovers", Vector3.zero, Quaternion.identity, ctx.eventsRoot).transform;   // fora do decorRoot: lá tudo vira estático
            Toaster();
            string[] cans = { "Can_A", "Can_B", "Can_C" };
            for (int i = 0; i < gates.Count; i++) { kit.Add(cans[i % 3], gates[i] + Vector3.down * 0.15f, Yaw(i * 70f + 20f), 1f); Use(gates[i], 4.5f); }
            ShelfAndSupports();
            Counter();
            FloorProps();
            Sweets(); Lights(); Swings();

            // ---- luz ----
            ToyBake bake = new ToyBake { toSun = -ctx.sun.transform.forward, skyReach = 46f, skyRays = 20, sunRays = 5, windowGain = 1.25f };
            bake.windowCenter = new Vector3((WX0 + WX1) * 0.5f, (WY0 + WY1) * 0.5f, Z1 - 1f); bake.windowRight = Vector3.right * 70f; bake.windowUp = Vector3.up * 34f;
            List<ToyBake.Plane> planes = Room(bake);
            List<GameObject> set = kit.Flush(id, root);
            foreach (GameObject g in set) bake.Cast(g);
            foreach (GameObject g in track.made) bake.Cast(g);
            foreach (ToyBake.Plane p in planes) bake.Cast(p.mesh, Matrix4x4.identity);
            GameObject cat = Cat();
            foreach (MeshFilter f in cat.GetComponentsInChildren<MeshFilter>()) bake.Cast(f.gameObject);
            foreach (ToyBake.Plane p in planes) bake.Bake(p);
            bake.Vertices(set, 0.5f); bake.Vertices(track.made, 0.5f);
            bake.Done();
            night.Tint(set); night.Tint(track.made);

            // fora do cálculo de luz: a vista da janela e os fachos
            glow.Add("Garden", new Vector3((WX0 + WX1) * 0.5f, 64f, Z1 + 3f), Yaw(180f), 1f);
            glow.Flush(id, root, "Garden");
            Shafts();
            Debug.Log("[Cozinha] " + set.Count + " malhas, " + kit.Triangles + " triângulos de cenário." + " " + kit.Heaviest(12));
        }

        /// <summary>Reflexo de cozinha: janela quente em cima, madeira embaixo.</summary>
        private static void Warm(Material m) { m.SetColor("_EnvHigh", new Color(1f, 0.93f, 0.80f)); m.SetColor("_EnvLow", new Color(0.46f, 0.35f, 0.30f)); m.SetFloat("_Rim", 0.18f); m.SetFloat("_Tile", 9f); m.SetFloat("_Brush", 0f); }

        // ---------- sala ----------

        private List<ToyBake.Plane> Room(ToyBake bake)
        {
            float w = X1 - X0, d = Z1 - Z0;
            Vector3 X = Vector3.right, Y = Vector3.up, Z = Vector3.forward;
            List<ToyBake.Plane> p = new List<ToyBake.Plane>();
            p.Add(bake.MakePlane(Dir, id, "Floor", new Vector3(X0, Floor, Z0), X * w, Z * d, "CZ_Floor.png", 34f, 34f, 2.2f, root, 0.35f, 0.42f));
            // bancada, com o buraco da pia
            p.Add(bake.MakePlane(Dir, id, "CounterW", new Vector3(-96f, Top, 64f), X * 82f, Z * 66f, "CZ_Counter.png", 22f, 22f, 2f, root, 0.7f, 0.4f));
            p.Add(bake.MakePlane(Dir, id, "CounterE", new Vector3(104f, Top, 60f), X * 108f, Z * 70f, "CZ_Counter.png", 22f, 22f, 2f, root, 0.7f, 0.4f));
            p.Add(bake.MakePlane(Dir, id, "CounterF", new Vector3(-14f, Top, 58f), X * 118f, Z * 26.5f, "CZ_Counter.png", 22f, 22f, 2f, root, 0.7f, 0.4f));
            p.Add(bake.MakePlane(Dir, id, "CounterB", new Vector3(-14f, Top, 108f), X * 118f, Z * 22f, "CZ_Counter.png", 22f, 22f, 2f, root, 0.7f, 0.4f));
            // paredes
            p.Add(bake.MakePlane(Dir, id, "WallN0", new Vector3(X0, 0f, Z1), X * w, Y * WY0, "CZ_Tile.png", 26f, 26f, 1f, root, 0.5f, 0.3f));
            p.Add(bake.MakePlane(Dir, id, "WallN1", new Vector3(X0, WY0, Z1), X * (WX0 - X0), Y * (Ceil - WY0), "CZ_Wall.png", 46f, 46f, 1f, root, 0f, 0.1f));
            p.Add(bake.MakePlane(Dir, id, "WallN2", new Vector3(WX1, WY0, Z1), X * (X1 - WX1), Y * (Ceil - WY0), "CZ_Wall.png", 46f, 46f, 1f, root, 0f, 0.1f));
            p.Add(bake.MakePlane(Dir, id, "WallN3", new Vector3(WX0, WY1, Z1), X * (WX1 - WX0), Y * (Ceil - WY1), "CZ_Wall.png", 46f, 46f, 1f, root, 0f, 0.1f));
            p.Add(bake.MakePlane(Dir, id, "WallW", new Vector3(X0, 0f, Z0), Z * d, Y * Ceil, "CZ_Wall.png", 46f, 46f, 1f, root, 0f, 0.1f));
            p.Add(bake.MakePlane(Dir, id, "WallE", new Vector3(X1, 0f, Z1), -Z * d, Y * Ceil, "CZ_Wall.png", 46f, 46f, 1f, root, 0f, 0.1f));
            p.Add(bake.MakePlane(Dir, id, "WallS", new Vector3(X1, 0f, Z0), -X * w, Y * Ceil, "CZ_Wall.png", 46f, 46f, 1f, root, 0f, 0.1f));
            return p;
        }

        private void Furniture()
        {
            // teto e rodapé
            kit.Grid(new Vector3(X0, Ceil, Z0), Vector3.forward * (Z1 - Z0), Vector3.right * (X1 - X0), 40f, Cream);
            kit.Box(new Vector3((X0 + X1) * 0.5f, 3f, Z0 + 0.8f), new Vector3(X1 - X0, 6.4f, 1.6f), Quaternion.identity, Cream);
            kit.Box(new Vector3(X0 + 0.8f, 3f, (Z0 + Z1) * 0.5f), new Vector3(1.6f, 6.4f, Z1 - Z0), Quaternion.identity, Cream);
            kit.Box(new Vector3(X1 - 0.8f, 3f, (Z0 + Z1) * 0.5f), new Vector3(1.6f, 6.4f, Z1 - Z0), Quaternion.identity, Cream);

            // corpo dos armários, portas e borda da bancada
            float[,] run = { { -96f, -14f, 64f }, { -14f, 104f, 58f }, { 104f, 212f, 60f } };
            for (int k = 0; k < 3; k++)
            {
                float a = run[k, 0], b = run[k, 1], z = run[k, 2], h = Top - 1.3f;
                kit.Grid(new Vector3(a, 0f, z + 1.4f), Vector3.right * (b - a), Vector3.up * h, 6f, TealD);
                kit.Grid(new Vector3(a, h, z), Vector3.right * (b - a), Vector3.up * (Top - h), 6f, Cream * 0.96f, 0.6f);
                kit.Grid(new Vector3(b, h, z), Vector3.left * (b - a), Vector3.forward * 1.5f, 6f, Cream * 0.7f);
                int n = Mathf.FloorToInt((b - a) / 24f); float pad = (b - a - n * 24f) * 0.5f;
                for (int i = 0; i < n; i++) kit.Add((i + k) % 3 == 1 ? "Drawers" : "Cabinet", new Vector3(a + pad + 12f + i * 24f, 0f, z + 1.2f), Yaw(180f), 1f, 1f);
            }
            kit.Grid(new Vector3(-96f, 0f, 130f), Vector3.back * 66f, Vector3.up * Top, 8f, TealD * 1.15f);      // lateral oeste
            for (int s = 0; s < 2; s++) kit.Grid(new Vector3(-14f, 0f, 58f + s * 6f), Vector3.forward * 6f, Vector3.up * Top, 6f, TealD);

            // pia: cuba de aço
            Vector3 lo = new Vector3(-14f, 10.62f, 84.5f), hi = new Vector3(104f, Top, 108f);
            kit.Grid(lo, Vector3.right * 118f, Vector3.forward * 23.5f, 3f, Steel, 1f);
            kit.Grid(new Vector3(lo.x, lo.y, hi.z), Vector3.right * 118f, Vector3.up * (Top - lo.y), 4f, Steel, 1f);
            kit.Grid(new Vector3(hi.x, lo.y, lo.z), Vector3.left * 118f, Vector3.up * (Top - lo.y), 4f, Steel, 1f);
            kit.Grid(new Vector3(lo.x, lo.y, lo.z), Vector3.forward * 23.5f, Vector3.up * (Top - lo.y), 4f, Steel, 1f);
            kit.Grid(new Vector3(hi.x, lo.y, hi.z), Vector3.back * 23.5f, Vector3.up * (Top - lo.y), 4f, Steel, 1f);
            kit.Puddle(new Vector3(47.5f, 11.03f, 96.5f), Vector3.left, 5.2f, 17.5f, Hex(0x58C8F0), Hex(0xE8FBFF), 1f, 3);

            // janelão, cortinas, armários de cima, geladeira, relógio, quadros
            Vector3 c = new Vector3((WX0 + WX1) * 0.5f, 64f, Z1);
            kit.Add("Window", c, Yaw(180f), 1f);
            kit.Add("Curtain", new Vector3(WX1 + 17f, 110f, Z1), Yaw(180f), 1f);
            kit.Add("Curtain", new Vector3(WX0 - 17f, 110f, Z1), Yaw(180f), new Vector3(-1f, 1f, 1f));
            for (int i = 0; i < 3; i++) kit.Add("UpperCabinet", new Vector3(88f + i * 49f, 50f, Z1 - 18f), Yaw(180f), 1f);
            kit.Add("Fridge", new Vector3(169f, 0f, -14f), Yaw(-90f), 1f);
            kit.Add("Clock", new Vector3(X1 - 1f, 82f, 60f), Yaw(-90f), 1.5f);
            kit.Add("Frame_A", new Vector3(X0 + 1f, 62f, -40f), Yaw(90f), 1.5f);
            kit.Add("Frame_B", new Vector3(X0 + 1f, 58f, -104f), Yaw(90f), 1.25f);
            kit.Add("Frame_B", new Vector3(120f, 60f, Z0 + 1f), Yaw(0f), 1.4f);
            kit.Add("Frame_A", new Vector3(-60f, 66f, Z0 + 1f), Yaw(0f), 1.6f);
            kit.Add("Clock", new Vector3(35f, 74f, Z0 + 1f), Yaw(0f), 1.8f);
            kit.Add("Lamp", new Vector3(-91f, 62f, -4f), Quaternion.identity, new Vector3(1.6f, 1.75f, 1.6f));
            kit.Add("Lamp", new Vector3(80f, 70f, -20f), Quaternion.identity, new Vector3(1.4f, 1.5f, 1.4f));

            // mesa posta
            kit.Add("Table", new Vector3(-91f, 10.76f, -4f), Quaternion.identity, 1f);
            kit.Add("Napkin", new Vector3(-91f, 10.8f, 8f), Yaw(45f), new Vector3(1.35f, 1f, 1.35f));
            kit.Add("Cake", new Vector3(-91f, 10.95f, 8f), Yaw(20f), 1f);

            // cadeira por cima do atalho
            kit.Add("Chair", new Vector3(-70f, 0f, -92f), Quaternion.identity, 1f);
            foreach (Vector2 l in new[] { new Vector2(-99f, -70f), new Vector2(-41f, -70f), new Vector2(-99f, -114f), new Vector2(-41f, -114f), new Vector2(-88f, -61f), new Vector2(-46f, -112f), new Vector2(-88f, -112f), new Vector2(-46f, -66f) })
            {
                Vector3 p = new Vector3(l.x, 0f, l.y);
                if (Free(p, 2.5f)) { kit.Add("ChairLeg", p, Quaternion.identity, 1f); Use(p, 14f); }
            }
            kit.Puddle(_grease + Vector3.up * 0.05f, _greaseFwd, 4.4f, 8f, Hex(0xF6C53A), Hex(0xFFE99A), 1f, 5);
        }

        // ---------- torradeira, prateleira, apoios ----------

        private void Toaster()
        {
            float y = 14f;
            // entrada: piso cor de mostarda com divisas e guias laterais
            kit.Grid(new Vector3(-101f, y - 0.01f, 86.5f), Vector3.right * 55f, Vector3.forward * 17f, 3f, Hex(0xF2A02E), 0.5f);
            for (int i = 0; i < 3; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 tip = new Vector3(-74f + i * 6f, y + 0.04f, 95f), wing = tip + new Vector3(3.2f, 0f, 5.6f * s);
                    Vector3 back = Vector3.right * 2f;
                    kit.Quad(tip, wing, wing + back, tip + back, Hex(0xFFF4C8), 0.35f);
                }
            foreach (string n in new[] { "SideN", "SideS", "Back", "JoinN", "JoinS" })
            {
                Transform t = ctx.trackRoot.Find("TOASTER/" + n);
                if (t == null) continue;
                t.GetComponent<Renderer>().enabled = false;
                bool back = n == "Back"; float h = back ? 0.5f : n[0] == 'J' ? ctx.blueprint.wallHeight : 3.2f;
                kit.Box(new Vector3(t.position.x, y + h * 0.5f, t.position.z), new Vector3(0.9f, h, t.localScale.z), t.rotation, n[0] == 'J' ? Hex(0xFAC43E) : Tom, 0.6f);
            }
            ToasterLaunch jump = ctx.trackRoot.Find("TOASTER/ToasterJump").GetComponent<ToasterLaunch>();
            Vector3 at = new Vector3(-88f, y - 0.1f, 95f); Transform pivot = ctx.PlaceEmpty("Toaster", at, Yaw(90f), movers).transform;
            jump.toaster = kit.Loose("Toaster", at, Yaw(90f), 1f, pivot).transform;
            jump.lever = kit.Loose("ToasterLever", pivot.TransformPoint(new Vector3(0f, 14.5f, 0f)), Yaw(90f), 1f, jump.toaster).transform;
            jump.hot = kit.Loose("ToasterHot", at, Yaw(90f), 1f, jump.toaster).transform;
            jump.tray = kit.Loose("ToasterTray", new Vector3(-94f, y + 0.5f, 95f), Yaw(90f), 1f, movers).transform;
            jump.lamps = new Transform[3];
            for (int i = 0; i < 3; i++) jump.lamps[i] = kit.Loose("ToasterLamp", pivot.TransformPoint(new Vector3(-4.6f + i * 4.6f, 18.2f, 10.5f)), Yaw(90f), 1f, jump.toaster, "Lamp_" + i).transform;
            jump.toasts = new[] { kit.Loose("Toast", new Vector3(-83.4f, 19.5f + 12f, 95f), Yaw(90f), 1.05f, movers).transform, kit.Loose("ToastPlain", new Vector3(-92.6f, 31.5f, 95f), Yaw(90f), 1.05f, movers).transform };
            jump.steam = Puff("ToasterSteam", at + Vector3.up * 26f, 10, 1.1f, new Vector2(1.4f, 2.8f), new Vector2(3f, 6f), 12f, 0, new Color(1f, 0.95f, 0.88f, 0.75f));
            jump.burst = Puff("ToasterBurst", at + new Vector3(-13f, 4f, 0f), 34, 0.9f, new Vector2(2.2f, 4.6f), new Vector2(9f, 20f), 0f, 26, new Color(1f, 0.93f, 0.82f, 0.9f));
            jump.burst.transform.rotation = Quaternion.LookRotation(Vector3.left + Vector3.up * 0.6f);
            night.Pool(new Vector3(-74f, y, 95f), Warm2, 10f, 0.4f, y); night.Pool(new Vector3(-86f, y, 95f), Warm2, 9f, 0.3f, y); night.Light(new Vector3(-78f, y + 7f, 95f), Warm2, 20f, 0.45f);
            Use(new Vector3(-88f, 0f, 95f), 17f);
        }

        private void ShelfAndSupports()
        {
            // tábua larga embaixo da rota alta, com mãos-francesas e potes no canto
            Gasoline.Track.TrackBranch b = ctx.track.branches.Find(q => q.routeId == "prateleira");
            for (int i = 8; i < b.nodes.Length - 1; i++)
            {
                Vector3 p = (b.nodes[i].position + b.nodes[i + 1].position) * 0.5f, f = b.nodes[i + 1].position - b.nodes[i].position;
                kit.Box(p + Vector3.down * 0.75f, new Vector3(18.4f, 1.1f, f.magnitude + 0.6f), Quaternion.LookRotation(f), Wood, 0.2f);
                if (i % 5 == 0 && p.x < -160f) kit.Box(new Vector3((p.x + X0) * 0.5f - 2f, p.y - 2.4f - Mathf.Abs(p.x - X0) * 0.121f, p.z), new Vector3(Mathf.Abs(p.x - X0), 1.4f, 2f), Quaternion.Euler(0f, 0f, 14f), WoodD);
                else if (i % 4 == 0 && p.z > 88f) kit.Box(new Vector3(p.x, p.y - 2.4f - (Z1 - p.z) * 0.104f, (p.z + Z1) * 0.5f), new Vector3(2f, 1.4f, Z1 - p.z), Quaternion.Euler(12f, 0f, 0f), WoodD);
            }
            kit.Box(new Vector3(-190f, 16.6f, 117f), new Vector3(48f, 1.2f, 26f), Quaternion.identity, Wood, 0.2f);
            string[] jars = { "Jar_B", "Jar_A", "Jar_C", "Can_A" };
            for (int i = 0; i < 4; i++) kit.Add(jars[i], new Vector3(-205f + i * 11.5f, 17.2f, 121f - (i % 2) * 2f), Yaw(150f + i * 10f), i == 1 ? 1.15f : 1f);
            kit.Add("Cactus", new Vector3(-203f, 17.2f, 107f), Yaw(130f), 0.9f);
            // segunda prateleira, só de enfeite
            kit.Box(new Vector3(-190f, 48f, 121f), new Vector3(48f, 1.4f, 18f), Quaternion.identity, Wood, 0.2f);
            string[] up = { "Book_A", "Jar_A", "Can_B", "Mug" };
            for (int i = 0; i < 4; i++) kit.Add(up[i], new Vector3(-207f + i * 11.5f, 48.7f, 121f), Yaw(i == 0 ? 0f : 170f), i == 0 ? 0.5f : 1f);

            kit.Box(BlueprintKitchen.SinkExit, BlueprintKitchen.SinkExitSize, BlueprintKitchen.SinkExitTilt, Hex(0xA9A6B4), 0.6f);

            // rampas em cima de livros
            string[] books = { "Book_A", "Book_B", "Book_C", "Book_D" };
            float walked = 99f; int pick = 0;
            for (int i = 0; i < ctx.NodeCount; i++)
            {
                Vector3 p = ctx.NodePos(i); walked += 6f;
                bool counter = p.z > 54f && p.x > -98f, table = p.x > -144f && p.x < -38f && p.z > -52f && p.z < 44f;
                if (p.y < 1.6f || walked < 18f || counter || table) continue;
                walked = 0f;
                float h = p.y - 0.95f; int n = Mathf.Max(1, Mathf.RoundToInt(h / 4f));
                Quaternion q = Quaternion.LookRotation(K.Flat(ctx.NodeFwd(i)));
                for (int k = 0; k < n; k++) kit.Add(books[pick++ % 4], new Vector3(p.x, Floor + h / n * k, p.z), q * Yaw((k % 2) * 180f + ctx.Range(-6f, 6f)), new Vector3(1.12f, h / n / 4.1f, 0.95f));
            }
        }

        // ---------- bancada ----------

        private void Counter()
        {
            Put("Tap", 42f, 116f, 180f, 1f, Top); Put("Soap", 72f, 120f, 170f, 1f, Top); Put("Duck", 60f, 115f, 200f, 1.15f, Top);
            Put("Sponge", 24f, 120f, 195f, 1f, Top); Put("Dishes", 90f, 119f, 180f, 1f, Top);
            Put("Kettle", 2f, 119f, 150f, 0.95f, Top); Put("Mug", -20f, 119f, 175f, 1f, Top); Put("KnifeBlock", -38f, 121f, 180f, 0.95f, Top);
            Put("Cereal_A", 118f, 121f, 190f, 1f, Top); Put("Milk", 134f, 121f, 172f, 1f, Top); Put("Cereal_B", 150f, 121f, 178f, 1f, Top);
            Put("Stove", 170f, 88f, -90f, 0.9f, 1.9f);
            kit.Add("Pan", new Vector3(182f, 14.9f, 78f), Yaw(-60f), 0.8f); kit.Add("Pot", new Vector3(182f, 14.9f, 98f), Yaw(-90f), 0.8f);
            Put("Pepper", 125f, 70f, 215f, 1f, Top); Put("Salt", 117f, 68f, 190f, 1f, Top);
            Put("Banana", -36f, 72f, 150f, 0.75f, Top); Put("Apple", -26f, 69f, 190f, 0.8f, Top);
            Put("Cupcake", 1f, 66f, 180f, 0.6f, Top); Put("Sugar", 100f, 66f, 195f, 0.8f, Top);
            // mesa
            Put("Mug", -131f, -40f, 60f, 0.9f, 10.8f); Put("Cookie", -52f, -36f, 0f, 1f, 10.8f); Put("Cookie", -47f, -41f, 40f, 0.9f, 10.8f); Put("Cupcake", -113f, 22f, 0f, 0.8f, 10.8f);
            Put("Spoon", -112f, -43f, 80f, 1f, 10.8f); Put("Jar_A", -44f, 32f, 30f, 0.7f, 10.8f); Put("Ants", -100f, 32f, 160f, 1f, 10.8f);
        }

        private void Put(string piece, float x, float z, float yaw, float scale, float y)
        {
            Mesh m = kit.MeshOf(piece); if (m == null) return;
            Vector3 p = new Vector3(x, y, z);
            float r = Mathf.Min(m.bounds.extents.x, m.bounds.extents.z) * scale;
            if (Gap(p) < r * 0.9f) { Debug.LogWarning("[Cozinha] " + piece + " em cima da pista: " + p + " folga " + Gap(p).ToString("F1") + " raio " + r.ToString("F1")); return; }
            kit.Add(piece, p, Yaw(yaw), scale); Use(p, r + 1f);
        }

        // ---------- chão ----------

        private void Use(Vector3 p, float r) { _used.Add(new Vector3(p.x, r, p.z)); }

        /// <summary>Folga até a borda externa do muro mais próximo (pista principal ou rota), em metros.</summary>
        private float Gap(Vector3 p)
        {
            float best = 9999f, side = ctx.blueprint.shoulderWidth + 0.8f; p.y = 0f;
            for (int i = 0; i < ctx.NodeCount; i++) { Vector3 q = (ctx.NodePos(i) + ctx.NodePos(i + 1)) * 0.5f, a = ctx.NodePos(i); q.y = a.y = 0f; best = Mathf.Min(best, Mathf.Min((a - p).magnitude, (q - p).magnitude) - ctx.HalfWidth - side); }
            foreach (Gasoline.Track.TrackBranch b in ctx.track.branches)
                foreach (Gasoline.Track.TrackNode n in b.nodes) { Vector3 a = n.position; a.y = 0f; best = Mathf.Min(best, (a - p).magnitude - n.width * 0.5f - side); }
            return best;
        }

        private bool Free(Vector3 p, float r)
        {
            if (Gap(p) < r) return false;
            foreach (Vector3 u in _used) if (new Vector2(u.x - p.x, u.z - p.z).magnitude < u.y + r) return false;
            return true;
        }

        private void FloorProps()
        {
            Use(CatAt, 24f); Use(CatAt + Vector3.forward * 34f, 22f);      // gato
            kit.Add("StartArch", ctx.NodePos(0) + Vector3.down * 0.1f, Quaternion.LookRotation(-ctx.NodeFwd(0)), 1f);
            Use(ctx.SidePoint(0, 14.4f), 4f); Use(ctx.SidePoint(0, -14.4f), 4f);
            Put("CatBowl", 102f, -62f, 200f, 1.1f, Floor); Put("Yarn", 36f, -66f, 200f, 1.2f, Floor);
            kit.Add("MouseHole", new Vector3(62f, -0.1f, Z0 + 1.8f), Quaternion.identity, 1.5f); kit.Add("MouseHole", new Vector3(X0 + 1.8f, -0.1f, -90f), Yaw(90f), 1.5f);

            // placas de curva
            float edge = ctx.HalfWidth + ctx.blueprint.shoulderWidth;
            float last = -99f;
            for (int i = 2; i < ctx.NodeCount - 2; i++)
            {
                float turn = Vector3.SignedAngle(K.Flat(ctx.NodeFwd(i - 2)), K.Flat(ctx.NodeFwd(i + 2)), Vector3.up);
                if (Mathf.Abs(turn) < 24f || i * 6f - last < 16f) continue;
                Vector3 p = ctx.SidePoint(i, -Mathf.Sign(turn) * (edge + 3.6f));   // a placa tem 6 m de largura: mais perto, ela passa por cima da pista
                if (ctx.InsideDetour(p, 1f) || ctx.InsideWallGap(p) || OnRoute(p, 4f)) continue;
                last = i * 6f; p.y -= 0.3f;
                kit.Add("Arrow", p, Quaternion.LookRotation(-K.Flat(ctx.NodeFwd(i - 2))), new Vector3(turn > 0f ? 1f : -1f, 1f, 1f) * 1.05f, 1.05f);
                if (p.y < 1f) Use(p, 3f);
            }

            // brinquedos e comida caídos: quanto mais longe da pista, maiores
            string[] small = { "Block_A", "Block_B", "Block_C", "Pencil_A", "Pencil_B", "Cookie", "Apple", "Can_A", "Can_B", "Can_C", "Sugar" };
            string[] tall = { "Cereal_A", "Cereal_B", "Milk", "Jar_A", "Jar_B", "Cactus", "Soap" };
            for (int i = 0; i < 260; i++)
            {
                Vector3 p = new Vector3(ctx.Range(X0 + 10f, X1 - 10f), Floor, ctx.Range(Z0 + 8f, 50f));
                bool big = i % 4 == 0; string n = big ? tall[ctx.RangeInt(0, tall.Length)] : small[ctx.RangeInt(0, small.Length)];
                Bounds b = kit.MeshOf(n).bounds; float r = Mathf.Max(b.extents.x, b.extents.z);
                if (!Free(p, r + (big ? 7f : 2.5f)) || Gap(p) > 40f) continue;
                if (p.x > -146f && p.x < -36f && p.z > -54f && p.z < 46f && big) continue;      // embaixo da mesa só coisa baixa
                kit.Add(n, p, Yaw(big ? Quaternion.LookRotation(K.Flat(ctx.NodePos(ctx.NodeNear(p)) - p)).eulerAngles.y + ctx.Range(-20f, 20f) : ctx.Range(0f, 360f)), 1f);
                Use(p, r + (big ? 16f : 8f));
            }
        }

        /// <summary>Se o ponto está em cima de uma rota alternativa ou colado nela.</summary>
        private bool OnRoute(Vector3 p, float margin)
        {
            foreach (Gasoline.Track.TrackBranch b in ctx.track.branches) foreach (Gasoline.Track.TrackNode n in b.nodes)
                if (Mathf.Abs(n.position.y - p.y) < 6f && new Vector2(n.position.x - p.x, n.position.z - p.z).magnitude < n.width * 0.5f + margin) return true;
            return false;
        }

        /// <summary>Doces e frutas gigantes onde ficava a plateia: grupos de três alturas, encostados na pista.</summary>
        private void Sweets()
        {
            float[,] group = { { 18f, -113f, 0f }, { 48f, -114f, 0f }, { 80f, -114f, 0f }, { 110f, -113f, 0f }, { 175f, -66f, -90f }, { -196f, -62f, 90f }, { -24f, -150f, -70f }, { 124f, -70f, 150f } };
            string[] low = { "Donut_A", "Donut_B", "Cookie", "Lemon" }, mid = { "Strawberry", "Cupcake", "Lemon", "Apple" }, top = { "Macaron", "Cupcake", "Macaron", "Cactus" };
            for (int k = 0; k < group.GetLength(0); k++)
            {
                Vector3 p = new Vector3(group[k, 0], Floor, group[k, 1]); Quaternion q = Yaw(group[k, 2]);
                Piece(low[k % 4], p + q * new Vector3(-8f, 0f, 1.5f), k * 40f, 1.1f, 0f); if (k % 2 == 0) Piece(low[(k + 1) % 4], p + q * new Vector3(-8f, 0f, 1.5f), k * 71f, 0.95f, 5f, true);
                Piece(top[k % 4], p + q * new Vector3(1f, 0f, -2.5f), k * 33f, 1.2f, 0f);
                Piece(mid[k % 4], p + q * new Vector3(9.5f, 0f, 1f), group[k, 2] + 160f, 1.05f, 0f);
            }
            float[,] solo = { { 26f, 63f, Top }, { 80f, 64f, Top }, { -70f, 40f, 10.8f }, { -58f, 40f, 10.8f }, { 113f, 116f, Top }, { 141f, 113f, Top }, { -196f, 104f, 17.2f } };
            string[] one = { "Donut_A", "Strawberry", "Macaron", "Donut_B", "Lemon", "Macaron", "Strawberry" };
            for (int i = 0; i < one.Length; i++) { Vector3 p = new Vector3(solo[i, 0], solo[i, 2], solo[i, 1]); if (Gap(p) > 3.6f) { kit.Add(one[i], p, Yaw(i * 50f), 0.8f); Use(p, 6f); } }
            kit.Add("Mouse", new Vector3(62f, Floor, Z0 + 9f), Yaw(0f), 1.5f);
        }

        private void Piece(string n, Vector3 p, float yaw, float scale, float up, bool stacked = false)
        {
            Bounds b = kit.MeshOf(n).bounds; float r = Mathf.Max(b.extents.x, b.extents.z) * scale;
            if (Gap(p) < r + 0.4f) return;
            kit.Add(n, p + Vector3.up * up, Yaw(yaw), scale); if (!stacked) Use(p, r + 1.5f);
        }

        /// <summary>Varais de luzinhas em lápis de pé, cruzando a reta e o tampo da mesa, e as luminárias.</summary>
        private void Lights()
        {
            string[] bulbs = { "Bulb_A", "Bulb_B", "Bulb_C" }; Color[] tone = { Warm1, Warm2, Cool }; int n = 0;
            List<Vector3> tops = new List<Vector3>();
            foreach (int first in new[] { 3, ctx.NodeNear(new Vector3(-91f, 11f, 8f)) - 7 })
            {
                tops.Clear(); bool table = first != 3;
                for (int k = 0; k < (table ? 5 : 6); k++)
                {
                    int i = first + k * (table ? 3 : 2); Vector3 p = ctx.SidePoint(i, (k % 2 == 0 ? 1f : -1f) * 13.4f);
                    if (table ? p.x < -140f || p.x > -42f || p.z < -48f || p.z > 40f : Mathf.Abs(p.x - CatAt.x) < 34f && Vector3.Dot(p - ctx.NodePos(i), Vector3.forward) > 0f) continue;      // nada entre o gato e a pista
                   
                    p.y = table ? 10.8f : Floor;
                    kit.Add(k % 2 == 0 ? "Pencil_A" : "Pencil_B", p + Vector3.up * 14.5f, Quaternion.Euler(0f, 0f, 90f), 1f); Use(p, 2f); tops.Add(p + Vector3.up * 26f);
                }
                for (int k = 0; k + 1 < tops.Count; k++)
                {
                    Vector3 a = tops[k], b = tops[k + 1], last = a; int steps = Mathf.Max(5, Mathf.RoundToInt((b - a).magnitude / 3.4f));
                    for (int j = 1; j <= steps; j++)
                    {
                        float f = j / (float)steps; Vector3 q = Vector3.Lerp(a, b, f) + Vector3.down * 5f * 4f * f * (1f - f);
                        kit.Box((last + q) * 0.5f, new Vector3(0.16f, 0.16f, (q - last).magnitude), Quaternion.LookRotation(q - last), Ink); last = q;
                        if (j == steps) continue;
                        int c = n++ % 3; kit.Add(bulbs[c], q, Quaternion.identity, 1.15f); night.Spark(q + Vector3.down * 1.3f, tone[c]);
                        if (j % 2 == 0) night.Pool(q, tone[c], 7f, 0.3f, table ? 11f : 0f);
                    }
                    night.Light((a + b) * 0.5f + Vector3.down * 5f, Warm1, 26f, 0.8f);
                }
            }
            night.Lantern(new Vector3(-91f, 62f, -4f), Warm1, 34f, 11f); night.Light(new Vector3(-91f, 40f, -4f), Warm1, 60f, 0.9f);
            night.Lantern(new Vector3(80f, 70f, -20f), Warm1, 40f);
        }

        /// <summary>Halos, manchas de luz e pó no ar. Depois do cenário e dos eventos.</summary>
        public void Glow()
        {
            night.Install(Dir, "CZ_Pool", 0.05f);
            night.Dust(Dir, "CZ", new Color(1f, 0.80f, 0.56f, 0.20f), new Color(1f, 0.90f, 0.62f, 0.95f), new Vector3(1.4f, 0.3f, -0.8f));
        }

        private ParticleSystem Puff(string name, Vector3 at, int max, float life, Vector2 size, Vector2 speed, float rate, int burst, Color color)
        {
            GameObject go = ctx.PlaceEmpty(name, at, Quaternion.Euler(-90f, 0f, 0f), movers);
            ParticleSystem ps = go.AddComponent<ParticleSystem>(); ParticleSystem.MainModule m = ps.main;
            m.playOnAwake = false; m.loop = rate > 0f; m.duration = 1f; m.maxParticles = max; m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life); m.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y); m.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f); m.startColor = color;
            ParticleSystem.EmissionModule e = ps.emission; e.rateOverTime = rate; if (burst > 0) e.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)burst) });
            ParticleSystem.ShapeModule sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = burst > 0 ? 38f : 14f; sh.radius = burst > 0 ? 2.5f : 3f;
            ParticleSystem.LimitVelocityOverLifetimeModule l = ps.limitVelocityOverLifetime; l.enabled = burst > 0; l.limit = 3f; l.dampen = 0.14f;
            ParticleSystem.SizeOverLifetimeModule z = ps.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.3f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0f)));
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/FX/TireSmoke_Mobile.mat");
            return ps;
        }

        // ---------- o que se mexe ----------

        /// <summary>Do lado de dentro da reta de largada, de frente para ela.</summary>
        private static readonly Vector3 CatAt = new Vector3(76f, Floor, -52f);

        private GameObject Cat()
        {
            GameObject cat = ctx.PlaceEmpty("CAT", CatAt, Yaw(180f), movers); Transform c = cat.transform; CatHunter h = cat.AddComponent<CatHunter>();
            h.body = kit.Loose("CatBody", c.position, c.rotation, 1f, c).transform;
            h.rump = kit.Loose("CatRump", c.TransformPoint(new Vector3(0f, 17f, -38f)), c.rotation, 1f, c).transform;
            h.tail = kit.Loose("CatTail", h.rump.TransformPoint(new Vector3(0f, 3f, -11f)), c.rotation, 1f, h.rump).transform;
            h.head = kit.Loose("CatHead", c.TransformPoint(new Vector3(0f, 17f, 10f)), c.rotation, 1f, c).transform;
            h.pupils = new Transform[2];
            for (int i = 0; i < 2; i++) h.pupils[i] = kit.Loose("CatPupil", h.head.TransformPoint(new Vector3(i == 0 ? -6.0f : 6.0f, 11.6f, 12.5f)), c.rotation, 1f, h.head, "Pupil_" + i).transform;
            h.arm = kit.Loose("CatArm", c.TransformPoint(new Vector3(9.6f, 10f, 6f)), c.rotation, 1f, c).transform;
            h.paw = kit.Loose("CatPaw", c.TransformPoint(new Vector3(9.8f, 0f, 19f)), c.rotation, 1f, c).transform;
            h.claws = kit.Loose("CatClaws", h.paw.position, h.paw.rotation, 1f, h.paw).transform;
            h.roadZ = 95f + CatAt.z; h.roadY = -Floor + 0.02f; h.travel = -1f;
            h.dust = Puff("PawDust", c.TransformPoint(new Vector3(0f, 0.5f, h.roadZ)), 40, 0.9f, new Vector2(2.2f, 5f), new Vector2(12f, 24f), 0f, 34, new Color(1f, 0.92f, 0.80f, 0.9f));
            ParticleSystem.ShapeModule wave = h.dust.shape; wave.angle = 80f; wave.radius = 4f;

            // alvo no asfalto e facho em cima dele
            Mesh m = new Mesh(); m.vertices = new[] { new Vector3(-1f, 0f, -1f), new Vector3(1f, 0f, -1f), new Vector3(1f, 0f, 1f), new Vector3(-1f, 0f, 1f) };
            m.uv = new[] { new Vector2(-1f, -1f), new Vector2(1f, -1f), Vector2.one, new Vector2(-1f, 1f) }; m.triangles = new[] { 0, 2, 1, 0, 3, 2 }; m.RecalculateBounds();
            h.ring = Mark("PawRing", m, 0f, c);
            const int n = 28; Mesh b = new Mesh(); List<Vector3> v = new List<Vector3>(); List<Vector2> uv = new List<Vector2>(); List<int> tri = new List<int>();
            for (int i = 0; i <= n; i++) { float a = i * 2f * Mathf.PI / n; for (int k = 0; k < 2; k++) { v.Add(new Vector3(Mathf.Cos(a), k, Mathf.Sin(a))); uv.Add(new Vector2(0f, k)); } if (i < n) foreach (int d in new[] { 0, 1, 3, 0, 3, 2 }) tri.Add(i * 2 + d); }
            b.SetVertices(v); b.SetUVs(0, uv); b.SetTriangles(tri, 0); b.RecalculateBounds();
            h.beam = Mark("PawBeam", b, 1f, c);

            // juiz: rato com a bandeira quadriculada na linha
            KitchenLife life = movers.gameObject.AddComponent<KitchenLife>();
            Vector3 p = ctx.SidePoint(0, 18f) + Vector3.up * Floor; Quaternion q = Quaternion.LookRotation(K.Flat(ctx.NodePos(ctx.NodeCount - 6) - p));
            kit.Loose("Mouse", p, q, 1.5f, movers, "Judge");
            life.flags = new[] { kit.Loose("MouseFlag", p + q * new Vector3(5.4f, 9f, 1.5f), q, 1.3f, movers).transform };
            return cat;
        }

        /// <summary>Tábua listrada de aviso, com as cordas. Origem no chão.</summary>
        private static Mesh Board()
        {
            List<Vector3> v = new List<Vector3>(); List<Color> c = new List<Color>(); List<Vector3> nrm = new List<Vector3>(); List<int> t = new List<int>();
            System.Action<Vector3, Vector3, Color> box = (at, size, color) =>
            {
                foreach (Vector3 n in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
                {
                    Vector3 u = Mathf.Abs(n.y) > 0.5f ? Vector3.right : Vector3.up, w = Vector3.Cross(n, u); int s = v.Count;
                    foreach (Vector2 k in new[] { new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(1f, 1f), new Vector2(-1f, 1f) }) { v.Add(at + Vector3.Scale(n + u * k.x + w * k.y, size * 0.5f)); c.Add(new Color(color.r, color.g, color.b, 0.4f)); nrm.Add(n); }
                    foreach (int d in new[] { 0, 1, 2, 0, 2, 3 }) t.Add(s + d);
                }
            };
            for (int i = 0; i < 5; i++) box(new Vector3(0f, 1.2f + i * 1.3f, 0f), new Vector3(7.4f, 1.3f, 0.9f), i % 2 == 0 ? Tom : Cream);
            box(new Vector3(0f, 7.35f, 0f), new Vector3(8f, 0.7f, 1.3f), WoodD); box(new Vector3(0f, 0.4f, 0f), new Vector3(8f, 0.5f, 1.3f), WoodD);
            for (int s = -1; s <= 1; s += 2) box(new Vector3(s * 3f, 15.4f, 0f), new Vector3(0.25f, 16f, 0.25f), Ink);
            Mesh m = new Mesh(); m.SetVertices(v); m.SetColors(c); m.SetNormals(nrm); m.SetTriangles(t, 0); m.RecalculateBounds(); return m;
        }

        private Renderer Mark(string name, Mesh mesh, float beam, Transform parent)
        {
            Material mat = ToyBatcher.Mat(Dir, "CZ_" + name, "Gasoline/DangerRing"); mat.SetFloat("_Beam", beam);
            GameObject go = ToyBatcher.Renderer(name, MapAssets.SaveMesh(mesh, id, name), mat, parent);
            go.isStatic = false; go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.identity;
            Renderer r = go.GetComponent<Renderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.enabled = false;
            return r;
        }

        /// <summary>Colheres penduradas do teto que balançam na boca dos atalhos.</summary>
        private void Swings()
        {
            // tábua que sobe e desce entre as latas da torradeira (par 0) e da pia (par 1)
            for (int k = 0; k < 2 && gates.Count > k * 2 + 1; k++)
            {
                Vector3 mid = (gates[k * 2] + gates[k * 2 + 1]) * 0.5f, across = K.Flat(gates[k * 2 + 1] - gates[k * 2]); Quaternion q = Quaternion.LookRotation(Vector3.Dot(Vector3.Cross(Vector3.up, across), Vector3.left) > 0f ? Vector3.Cross(Vector3.up, across) : Vector3.Cross(across, Vector3.up));
                GameObject go = ctx.PlaceEmpty("DropGate_" + k, mid, q, movers); DropGate g = go.AddComponent<DropGate>(); Transform b = ctx.PlaceEmpty("Board", mid, q, go.transform).transform; g.board = b;
                ToyBatcher.Renderer("BoardMesh", MapAssets.SaveMesh(Board(), id, "DropBoard"), ToyBatcher.Fine(Dir, "CZ_Kit", 0.05f, 0f), b).isStatic = false;
                kit.Box(mid + Vector3.up * 23f, new Vector3(1.4f, 1.4f, 9f), Quaternion.identity, Tom, 0.6f);
                for (int s = -1; s <= 1; s += 2) kit.Box(new Vector3(mid.x, (mid.y + 23f + Ceil) * 0.5f, mid.z + s * 3f), new Vector3(0.3f, Ceil - mid.y - 23f, 0.3f), Quaternion.identity, Ink);
            }
            foreach (KeyValuePair<string, Pose> s in swings)
            {
                const float up = 17f, len = 15f; Vector3 at = s.Value.position + Vector3.up * up;
                GameObject go = ctx.PlaceEmpty("Swing_" + s.Key, at, s.Value.rotation, movers); SwingGate g = go.AddComponent<SwingGate>(); g.length = len; g.phase = swings.Count * 0.37f + at.x * 0.013f;
                g.arm = ctx.PlaceEmpty("Arm", at, s.Value.rotation, go.transform).transform;
                Mesh spoon = kit.MeshOf("Spoon"); Bounds b = spoon.bounds;
                // a concha fica embaixo, de frente para quem chega
                Quaternion hang = s.Value.rotation * Quaternion.Euler(-90f, 0f, 0f);
                Vector3 low = hang * new Vector3(b.center.x, b.center.y, b.max.z), high = hang * new Vector3(b.center.x, b.center.y, b.min.z);
                bool flip = Mathf.Abs(b.max.z) < Mathf.Abs(b.min.z); if (flip) { hang = s.Value.rotation * Quaternion.Euler(90f, 0f, 0f); low = hang * new Vector3(b.center.x, b.center.y, b.min.z); high = hang * new Vector3(b.center.x, b.center.y, b.max.z); }
                kit.Loose("Spoon", at + Vector3.down * (len + 1.2f) - Vector3.up * low.y, hang, 1f, g.arm);
                kit.Box(at + Vector3.up * 0.2f, new Vector3(3f, 1.1f, 1.1f), s.Value.rotation, Tom, 0.6f);
                kit.Box(new Vector3(at.x, (at.y + Ceil) * 0.5f, at.z), new Vector3(0.3f, Ceil - at.y, 0.3f), Quaternion.identity, Ink);
                night.Pool(s.Value.position, Warm1, 9f, 0.4f, s.Value.position.y);
            }
        }

        private void Shafts()
        {
            // três folhas de luz, uma por vidro da janela, na direção do sol
            Vector3 dir = ctx.sun.transform.forward;
            List<Vector3> v = new List<Vector3>(); List<Vector2> uv = new List<Vector2>(); List<int> t = new List<int>();
            float third = (WX1 - WX0) / 3f;
            for (int k = 0; k < 3; k++)
                for (int layer = 0; layer < 2; layer++)
                {
                    float x0 = WX0 + third * k + 2f, x1 = x0 + third - 4f, y = layer == 0 ? 92f : 58f; int s = v.Count;
                    for (int j = 0; j <= 6; j++)
                    {
                        float f = j / 6f, len = 150f * f;
                        for (int i = 0; i <= 4; i++) { v.Add(new Vector3(Mathf.Lerp(x0, x1, i / 4f), y, Z1 - 1f) + dir * len); uv.Add(new Vector2(i / 2f - 1f, (1f - f) * Mathf.Clamp01(f * 5f + 0.4f))); }
                    }
                    for (int j = 0; j < 6; j++) for (int i = 0; i < 4; i++) { int a = s + j * 5 + i; foreach (int d in new[] { 0, 5, 6, 0, 6, 1 }) t.Add(a + d); }
                }
            Mesh m = new Mesh(); m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds();
            Material mat = ToyBatcher.Mat(Dir, "CZ_Shaft", "Gasoline/ToyShaft");
            mat.SetColor("_Color", new Color(1f, 0.80f, 0.48f)); mat.SetFloat("_Power", 0.24f);
            ToyBatcher.Renderer("Shafts", MapAssets.SaveMesh(m, id, "Shafts"), mat, root);
        }
    }
}
