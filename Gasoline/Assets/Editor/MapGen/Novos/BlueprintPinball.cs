using System.Collections.Generic;
using UnityEngine;
using Gasoline.Proposals;
using K = Gasoline.EditorTools.ProposalKit;
using N = Gasoline.EditorTools.NovosKit;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// PINBALL GIGANTE. Máquina dos anos 70 vista de dentro: mesa pintada, lâmpadas correndo, placas que giram quando alguém
    /// passa e a bola cromada quicando fora da pista. Traçado: ArtSource/NovosMapas/tracks5.py; pintura: mesa.py; peças: pinball.py.
    /// </summary>
    public static class BlueprintPinball
    {
        private const float Ground = -6f;
        private static readonly Color Pink = N.C(0xff3d8b), Cyan = N.C(0x35e0ff), Yellow = N.C(0xffd23f), Navy = N.C(0x1b1f4a);
        private static NovosKit k;
        private static Paint p;
        private static MapBuildContext c;

        public static MapBlueprint Create()
        {
            MapBlueprint bp = new MapBlueprint();
            bp.trackId = "pinball"; bp.displayName = "Pinball Gigante"; bp.sceneName = "GS_Map_14_Pinball";
            bp.signatureEvent = "Multibola na última volta";
            bp.description = "A corrida é dentro da máquina: quique nos rebatedores, gire as placas e pegue a palheta. A bola de aço corre solta pela mesa e às vezes cruza a pista; na última volta mais duas quicam fora dela.";
            bp.controlPoints = NovosTrackData.Pinball;
            bp.laps = 3; bp.gridSize = 6; bp.roadWidth = 20f; bp.nodeSpacing = 6f;
            bp.shoulderWidth = 2f; bp.shoulderDrop = 0.05f; bp.wallHeight = 8f; bp.checkpointCount = 16; bp.randomSeed = 1978;
            bp.shoulderColor = N.C(0x3a2f7a); bp.wallColor = Pink; bp.groundColor = N.C(0x15162e);
            bp.groundSize = 1400f; bp.groundY = Ground;
            bp.sunEuler = new Vector3(55f, 20f, 0f); bp.sunColor = N.C(0xfff0ff); bp.sunIntensity = 0.7f;
            bp.ambientColor = N.C(0x9088b8); bp.fogColor = N.C(0x2a1a4a); bp.fogDensity = 0.0008f;
            bp.boostPads.Add(K.TNear(bp, new Vector3(140f, 14f, 20f)));
            bp.dressSet = Dress;
            bp.buildEvents = N.Combat;
            return bp;
        }

        private static float Table(float z) { return (z + 195f) * 0.075f - 0.75f; }
        private static Vector3 On(float x, float z, float up = 0f) { return new Vector3(x, Table(z) + up, z); }

        private static Paint lamps;   // todas as lâmpadas de letreiro numa malha só
        private static readonly List<Vector3> posts = new List<Vector3>();
        private static readonly List<Transform> pops = new List<Transform>(), plates = new List<Transform>();
        private static readonly Color Red = N.C(0xff4038), Cream = N.C(0xfff0cf), Green = N.C(0x6dff8f), Purple = N.C(0x3a1f86);
        private const string Mats = "Assets/Generated/Maps/Materials/";

        private static void Dress(MapBuildContext ctx)
        {
            c = ctx; k = new NovosKit(ctx, 0f, 0.12f, "PinballKit", "PB"); p = k.p; k.depth = 0.5f; k.roadDust = new Color(0.12f, 0.10f, 0.26f, 0.2f); k.roadCrack = 0f; k.roadGloss = 0.5f; k.roadSheen = 0.35f;
            Paint.Rich(k.mat, 0.5f, 0.4f, 0.10f); k.Env(N.C(0xd9a8ff), N.C(0x5a2a7a)); k.skirtTex = Paint.Liso;
            lamps = new Paint { shade = 0f }; posts.Clear(); pops.Clear(); plates.Clear();
            K.HideGantry(ctx);
            k.Sky("Gasoline/ArcadeSky", N.C(0x0a0618), N.C(0x33104f), N.C(0x9a2a72), "_Unused");
            k.HideGround();
            Board(); Cabinet(); Backglass();
            k.roadGlow = 1f;
            Marks();
            k.Start(N.C(0x5a1fb0), Red, Cream);
            StartLamps(); Bumpers(); Flippers(); Spinners(); Lanes(); Ramp(); Toys(); Balls();
            Material m = ToyBatcher.Mat(Mats, "NV_pinball_Marquee", "Gasoline/Marquee"); m.SetFloat("_Speed", 1f); m.SetFloat("_Low", 0.42f);
            GameObject all = k.Loose(lamps, "Marquee", Vector3.zero, Quaternion.identity); all.GetComponent<MeshRenderer>().sharedMaterial = m;
            k.Finish();
            NovosLight.Grade(k, 4f, 14f, 12f, 0.98f);
        }

        /// <summary>Lâmpada de letreiro. mode: 0 = luz que corre, 0,5 = alternada, 1 = suave.</summary>
        private static void Bulb(Vector3 q, float r, Color col, float phase, float mode)
        {
            lamps.wind = Mathf.Repeat(phase, 1f); lamps.glow = mode; lamps.Ball(q, Vector3.one * r, col, r > 0.6f ? 7 : 5, r > 0.6f ? 5 : 4);
        }

        private static void Row(Vector3 a, Vector3 b, float every, float r, Color one, Color two, float mode, float step = 0.125f)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(Vector3.Distance(a, b) / every));
            for (int i = 0; i <= n; i++) Bulb(Vector3.Lerp(a, b, i / (float)n), r, i % 2 == 0 ? one : two, i * step, mode);
        }

        /// <summary>A mesa pintada (PB_Mesa.png), em grade para receber a sombra assada da pista e das peças.</summary>
        private static void Board()
        {
            const int nx = 36, nz = 50; List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); List<Vector2> uv = new List<Vector2>(); List<Color> col = new List<Color>(); List<int> t = new List<int>();
            Vector3 up = new Vector3(0f, 1f, -0.075f).normalized;
            for (int j = 0; j <= nz; j++) for (int i = 0; i <= nx; i++) { float x = Mathf.Lerp(-180f, 180f, i / (float)nx), z = Mathf.Lerp(-240f, 262f, j / (float)nz); v.Add(On(x, z)); n.Add(up); uv.Add(new Vector2(i / (float)nx, j / (float)nz)); col.Add(Color.white); }
            for (int j = 0; j < nz; j++) for (int i = 0; i < nx; i++) { int o = j * (nx + 1) + i; t.AddRange(new[] { o, o + nx + 1, o + nx + 2, o, o + nx + 2, o + 1 }); }
            Mesh m = new Mesh(); m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetColors(col); m.SetTriangles(t, 0); m.RecalculateBounds();
            k.Baked(ToyBatcher.Renderer("Playfield", MapAssets.SaveMesh(m, k.id, "Playfield"), Art("Playfield", "PB_Mesa.png"), k.root));
        }

        private static Material Art(string name, string file)
        {
            Material m = ToyBatcher.Mat(Mats, "NV_pinball_" + name, "Gasoline/Playfield"); m.mainTexture = ToyBake.Texture(N.Art + file); m.SetTexture("_Noise", Paint.Noise()); return m;
        }

        /// <summary>Gabinete: laterais altas com faixas em ziguezague, trilho cromado e duas fileiras de lâmpadas correndo.</summary>
        private static void Cabinet()
        {
            Color[] zig = { N.C(0xe8313a), N.C(0xff7a1f), N.C(0xffc928), Cream, N.C(0x12a59a) };
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 n = Vector3.left * s; System.Func<float, float, float, Vector3> at = (z, y, o) => On(s * (180f - o), z, y);
                for (int i = 0; i < 50; i++)
                {
                    float z0 = -240f + i * 10.04f, z1 = z0 + 10.04f; p.wind = 0.5f;
                    p.Face(at(z0, -2f, 0f), at(z1, -2f, 0f), at(z1, 26f, 0f), at(z0, 26f, 0f), n, N.C(0x2a1466), Purple);
                    p.wind = 0f; p.glow = 0.4f; bool odd = i % 2 == 0;
                    for (int j = 0; j < 5; j++) { float a = (odd ? 3f : 10f) + j * 2.6f, b = (odd ? 10f : 3f) + j * 2.6f; p.Face(at(z0, a, 0.25f), at(z1, b, 0.25f), at(z1, b + 2.6f, 0.25f), at(z0, a + 2.6f, 0.25f), n, zig[j], zig[j]); }
                    p.glow = 0f;
                }
                p.wind = 1.6f; p.Bar(On(s * 180f, -240f, 27f), On(s * 180f, 262f, 27f), 3f, N.C(0xd6dbea)); p.Bar(On(s * 179.4f, -240f, 1f), On(s * 179.4f, 262f, 1f), 1.2f, N.C(0xc3c9da)); p.wind = 0f;
                Row(On(s * 178.6f, -236f, 24.4f), On(s * 178.6f, 258f, 24.4f), 7f, 0.95f, Yellow, Cream, 0f);
            }
            // frente e fundo
            p.wind = 0.5f; p.Box(On(0f, -243f, 6f), new Vector3(366f, 18f, 6f), Purple); p.Box(On(0f, 266f, 6f), new Vector3(366f, 24f, 8f), Purple); p.wind = 1.6f; p.Bar(On(-181f, -241f, 15.6f), On(181f, -241f, 15.6f), 2.6f, N.C(0xd6dbea)); p.wind = 0f;
            Row(On(-172f, -239.4f, 11f), On(172f, -239.4f, 11f), 8f, 1f, Red, Yellow, 0f); Row(On(-172f, 261.5f, 14f), On(172f, 261.5f, 14f), 8f, 1f, Cyan, Pink, 0.5f);
        }

        /// <summary>Vidro do fundo: pintura sem letra nem número (PB_Painel.png), moldura cromada e lâmpadas em volta.</summary>
        private static void Backglass()
        {
            Vector3 o = On(0f, 284f, 20f); float w = 150f, h = 112f; Quaternion q = Quaternion.Euler(-6f, 0f, 0f); System.Func<float, float, float, Vector3> at = (x, y, z) => o + q * new Vector3(x, y, z);
            Mesh m = new Mesh { vertices = new[] { at(-w, 0f, 0f), at(-w, h, 0f), at(w, h, 0f), at(w, 0f, 0f) }, uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right }, colors = new[] { Color.white, Color.white, Color.white, Color.white }, triangles = new[] { 0, 1, 2, 0, 2, 3 } }; m.RecalculateNormals(); m.RecalculateBounds();
            Material art = Art("Backglass", "PB_Painel.png"); art.SetFloat("_Light", 1.12f); art.SetVector("_Wave", new Vector4(0.02f, 0.013f, 0f, 0f));
            ToyBatcher.Renderer("Backglass", MapAssets.SaveMesh(m, k.id, "Backglass"), art, k.root);
            p.wind = 0.6f; p.Box(at(0f, h * 0.5f, 7f), new Vector3(w * 2f + 22f, h + 24f, 12f), q, N.C(0x4a1a8a)); p.wind = 1.6f;
            foreach (float s in new[] { -1f, 1f }) { p.Box(at(s * (w + 2f), h * 0.5f, -0.5f), new Vector3(3f, h + 7f, 3f), q, N.C(0xd6dbea)); p.Box(at(0f, s > 0f ? h + 2f : -2f, -0.5f), new Vector3(w * 2f + 7f, 3f, 3f), q, N.C(0xd6dbea)); }
            p.wind = 0f;
            Row(at(-w - 7f, h + 7f, 0f), at(w + 7f, h + 7f, 0f), 8f, 2.1f, Yellow, Red, 0f); Row(at(w + 7f, h + 7f, 0f), at(w + 7f, -7f, 0f), 8f, 2.1f, Yellow, Red, 0f); Row(at(-w - 7f, -7f, 0f), at(-w - 7f, h + 7f, 0f), 8f, 2.1f, Yellow, Red, 0f);
            foreach (float s in new[] { -1f, 1f }) Star(at(s * (w + 6f), h + 12f, -5f), Quaternion.Euler(0f, 180f, 0f), 2.1f);
        }

        /// <summary>Estrela com lâmpadas nas pontas (a frente da peça é +Z).</summary>
        private static void Star(Vector3 q, Quaternion r, float size)
        {
            p.Piece("Estrelao", q, r, size);
            for (int i = 0; i < 10; i++) { float a = i * 36f; Bulb(q + r * (Quaternion.Euler(0f, 0f, a) * Vector3.up * (i % 2 == 0 ? 8.3f : 3.9f) + Vector3.forward * 1.1f) * size, 0.42f * size, i % 2 == 0 ? Cream : Yellow, i * 0.1f, 0f); }
        }

        private static void StartLamps()
        {
            Quaternion q = Quaternion.LookRotation(K.Flat(c.NodeFwd(0))); float w = k.edge + 1.4f; Vector3 o = c.NodePos(0);
            foreach (float z in new[] { -1f, 1f }) { Row(o + q * new Vector3(-w, 11.8f, z), o + q * new Vector3(w, 11.8f, z), 1.6f, 0.5f, Yellow, Cream, 0f); foreach (float s in new[] { -1f, 1f }) Row(o + q * new Vector3(s * w, 1f, z), o + q * new Vector3(s * w, 10.5f, z), 1.6f, 0.45f, Red, Cream, 0f); }
        }

        /// <summary>Lâmpadas correndo nas duas bordas da pista, e arcos de luz na reta de baixo: a onda anda junto com quem corre.</summary>
        private static void Lanes()
        {
            Color[] cols = { Yellow, Cyan, Pink, Cream };
            for (int i = 0; i < c.NodeCount; i++)
                foreach (float s in new[] { -1f, 1f }) Bulb(c.SidePoint(i, s * (k.edge + 0.75f), 1.15f), 0.42f, cols[i / 8 % 4], i * 0.0833f, 0f);
            for (int g = 0; g < 7; g++)
            {
                int i = 184 + g * 5; Color a = g % 2 == 0 ? N.C(0xe8313a) : N.C(0x12a59a);
                for (int j = 0; j < 14; j++)
                {
                    float t0 = Mathf.PI * j / 14f, t1 = Mathf.PI * (j + 1) / 14f; p.wind = 0.6f; p.Bar(k.Vault(i, t0, k.edge + 2.2f, 12f), k.Vault(i, t1, k.edge + 2.2f, 12f), 1.3f, j % 2 == 0 ? a : Cream); p.wind = 0f;
                    if (j > 0) Bulb(k.Vault(i, t0, k.edge + 1.35f, 11.2f), 0.55f, g % 2 == 0 ? Yellow : Cyan, g * 0.143f, 0f);
                }
            }
        }

        /// <summary>Um eixo com placas: gira quando algo passa. Os postes ficam fora da pista.</summary>
        private static void Gate(Vector3 mid, Quaternion q, int count, float axis, float reach, float size)
        {
            float gap = 6.5f * size;
            foreach (float s in new[] { -1f, 1f }) { Vector3 f = mid + q * new Vector3(s * reach, 0f, 0f); p.Piece("Haste", f, q, new Vector3(size, axis / 8.2f * 1.12f, size)); Bulb(f + Vector3.up * (axis * 1.12f + 1f), 0.7f * size, Yellow, s * 0.25f, 0.5f); }
            Vector3 a = mid + Vector3.up * axis; p.wind = 1.6f; p.Bar(a - q * Vector3.right * reach, a + q * Vector3.right * reach, 0.34f, N.C(0xd6dbea)); p.wind = 0f;
            for (int i = 0; i < count; i++) { GameObject g = k.kitLoose("Placa", a + q * Vector3.right * ((i - (count - 1) * 0.5f) * gap), q, k.root, "Plate_" + plates.Count); g.transform.localScale = Vector3.one * size; plates.Add(g.transform); }
        }

        private static void Spinners()
        {
            foreach (int n in new[] { 18, 109, 166 }) Gate(c.NodePos(n), Quaternion.LookRotation(K.Flat(c.NodeFwd(n))), 3, 5.0f, k.edge + 2.8f, 1f);
            // na mesa, para a bola: placas maiores
            foreach (Vector4 e in new[] { new Vector4(96f, 90f, 0f, 1.5f), new Vector4(62f, 60f, 90f, 1.5f), new Vector4(100f, -60f, 0f, 1.5f), new Vector4(-20f, -120f, 90f, 1.5f), new Vector4(-80f, 128f, 90f, 1.5f), new Vector4(-166f, 10f, 0f, 1.1f), new Vector4(-166f, -100f, 0f, 1.1f) })
            {
                Vector3 q = On(e.x, e.y); if (!k.Free(q, 7f, 4f)) continue; Quaternion r = N.Yaw(e.z); k.Take(q, 9f);
                Gate(q, r, 1, 6.2f, 4.6f * e.w, e.w); foreach (float s in new[] { -1f, 1f }) { Vector3 f = q + r * new Vector3(s * 4.6f * e.w, 0f, 0f); posts.Add(new Vector3(f.x, f.z, 1.1f)); }
            }
        }

        private static void Marks()
        {
            p.glow = 0.8f;
            for (int i = 1; i < c.NodeCount; i += 4)
            {
                Vector3 q = c.NodePos(i) + Vector3.up * 0.06f, r = c.NodeRight(i), f = c.NodeFwd(i);
                Color col = i / 4 % 2 == 0 ? Cyan : Yellow;
                foreach (float s in new[] { -1f, 1f }) p.Face(q + f * 1.8f, q + f * 0.7f, q + r * s * 1.8f - f * 1.1f, q + r * s * 1.8f, Vector3.up, col, col);
            }
            p.glow = 0f;
        }

        private static void Bumpers()
        {
            GameObject go = c.PlaceEmpty("Bumpers", Vector3.zero, Quaternion.identity, k.root);
            Bumper b = go.AddComponent<Bumper>();
            string[] looks = { "Rebate_A", "Rebate_C", "Rebate_B" };
            List<Transform> all = new List<Transform>();
            // sempre de um lado e com 60 m ou mais entre eles: sobra faixa livre
            int[] nodes = { 66, 78, 98, 118, 128, 146, 156, 178, 206 };
            for (int i = 0; i < nodes.Length; i++) all.Add(k.kitLoose(looks[i % 3], c.SidePoint(nodes[i], i % 2 == 0 ? -5.5f : 5.5f), c.NodeRot(nodes[i]), go.transform, "Bumper_" + i).transform);
            // alvo aceso no piso em volta de cada um: de longe se lê que é para desviar (ou quicar de propósito)
            p.glow = 0.75f;
            foreach (Transform q in all) for (int i = 0; i < 24; i++)
            {
                if (i % 4 == 3) continue; Vector3 d = N.Yaw(i * 15f) * Vector3.forward, e = N.Yaw(i * 15f + 15f) * Vector3.forward; int n = c.NodeNear(q.position);
                System.Func<Vector3, float, Vector3> on = (v, r) => { Vector3 w = q.position + v * r; w.y = q.position.y + Vector3.Dot(v * r, c.NodeFwd(n)) * (c.NodePos(n + 1).y - c.NodePos(n).y) / 6f + 0.07f; return w; };
                p.Face(on(d, 3.6f), on(e, 3.6f), on(e, 4.2f), on(d, 4.2f), Vector3.up, i % 2 == 0 ? Pink : Yellow, i % 2 == 0 ? Pink : Yellow);
            }
            p.glow = 0f;
            b.bumpers = all.ToArray(); b.burst = k.Puff("Sparks", N.C(0xffe67a), 0.9f, 13f, 0.45f, 0f, 0.6f, 1.2f, Vector3.zero, go.transform);
            // os grandes da mesa: a bola quica neles, com lâmpadas correndo em volta
            Vector3[] big = { new Vector3(-62f, 118f, 3.4f), new Vector3(40f, 96f, 3.4f), new Vector3(52f, 152f, 3.4f), new Vector3(74f, 20f, 4.2f), new Vector3(62f, -118f, 5f), new Vector3(-66f, -112f, 3.6f), new Vector3(-72f, 14f, 3.2f), new Vector3(-6f, 134f, 3f) };
            for (int i = 0; i < big.Length; i++)
            {
                Vector3 q = On(big[i].x, big[i].y); float s = big[i].z; if (c.MinDistanceToRoads(q) < k.edge + 3f * s + 1f) { Debug.Log("[Novos] rebatedor grande " + i + " sem espaço"); continue; }
                pops.Add(k.kitLoose(looks[i % 3], q, Quaternion.identity, go.transform, "BigBumper_" + i).transform); pops[pops.Count - 1].localScale = Vector3.one * s;
                posts.Insert(pops.Count - 1, new Vector3(q.x, q.z, 2.9f * s)); k.Take(q, 3.2f * s + 2f);
                for (int j = 0; j < 16; j++) Bulb(q + N.Yaw(j * 22.5f) * Vector3.forward * 3.35f * s + Vector3.up * 0.7f, 0.75f, j % 2 == 0 ? Yellow : Cream, j / 16f * 2f, 0f);
            }
        }

        private static GameObject Blade(string name, float len, Transform parent)
        {
            GameObject g = k.kitLoose("Palheta", parent.position, parent.rotation, parent, name); g.transform.localScale = Vector3.one * (len / 14f); return g;
        }

        private static void Flippers()
        {
            // no fim da reta de baixo, já dentro da última curva: joga o carro ladeira acima
            int n = c.NodeNear(new Vector3(139f, 0f, -168f));
            GameObject go = c.PlaceEmpty("Flipper", c.NodePos(n), c.NodeRot(n), k.root);
            Flipper f = go.AddComponent<Flipper>();
            Transform pivot = c.PlaceEmpty("Pivot", c.SidePoint(n - 1, k.edge + 2.4f), c.NodeRot(n) * N.Yaw(180f + 28f), go.transform).transform;
            GameObject blade = Blade("Blade", 14f, pivot); blade.transform.localRotation = Quaternion.identity;
            f.blade = blade.transform; f.swing = 46f; f.zone = new Vector2(9.5f, 4f);
            p.glow = 0.8f;
            for (int i = 0; i < 3; i++) for (int s = -1; s <= 1; s += 2)
            {
                Vector3 q = go.transform.position + go.transform.forward * (i * 3f - 2f) + Vector3.up * 0.08f, r = go.transform.right * s, u = go.transform.forward;
                p.Face(q + u * 2.4f, q + u, q + r * 7f - u * 1.4f, q + r * 7f, Vector3.up, Pink, Pink);
            }
            p.glow = 0f;
            // par grande no fundo da mesa, no lugar de sempre
            foreach (float s in new[] { -1f, 1f }) { GameObject d = k.kitLoose("Palheta", On(s * 46f, -224f, 1f), Quaternion.Euler(0f, s < 0f ? 14f : 166f, 0f), k.root, "DecorFlipper"); d.transform.localScale = Vector3.one * 1.9f; }
        }

        /// <summary>Rampa de arame: dois trilhos cromados que cruzam por cima da pista, com bolas correndo sem parar.</summary>
        private static Vector3[] rail;
        private static void Ramp()
        {
            Vector3[] knot = { new Vector3(-20f, 160f, 9f), new Vector3(12f, 96f, 9f), new Vector3(-6f, 78f, 13f), new Vector3(-40f, 58f, 17f), new Vector3(-74f, 40f, 15f), new Vector3(-104f, 14f, 10f), new Vector3(-150f, 24f, 12f), new Vector3(-162f, 70f, 14f), new Vector3(-148f, 116f, 18f), new Vector3(-112f, 146f, 13f), new Vector3(-70f, 164f, 10f) };
            List<Vector3> path = new List<Vector3>(); int n = knot.Length;
            for (int i = 0; i < n; i++) for (int j = 0; j < 9; j++)
            {
                float t = j / 9f; Vector3 a = knot[(i + n - 1) % n], b = knot[i], d = knot[(i + 1) % n], e = knot[(i + 2) % n];
                Vector3 q = 0.5f * (2f * b + (d - a) * t + (2f * a - 5f * b + 4f * d - e) * t * t + (3f * b - a - 3f * d + e) * t * t * t); Vector3 w = On(q.x, q.y, q.z);
                float near; float road = N.Near(c.points, w.x, w.z, out near); if (near < k.edge + 5f) w.y = Mathf.Max(w.y, road + 10.5f);
                path.Add(w);
            }
            for (int pass = 0; pass < 6; pass++) for (int i = 0; i < path.Count; i++) { Vector3 q = path[i]; q.y = Mathf.Max(q.y, (path[(i + 1) % path.Count].y + path[(i + path.Count - 1) % path.Count].y) * 0.5f); path[i] = q; }
            Color steel = N.C(0xd6dbea); p.wind = 1.8f; List<Vector3> run = new List<Vector3>();
            for (int i = 0; i < path.Count; i++)
            {
                Vector3 a = path[i], b = path[(i + 1) % path.Count], d = path[(i + 2) % path.Count], r = N.Right((b - a).normalized), r2 = N.Right((d - b).normalized);
                foreach (float s in new[] { -1f, 1f }) { p.Bar(a + r * s * 1.5f, b + r2 * s * 1.5f, 0.34f, steel); p.Bar(a + r * s * 2.1f + Vector3.up * 2f, b + r2 * s * 2.1f + Vector3.up * 2f, 0.24f, steel); if (i % 2 == 0) p.Bar(a + r * s * 1.5f, a + r * s * 2.1f + Vector3.up * 2f, 0.2f, steel); }
                if (i % 2 == 0) p.Bar(a - r * 1.5f, a + r * 1.5f, 0.22f, steel);
                if (i % 8 == 4 && k.Free(On(a.x, a.z), 1.5f, 3f)) { Vector3 f = On(a.x, a.z); p.Bar(f, a, 0.7f, steel); posts.Add(new Vector3(a.x, a.z, 0.8f)); k.Take(f, 2f); }
                run.Add(a + Vector3.up * 1.75f);
            }
            p.wind = 0f; rail = run.ToArray();
        }

        /// <summary>As bolas cromadas: uma solta desde a largada, mais duas na última volta, e três correndo no trilho.</summary>
        private static void Balls()
        {
            GameObject go = c.PlaceEmpty("SteelBalls", Vector3.zero, Quaternion.identity, k.root); SteelBalls r = go.AddComponent<SteelBalls>();
            r.track = c.track; r.edge = k.edge; r.posts = posts.ToArray(); r.pops = pops.ToArray();
            Material chrome = ToyBatcher.Mat(Mats, "NV_pinball_Chrome", "Gasoline/Chrome"); chrome.SetTexture("_Table", ToyBake.Texture(N.Art + "PB_Mesa.png")); chrome.SetColor("_Top", N.C(0x5a5880)); chrome.SetColor("_Side", N.C(0xe2c8f6)); chrome.SetVector("_Plane", new Vector4(0.075f, 195f * 0.075f - 0.75f, 0f, 0f)); chrome.SetVector("_Rect", new Vector4(-180f, -240f, 1f / 360f, 1f / 502f));
            Material soft = ToyBatcher.Mat(Mats, "NV_pinball_Sign", "Gasoline/Bubble"); soft.mainTexture = null; soft.color = Color.white;
            Paint b = new Paint { shade = 0f }; b.Ball(Vector3.zero, Vector3.one * r.radius, Color.white, 30, 18);
            GameObject one = k.Loose(b, "Ball", On(20f, 60f, r.radius), Quaternion.identity, go.transform); one.GetComponent<MeshRenderer>().sharedMaterial = chrome;
            Paint d = new Paint { shade = 0f }; Color dark = new Color(0.04f, 0.01f, 0.10f, 0.72f), none = new Color(0.04f, 0.01f, 0.10f, 0f);
            for (int i = 0; i < 20; i++) { Vector3 u = N.Yaw(i * 18f) * Vector3.forward, w = N.Yaw(i * 18f + 18f) * Vector3.forward; d.Quad(Vector3.zero, u * 2.2f, w * 2.2f, Vector3.zero, dark, dark, dark, dark); d.Quad(u * 2.2f, u * 4.6f, w * 4.6f, w * 2.2f, dark, none, none, dark); }
            GameObject sh = k.Loose(d, "BallShadow", On(20f, 60f, 0.1f), Quaternion.Euler(-4.3f, 0f, 0f), go.transform); sh.GetComponent<MeshRenderer>().sharedMaterial = soft;
            Vector3[] at = { On(20f, 60f), On(20f, -60f), On(90f, 130f) }; r.balls = new Transform[3]; r.shadows = new Transform[3];
            for (int i = 0; i < 3; i++) { r.balls[i] = i == 0 ? one.transform : Paint.Copy(one, "Ball_" + i, at[i], Quaternion.identity).transform; r.shadows[i] = i == 0 ? sh.transform : Paint.Copy(sh, "BallShadow_" + i, at[i], sh.transform.rotation).transform; }
            r.rail = rail; r.railBalls = new Transform[3]; for (int i = 0; i < 3; i++) r.railBalls[i] = Paint.Copy(one, "RailBall_" + i, rail[i * 20], Quaternion.identity, 0.5f).transform;
            // aviso de travessia: faixa de um lado ao outro, setas no sentido da bola, enchendo de lá para cá
            float len = k.edge * 2f, wide = 4.2f; Color no = new Color(1f, 1f, 1f, 0f);
            GameObject mark = c.PlaceEmpty("CrossMark", On(0f, 0f), Quaternion.identity, go.transform);
            Paint ring = new Paint { shade = 0f }, fill = new Paint { shade = 0f }, beam = new Paint { shade = 0f };
            foreach (float s in new[] { -1f, 1f }) for (int i = 0; i < 8; i++) { float z = i * len / 8f; ring.Face(new Vector3(s * wide, 0f, z), new Vector3(s * (wide + 0.8f), 0f, z), new Vector3(s * (wide + 0.8f), 0f, z + 2f), new Vector3(s * wide, 0f, z + 2f), Vector3.up, Color.white, Color.white); }
            for (int i = 0; i < 4; i++) { float z = 3f + i * 5.6f; foreach (float s in new[] { -1f, 1f }) ring.Face(new Vector3(0f, 0f, z + 2.6f), new Vector3(0f, 0f, z + 1.2f), new Vector3(s * 2.6f, 0f, z - 0.8f), new Vector3(s * 2.6f, 0f, z + 0.6f), Vector3.up, Color.white, Color.white); }
            for (int i = 0; i < 6; i++) { float z = i * len / 6f; fill.Quad(new Vector3(-wide, 0f, z), new Vector3(-wide, 0f, z + len / 6f), new Vector3(wide, 0f, z + len / 6f), new Vector3(wide, 0f, z), new Color(1f, 1f, 1f, 0.7f)); foreach (float s in new[] { -1f, 1f }) beam.Quad(new Vector3(s * wide, 0f, z), new Vector3(s * wide, 8f, z), new Vector3(s * wide, 8f, z + len / 6f), new Vector3(s * wide, 0f, z + len / 6f), Color.white, no, no, Color.white); }
            System.Func<Paint, string, float, Transform> lay = (q, name, up) => { GameObject g = k.Loose(q, name, mark.transform.position + Vector3.up * up, Quaternion.identity, mark.transform); g.GetComponent<MeshRenderer>().sharedMaterial = soft; return g.transform; };
            r.mark = mark.transform; r.sign = new WarnSign { along = true, fill = lay(fill, "CrossFill", 0.02f), ring = lay(ring, "CrossDashes", 0.06f).GetComponent<Renderer>(), beam = lay(beam, "CrossWall", 0f).GetComponent<Renderer>() };
            mark.SetActive(false);
            r.burst = k.Puff("BallSparks", N.C(0xffe67a), 0.9f, 15f, 0.45f, 0f, 0.6f, 1.2f, Vector3.zero, go.transform); r.lastLapOn = new[] { Party() };
            SpinnerPlates sp = go.AddComponent<SpinnerPlates>(); sp.plates = plates.ToArray(); sp.balls = r.balls; sp.sparks = k.Puff("PlateSparks", N.C(0xfff0a0), 0.6f, 9f, 0.4f, 0f, 1.6f, 1f, Vector3.zero, go.transform);
        }

        /// <summary>Última volta: fachos coloridos varrendo a mesa a partir das paredes.</summary>
        private static GameObject Party()
        {
            GameObject go = c.PlaceEmpty("Party", Vector3.zero, Quaternion.identity, k.root); Color[] cols = { Pink, Cyan, Yellow, Green };
            Material soft = ToyBatcher.Mat(Mats, "NV_pinball_Sign", "Gasoline/Bubble");
            for (int i = 0; i < 8; i++)
            {
                Paint b = new Paint { shade = 0f }; Color a = cols[i % 4], z = a; a.a = 0.34f; z.a = 0f; Quaternion tilt = Quaternion.Euler(66f, 0f, 0f);
                for (int j = 0; j < 12; j++) { Vector3 u = N.Yaw(j * 30f) * Vector3.forward, w = N.Yaw(j * 30f + 30f) * Vector3.forward; b.Quad(tilt * (u * 1f), tilt * (u * 9f + Vector3.up * 150f), tilt * (w * 9f + Vector3.up * 150f), tilt * (w * 1f), a, z, z, a); }
                GameObject beam = k.Loose(b, "Beam_" + i, On(i % 2 == 0 ? -178f : 178f, -200f + i / 2 * 140f, 29f), N.Yaw(i * 45f), go.transform); beam.GetComponent<MeshRenderer>().sharedMaterial = soft; k.Move(beam, SceneryMotion.Kind.Spin, i % 2 == 0 ? 60f : -60f, 1f);
            }
            go.SetActive(false); return go;
        }

        private static void Toys()
        {
            // peças em grupos com função, viradas para a pista: bancos de alvos, triângulos de elástico, pinos em fila, discos girando
            System.Func<string, Vector3, float, float, float, bool> put = (name, q, yaw, size, r) =>
            {
                if (!k.Free(q, r, 3.5f)) return false; k.Take(q, r + 1f); p.Piece(name, q, N.Yaw(yaw), size); posts.Add(new Vector3(q.x, q.z, r)); return true;
            };
            foreach (Vector4 e in new[] { new Vector4(20f, 30f, 1f, 0f), new Vector4(100f, 108f, 0.9f, 0f), new Vector4(-100f, 128f, 0.8f, 0f), new Vector4(10f, -140f, 0.9f, 0f), new Vector4(158f, 236f, 1f, 0f), new Vector4(-160f, -222f, 1f, 0f) })
            {
                Vector3 q = On(e.x, e.y, 0.1f); float r = 13f * e.z; if (!k.Free(q, r, 3f)) continue; k.Take(q, r + 1f);
                GameObject g = k.kitLoose("Disco", q, Quaternion.Euler(-4.3f, 0f, 0f), k.root, "Disc_" + e.x); g.transform.localScale = Vector3.one * e.z; k.Move(g, SceneryMotion.Kind.Spin, e.x > 0f ? 70f : -70f, 1f);
                for (int j = 0; j < 14; j++) Bulb(q + N.Yaw(j * 25.7f) * Vector3.forward * (r + 1f) + Vector3.up * 0.5f, 0.6f, j % 2 == 0 ? Pink : Cyan, j / 14f, 0f);
            }
            string[] pin = { "Pino_A", "Pino_B", "Pino_C" };
            for (int i = 3; i < c.NodeCount; i += 5)
                foreach (float s in new[] { -1f, 1f })
                {
                    float off = k.edge + (i % 3 == 0 ? 13f : 9f); Vector3 q = c.SidePoint(i, s * off); q = On(q.x, q.z); float yaw = Quaternion.LookRotation(K.Flat(c.NodeRight(i)) * -s).eulerAngles.y; int kind = (i / 5 + (s > 0f ? 2 : 0)) % 6;
                    if (Mathf.Abs(q.x) > 170f || q.z < -232f || q.z > 252f) continue;
                    if (kind == 0) put("Alvos", q, yaw, 1f, 5f); else if (kind == 2) put("Estilingue", q, yaw + 40f, 0.9f, 7f); else if (kind == 4) put("Cogumelo", q, yaw, 1.3f, 4f);
                    else for (int j = -1; j <= 1; j++) { Vector3 e = q + K.Flat(c.NodeFwd(i)) * j * 4.4f; put(pin[(i + j + 3) % 3], On(e.x, e.z), yaw, 1f, 1.5f); }
                }
            for (int i = 0; i < 120; i++) { Vector3 q = On(c.Range(-168f, 168f), c.Range(-228f, 250f)); put(i % 5 == 0 ? "Cogumelo" : i % 7 == 0 ? "Alvos" : pin[i % 3], q, c.Range(0f, 360f), i % 5 == 0 ? 1.6f : 1.15f, i % 5 == 0 ? 5f : i % 7 == 0 ? 5.5f : 1.7f); }
            p.Piece("Lancador", On(164f, -205f), Quaternion.identity, 1.7f); posts.Add(new Vector3(164f, -205f, 9f));
            // estrelas acesas nas saídas de curva, de frente para quem chega
            foreach (Vector3 e in new[] { new Vector3(140f, 0f, 238f), new Vector3(-166f, 0f, 200f), new Vector3(24f, 0f, -10f), new Vector3(-166f, 0f, -200f), new Vector3(166f, 0f, -226f) })
            {
                Vector3 q = On(e.x, e.z); int n = c.NodeNear(q); Vector3 to = K.Flat(c.NodePos(c.Wrap(n - 9)) - q); if (c.MinDistanceToRoads(q) < k.edge + 7f) continue;
                p.wind = 1.4f; p.Bar(q, q + Vector3.up * 14f, 1.1f, N.C(0xd6dbea)); p.wind = 0f; Star(q + Vector3.up * 20f, Quaternion.LookRotation(to), 1f); Star(q + Vector3.up * 20f - to * 1.7f, Quaternion.LookRotation(-to), 1f); posts.Add(new Vector3(q.x, q.z, 1.2f));
            }
        }

        public static string Generate() { MapAssets.ClearCache(); return MapBuilder.Build(Create()); }
    }
}
