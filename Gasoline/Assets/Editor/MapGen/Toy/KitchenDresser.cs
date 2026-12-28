using System.Collections.Generic;
using UnityEngine;
using Gasoline.Proposals;
using K = Gasoline.EditorTools.ProposalKit;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Cenário da Cozinha Gigante: piso, paredes, armários, janelão com sol de fim de tarde (luz assada pelo
    /// ToyBake), plateia de ovos e um gato que acompanha a corrida. Só visual, sem colisão.
    /// </summary>
    public class KitchenDresser
    {
        private const string Dir = "Assets/Art/Cozinha/";
        private const float Top = 13.78f, Floor = -0.12f, X0 = -214f, X1 = 212f, Z0 = -176f, Z1 = 130f, Ceil = 121f;
        private const float WX0 = -135f, WX1 = 15f, WY0 = 26f, WY1 = 102f;     // vão da janela
        private readonly MapBuildContext ctx;
        private readonly ToyBatcher kit, crowd, glow;
        private readonly Vector3 _grease, _greaseFwd;
        private readonly List<Vector3> _used = new List<Vector3>();
        private readonly string id;
        private Transform root;

        private static readonly Color Cream = Hex(0xFFF0D2), Mint = Hex(0x7FD0BA), TealD = Hex(0x1D6C68), Mus = Hex(0xF7B92C), Steel = Hex(0xBFCBD6), Wood = Hex(0xC98848), WoodD = Hex(0x7D4A26), Ink = Hex(0x2A2230), Tom = Hex(0xEC4A30);

        public KitchenDresser(MapBuildContext c, Vector3 grease, Vector3 greaseFwd)
        {
            ctx = c; id = c.blueprint.trackId; _grease = grease; _greaseFwd = greaseFwd;
            kit = new ToyBatcher(Dir, "CozinhaKit.fbx", "CZ_", "CZ_Kit", 110f);
            crowd = new ToyBatcher(Dir, "CozinhaKit.fbx", "CZ_", "CZ_Kit", 160f);
            glow = new ToyBatcher(Dir, "CozinhaKit.fbx", "CZ_", "CZ_Kit", 999f);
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
            kit.material.SetFloat("_Gloss", 1f); kit.material.SetFloat("_Wind", 0f); kit.material.SetFloat("_Snow", 0f); kit.material.SetFloat("_Rim", 0.22f);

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
            Toaster();
            ShelfAndSupports();
            Counter();
            FloorProps();
            Crowd();

            // ---- luz ----
            ToyBake bake = new ToyBake { toSun = -ctx.sun.transform.forward, skyReach = 46f, skyRays = 20, sunRays = 5, windowGain = 1.25f };
            bake.windowCenter = new Vector3((WX0 + WX1) * 0.5f, (WY0 + WY1) * 0.5f, Z1 - 1f); bake.windowRight = Vector3.right * 70f; bake.windowUp = Vector3.up * 34f;
            List<ToyBake.Plane> planes = Room(bake);
            List<GameObject> set = kit.Flush(id, root), eggs = crowd.Flush(id, root, "Crowd", CrowdMat());
            foreach (GameObject g in set) bake.Cast(g);
            foreach (GameObject g in eggs) bake.Cast(g);
            foreach (GameObject g in track.made) bake.Cast(g);
            foreach (ToyBake.Plane p in planes) bake.Cast(p.mesh, Matrix4x4.identity);
            GameObject cat = Cat();
            foreach (MeshFilter f in cat.GetComponentsInChildren<MeshFilter>()) bake.Cast(f.gameObject);
            foreach (ToyBake.Plane p in planes) bake.Bake(p);
            bake.Vertices(set, 0.5f); bake.Vertices(eggs, 0.4f); bake.Vertices(track.made, 0.5f);
            bake.Done();

            // fora do cálculo de luz: a vista da janela e os fachos
            glow.Add("Garden", new Vector3((WX0 + WX1) * 0.5f, 64f, Z1 + 3f), Yaw(180f), 1f);
            glow.Flush(id, root, "Garden");
            Shafts();
            Debug.Log("[Cozinha] " + set.Count + " malhas, " + (kit.Triangles + crowd.Triangles) + " triângulos de cenário.");
        }

        private Material CrowdMat()
        {
            Material m = ToyBatcher.Mat(Dir, "CZ_Crowd", "Gasoline/ToyKit");
            m.SetFloat("_Gloss", 1f); m.SetFloat("_Hop", 1.1f); m.SetFloat("_Rim", 0.22f);
            return m;
        }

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
            kit.Puddle(new Vector3(42f, 11.03f, 96.5f), Vector3.left, 5.2f, 23f, Hex(0x58C8F0), Hex(0xE8FBFF), 1f, 3);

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
            kit.Add("Toaster", new Vector3(-88f, y - 0.1f, 95f), Yaw(90f), 1f);
            // entrada: piso cor de mostarda com divisas e guias laterais
            kit.Grid(new Vector3(-98f, y - 0.01f, 86.5f), Vector3.right * 52f, Vector3.forward * 17f, 3f, Hex(0xF2A02E), 0.5f);
            for (int i = 0; i < 4; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 tip = new Vector3(-72f + i * 6f, y + 0.04f, 95f), wing = tip + new Vector3(3.2f, 0f, 5.6f * s);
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
            kit.Add("Sign_Torradeira", new Vector3(-66f, y + 2f, 119f), Yaw(118f), 1.1f);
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
                if (i % 5 == 0 && p.x < -160f) kit.Box(new Vector3((p.x + X0) * 0.5f - 2f, p.y - 4.2f, p.z), new Vector3(Mathf.Abs(p.x - X0), 1.4f, 2f), Quaternion.Euler(0f, 0f, 14f), WoodD);
                else if (i % 4 == 0 && p.z > 88f) kit.Box(new Vector3(p.x, p.y - 4.6f, (p.z + Z1) * 0.5f), new Vector3(2f, 1.4f, Z1 - p.z), Quaternion.Euler(12f, 0f, 0f), WoodD);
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
            kit.Add("Sign_Pia", new Vector3(101f, Top + 2f, 108.5f), Yaw(90f), 1f);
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
            Use(new Vector3(42f, 0f, -20f), 27f);      // gato
            kit.Add("StartArch", ctx.NodePos(0) + Vector3.down * 0.1f, Quaternion.LookRotation(-ctx.NodeFwd(0)), 1f);
            Use(ctx.SidePoint(0, 14.4f), 4f); Use(ctx.SidePoint(0, -14.4f), 4f);
            Put("CatBowl", 88f, -52f, 200f, 1.1f, Floor); Put("Yarn", 8f, -58f, 200f, 1.2f, Floor);
            kit.Add("Sign_Atalho", new Vector3(-104f, 2.6f, -60f), Yaw(-90f), 1f); Use(new Vector3(-104f, 0f, -60f), 9f);
            kit.Add("MouseHole", new Vector3(62f, -0.1f, Z0 + 1.8f), Quaternion.identity, 1.5f); kit.Add("MouseHole", new Vector3(X0 + 1.8f, -0.1f, -90f), Yaw(90f), 1.5f);

            // placas de curva
            float edge = ctx.HalfWidth + ctx.blueprint.shoulderWidth;
            float last = -99f;
            for (int i = 2; i < ctx.NodeCount - 2; i++)
            {
                float turn = Vector3.SignedAngle(K.Flat(ctx.NodeFwd(i - 2)), K.Flat(ctx.NodeFwd(i + 2)), Vector3.up);
                if (Mathf.Abs(turn) < 24f || i * 6f - last < 16f) continue;
                Vector3 p = ctx.SidePoint(i, -Mathf.Sign(turn) * (edge + 2f));
                if (ctx.InsideDetour(p, 1f) || ctx.InsideWallGap(p)) continue;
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

        private void Crowd()
        {
            // arquibancadas dos dois lados da reta de largada, na saída da curva e na mesa
            string[] eggs = { "Egg_A", "Egg_B", "Egg_C", "Egg_D" };
            float[,] box = { { 52f, -77f, 180f, Floor }, { 86f, -77f, 180f, Floor }, { 18f, -113f, 0f, Floor }, { 52f, -113f, 0f, Floor }, { 86f, -113f, 0f, Floor }, { 175f, -66f, -90f, Floor }, { -196f, -62f, 90f, Floor }, { -24f, -150f, -70f, Floor }, { 44f, 53f, 180f, -99f } };
            for (int k = 0; k < box.GetLength(0) - 1; k++)
            {
                Vector3 p = new Vector3(box[k, 0], box[k, 3], box[k, 1]); Quaternion q = Yaw(box[k, 2]);
                if (Gap(p) < 5.5f) { Debug.LogWarning("[Cozinha] arquibancada na pista " + p); continue; }
                kit.Add("EggBox", p, q, 1f); Use(p, 15f);
                for (int i = 0; i < 6; i++)
                    for (int j = 0; j < 2; j++)
                    {
                        if (ctx.Chance(0.12f)) continue;
                        crowd.phase = ctx.Range(0f, 1f);
                        crowd.Add(eggs[ctx.RangeInt(0, 4)], p + q * new Vector3(-12.6f + i * 5.05f, 1.7f, j == 0 ? 2.8f : -2.8f), q * Yaw(ctx.Range(-14f, 14f)), ctx.Range(0.92f, 1.08f));
                    }
            }
            // soltos: na bancada, na mesa e na prateleira
            float[,] solo = { { 26f, 62.5f, 0f, Top }, { 34f, 61f, 0f, Top }, { 80f, 64f, 0f, Top }, { -70f, 40f, 180f, 10.8f }, { -61f, 40f, 180f, 10.8f }, { -47f, -28f, -60f, 10.8f }, { -196f, 104f, 130f, 17.2f }, { -186f, 109f, 150f, 17.2f }, { 113f, 116f, 180f, Top }, { 141f, 114f, 180f, Top } };
            for (int i = 0; i < solo.GetLength(0); i++)
            {
                Vector3 p = new Vector3(solo[i, 0], solo[i, 3], solo[i, 1]);
                if (Gap(p) < 2.2f) continue;
                crowd.phase = ctx.Range(0f, 1f); crowd.Add(eggs[i % 4], p, Yaw(solo[i, 2]), 1f);
            }
            crowd.phase = 0.4f;
            crowd.Add("Mouse", new Vector3(62f, Floor, Z0 + 9f), Yaw(0f), 1.5f);
        }

        // ---------- o que se mexe ----------

        private GameObject Cat()
        {
            // fora do decorRoot: lá tudo vira Batching Static e para de se mexer
            Transform movers = ctx.PlaceEmpty("KitchenMovers", Vector3.zero, Quaternion.identity, ctx.eventsRoot).transform;
            GameObject cat = ctx.PlaceEmpty("CAT", new Vector3(42f, Floor, -20f), Yaw(180f), movers);
            KitchenLife life = cat.AddComponent<KitchenLife>();
            Transform c = cat.transform;
            kit.Loose("CatBody", c.position, c.rotation, 1f, c);
            GameObject head = kit.Loose("CatHead", c.TransformPoint(new Vector3(0f, 34f, 2f)), c.rotation, 1f, c);
            life.catHead = head.transform;
            life.catPupils = kit.Loose("CatPupil", head.transform.position, head.transform.rotation, 1f, head.transform).transform;
            life.catTail = kit.Loose("CatTail", c.TransformPoint(new Vector3(-10f, 0f, -9f)), c.rotation, 1f, c).transform;

            // juiz: rato com a bandeira quadriculada na linha
            Vector3 p = ctx.SidePoint(0, 18f) + Vector3.up * Floor; Quaternion q = Quaternion.LookRotation(K.Flat(ctx.NodePos(ctx.NodeCount - 6) - p));
            kit.Loose("Mouse", p, q, 1.5f, movers, "Judge");
            life.flags = new[] { kit.Loose("MouseFlag", p + q * new Vector3(5.4f, 9f, 1.5f), q, 1.3f, movers).transform };

            // torradas na torradeira, viradas para quem chega
            life.toasts = new[] { kit.Loose("Toast", new Vector3(-83.4f, 31.5f, 95f), Yaw(90f), 1.05f, movers).transform, kit.Loose("ToastPlain", new Vector3(-92.6f, 31.5f, 95f), Yaw(90f), 1.05f, movers).transform };
            return cat;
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
            mat.SetColor("_Color", new Color(1f, 0.80f, 0.48f)); mat.SetFloat("_Power", 0.17f);
            ToyBatcher.Renderer("Shafts", MapAssets.SaveMesh(m, id, "Shafts"), mat, root);
        }
    }
}
