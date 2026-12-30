using System.Collections.Generic;
using UnityEngine;
using Gasoline.Proposals;
using Gasoline.Track;
using K = Gasoline.EditorTools.ProposalKit;
using N = Gasoline.EditorTools.NovosKit;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// SÃO PAULO (protótipo). Uma volta que faz sentido no mapa da cidade: Paulista no alto (MASP e Trianon), desce a
    /// Consolação, passa o Centro (Copan, Itália, Farol Santander), pega a avenida baixa ao lado do Minhocão, cruza o rio
    /// pela Ponte Estaiada, faz a Marginal, volta pela ponte e sobe a Rebouças até a Paulista.
    /// Na volta 2 cai o temporal: a avenida baixa alaga e o Minhocão, até então fechado, vira o caminho seco.
    /// Traçado: ArtSource/NovosMapas/tracks5.py. Peças: ArtSource/NovosMapas/saopaulo.py.
    /// </summary>
    public static class BlueprintSaoPaulo
    {
        private const float River = -1.2f, Bed = -4f;
        private static readonly Vector3 Mast = new Vector3(-322f, 0f, 110f);
        private static readonly Vector3 AvenueIn = new Vector3(20f, 3f, 168f), AvenueOut = new Vector3(-215f, 5f, 200f);
        private static NovosKit k;
        private static Paint p;
        private static MapBuildContext c;
        private static readonly List<Vector3> _ground = new List<Vector3>();

        public static MapBlueprint Create()
        {
            MapBlueprint bp = new MapBlueprint();
            bp.trackId = "saopaulo"; bp.displayName = "São Paulo"; bp.sceneName = "GS_Map_10_SaoPaulo";
            bp.signatureEvent = "Temporal: a avenida alaga e o Minhocão abre";
            bp.description = "Da Paulista ao Centro, da Ponte Estaiada à Marginal. Quando o temporal chegar, suba no Minhocão.";
            bp.controlPoints = NovosTrackData.SaoPaulo;
            bp.laps = 3; bp.gridSize = 6; bp.roadWidth = 20f; bp.nodeSpacing = 6f;
            bp.shoulderWidth = 2f; bp.shoulderDrop = 0.05f; bp.wallHeight = 2.6f; bp.checkpointCount = 42; bp.randomSeed = 1554;
            bp.shoulderColor = N.C(0x8f8c86); bp.wallColor = N.C(0xb9b4aa); bp.groundColor = N.C(0x6f6d6a);
            bp.groundSize = 2000f; bp.groundY = Bed;
            bp.sunEuler = new Vector3(38f, 28f, 0f); bp.sunColor = N.C(0xffe0b0); bp.sunIntensity = 1.0f;
            bp.ambientColor = N.C(0xb2b4c8); bp.fogColor = N.C(0xe6d3c2); bp.fogDensity = 0.0015f;
            N.Detour(bp, "galeria", 11f, new Vector3(205f, 9.6f, 55f), new Vector3(130f, 9f, 135f), NovosTrackData.SaoPauloGaleria);
            N.Detour(bp, "minhocao", 13f, new Vector3(92f, 9f, 165f), new Vector3(-255f, 8.2f, 200f), NovosTrackData.SaoPauloMinhocao);
            N.Detour(bp, "tunel", 12f, new Vector3(-215f, 9.6f, -15f), new Vector3(-36f, 28f, -155.5f), NovosTrackData.SaoPauloTunel);
            bp.boostPads.Add(K.TNear(bp, new Vector3(120f, 28f, -150f)));
            bp.boostPads.Add(K.TNear(bp, new Vector3(-420f, 3f, 130f)));
            bp.dressSet = Dress;
            bp.buildEvents = N.Combat;
            return bp;
        }

        private static void Dress(MapBuildContext ctx)
        {
            c = ctx; k = new NovosKit(ctx, 0f, 0.18f, "SaoPauloKit", "SP"); p = k.p; Paint.Rich(k.mat, 0.85f, 0.9f, 0.2f);
            k.Env(N.C(0xfff0dc), N.C(0x6a6470));
            k.depth = 0.3f; k.roadDust = new Color(0.44f, 0.42f, 0.42f, 0.45f); k.roadCrack = 0.4f;
            K.HideGantry(ctx);
            k.Sky("Gasoline/IslandSky", N.C(0x4a86cc), N.C(0xa3c6e0), ctx.blueprint.fogColor);
            k.HideGround();
            // nós que o terreno acompanha: tudo que não é ponte
            _ground.Clear();
            foreach (Vector3 n in ctx.points)
                if (!(n.x < -232f && n.x > -404f)) _ground.Add(new Vector3(n.x, n.z > 150f && n.x < 40f && n.x > -260f ? Mathf.Min(n.y, 1.6f) : n.y, n.z));
            foreach (Vector3 n in ctx.detourCorridors[0].points) _ground.Add(n);
            _tunnel = new SaoPauloTunnel(ctx, k, 2);
            for (int i = 0; i < ctx.detourCorridors[2].points.Count; i++) if (i <= _tunnel.from + 1 || i >= _tunnel.to - 1) _ground.Add(ctx.detourCorridors[2].points[i]);
            Terrain();
            k.Walk(5f, N.C(0xb3ada3)); k.Noses(N.C(0xf4bd34), N.C(0x2b2b2e));
            k.SkirtAll(q => { float top; return _tunnel.Over(q.x, q.z, 7f, out top) ? Mathf.Min(q.y - 1.8f, top - 0.6f) : q.y - 1.8f; }, 0f, N.C(0xb0aaa0), N.C(0x857f76), 0f, true);
            k.Pillars(ctx.points, 30f, Bed, N.C(0xaaa59b), new Vector3(5f, 0f, 3f), q => q.x > -232f || q.x < -404f);
            k.Pillars(ctx.detourCorridors[1].points, 24f, 0f, N.C(0xaaa59b), new Vector3(4.5f, 0f, 3f), q => ctx.InsideMainRoad(new Vector3(q.x, 2f, q.z), 2f, 9f));
            k.Start(N.C(0x2b2b2e), N.C(0xf6f2ea), N.C(0x26262c));
            Masp(); Trianon(); Copan(); Bridge(); _tunnel.Build();
            p.tex = Paint.Cantaria; Santander(Foot(66f, 98f)); p.tex = 0; Italia(Foot(196f, 128f));
            Antenna(Foot(-8f, -196f)); Antenna(Foot(196f, -196f));
            Capybaras(); Flood();
            City(); Street(); Painted();
            k.Finish();
        }

        // ---------- terreno ----------

        private static SaoPauloTunnel _tunnel;
        private static float Height(float x, float z) { float top; return _tunnel.Over(x, z, 0f, out top) ? top : Ground(x, z); }
        private static float Ground(float x, float z)
        {
            float d, h = N.Near(_ground, x, z, out d) - 0.9f;
            h += Paint.Fbm(x, z, 90f, 4, 9f) * Mathf.Clamp(d - 40f, 0f, 60f) * 0.09f;
            // vale do rio
            float bank = Mathf.Min(x + 384f, -272f - x);
            return bank <= 0f && bank > -40f ? Mathf.Lerp(Mathf.Min(h, 2.2f), h, Mathf.SmoothStep(0f, 1f, -bank / 40f)) : bank > 0f ? Mathf.Lerp(Mathf.Min(h, 2.2f), Bed, Mathf.SmoothStep(0f, 1f, bank / 16f)) : h;
        }

        private static Vector3 Foot(float x, float z) { return new Vector3(x, Height(x, z), z); }

        private static void Terrain()
        {
            Color pave = N.C(0x8f8a83), pave2 = N.C(0x7f7b76), grass = N.C(0x6f9a4c), mud = N.C(0x7c6a4c);
            k.Land(-640f, -400f, 104, 88, 10f, (x, z) => _tunnel.Dig(x, z, Ground(x, z)), (q, up) =>
            {
                float river = Mathf.Clamp01((60f - Mathf.Abs(q.x + 328f)) / 14f + 0.4f);
                Color g = Color.Lerp(pave, pave2, Mathf.Clamp01(0.5f + Paint.Fbm(q.x, q.z, 55f, 4) * 1.2f));
                g = Color.Lerp(g, grass, Mathf.Clamp01(Paint.Fbm(q.x, q.z, 46f, 3, 31f) * 7f)); // canteiros
                g = Color.Lerp(g, grass, Mathf.Max(river, Mathf.Clamp01((0.965f - up) * 40f)));
                return q.y < 0.2f && river > 0.5f ? Color.Lerp(g, mud, 0.7f) : g;
            }, null, (q, up) => q.y < 0.2f ? Paint.Areia : up < 0.965f || Paint.Fbm(q.x, q.z, 46f, 3, 31f) > 0.05f || Mathf.Abs(q.x + 328f) < 62f ? Paint.Grama : Paint.Calcada);
            Material w = ToyBatcher.Mat("Assets/Generated/Maps/Materials/", "NV_saopaulo_River", "Gasoline/SimpleSea");
            w.SetColor("_Deep", N.C(0x4f6e62)); w.SetColor("_Far", N.C(0xa9b7ae)); w.SetFloat("_Glint", 0.18f); w.SetFloat("_Scale", 0.14f); w.SetTexture("_Noise", Paint.Noise());
            Water("River", new Vector3(-328f, River, 40f), 116f, 880f, w);
        }

        private static GameObject Water(string name, Vector3 at, float wide, float len, Material m)
        {
            Mesh q = new Mesh();
            q.vertices = new[] { new Vector3(-wide, 0f, -len) * 0.5f, new Vector3(-wide, 0f, len) * 0.5f, new Vector3(wide, 0f, len) * 0.5f, new Vector3(wide, 0f, -len) * 0.5f };
            q.triangles = new[] { 0, 1, 2, 0, 2, 3 }; q.RecalculateNormals(); q.RecalculateBounds();
            GameObject go = ToyBatcher.Renderer(name, MapAssets.SaveMesh(q, "saopaulo", name), m, k.root);
            go.transform.position = at;
            return go;
        }

        // ---------- marcos ----------

        /// <summary>MASP: caixa de vidro pendurada em dois pórticos vermelhos, por cima da Paulista.</summary>
        private static void Masp()
        {
            Color red = N.C(0xd42a1e), glass = N.C(0x3c5064), slab = N.C(0xd6d1c6);
            const float x = 70f, z0 = -150f, wide = 38f, len = 62f, y0 = 27f;
            float low = y0 + 13f, high = y0 + 26f;
            p.wind = 0.9f; p.Box(new Vector3(x, (low + high) * 0.5f, z0), new Vector3(wide, high - low - 2f, len), glass); p.wind = 0f;
            for (int i = 0; i < 5; i++) for (int j = 0; j < 8; j++)
                p.Box(new Vector3(x - wide * 0.4f + i * wide * 0.2f, low, z0 - len * 0.44f + j * len * 0.126f), new Vector3(wide * 0.19f, 1.6f, len * 0.12f), slab);
            p.Box(new Vector3(x, low + 0.2f, z0), new Vector3(wide + 2f, 1.5f, len + 2f), slab);
            p.Box(new Vector3(x, high, z0), new Vector3(wide + 2f, 1.6f, len + 2f), slab);
            p.Box(new Vector3(x, (low + high) * 0.5f, z0), new Vector3(wide + 0.5f, 0.5f, len + 0.5f), slab);
            for (int i = -7; i <= 7; i++)
                foreach (float s in new[] { -1f, 1f }) p.Box(new Vector3(x + s * wide * 0.5f, (low + high) * 0.5f, z0 + i * 4.2f), new Vector3(0.7f, high - low, 0.5f), slab);
            for (int i = -4; i <= 4; i++)
                foreach (float s in new[] { -1f, 1f }) p.Box(new Vector3(x + i * 4.2f, (low + high) * 0.5f, z0 + s * len * 0.5f), new Vector3(0.5f, high - low, 0.7f), slab);
            foreach (float s in new[] { -1f, 1f })
            {
                p.Box(new Vector3(x + s * 12f, high + 4f, z0), new Vector3(4.5f, 5.5f, len + 22f), red);
                foreach (float e in new[] { -1f, 1f }) p.Box(new Vector3(x + s * 12f, (high + y0) * 0.5f - 2f, z0 + e * (len * 0.5f + 8.2f)), new Vector3(4.5f, high - y0 + 4f, 5.5f), red);
            }
            foreach (float s in new[] { -1f, 1f })
            {
                k.Take(new Vector3(x, 0f, z0 + s * 38f), 25f);
                for (int i = 0; i < 5; i++) p.Piece(i % 2 == 0 ? "Ipe_Amarelo" : "Palmeira", Foot(x - 18f + i * 9f, z0 + s * 50f), N.Yaw(i * 70f), 1.2f);
            }
        }

        /// <summary>Parque Trianon: quadra de mata fechada em frente ao MASP.</summary>
        private static void Trianon()
        {
            k.Take(new Vector3(130f, 0f, -190f), 24f); k.Take(new Vector3(152f, 0f, -190f), 20f);
            for (int i = 0; i < 26; i++) { Vector3 q = Foot(112f + i % 9 * 6.4f + c.Range(-1.5f, 1.5f), -174f - i / 9 * 11f + c.Range(-2f, 2f)); p.Piece(i % 6 == 2 ? "Ipe_Rosa" : i % 5 == 1 ? "Palmeira" : "Arvore", q, N.Yaw(i * 47f), c.Range(1.2f, 1.7f), c.Range(0.88f, 1.06f)); }
        }

        /// <summary>Copan: o prédio em S acompanha o atalho, que passa por dentro da galeria do térreo.</summary>
        private static void Copan()
        {
            MapBuildContext ctx = c;
            List<Vector3> q = ctx.detourCorridors[0].points;
            Color wall = N.C(0xded6c6), dark = N.C(0x4d5e70), shop = N.C(0xf3b63f);
            int from = 1, to = q.Count - 2;
            while (k.web.ToMain(q[from]) < 15f) from++;   // o prédio só começa onde a galeria já se soltou da avenida
            while (k.web.ToMain(q[to]) < 15f) to--;
            const float half = 11.5f, floor = 3.6f, top = 92f;
            for (int i = from; i < to; i++)
            {
                Vector3 a = q[i], b = q[i + 1], ra = N.Right(q[i + 1] - q[i - 1]), rb = N.Right(q[i + 2] - q[i]);
                float baseY = a.y + 11f;
                foreach (float s in new[] { -1f, 1f })
                {
                    Vector3 u = a + ra * s * half, v = b + rb * s * half;
                    u.y = v.y = baseY;
                    p.wind = 0.8f; p.Face(u, v, v + Vector3.up * (top - baseY), u + Vector3.up * (top - baseY), ra * s, dark, dark); p.wind = 0f;
                    for (float y = 0f; y < top - baseY; y += floor)   // brises
                    {
                        Vector3 h = Vector3.up * y, o = ra * s * 1.4f, w = rb * s * 1.4f;
                        p.Face(u + h + o, v + h + w, v + h + w + Vector3.up * 1.5f, u + h + o + Vector3.up * 1.5f, ra * s, wall, wall);
                        p.Face(u + h, v + h, v + h + w, u + h + o, Vector3.down, wall, wall);
                    }
                    // lojas da galeria
                    if (i % 2 == 0)
                    {
                        Vector3 c = a + ra * s * (half - 1f);
                        p.Box(new Vector3(c.x, baseY - 6.5f, c.z), new Vector3(1.2f, 13f, 1.2f), wall);
                        p.glow = 0.7f;
                        p.Bar(a + ra * s * (half - 1.6f) + Vector3.up * 7f, b + rb * s * (half - 1.6f) + Vector3.up * 7f, 1.3f, i % 4 == 0 ? shop : N.C(0x3aa8a0));
                        p.glow = 0f;
                    }
                }
                Vector3 l = a - ra * half, r = a + ra * half, l2 = b - rb * half, r2 = b + rb * half;
                l.y = r.y = l2.y = r2.y = baseY;
                p.Face(l, r, r2, l2, Vector3.down, N.C(0xf4e3c0), N.C(0xf4e3c0));
                l.y = r.y = l2.y = r2.y = top;
                p.Face(l, r, r2, l2, Vector3.up, wall, wall);
                if (i == from || i == to - 1) { Vector3 x = i == from ? a : b, y = (i == from ? ra : rb) * half; Vector3 lo = new Vector3(x.x, baseY, x.z), hi = new Vector3(x.x, top, x.z); p.Face(lo - y, lo + y, hi + y, hi - y, i == from ? a - b : b - a, wall, wall); }
                k.Take(a, 16f);
            }
            // café derramado
            int m = q.Count / 2;
            Vector3 f = K.Flat(q[m + 1] - q[m - 1]);
            Material coffee = MapAssets.SolidMaterial("NV_saopaulo_Coffee", N.C(0x3b2115), 0.25f);
            K.Slippery(ctx, "Coffee", q[m], f, new Vector2(8f, 15f), 0.5f, coffee);
            Object.DestroyImmediate(ctx.trackRoot.Find("Coffee").gameObject);
            for (int i = 0; i < 24; i++)   // mancha irregular
            {
                System.Func<int, Vector3> rim = j => { float a = j * Mathf.PI / 12f, w = 1f + 0.18f * Mathf.Sin(a * 3f) + 0.1f * Mathf.Sin(a * 5f + 1f); return q[m] + Vector3.up * 0.07f + N.Right(f) * Mathf.Cos(a) * 3.9f * w + f * Mathf.Sin(a) * 7.6f * w; };
                p.Face(q[m] + Vector3.up * 0.08f, rim(i), rim(i + 1), q[m] + Vector3.up * 0.08f, Vector3.up, N.C(0x4a2a18), N.C(0x4a2a18));
            }
            Vector3 cup = q[m] + N.Right(f) * 8.4f + f * 9f;
            p.Cone(cup + Vector3.up * 1.3f, 1.3f, 1.7f, 3.6f, 12, N.C(0xf7f3ea), Quaternion.LookRotation(Vector3.up, -f) * Quaternion.Euler(6f, 0f, 0f));
            K.Chooser(ctx, "galeria", ctx.track.branches[0].entryNode, 0.4f);
        }

        private static void Italia(Vector3 at)
        {
            Color rib = N.C(0x8a6f58), glass = N.C(0x3d4c5c), slab = N.C(0xd9c9ae);
            k.Take(at, 21f);
            const int n = 22; const float h = 104f;
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.PI * 2f * i / n, b = Mathf.PI * 2f * (i + 1) / n;
                Vector3 da = new Vector3(Mathf.Cos(a) * 19f, 0f, Mathf.Sin(a) * 12f), db = new Vector3(Mathf.Cos(b) * 19f, 0f, Mathf.Sin(b) * 12f), mid = (da + db) * 0.5f;
                p.wind = 0.8f; p.Face(at + da + Vector3.down * 6f, at + db + Vector3.down * 6f, at + db + Vector3.up * h, at + da + Vector3.up * h, mid, glass, glass); p.wind = 0f;
                p.Bar(at + da + Vector3.down * 4f, at + da + Vector3.up * h, 1.3f, rib);
                foreach (float y in new[] { 9f, 34f, 60f, 86f, h }) p.Bar(at + da * 1.02f + Vector3.up * y, at + db * 1.02f + Vector3.up * y, 1.5f, slab);
                p.Face(at + Vector3.up * h, at + da + Vector3.up * h, at + db + Vector3.up * h, at + Vector3.up * h, Vector3.up, slab, slab);
            }
            p.Cone(at + Vector3.up * h, 7f, 6f, 6f, 14, slab);
        }

        /// <summary>Ponte Estaiada: mastro em X no meio do rio, com um leque de cabos amarelos para cada pista da ponte.</summary>
        private static void Bridge()
        {
            Color stone = N.C(0xe0dbcf), cable = N.C(0xf7c325);
            Vector3 m = Mast + Vector3.up * Bed;
            const float h = 128f; p.tex = Paint.Concreto;
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 cross = m + Vector3.up * h * 0.42f;
                p.Bar(m + new Vector3(0f, 0f, s * 34f), cross + new Vector3(0f, 0f, s * 1.5f), 8f, stone, 6f);
                p.Bar(cross - new Vector3(0f, 0f, s * 1.5f), m + new Vector3(0f, h, s * 27f), 6.5f, stone, 4f);
                p.Cone(m + new Vector3(0f, 0f, s * 34f), 9f, 8f, 5f, 14, N.C(0xb8b2a6));
            }
            p.Box(m + Vector3.up * h * 0.42f, new Vector3(8.5f, 9f, 9f), stone); p.tex = 0;
            k.Take(Mast, 40f);
            for (int e = 0; e < 2; e++)
            {
                float z = e == 0 ? 200f : 20f, s = e == 0 ? 1f : -1f;
                for (int i = 0; i < 15; i++)
                {
                    float t = i / 14f, x = Mathf.Lerp(-388f, -258f, t); int n = c.NodeNear(new Vector3(x, 0f, z));
                    float up = 0.60f + 0.38f * (1f - Mathf.Abs(t - 0.5f) * 1.6f);
                    Vector3 top = m + new Vector3(0f, h * up, s * Mathf.Lerp(2f, 27f, (up - 0.42f) / 0.58f));
                    // só na beira do lado do mastro: do outro lado o cabo cruzaria por cima da pista, na altura da câmera
                    float side = Vector3.Dot(c.NodeRight(n), Mast - c.NodePos(n)) > 0f ? 1f : -1f;
                    p.Bar(top, c.SidePoint(n, side * (k.edge + 1.5f), 0.2f), 0.42f, cable);
                    p.Cone(c.SidePoint(n, side * (k.edge + 1.5f), -0.6f), 0.7f, 0.5f, 1.3f, 8, stone);
                }
            }
        }

        private static void Santander(Vector3 at)
        {
            Color w = N.C(0xf3efe4), g = N.C(0x6d7f8c);
            k.Take(at, 22f); at.y -= 4f;
            p.Tower(at, new Vector3(34f, 34f, 34f), 0f, w, g, 1, 4f);
            p.Tower(at + Vector3.up * 34f, new Vector3(26f, 30f, 26f), 0f, w, g, 1, 4f);
            p.Tower(at + Vector3.up * 64f, new Vector3(18f, 26f, 18f), 0f, w, g, 1, 4f);
            p.Tower(at + Vector3.up * 90f, new Vector3(11f, 12f, 11f), 0f, w, g, 1, 4f);
            p.glow = 0.6f; p.Cone(at + Vector3.up * 102f, 4f, 0.4f, 9f, 8, N.C(0xe8412f)); p.glow = 0f;
        }

        private static void Antenna(Vector3 at)
        {
            Color c = N.C(0xf7c325);
            k.Take(at, 14f); at.y -= 4f;
            p.Tower(at, new Vector3(20f, 38f, 20f), 0f, N.C(0x8c8a90), N.C(0x3f4b57), 0);
            float y0 = at.y + 38f;
            for (int i = 0; i < 9; i++)
            {
                float a = 7f * (1f - i / 9f) + 0.4f, b = 7f * (1f - (i + 1) / 9f) + 0.4f, lo = y0 + i * 7f, hi = lo + 7f;
                for (int s = 0; s < 4; s++)
                {
                    Quaternion q = N.Yaw(90f * s);
                    p.Bar(new Vector3(at.x, lo, at.z) + q * new Vector3(a, 0f, a), new Vector3(at.x, hi, at.z) + q * new Vector3(b, 0f, b), 0.7f, c);
                    p.Bar(new Vector3(at.x, lo, at.z) + q * new Vector3(a, 0f, a), new Vector3(at.x, hi, at.z) + q * new Vector3(b, 0f, -b), 0.4f, c);
                }
            }
        }

        private static void Capybaras()
        {
            int node = c.NodeNear(new Vector3(-420f, 0f, 96f));
            GameObject go = c.PlaceEmpty("Capybaras", c.NodePos(node), c.NodeRot(node), k.root);
            AnimalCrossing cross = go.AddComponent<AnimalCrossing>();
            cross.animals = new AnimalCrossing.Beast[5];
            for (int i = 0; i < 5; i++)
            {
                float size = i == 4 ? 0.72f : 1.15f + i % 3 * 0.13f;
                Transform[] j = k.Rigged("Capybara_" + (i == 4 ? "Filhote" : i % 3 == 0 ? "A" : i % 3 == 1 ? "B" : "C"), new[] { "Capivara", "CapivaraCabeca", "CapivaraPata", "CapivaraPata", "CapivaraPata", "CapivaraPata" },
                    new[] { Vector3.zero, new Vector3(0f, 1.75f, 1.3f), new Vector3(-0.4f, 0.78f, 0.85f), new Vector3(0.4f, 0.78f, 0.85f), new Vector3(-0.42f, 0.78f, -1f), new Vector3(0.42f, 0.78f, -1f) }, size, go.transform.position, go.transform.rotation, go.transform);
                cross.animals[i] = new AnimalCrossing.Beast { body = j[0], head = j[1], legs = new[] { j[2], j[3], j[4], j[5] }, size = size };
                if (i == 1) { Paint o = k.New(); o.Piece("Laranja", Vector3.zero, Quaternion.identity, 1.3f); GameObject hat = k.Loose(o, "Laranja", j[1].position, j[1].rotation, j[1]); hat.transform.localPosition = new Vector3(0f, 1.0f, 0.35f) * size; }
            }
            Texture2D plate = ToyBake.Texture("Assets/Art/Novos/NV_Placa.png");
            cross.sign = go.AddComponent<WarningSign>(); cross.sign.picture = plate;
            // outras, de folga no barranco
            for (int i = 0; i < 9; i++) p.Piece("CapivaraDeitada", Foot(-396f + i % 3 * 3.2f, 40f + i * 11f), N.Yaw(i * 77f), 1.1f + i % 3 * 0.15f);
            // placa de estrada, antes da travessia
            Material pic = ToyBatcher.Mat("Assets/Art/Novos/", "NV_Placa", "Unlit/Transparent Cutout"); pic.mainTexture = plate; pic.SetFloat("_Cutoff", 0.5f);
            foreach (int back in new[] { 18, 9 })
            {
                int n = c.Wrap(node - back); Vector3 q = c.SidePoint(n, k.edge + 2.6f), f = c.NodeFwd(n);
                p.Bar(q + Vector3.down, q + Vector3.up * 5f, 0.3f, N.C(0x6a6f75));
                Mesh m = new Mesh { vertices = new[] { new Vector3(-2.6f, -2.6f, 0f), new Vector3(-2.6f, 2.6f, 0f), new Vector3(2.6f, 2.6f, 0f), new Vector3(2.6f, -2.6f, 0f) }, uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right }, triangles = new[] { 0, 1, 2, 0, 2, 3 } }; m.RecalculateNormals(); m.RecalculateBounds();
                GameObject b = ToyBatcher.Renderer("Placa_" + back, MapAssets.SaveMesh(m, "saopaulo", "Placa"), pic, k.root); b.transform.SetPositionAndRotation(q + Vector3.up * 6.4f - f * 0.25f, Quaternion.LookRotation(K.Flat(f)));
            }
        }

        // ---------- temporal ----------

        private static void Flood()
        {
            RouteChooser choose = Choosers();
            GameObject gate = k.Gate("minhocao", k.Mouth(1), 1f, N.C(0xf07a22), N.C(0xf6f2ea));
            // cones e cavaletes na boca do elevado: somem junto com o portão
            List<Vector3> up = c.detourCorridors[1].points;
            Paint b = k.New();
            Vector3 f = K.Flat(up[4] - up[3]), r = N.Right(f);
            for (int i = -2; i <= 2; i++) b.Piece(i % 2 == 0 ? "Cavalete" : "Cone", up[4] + r * i * 2.6f, Quaternion.LookRotation(-f), i % 2 == 0 ? 1.3f : 1.5f);
            k.Loose(b, "Cones", Vector3.zero, Quaternion.identity, gate.transform);

            GameObject go = c.PlaceEmpty("Torrent", AvenueIn, Quaternion.identity, k.root);
            Torrent t = go.AddComponent<Torrent>();
            int from = c.NodeNear(AvenueIn), to = c.NodeNear(AvenueOut);
            List<Vector3> path = new List<Vector3>();
            for (int i = from; i <= to; i++) path.Add(c.NodePos(i));
            t.path = path.ToArray(); t.water = FloodSheet().transform; t.lowY = 0.4f; t.highY = 2.7f; t.riseSeconds = 6f; t.halfWidth = k.edge;
            t.flow = 19f; t.grab = 1.3f; t.swirl = 4.5f; t.floatSpeed = 6f; t.sideLane = 0.6f;
            string[] what = { "Carro_A", "Cone", "Onibus_A", "Taxi", "Cavalete", "Carro_B", "Orelhao", "Carro_C", "Cone", "Carro_A" };
            t.floats = new Transform[what.Length]; t.sizes = new Vector3[what.Length]; t.weights = new float[what.Length];
            List<GameObject> blink = new List<GameObject>();
            for (int i = 0; i < what.Length; i++)
            {
                GameObject one = k.kitLoose(what[i], path[path.Count / 2], Quaternion.identity, go.transform, "Float_" + i);
                Bounds e = one.GetComponent<MeshFilter>().sharedMesh.bounds;
                t.floats[i] = one.transform; t.sizes[i] = new Vector3(e.extents.x, e.max.y, e.extents.z);
                bool car = what[i].StartsWith("Carro") || what[i] == "Taxi", bus = what[i].StartsWith("Onibus");
                t.weights[i] = bus ? 1f : car ? 0.62f : 0.1f;
                if (!car && !bus) { one.transform.localScale = Vector3.one * 1.3f; t.sizes[i] *= 1.3f; continue; }
                Paint l = new Paint { shade = 0f }; l.glow = 1f;   // pisca-alerta: de longe se vê que é um carro à deriva
                foreach (float x in new[] { -1f, 1f }) foreach (float z in new[] { -1f, 1f }) l.Ball(new Vector3(e.center.x + x * e.extents.x * 0.8f, e.max.y * 0.46f, e.center.z + z * e.extents.z * 0.99f), new Vector3(0.24f, 0.2f, 0.14f) * (bus ? 1.7f : 1f), N.C(0xffa21f), 7, 4);
                blink.Add(k.Loose(l, "Blink_" + i, one.transform.position, Quaternion.identity, one.transform));
            }
            t.blink = blink.ToArray();
            t.splash = k.Puff("Splash", N.C(0xe6f1f1), 1.1f, 9f, 0.55f, 0f, 1.4f, 2.2f, path[0], go.transform);
            t.crash = k.Puff("Crash", N.C(0xf4fbfb), 2.2f, 9f, 0.8f, 0f, 1.4f, 2.4f, path[0], go.transform);
            foreach (ParticleSystem ps in new[] { t.splash, t.crash }) { ParticleSystem.MainModule mm = ps.main; mm.maxParticles = 110; }

            GameObject ev = c.PlaceEmpty("GrandEvent", AvenueIn, Quaternion.identity, k.root);
            GrandEvent g = ev.AddComponent<GrandEvent>();
            g.track = c.track; g.lap = 2; g.fraction = Mathf.Max(0.02f, from / (float)c.NodeCount - 0.26f);
            g.torrent = t; g.torrentAt = 2.5f; g.chooser = choose; g.routeAt = 1.5f; g.botChance = 0.85f;
            g.weatherAt = 0f; g.weatherSeconds = 3.5f; g.sun = c.sun; g.sunIntensity = 0.5f;
            g.ambient = N.C(0x9ea6b8); g.fog = N.C(0x7b8593); g.skyTop = N.C(0x46505f); g.skyMid = N.C(0x59636f); g.fogDensity = 0.0036f; g.wet = 1f;
            ParticleSystem rain = Rain(ev.transform);
            g.followCamera = rain.transform;
            g.cues = new[]
            {
                new GrandEvent.Cue { at = 0f, play = new[] { rain }, shake = 0.5f, shakeSeconds = 0.9f },
                new GrandEvent.Cue { at = 1.5f, off = new[] { gate } },
            };
        }

        /// <summary>Lâmina da enchente em grade: cada vértice sabe a altura do chão embaixo dele, e o material tira daí cor, espuma e transparência.</summary>
        private static GameObject FloodSheet()
        {
            const int nx = 66, nz = 34; const float step = 5f, x0 = -277f, z0 = 120f;
            List<Vector3> v = new List<Vector3>(); List<Vector2> uv = new List<Vector2>(); List<int> t = new List<int>();
            for (int i = 0; i <= nx; i++) for (int j = 0; j <= nz; j++)
            {
                Vector3 q = new Vector3(x0 + i * step, 1.5f, z0 + j * step); float y, off = Mathf.Abs(k.web.main.Off(q, out y, 9f));
                v.Add(new Vector3(q.x, 0f, q.z)); uv.Add(new Vector2(off < k.edge + 2f ? y : Height(q.x, q.z), 0f));
                if (i == nx || j == nz) continue;
                int a = i * (nz + 1) + j, b = a + nz + 1; foreach (int e in new[] { a, a + 1, b + 1, a, b + 1, b }) t.Add(e);
            }
            Mesh m = new Mesh(); m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateNormals(); m.bounds = new Bounds(new Vector3(-112f, 0f, 205f), new Vector3(332f, 4f, 172f));
            Material w = ToyBatcher.Mat("Assets/Generated/Maps/Materials/", "NV_saopaulo_Flood", "Gasoline/FloodWater");
            w.SetTexture("_Noise", Paint.Noise());
            w.SetColor("_Shallow", N.C(0x6d8579)); w.SetColor("_Deep", N.C(0x24454a)); w.SetColor("_SkyLow", N.C(0xa9b8c4)); w.SetColor("_SkyHigh", N.C(0x5f7184)); w.SetColor("_Foam", N.C(0xeef6f5));
            w.SetVector("_Flow", new Vector4(-0.993f, 0.12f, 6f, 0f)); w.SetFloat("_Rain", 1f);
            GameObject go = ToyBatcher.Renderer("Flood", MapAssets.SaveMesh(m, "saopaulo", "Flood"), w, k.root);
            go.isStatic = false;   // sobe durante a corrida: no lote estático o desenho ficaria preso embaixo da pista
            return go;
        }

        private static RouteChooser Choosers()
        {
            K.Chooser(c, "minhocao", c.track.branches[1].entryNode, 0f);
            return k.ChooserOf("minhocao");
        }

        private static ParticleSystem Rain(Transform parent)
        {
            GameObject go = c.PlaceEmpty("Rain", Vector3.up * 60f, Quaternion.identity, parent);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule m = ps.main;
            m.startColor = new Color(0.82f, 0.88f, 0.96f, 0.42f); m.startSize = 0.055f; m.startSpeed = 0f; m.startLifetime = 0.55f; m.maxParticles = 420;
            m.playOnAwake = false; m.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule e = ps.emission; e.rateOverTime = 720f;
            ParticleSystem.ShapeModule sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(36f, 4f, 30f);
            ParticleSystem.VelocityOverLifetimeModule v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
            v.x = new ParticleSystem.MinMaxCurve(-5f); v.y = new ParticleSystem.MinMaxCurve(-38f); v.z = new ParticleSystem.MinMaxCurve(3f);
            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch; r.lengthScale = 1f; r.velocityScale = 0.035f;
            r.sharedMaterial = ToyBatcher.Mat("Assets/Generated/Maps/Materials/", "NV_Rain", "Gasoline/Bubble");
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return ps;
        }

        // ---------- cidade ----------

        private static void Building(string name, Vector3 q, Quaternion r, float w, float d, float tall)
        {
            float lo = 99f;
            for (int i = 0; i < 4; i++) { Vector3 e = q + r * new Vector3((i & 1) == 0 ? w : -w, 0f, (i & 2) == 0 ? d : -d) * 0.5f; lo = Mathf.Min(lo, Height(e.x, e.z)); }
            float y = Mathf.Max(lo, Height(q.x, q.z) - 1f) + 0.2f;
            bool row = name.StartsWith("Sobrado");
            p.Piece(name, new Vector3(q.x, y, q.z), r, new Vector3(w / (row ? 24f : 20f), tall, d / (row ? 11f : 16f)), c.Range(0.96f, 1.08f) * (name.StartsWith("Vidro") ? 1.55f : 1.18f));
            if (y - lo > 0.3f) p.Box(new Vector3(q.x, (y + lo) * 0.5f - 0.5f, q.z), new Vector3(w * 0.99f, y - lo + 1f, d * 0.99f), r, N.C(0x8d877c));
        }

        private static readonly string[] Paulista = { "Vidro_A", "Vidro_C", "Apto_C", "Vidro_B", "Deco_C", "Vidro_A", "Vidro_C" };
        private static readonly string[] Slope = { "Apto_A", "Apto_B", "Sobrado_A", "Apto_D", "Apto_C", "Sobrado_B" };
        private static readonly string[] Downtown = { "Deco_A", "Deco_B", "Apto_A", "Deco_C", "Apto_B", "Deco_A" };
        private static readonly string[] Avenue = { "Apto_D", "Sobrado_A", "Apto_B", "Deco_B", "Sobrado_B", "Apto_A" };
        private static readonly string[] Climb = { "Sobrado_B", "Apto_D", "Sobrado_A", "Vidro_C", "Apto_C" };

        private static string[] Zone(Vector3 q)
        {
            if (q.z < -112f && q.x > -110f) return Paulista;
            if (q.x > 215f) return Slope;
            if (q.x > 95f || (q.z < 160f && q.z > 60f && q.x > 10f)) return Downtown;
            return q.z > 90f ? Avenue : Climb;
        }

        private static void City()
        {
            int turn = 0;
            // prédios colados na calçada, cada trecho com o seu tipo
            k.Row(0, c.NodeCount, 6.5f, new Vector2(18f, 24f), new Vector2(15f, 17f), i => c.NodePos(i).x < -232f, (q, r, w, d) =>
            {
                string[] z = Zone(q); string n = z[turn++ % z.Length];
                Building(n, q, r, w, n.StartsWith("Sobrado") ? 12f : d, c.Range(0.85f, 1.15f));
                if (n.StartsWith("Apto") && turn % 2 == 0) Mural(q, r, w, d);
            });
            // rente ao Minhocão: janelas na altura de quem passa
            List<Vector3> m = c.detourCorridors[1].points;
            for (int i = 6; i < m.Count - 6; i += 4)
            {
                Vector3 r = N.Right(m[i + 1] - m[i - 1]), q = m[i] + r * -18.5f;
                if (r.z > 0f) q = m[i] + r * 18.5f;
                foreach (float s in new[] { -1f, 1f })
                {
                    q = m[i] + r * s * 18.5f;
                    if (c.InsideMainRoad(new Vector3(q.x, 2f, q.z), 9f, 20f) || !k.Free(q, 9f, -4f)) continue;
                    k.Take(q, 11f); string n = Avenue[turn++ % 2 == 0 ? 0 : 5];
                    Building(n, q, Quaternion.LookRotation(r * -s), 21f, 16f, c.Range(0.8f, 1.1f)); Mural(q, Quaternion.LookRotation(r * -s), 21f, 16f);
                }
            }
            // escritórios espelhados do outro lado da Marginal
            for (int z = -250; z < 400; z += 27) { Vector3 q = new Vector3(-466f - (z / 27 & 1) * 6f, 0f, z); if (!k.Free(q, 12f, 4f)) continue; k.Take(q, 13f); Building(Paulista[(z + 270) / 27 % 7], q, N.Yaw(90f), 23f, 18f, c.Range(0.9f, 1.3f)); }
            // quarteirões atrás, simples
            Color[] walls = { N.C(0xd9cdb8), N.C(0xc9b79c), N.C(0xb9bcc0), N.C(0xe5dfd2), N.C(0xb3a596), N.C(0xcf9f7c), N.C(0x9fb0b8) };
            Color[] trims = { N.C(0xf1e9da), N.C(0x8d7b6a), N.C(0xe0c9a4), N.C(0x9a4f3c), N.C(0x6f7f8a) }, panes = { N.C(0x4b6276), N.C(0x3f5a6e), N.C(0x5f7f8f), N.C(0x4a4f63) };
            for (int x = -610; x <= 390; x += 40)
                for (int z = -380; z <= 470; z += 40)
                {
                    Vector3 q = new Vector3(x + c.Range(-5f, 5f), 0f, z + c.Range(-5f, 5f));
                    if (Mathf.Abs(q.x + 328f) < 82f || !k.Free(q, 15f, 6f) || (c.MinDistanceToRoads(q) > 130f && ((x + 610) / 40 + (z + 380) / 40) % 2 == 0)) continue;
                    k.Take(q, 14f); q.y = Height(q.x, q.z) - 3f;
                    float far = c.MinDistanceToRoads(q), h = c.Range(28f, 62f) + Mathf.Clamp(far - 60f, 0f, 100f) * 0.35f;
                    p.tex = Paint.Reboco; p.Block(q, new Vector3(c.Range(18f, 27f), h, c.Range(18f, 27f)), c.rng.Next(4) * 90f, k.Shade(k.Pick(walls), 0.08f), k.Pick(trims), k.Pick(panes), x * 31 + z, far > 60f); p.tex = 0;
                }
            // praças, estacionamentos e canteiros no que sobra entre os prédios
            string[] car = { "Carro_A", "Carro_B", "Carro_C", "Taxi" };
            for (int i = 0; i < 420; i++)
            {
                Vector3 q = new Vector3(c.Range(-250f, 330f), 0f, c.Range(-215f, 265f)); float lawn = Paint.Fbm(q.x, q.z, 46f, 3, 31f);
                if (!k.Free(q, 2.6f, 5.5f) || c.MinDistanceToRoads(q) > 42f) continue;
                bool green = lawn > 0.02f; k.Take(q, green ? 3.4f : 2.8f); q = Foot(q.x, q.z);
                if (green) p.Piece(i % 5 == 0 ? "Ipe_Rosa" : i % 7 == 0 ? "Ipe_Amarelo" : "Arvore", q, N.Yaw(i * 53f), c.Range(0.7f, 1.15f), c.Range(0.88f, 1.06f));
                else p.Piece(car[i % 4], q + Vector3.up * 0.05f, N.Yaw(i % 2 * 90f + c.Range(-4f, 4f)));
            }
            // mata da margem do rio
            for (int i = 0; i < 90; i++)
            {
                Vector3 q = new Vector3(i % 2 == 0 ? c.Range(-402f, -390f) : c.Range(-262f, -244f), 0f, c.Range(-330f, 400f));
                if (c.MinDistanceToRoads(q) < k.edge + 4f) continue;
                p.Piece(i % 5 == 0 ? "Ipe_Rosa" : i % 3 == 0 ? "Palmeira" : "Arvore", Foot(q.x, q.z) + Vector3.down * 0.3f, N.Yaw(i * 63f), c.Range(0.9f, 1.4f), c.Range(0.88f, 1.06f));
            }
        }

        /// <summary>Empena pintada, como as do Minhocão: formas grandes em poucas cores numa lateral cega.</summary>
        private static void Mural(Vector3 q, Quaternion r, float w, float d)
        {
            Color[] ink = { N.C(0xf25c54), N.C(0x2ec4b6), N.C(0xffbf3c), N.C(0x7b5ea7), N.C(0x3a86ff), N.C(0xff7bac), N.C(0xfff3dc) };
            int a = c.rng.Next(6); float s = c.Chance(0.5f) ? 1f : -1f, x = s * (w * 0.5f + 0.75f), lo = 6f, hi = 32f;
            Vector3 foot = Foot(q.x, q.z), o = r * Vector3.right * s, u = r * Vector3.forward;
            p.tex = Paint.Reboco; p.Box(foot + r * new Vector3(s * (w * 0.5f + 0.35f), (lo + hi) * 0.5f, 0f), new Vector3(0.7f, hi - lo, d * 0.94f), r, ink[a]);
            Vector3 m = foot + r * new Vector3(x, 0f, 0f);
            System.Action<float, float, float, Color, float> disc = (y, z, rad, col, lift) =>
            {
                for (int i = 0; i < 14; i++) { float e = i * Mathf.PI / 7f, g = (i + 1) * Mathf.PI / 7f; Vector3 t = m + o * lift + u * z + Vector3.up * y; p.Face(t, t + (u * Mathf.Cos(e) + Vector3.up * Mathf.Sin(e)) * rad, t + (u * Mathf.Cos(g) + Vector3.up * Mathf.Sin(g)) * rad, t, o, col, col); }
            };
            Color b = ink[(a + 2) % 7], e2 = ink[(a + 4) % 7], f = ink[(a + 1) % 7];
            for (int i = 0; i < 4; i++) p.Face(m + o * 0.02f + u * (-d * 0.45f) + Vector3.up * (lo + i * 3f), m + o * 0.02f + u * (d * 0.45f) + Vector3.up * (lo + 5f + i * 3f), m + o * 0.02f + u * (d * 0.45f) + Vector3.up * (lo + 6.6f + i * 3f), m + o * 0.02f + u * (-d * 0.45f) + Vector3.up * (lo + 1.6f + i * 3f), o, i % 2 == 0 ? b : f, i % 2 == 0 ? b : f);
            disc(24f, 0f, 5.6f, e2, 0.05f); disc(24f, 0f, 3.8f, f, 0.08f); disc(25f, 1.6f, 1.1f, N.C(0x26252c), 0.11f); disc(25f, -1.6f, 1.1f, N.C(0x26252c), 0.11f); p.tex = 0;
        }

        /// <summary>Pintura de rua: ciclovia da Paulista, faixa de ônibus da avenida, faixas de pedestre, e os pórticos de placa por cima da pista.</summary>
        private static void Painted()
        {
            System.Action<int, int, float, float, Color> strip = (from, to, x0, x1, col) =>
            {
                for (int i = from; i < to; i++) { int j = c.Wrap(i); Vector3 up = Vector3.up * 0.05f; p.Face(k.web.At(k.web.main, j, 0f, x0) + up, k.web.At(k.web.main, j, 0f, x1) + up, k.web.At(k.web.main, j, 1f, x1) + up, k.web.At(k.web.main, j, 1f, x0) + up, Vector3.up, col, col); }
            };
            int a = c.NodeNear(new Vector3(-10f, 0f, -150f)), b = c.NodeNear(new Vector3(200f, 0f, -150f));
            strip(a, b, 7f, 9f, N.C(0xa8382f));
            foreach (Vector3 q in new[] { new Vector3(20f, 0f, -150f), new Vector3(120f, 0f, -145f), new Vector3(255f, 0f, -40f), new Vector3(130f, 0f, 80f), new Vector3(-215f, 0f, -20f), new Vector3(-95f, 0f, -110f) })
            {
                int n = c.NodeNear(q); Color w = N.C(0xf1ede2);
                for (float x = -8.6f; x <= 8.7f; x += 1.75f) { Vector3 up = Vector3.up * 0.06f; p.Face(k.web.At(k.web.main, n, 0.1f, x - 0.45f) + up, k.web.At(k.web.main, n, 0.1f, x + 0.45f) + up, k.web.At(k.web.main, n, 0.8f, x + 0.45f) + up, k.web.At(k.web.main, n, 0.8f, x - 0.45f) + up, Vector3.up, w, w); }
            }
            // pórtico verde com setas: mostra a curva, sem nome de lugar. bend = para onde vai (-1 esquerda, 0 reto, 1 direita)
            System.Action<Vector3, float> sign = (q, bend) =>
            {
                int n = c.NodeNear(q); Color steel = N.C(0x5b636b), white = N.C(0xf4f1e8); Vector3 r = c.NodeRight(n), f = c.NodeFwd(n), o = c.NodePos(n);
                foreach (float s in new[] { -1f, 1f }) p.Bar(o + r * s * (k.edge + 2f) + Vector3.down, o + r * s * (k.edge + 2f) + Vector3.up * 11.6f, 0.7f, steel);
                foreach (float y in new[] { 9.2f, 11.2f }) p.Bar(o - r * (k.edge + 2f) + Vector3.up * y, o + r * (k.edge + 2f) + Vector3.up * y, 0.4f, steel);
                Vector3 m = o + Vector3.up * 10.4f - f * 0.5f; p.Box(m, new Vector3(16f, 4.2f, 0.4f), Quaternion.LookRotation(f), white); p.Box(m - f * 0.08f, new Vector3(15.4f, 3.6f, 0.4f), Quaternion.LookRotation(f), N.C(0x1d7a4a));
                System.Action<Vector3, Vector3, float> bar = (a0, b0, w) => { Vector3 e = Vector3.Cross(f, b0 - a0).normalized * w; p.Face(a0 - e, a0 + e, b0 + e, b0 - e, -f, white, white); };
                p.glow = 0.25f;
                for (int i = -1; i <= 1; i++)
                {
                    float t = i == 0 ? 0f : bend; Vector3 a1 = m - f * 0.32f + r * i * 4.8f; Vector3 low = a1 - Vector3.up * 1.4f, mid = a1 - Vector3.up * 0.1f, tip = t == 0f ? a1 + Vector3.up * 1.4f : a1 + r * t * 1.6f + Vector3.up * 0.7f, d = (tip - mid).normalized, w = Vector3.Cross(f, d);
                    bar(low, mid, 0.24f); bar(mid, tip - d * 0.6f, 0.24f); p.Face(tip - d * 0.95f + w * 0.75f, tip, tip - d * 0.95f - w * 0.75f, tip - d * 0.7f, -f, white, white);
                }
                p.glow = 0f;
            };
            sign(new Vector3(255f, 0f, -95f), 1f); sign(new Vector3(-420f, 0f, 170f), 1f); sign(new Vector3(-215f, 0f, -45f), -1f);
        }

        /// <summary>Calçada: postes, árvores, bancas, orelhões, pontos e semáforos, na ordem de uma rua de verdade.</summary>
        private static void Street()
        {
            for (int i = 2; i < c.NodeCount; i += 3)
                foreach (float s in new[] { -1f, 1f })
                {
                    Vector3 q = c.SidePoint(i, s * (k.edge + 2.9f), 0.4f), n = c.NodePos(i);
                    if (c.InsideDetour(q, 4f, 14f) || c.MinDistanceToRoads(q) < k.edge + 1.5f) continue;
                    bool bridge = n.x < -232f && n.x > -404f, masp = Mathf.Abs(n.x - 70f) < 24f && n.z < -100f;
                    Quaternion r = Quaternion.LookRotation(c.NodeRight(i) * -s);
                    if (i % 6 == 2) { if (!masp) p.Piece("Poste", bridge ? c.SidePoint(i, s * (k.edge + 0.3f), 0.4f) : q, r); continue; }
                    if (bridge || masp) continue;
                    int j = i / 3 + (s > 0f ? 5 : 0); string[] zone = Zone(n);
                    if (j % 16 == 3) p.Piece("Banca", q, r);
                    else if (j % 16 == 9) p.Piece("Orelhao", q, r, 1.15f);
                    else if (j % 16 == 13) p.Piece("Ponto", q, r);
                    else p.Piece(zone == Paulista || j % 7 == 0 ? "Ipe_Amarelo" : j % 5 == 0 ? "Ipe_Rosa" : "Arvore", q, N.Yaw(i * 53f), c.Range(0.85f, 1.1f), c.Range(0.9f, 1.05f));
                }
            foreach (Vector3 q in new[] { new Vector3(-60f, 0f, -150f), new Vector3(215f, 0f, -150f), new Vector3(255f, 0f, 10f), new Vector3(130f, 0f, 95f) })
            {
                int n = c.NodeNear(q);
                p.Piece("Semaforo", c.SidePoint(n, k.edge + 1.2f, 0.3f), Quaternion.LookRotation(-c.NodeRight(n)), 1.35f);
            }
        }

        public static string Generate() { MapAssets.ClearCache(); return MapBuilder.Build(Create()); }
    }
}
