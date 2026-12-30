using System.Collections.Generic;
using UnityEngine;
using Gasoline.Kaiju;
using Gasoline.Proposals;
using Gasoline.Track;
using K = Gasoline.EditorTools.ProposalKit;
using N = Gasoline.EditorTools.NovosKit;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// RIVIERA (protótipo). Uma volta pela costa: calçadão da praia, contorna o porto, sobe a vila em zigue-zague, corre a
    /// estrada do penhasco, atravessa o túnel do cabo, desce até o farol, cruza a enseada na ponte de pedra e volta à praia.
    /// No fim da volta 1 um iate gigante perde o rumo e entala na boca do porto: o convés vira rampa por cima dele.
    /// Traçado: ArtSource/NovosMapas/tracks5.py. Peças: ArtSource/NovosMapas/riviera.py.
    /// </summary>
    public static class BlueprintRiviera
    {
        // rota do iate, no plano z = 0: pé da rampa, dobra do convés, ponta, pouso
        private static readonly Vector3 Fork = new Vector3(-84f, 3f, 0f), Foot = new Vector3(-44f, 3f, 0f), Bend = new Vector3(14f, 8.86f, 0f), Lip = new Vector3(34.6f, 11.4f, 0f), Land = new Vector3(104f, 3f, 0f), Merge = new Vector3(150f, 3f, 0f);
        private static NovosKit k;
        private static Paint p;
        private static MapBuildContext c;
        private static int _t0, _t1;
        private static readonly List<Vector3> _ground = new List<Vector3>(), _tunnel = new List<Vector3>();

        public static MapBlueprint Create()
        {
            MapBlueprint bp = new MapBlueprint();
            bp.trackId = "riviera"; bp.displayName = "Riviera"; bp.sceneName = "GS_Map_11_Riviera";
            bp.signatureEvent = "O iate entala no porto e vira rampa";
            bp.description = "Do calçadão ao penhasco e de volta pela enseada. Fique de olho no iate: ele vai abrir um atalho.";
            bp.controlPoints = NovosTrackData.Riviera;
            bp.laps = 2; bp.gridSize = 6; bp.roadWidth = 18f; bp.nodeSpacing = 6f;
            bp.shoulderWidth = 2f; bp.shoulderDrop = 0.05f; bp.wallHeight = 2.6f; bp.checkpointCount = 20; bp.randomSeed = 1955;
            bp.shoulderColor = N.C(0xd9c9a6); bp.wallColor = N.C(0xf3ead6);
            bp.groundSize = 2400f; bp.groundY = -6f;
            bp.sunEuler = new Vector3(27f, 56f, 0f); bp.sunColor = N.C(0xffd9a0); bp.sunIntensity = 1.12f;
            bp.ambientColor = N.C(0xbdb4c2); bp.fogColor = N.C(0xf6dcbc); bp.fogDensity = 0.0013f;
            bp.checkpointSkips.Add(new SegmentRange(K.TNear(bp, Fork), K.TNear(bp, Merge)));
            bp.boostPads.Add(K.TNear(bp, new Vector3(-40f, 35f, 213f)));
            bp.boostPads.Add(K.TNear(bp, new Vector3(-215f, 11f, -100f)));
            bp.dressSet = Dress;
            bp.buildEvents = N.Combat;
            return bp;
        }

        // ---------- terreno ----------

        private static bool OnBridge(Vector3 n) { return n.x > -250f && n.x < -196f && n.z < -22f && n.z > -134f; }

        /// <summary>Metros para dentro da terra (negativo = mar).</summary>
        private static float Shore(float x, float z)
        {
            float w = Mathf.Sin(x * 0.05f) * 2f + Mathf.Sin(z * 0.06f) * 2f;
            float north = z + (x < -62f ? 31f : 15f), west = Mathf.Min(Mathf.Min(-316f - x, x + 445f), z + 218f) + w, cape = Mathf.Min(Mathf.Min(-194f - x, x + 445f), Mathf.Min(z + 206f, -132f - z)) + w;
            float land = Mathf.Max(north, Mathf.Max(west, cape));
            return Mathf.Min(land, -Mathf.Min(Mathf.Min(x + 31f, 61f - x), 74f - z));
        }

        private static float Height(float x, float z)
        {
            float d, h = N.Near(_ground, x, z, out d) - 0.9f;
            // a serra sobe atrás da estrada do penhasco e a oeste do cabo
            h += Mathf.Max(0f, Mathf.Min(z - 236f, d - 21f)) * 0.62f + Mathf.Max(0f, Mathf.Min(x - 300f, d - 21f)) * 0.55f + Mathf.Max(0f, Mathf.Min(-372f - x, d - 21f)) * 0.25f * Mathf.Clamp01((z + 40f) / 80f);
            h += (Paint.Fbm(x, z, 60f, 5, 7f) * 0.62f + 0.05f) * Mathf.Clamp(d - 16f, 0f, 50f) * 0.36f;
            float s = Shore(x, z);
            bool beach = x < -62f && x > -262f && z > -60f && z < 0f;
            if (beach) return Mathf.Lerp(-3f, h, Mathf.SmoothStep(0f, 1f, (s + 4f) / 22f));
            return Mathf.Lerp(-7f, h, Mathf.SmoothStep(0f, 1f, s / 9f));
        }

        private static float Tun(float x, float z)
        {
            float d = 9999f;
            foreach (Vector3 n in _tunnel) d = Mathf.Min(d, (n.x - x) * (n.x - x) + (n.z - z) * (n.z - z));
            return Mathf.Sqrt(d);
        }

        private static float Hill(float x, float z)
        {
            float h = Height(x, z), d = Tun(x, z);
            if (d > 62f || Shore(x, z) < 9f) return h;
            float near; float road = N.Near(_ground, x, z, out near);
            if (d < 22f || near < 22f) return h;
            return Mathf.Max(h, Mathf.Lerp(road + 15f, h, Mathf.SmoothStep(0f, 1f, (d - 26f) / 36f)));
        }

        private static Vector3 At(float x, float z) { return new Vector3(x, Height(x, z), z); }

        private static void Terrain()
        {
            Color grass = N.C(0x587f3a), dry = N.C(0x7f8745), rock = N.C(0xb39a72), rock2 = N.C(0x957c5b), sand = N.C(0xd9c28c), pave = N.C(0xb7a481);
            k.Land(-520f, -250f, 112, 88, 8f, Hill, (q, up) =>
            {
                float n = Mathf.Clamp01(0.5f + Paint.Fbm(q.x, q.z, 48f, 4, 3f) * 1.3f);
                Color g = Color.Lerp(grass, dry, n);
                bool town = q.x > -205f && q.x < 300f && q.z < 262f && q.z > -20f;
                if (town) g = Color.Lerp(g, pave, Mathf.Clamp01(1.4f - Mathf.Abs(q.y - 14f) * 0.03f) * 0.75f);
                g = Color.Lerp(g, Color.Lerp(rock, rock2, Mathf.Clamp01(0.5f + Paint.Fbm(q.x + q.z, q.y * 4f, 26f, 3) * 1.4f)), Mathf.Clamp01((0.90f - up) * 7f));
                return q.x < -58f && q.x > -270f && q.z < -8f && q.z > -70f ? sand : g;
            }, (q, top) => top < -5.5f, (q, up) => q.x < -58f && q.x > -270f && q.z < -8f && q.z > -70f ? Paint.Areia : up < 0.86f ? Paint.Rocha : q.x > -205f && q.x < 300f && q.z < 262f && q.z > -20f && q.y < 22f ? Paint.Calcada : Paint.Grama);
        }

        // ---------- montagem ----------

        private static void Dress(MapBuildContext ctx)
        {
            c = ctx; k = new NovosKit(ctx, 0f, 0.2f, "RivieraKit", "RV"); p = k.p; Paint.Rich(k.mat, 0.9f, 0.8f, 0.2f).SetColor("_Warm", new Color(1f, 0.62f, 0.28f) * 0.55f); k.skirtTex = Paint.Cantaria; k.depth = 0.4f; k.roadGloss = 0.2f; k.roadDust = new Color(0.80f, 0.72f, 0.55f, 0.40f);
            k.Env(N.C(0xffe9c8), N.C(0x8a7a78));
            K.HideGantry(ctx);
            k.Sky("Gasoline/IslandSky", N.C(0x3f7fc4), N.C(0xa9cbe0), ctx.blueprint.fogColor);
            k.HideGround();
            Sea();
            _ground.Clear(); _tunnel.Clear();
            foreach (Vector3 n in ctx.points) if (!OnBridge(n)) _ground.Add(n);
            _t0 = ctx.NodeNear(new Vector3(-262f, 0f, 215f)); _t1 = ctx.NodeNear(new Vector3(-345f, 0f, 128f));
            for (int i = _t0; i <= _t1; i++) _tunnel.Add(ctx.NodePos(i));
            // píer: a pista segue reto pelo cais até onde a popa do iate encosta
            List<Vector3> a = new List<Vector3>(), t = new List<Vector3>();
            for (float x = Fork.x; x <= Foot.x + 0.1f; x += 5f) { a.Add(new Vector3(x, 3f, 0f)); t.Add(Vector3.right); }
            k.web.Add("pier", a, t, 8.8f);
            Terrain(); Quay(); k.Noses(N.C(0xd9402f), N.C(0xf8f4ea));
            k.SkirtAll(q => q.y - 2.2f, 0f, N.C(0xe6d6b4), N.C(0xbfa981), 0f, true);
            Tunnel(); StoneBridge();
            k.Start(N.C(0xf3ead6), N.C(0xfbf7ee), N.C(0x26252c), Paint.Reboco);
            Yacht(); Boats(); Village(); Beach(); Lemons(); Cape(); Street(); Trees(); Beams();
            k.Finish(); NovosLight.Lens(k, new Color(1f, 0.74f, 0.40f), 1.15f, 0.62f, 1.1f); NovosLight.Grade(k, 6f, 9f, 13f, 0.94f);
        }

        /// <summary>Cais de pedra: contorno do porto e do calçadão a leste, com piso até a pista e parede até a água.</summary>
        private static void Quay()
        {
            Color top = N.C(0xe2d3ae), top2 = N.C(0xd2c096), wall = N.C(0xcdb88e), low = N.C(0x8d8264);
            p.tex = Paint.Cantaria;
            Vector2[] e = { new Vector2(-62f, -15f), new Vector2(-31f, -15f), new Vector2(-31f, 74f), new Vector2(61f, 74f), new Vector2(61f, -15f), new Vector2(345f, -15f) };
            Vector2[] land = { new Vector2(0f, 1f), new Vector2(-1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 0f), new Vector2(0f, 1f) };
            for (int i = 0; i < 5; i++)
            {
                Vector2 a = e[i], b = e[i + 1]; int n = Mathf.CeilToInt((b - a).magnitude / 6f);
                Vector3 o = new Vector3(land[i].x, 0f, land[i].y);
                for (int j = 0; j < n; j++)
                {
                    Vector2 u2 = Vector2.Lerp(a, b, j / (float)n), v2 = Vector2.Lerp(a, b, (j + 1f) / n);
                    Vector3 u = new Vector3(u2.x, 2.6f, u2.y), v = new Vector3(v2.x, 2.6f, v2.y);
                    p.Face(u, v, v + o * 13f, u + o * 13f, Vector3.up, j % 2 == 0 ? top : top2, j % 2 == 0 ? top : top2);
                    p.Face(u, v, v + Vector3.down * 5f, u + Vector3.down * 5f, -o, wall, low);
                    bool road = k.web.ToMain(u) < 3.6f || k.web.ToMain(v) < 3.6f || k.web.ToSide(u) < 3.6f || k.web.ToSide(v) < 3.6f;   // na curva a mureta da pista já é a beira
                    if (!road) p.Bar(u + Vector3.up * 0.25f, v + Vector3.up * 0.25f, 0.8f, N.C(0xf2e8cf));
                    if (j % 3 == 1 && !road && k.web.ToMain(u + o * 1.6f) > 3.6f) p.Cone(u + o * 1.6f, 0.45f, 0.6f, 1f, 8, N.C(0x3a4048));
                }
            }
            p.tex = 0;
        }

        private static void Tunnel()
        {
            Color stone = N.C(0xe0cfa8), dark = N.C(0x8f7f68), grass = N.C(0x587f3a), lampc = N.C(0xffd98a);
            p.tex = Paint.Cantaria; k.Tunnel(_t0, _t1, k.edge + 0.6f, 9.5f, true, 6, dark, stone, lampc, 0.8f); p.tex = Paint.Grama;
            for (int i = _t0; i < _t1; i++)   // teto de mato por cima da casca
            {
                Vector3 h = Vector3.up * 13.4f, a = c.NodePos(i) + h, b = c.NodePos(i + 1) + h, ra = c.NodeRight(i), rb = c.NodeRight(i + 1);
                foreach (float s in new[] { -1f, 1f }) p.Face(a, b, b + rb * s * 28f + Vector3.down * 2f, a + ra * s * 28f + Vector3.down * 2f, Vector3.up, grass, k.Shade(grass, 0.05f));
            }
            p.tex = Paint.Cantaria;
            foreach (int e in new[] { _t0, _t1 })   // portais em cantaria
            {
                Vector3 o = c.NodePos(e), r = c.NodeRight(e), f = c.NodeFwd(e) * (e == _t0 ? -1f : 1f); const int n = 14;
                System.Func<int, float, Vector3> arc = (i, g) => { float a = Mathf.PI * i / n; return o + f * 0.6f + r * Mathf.Cos(a) * (k.edge + 0.6f + g) + Vector3.up * (Mathf.Pow(Mathf.Max(0f, Mathf.Sin(a)), 0.7f) * (9.5f + g * 0.55f) - 0.6f); };
                for (int i = 0; i < n; i++)
                {
                    p.Face(arc(i, 0f), arc(i + 1, 0f), arc(i + 1, 2.4f), arc(i, 2.4f), f, i % 2 == 0 ? N.C(0xf0e3c2) : N.C(0xd6c398), i % 2 == 0 ? N.C(0xf0e3c2) : N.C(0xd6c398));
                    p.Face(arc(i, 2.4f), arc(i + 1, 2.4f), arc(i + 1, 19f), arc(i, 19f), f, N.C(0xc9b48c), N.C(0xb8a37c));
                }
            }
            p.tex = 0;
        }

        /// <summary>Ponte da enseada: arcos de pedra até a água.</summary>
        private static void StoneBridge()
        {
            Color a = N.C(0xe3d2ab), b = N.C(0xcdb98f), under = N.C(0xa8946f); p.tex = Paint.Cantaria;
            int from = c.NodeNear(new Vector3(-215f, 0f, -134f)), to = c.NodeNear(new Vector3(-215f, 0f, -26f)); const int bay = 4;
            for (int i = from; i + bay <= to; i += bay)
            {
                foreach (int e in new[] { i, i + bay })
                {
                    if (e == i + bay && i + 2 * bay <= to) continue;
                    Vector3 q = c.NodePos(e); float h = q.y - 0.6f + 5f;
                    p.Box(new Vector3(q.x, q.y - 0.6f - h * 0.5f, q.z), new Vector3(k.edge * 2f + 1.6f, h, 4.4f), c.NodeRot(e), b);
                    p.Box(new Vector3(q.x, 0.4f, q.z), new Vector3(k.edge * 2f + 4f, 3f, 7f), c.NodeRot(e), under);
                }
                const int n = 10;
                for (int j = 0; j < n; j++)
                {
                    float u = j / (float)n, v = (j + 1f) / n; int iu = i + Mathf.Min(bay - 1, (int)(u * bay)), iv = i + Mathf.Min(bay - 1, (int)(v * bay));
                    Vector3 pu = Vector3.Lerp(c.NodePos(iu), c.NodePos(iu + 1), u * bay - (iu - i)), pv = Vector3.Lerp(c.NodePos(iv), c.NodePos(iv + 1), v * bay - (iv - i));
                    float spring = 2f, rise = Mathf.Max(2f, (pu.y + pv.y) * 0.5f - 2.2f - spring), hu = spring + rise * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(u * 2f - 1f, 2f))), hv = spring + rise * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(v * 2f - 1f, 2f)));
                    foreach (float s in new[] { -1f, 1f })
                    {
                        Vector3 r = c.NodeRight(i) * s * (k.edge + 0.5f), tu = pu + r + Vector3.down * 0.2f, tv = pv + r + Vector3.down * 0.2f;
                        p.Face(tu, tv, new Vector3(tv.x, hv, tv.z), new Vector3(tu.x, hu, tu.z), r, a, b);
                    }
                    Vector3 w = c.NodeRight(i) * (k.edge + 0.5f);
                    p.Face(new Vector3(pu.x, hu, pu.z) - w, new Vector3(pv.x, hv, pv.z) - w, new Vector3(pv.x, hv, pv.z) + w, new Vector3(pu.x, hu, pu.z) + w, Vector3.down, under, under);
                }
            }
            p.tex = 0;
        }

        // ---------- o iate ----------

        private static void Yacht()
        {
            // parado, o convés vai do pé (cais oeste, y 3) até a ponta (cais leste, y 11)
            Vector3 rest = new Vector3(1.4f, 1.55f, 0f);
            GameObject ship = k.kitLoose("Iate", new Vector3(-70f, 0.6f, -235f), N.Yaw(38f));
            // rocha onde a proa sobe
            p.tex = Paint.Rocha; for (int i = 0; i < 9; i++) p.Rock(new Vector3(40f + i % 3 * 6f, 0.2f, -8f + i / 3 * 8f), new Vector3(5f, 3.4f + i % 2, 4.6f), k.Shade(N.C(0xb79d78), 0.12f), i * 3.7f, 0.4f, 9, 6, N.Yaw(i * 50f)); p.tex = 0;

            Transform holder = c.PlaceEmpty("YachtRoute", Vector3.zero, Quaternion.identity, c.trackRoot).transform;
            // altura real do convés com o iate já entalado: a passarela encosta nele
            Vector3 was = ship.transform.position; Quaternion wasTo = ship.transform.rotation;
            ship.transform.SetPositionAndRotation(rest, Quaternion.Euler(-5.77f, 90f, 0f));
            List<MeshCollider> probe = new List<MeshCollider>(); foreach (MeshFilter mf in ship.GetComponentsInChildren<MeshFilter>()) { MeshCollider mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; probe.Add(mc); }
            Physics.SyncTransforms();
            System.Func<float, float> deck = x => { float y = 0f; foreach (float z in new[] { -4.6f, -2.2f, 0.4f, 1.1f, 2.7f, 5f }) { Ray ray = new Ray(new Vector3(x, 3f + (x + 44f) * 0.101f + 2.2f, z), Vector3.down); foreach (MeshCollider mc in probe) { RaycastHit h; if (mc.Raycast(ray, out h, 2.6f)) y = Mathf.Max(y, h.point.y); } } return y; };
            bool back = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true;   // o convés é uma folha só: pode estar virado para baixo
            string log = ""; for (float x = -52f; x < 36f; x += 2f) log += " " + x.ToString("0") + ":" + deck(x).ToString("0.00");
            float board = Foot.x; while (board < -20f && deck(board) < 3.05f) board += 0.25f;
            // perfil único do chão, de 2 em 2 m: sai do píer com curva suave (sem quina), passa 6 cm acima do convés de verdade e
            // chega à ponta. O colisor e a madeira desenhada usam a mesma linha, então o carro nunca entra no piso.
            float first = Fork.x; while (first < board - 3f && Mathf.Min(k.web.ToMain(new Vector3(first, 3f, 8.7f)), k.web.ToMain(new Vector3(first, 3f, -8.7f))) < 1.2f) first += 0.5f;   // só depois de a pista principal se afastar
            float join = Mathf.Max(board + 11f, first + 14f); const float gap = 0.06f;
            List<Vector3> line = new List<Vector3>(); List<float> wide = new List<float>();
            float joinY = deck(join) + gap, slope = (Lip.y - joinY) / (Lip.x - join);
            for (float x = first; x < Lip.x + 0.1f; x += 2f)
            {
                float u = Mathf.Clamp01((x - first) / (join - first)), y;
                if (x < join) { float rise = joinY - 3f, len = join - first, u2 = u * u, u3 = u2 * u; y = 3f + (3f * u2 - 2f * u3) * rise + (u3 - u2) * slope * len; }   // Hermite: plano na saída, inclinação do convés na chegada
                else y = Mathf.Lerp(joinY, Lip.y, (x - join) / (Lip.x - join));
                line.Add(new Vector3(x, Mathf.Max(y, x > board - 1f ? deck(x) + gap : 3.02f), 0f)); wide.Add(Mathf.Lerp(8.7f, 6.4f, Mathf.SmoothStep(0f, 1f, (x - first) / 14f)));
            }
            line[line.Count - 1] = new Vector3(Lip.x, Mathf.Max(Lip.y, line[line.Count - 1].y), 0f);
            for (int e = 0; e < 3; e++) for (int i = 1; i < line.Count - 1; i++) line[i] = new Vector3(line[i].x, Mathf.Max(line[i].y, (line[i - 1].y + line[i].y * 2f + line[i + 1].y) * 0.25f), 0f);   // só levanta: alisa sem furar o convés
            Debug.Log("[Novos] convés do iate" + log + "; popa em " + board + "; rampa de " + first + " a " + join);
            Physics.queriesHitBackfaces = back;
            foreach (MeshCollider mc in probe) Object.DestroyImmediate(mc);
            ship.transform.SetPositionAndRotation(was, wasTo);
            Mesh m = new Mesh(); List<Vector3> v = new List<Vector3>(); List<int> t = new List<int>();
            line.Insert(0, new Vector3(first - 0.6f, 2.98f, 0f)); wide.Insert(0, 8.7f);
            for (int i = 0; i < line.Count; i++)
            {
                v.Add(line[i] + Vector3.back * wide[i]); v.Add(line[i] + Vector3.forward * wide[i]);
                if (i > 0) { int a = i * 2 - 2; foreach (int x in new[] { a, a + 1, a + 3, a, a + 3, a + 2 }) t.Add(x); }
            }
            m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            GameObject solid = c.PlaceEmpty("Deck", Vector3.zero, Quaternion.identity, holder);
            solid.AddComponent<MeshCollider>().sharedMesh = MapAssets.SaveMesh(m, "riviera", "YachtDeck");
            foreach (float s in new[] { -1f, 1f }) for (int i = 3; i < line.Count; i += 2) Wall(line[i - 2] + Vector3.forward * s * wide[i - 2], line[i] + Vector3.forward * s * wide[i], holder);
            // passarela: tábuas sobre a mesma linha, 2 cm abaixo do colisor, com saia e guarda-corpo
            Paint b = k.New(); Vector3 side = Vector3.forward; int last = 0; while (last < line.Count - 1 && line[last].x < join + 3f) last++;
            for (int i = 1; i <= last; i++)
                for (int e = 0; e < 2; e++)
                {
                    if (line[i].y < 3.07f) continue;   // rente ao píer o próprio asfalto é o piso
                    Vector3 q0 = Vector3.Lerp(line[i - 1], line[i], e * 0.5f), q1 = Vector3.Lerp(line[i - 1], line[i], e * 0.5f + 0.48f); float w0 = wide[i] - 0.5f; q0.y -= 0.02f; q1.y -= 0.02f;
                    Color wood = k.Shade(N.C(0xb98350), 0.12f); b.tex = Paint.Tabua; b.Face(q0 - side * w0, q0 + side * w0, q1 + side * w0, q1 - side * w0, Vector3.up, wood, wood); b.tex = 0;
                }
            foreach (float s in new[] { -1f, 1f })
                for (int i = 1; i <= last; i++)
                {
                    Vector3 u0 = line[i - 1] + side * s * (wide[i - 1] - 0.4f), u1 = line[i] + side * s * (wide[i] - 0.4f);
                    b.tex = Paint.Tabua; b.Face(u0, u1, new Vector3(u1.x, 2.4f, u1.z), new Vector3(u0.x, 2.4f, u0.z), side * s, N.C(0x8d6238), N.C(0x8d6238)); b.Bar(u0, u1, 0.6f, N.C(0x9a6c3e)); b.tex = 0;
                    b.Bar(u0 + Vector3.up * 1.05f, u1 + Vector3.up * 1.05f, 0.2f, N.C(0xf8f4ea)); if (i % 2 == 0) b.Bar(u0, u0 + Vector3.up * 1.1f, 0.18f, N.C(0xf8f4ea));
                }
            System.Func<float, Vector3> on = x => { int i = 1; while (i < line.Count - 1 && line[i].x < x) i++; return Vector3.Lerp(line[i - 1], line[i], (x - line[i - 1].x) / (line[i].x - line[i - 1].x)) + Vector3.up * 0.01f; };
            foreach (float x in new[] { -36f, -20f, -4f, 12f })
                foreach (float s in new[] { -1f, 1f }) for (int i = 0; i < 3; i++)
                { float z0 = i * 1.2f, z1 = z0 + 1.2f; Vector3 o0 = side * s * z0, o1 = side * s * z1; float d0 = 2.4f - z0 * 1.1f, d1 = 2.4f - z1 * 1.1f; b.Face(on(x + d0) + o0, on(x + d1) + o1, on(x + d1 + 1.1f) + o1, on(x + d0 + 1.1f) + o0, Vector3.up, N.C(0xffc62e), N.C(0xffc62e)); }
            k.Loose(b, "Planks", Vector3.zero, Quaternion.identity, holder);

            GameObject go = c.PlaceEmpty("Jump_iate", Lip + new Vector3(-3f, 3f, 0f), N.Yaw(90f), holder);
            go.AddComponent<BoxCollider>().size = new Vector3(13f, 6f, 3f);
            ToonJump jump = go.AddComponent<ToonJump>();
            jump.takeoff = k.Puff("Takeoff", N.C(0xf4fcff), 1.6f, 12f, 0.7f, 0f, 2.5f, 1.2f, Lip, holder); BlueprintAtlantida.Burst(jump.takeoff, 22);
            jump.landed = k.Puff("Landed", N.C(0xeedcb6), 2.6f, 17f, 0.9f, 0f, 2f, 1.6f, Land, holder); BlueprintAtlantida.Burst(jump.landed, 38);
            jump.landing = c.PlaceEmpty("Landing", Land + Vector3.forward * 0.8f, N.Yaw(90f), holder).transform;

            TrackBranch br = new TrackBranch { routeId = "iate", alternate = true, entryNode = K.Nearest(c.points, Fork), exitNode = K.Nearest(c.points, Merge) };
            List<TrackNode> nodes = new List<TrackNode>();
            Vector3[] all = { Fork, Foot, Bend, Lip, Land, Merge };
            for (int i = 0; i < all.Length - 1; i++)
            {
                int n = Mathf.Max(1, Mathf.RoundToInt(Vector3.Distance(all[i], all[i + 1]) / (i == 3 ? 12f : 6f)));
                for (int j = i == 0 ? 0 : 1; j <= n; j++) nodes.Add(new TrackNode(Vector3.Lerp(all[i], all[i + 1], j / (float)n), Vector3.right, 12f));
            }
            br.nodes = nodes.ToArray(); k.Free(br);
            K.Chooser(c, "iate", br.entryNode, 0f);
            GameObject gate = k.Gate("iate", k.Mouth(0), 1f, N.C(0xd9402f), N.C(0xf8f4ea));

            GameObject ev = c.PlaceEmpty("GrandEvent", new Vector3(10f, 0f, 0f), Quaternion.identity, k.root);
            ParticleSystem foam = k.Puff("Foam", N.C(0xf4fcff), 2.6f, 20f, 1.5f, 0f, 12f, 2f, new Vector3(30f, 1f, -4f), ev.transform); BlueprintAtlantida.Burst(foam, 60);
            ParticleSystem dust = k.Puff("Crash", N.C(0xe0cfa8), 2f, 15f, 1.3f, 0f, 7f, 2f, new Vector3(-36f, 3f, 0f), ev.transform); BlueprintAtlantida.Burst(dust, 40);
            GrandEvent g = ev.AddComponent<GrandEvent>();
            g.track = c.track; g.lap = 1; g.fraction = c.NodeNear(new Vector3(-230f, 0f, -160f)) / (float)c.NodeCount;
            const float hit = 5.2f;
            g.actors = new[]
            {
                new GrandEvent.Actor
                {
                    what = ship.transform, bob = 0.5f, bobSpeed = 0.8f, at = new[] { 0f, 2.6f, hit, hit + 0.9f, hit + 1.8f },
                    pos = new[] { new Vector3(-70f, 0.6f, -235f), new Vector3(-26f, 0.8f, -105f), rest + new Vector3(-3f, -0.6f, -9f), rest + new Vector3(0.6f, 1.5f, 0.4f), rest },
                    euler = new[] { new Vector3(0f, 38f, 0f), new Vector3(-1f, 62f, 9f), new Vector3(-3f, 88f, -6f), new Vector3(-7.4f, 91f, 3f), new Vector3(-5.77f, 90f, 0f) },
                    ease = new[] { 1.5f, 1f, 0.6f, -1f }
                }
            };
            g.waveAt = hit; g.waveCenter = new Vector3(8f, 3f, 0f); g.waveReach = 90f; g.waveSpeed = 48f; g.wavePush = 9f; g.waveLift = 4f;
            g.chooser = k.ChooserOf("iate"); g.routeAt = hit; g.botChance = 0.6f;
            g.cues = new[] { new GrandEvent.Cue { at = hit, on = new[] { holder.gameObject }, off = new[] { gate }, play = new[] { foam, dust }, shake = 1f, shakeSeconds = 1.1f, shakeReach = 260f } };
            holder.gameObject.SetActive(false);
        }

        private static void Wall(Vector3 a, Vector3 b, Transform parent)
        {
            K.Wall(c, "Side", a, b, 3f, c.wallMaterial, parent);
            parent.GetChild(parent.childCount - 1).GetComponent<Renderer>().enabled = false;
        }

        // ---------- água e praia ----------

        /// <summary>Mar em grade: cada ponto sabe a que distância está da terra (cor do raso e espuma da beira).</summary>
        private static void Sea()
        {
            Material m = ToyBatcher.Mat("Assets/Generated/Maps/Materials/", "NV_riviera_Coast", "Gasoline/CoastSea"); m.SetTexture("_Noise", Paint.Noise());
            const float x0 = -560f, z0 = -330f, step = 11f; const int nx = 86, nz = 48;
            List<Vector3> v = new List<Vector3>(); List<Color32> col = new List<Color32>(); List<int> t = new List<int>();
            for (int j = 0; j <= nz; j++) for (int i = 0; i <= nx; i++) { float x = x0 + i * step, z = z0 + j * step; v.Add(new Vector3(x, 0f, z)); col.Add(new Color(Mathf.Clamp01((9f - Shore(x, z)) / 80f), 0f, 0f)); }
            for (int j = 0; j < nz; j++) for (int i = 0; i < nx; i++)
            {
                int a = j * (nx + 1) + i; Vector3 q = v[a]; bool dry = true;
                foreach (int e in new[] { 0, 1, nx + 1, nx + 2 }) dry &= Shore(v[a + e].x, v[a + e].z) > 14f;
                if (!dry) foreach (int e in new[] { a, a + nx + 1, a + nx + 2, a, a + nx + 2, a + 1 }) t.Add(e);
            }
            float x1 = x0 + nx * step, z1 = z0 + nz * step; const float far = 1500f;   // moldura até o horizonte
            System.Action<float, float, float, float> rim = (ax, az, bx, bz) => { int a = v.Count; v.Add(new Vector3(ax, 0f, az)); v.Add(new Vector3(ax, 0f, bz)); v.Add(new Vector3(bx, 0f, bz)); v.Add(new Vector3(bx, 0f, az)); for (int i = 0; i < 4; i++) col.Add(Color.red); foreach (int e in new[] { 0, 1, 2, 0, 2, 3 }) t.Add(a + e); };
            rim(-far, -far, far, z0); rim(-far, z0, x0, far); rim(x1, z0, far, far); rim(x0, z1, x1, far);
            Mesh s = new Mesh(); s.SetVertices(v); s.SetColors(col); s.SetTriangles(t, 0); s.RecalculateNormals(); s.RecalculateBounds();
            ToyBatcher.Renderer("Sea", MapAssets.SaveMesh(s, "riviera", "Coast"), m, k.root);
        }

        /// <summary>Fachos de sol entre as casas, na saída do túnel e por cima do calçadão.</summary>
        private static void Beams()
        {
            Vector3 sun = -(Quaternion.Euler(c.blueprint.sunEuler) * Vector3.forward); List<NovosLight.Beam> all = new List<NovosLight.Beam>();
            for (int i = 6; i < c.NodeCount; i += 9)
            {
                if (OnBridge(c.NodePos(i)) || (i > _t0 - 1 && i < _t1 + 1)) continue;
                for (int j = 0; j < 2; j++) { Vector3 q = c.SidePoint(i, (j == 0 ? -1f : 1f) * c.Range(5f, 13f)); all.Add(new NovosLight.Beam { foot = q - sun * 3f, axis = sun, length = c.Range(30f, 44f), width = c.Range(2.2f, 4.6f), phase = i * 1.7f + j }); }
            }
            foreach (int e in new[] { _t0 - 1, _t1 + 1 }) for (int j = -1; j <= 1; j++) all.Add(new NovosLight.Beam { foot = c.SidePoint(e, j * 5f) - sun * 2f, axis = sun, length = 36f, width = 3.4f, phase = e + j });
            NovosLight.Beams(k, all, new Color(1f, 0.78f, 0.46f), 0.55f, 0.35f, 230f);
        }

        private static void Boats()
        {
            string[] kind = { "Barco_A", "Veleiro_A", "Barco_B", "Veleiro_B" };
            // atracados no fundo do porto, de popa para o cais, com píeres entre eles
            for (int i = 0; i < 8; i++)
            {
                float x = -24f + i * 11f;
                k.Move(k.kitLoose(kind[i % 4], new Vector3(x, 0.1f, 62f), N.Yaw(180f), null, "Moored_" + i), SceneryMotion.Kind.Bob, 0.18f, 1f + i % 3 * 0.2f, i);
                if (i < 7) p.Box(new Vector3(x + 5.5f, 1.3f, 65f), new Vector3(1.8f, 0.35f, 18f), N.C(0xb98350));
            }
            Vector3[] sea = { new Vector3(-250f, 0f, -70f), new Vector3(-282f, 0f, -95f), new Vector3(-262f, 0f, -48f), new Vector3(-130f, 0f, -95f), new Vector3(-20f, 0f, -120f), new Vector3(110f, 0f, -70f), new Vector3(170f, 0f, -120f), new Vector3(240f, 0f, -60f), new Vector3(60f, 0f, -190f), new Vector3(-150f, 0f, -230f) };
            for (int i = 0; i < sea.Length; i++) { GameObject b = k.kitLoose(kind[(i * 3 + 1) % 4], sea[i], N.Yaw(i * 67f), null, "Boat_" + i); b.transform.localScale = Vector3.one * (1f + i % 3 * 0.25f); k.Move(b, SceneryMotion.Kind.Bob, 0.3f, 0.9f + i % 4 * 0.15f, i); }
        }

        private static void Beach()
        {
            for (int i = 0; i < 26; i++)
            {
                float x = -196f + i % 13 * 10.2f, z = -17f - i / 13 * 7f; Vector3 q = At(x + (i / 13) * 4f, z); if (q.y < 0.3f || k.web.ToMain(q) < 6f) continue;
                p.Piece(i % 3 == 0 ? "GuardaSol_A" : i % 3 == 1 ? "GuardaSol_B" : "GuardaSol_C", q, N.Yaw(180f + i * 13 % 30 - 15f));
            }
        }

        // ---------- vila ----------

        private static void House(string name, Vector3 q, Quaternion r, float scale)
        {
            float lo = 999f, hi = -999f;
            for (int i = 0; i < 4; i++) { Vector3 e = q + r * new Vector3((i & 1) == 0 ? 5f : -5f, 0f, (i & 2) == 0 ? 4f : -4f); float h = Height(e.x, e.z); lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h); }
            Vector3 f = q + r * new Vector3(0f, 0f, 5f); float y = Mathf.Clamp(Height(f.x, f.z), lo, lo + 4.6f);
            p.Piece(name, new Vector3(q.x, y, q.z), r, scale, c.Range(1f, 1.1f));
        }

        private static void Village()
        {
            string[] all = { "Casa_A", "Casa_F", "Casa_C", "Casa_B", "Casa_G", "Casa_D", "Casa_E", "Casa_H" }; int turn = 0;
            k.Take(new Vector3(212f, 0f, 121f), 19f); p.Piece("Igreja", At(208f, 121f) + Vector3.up * 0.6f, N.Yaw(180f), 0.95f);
            k.Take(new Vector3(15f, 0f, 118f), 9f);
            k.Row(0, c.NodeCount, 4.4f, new Vector2(11f, 13.5f), new Vector2(9f, 10f), i => { Vector3 n = c.NodePos(i); return n.x < -204f || (n.z > 196f && n.x < 215f); }, (q, r, w, d) =>
            {
                if (Shore(q.x, q.z) < 15f && q.z < 74f) return;
                House(all[turn++ % 8], q, r, 1.02f);
            });
            for (int x = -190; x < 330; x += 17)
                for (int z = 24; z < 262; z += 16)
                {
                    Vector3 q = new Vector3(x + c.Range(-3f, 3f), 0f, z + c.Range(-3f, 3f));
                    if (Shore(q.x, q.z) < 12f || !c.Chance(x > 80 ? 0.85f : 0.62f) || !k.Free(q, 6.5f, 1f)) continue;
                    k.Take(q, 7f); House(all[c.rng.Next(8)] + "_L", q, N.Yaw(180f + c.Range(-14f, 14f)), c.Range(0.92f, 1.05f));
                }
            // casarões no alto, acima da estrada do penhasco
            foreach (Vector2 v in new[] { new Vector2(90f, 292f), new Vector2(-30f, 262f), new Vector2(-150f, 262f), new Vector2(190f, 300f) })
            {
                Vector3 q = new Vector3(v.x, 0f, v.y); if (!k.Free(q, 13f, 1f)) continue;
                k.Take(q, 15f); p.Piece("Vila", At(q.x, q.z) + Vector3.up * 1.5f, N.Yaw(180f));
            }
        }

        private static void Lemons()
        {
            int hi = c.NodeNear(new Vector3(275f, 0f, 208f)), lo = c.NodeNear(new Vector3(254f, 0f, 40f));
            GameObject go = c.PlaceEmpty("Lemons", c.NodePos(hi), Quaternion.identity, k.root);
            RollingHazard r = go.AddComponent<RollingHazard>();
            List<Vector3> path = new List<Vector3>();
            for (int i = hi; i >= lo; i--) path.Add(c.SidePoint(i, Mathf.Sin(i * 0.42f) * 5.4f));
            r.path = path.ToArray(); r.radius = 1.8f; r.speed = 13f; r.spacing = 70f; r.push = 9f; r.burst = k.Puff("Juice", N.C(0xffe24a), 1.3f, 9f, 0.7f, 0f, 0.8f, 2f, c.NodePos(hi), go.transform);
            r.balls = new Transform[4];
            for (int i = 0; i < 4; i++) r.balls[i] = k.kitLoose("Limao", c.NodePos(hi), Quaternion.identity, go.transform, "Lemon_" + i).transform;
            // de onde eles vêm: carroças de limão paradas na subida
            for (int i = 0; i < 2; i++) { Vector3 q = c.SidePoint(hi + 2 + i * 3, k.edge + 3.6f); q.y = Height(q.x, q.z) + 0.6f; k.Take(q, 4f); p.Piece("Carroca", q, Quaternion.LookRotation(c.NodeFwd(hi)) * Quaternion.Euler(0f, 90f, i == 0 ? 14f : 0f), 1.5f); }
        }

        private static void Cape()
        {
            Vector3 q = At(-392f, -176f); k.Take(q, 14f); p.Piece("Farol", q + Vector3.up * 0.5f, N.Yaw(40f), 1.35f);
            k.Take(new Vector3(-280f, 0f, -186f), 13f); p.Piece("Vila", At(-280f, -186f) + Vector3.up, N.Yaw(0f), 0.8f);
        }

        private static void Street()
        {
            for (int i = 2; i < c.NodeCount; i += 2)
                foreach (float s in new[] { -1f, 1f })
                {
                    Vector3 n = c.NodePos(i), q = c.SidePoint(i, s * (k.edge + 2.5f));
                    if (OnBridge(n) || (i >= _t0 - 2 && i <= _t1 + 2) || c.MinDistanceToRoads(q) < k.edge + 0.6f || Shore(q.x, q.z) < 0.5f || (n.x < -36f && n.x > -84f && n.z < 14f) || (n.x > 60f && n.x < 156f && n.z < 14f && s > 0f)) continue;   // sem palmeira onde o salto do iate pousa
                    Quaternion r = Quaternion.LookRotation(c.NodeRight(i) * -s);
                    bool flat = n.y < 4.5f; q.y = flat ? Mathf.Max(2.6f, Height(q.x, q.z)) : Height(q.x, q.z);
                    int j = i / 2 + (s > 0f ? 4 : 0);
                    if (j % 7 == 0) p.Piece("Poste", q, r);
                    else if (flat && s > 0f && j % 3 == 1) p.Piece("Palmeira", q, N.Yaw(i * 41f), c.Range(0.95f, 1.2f));
                    else if (flat && j % 5 == 2) p.Piece("Cafe", q + r * Vector3.back * 0.8f, r);
                    else if (j % 9 == 4) p.Piece("Vespa", q, r * N.Yaw(90f), 1.15f);
                    else if (j % 4 == 3) p.Piece(n.y > 30f ? "Arbusto" : "Limoeiro", q + r * Vector3.back * 0.6f, N.Yaw(i * 53f), c.Range(0.8f, 1f));
                }
        }

        private static void Trees()
        {
            for (int i = 0; i < 1500; i++)
            {
                Vector3 q = new Vector3(c.Range(-435f, 372f), 0f, c.Range(-205f, 440f));
                if (Shore(q.x, q.z) < 10f || !k.Free(q, 1.6f, 1.2f)) continue;
                bool tun = Tun(q.x, q.z) < 62f; q.y = tun ? Hill(q.x, q.z) : Height(q.x, q.z);
                k.Take(q, q.z > 250f ? 6f : 3.6f);
                p.Piece(i % 4 == 0 ? "Pinheiro" : i % 4 == 1 ? "Arbusto" : i % 9 == 2 ? "Limoeiro" : "Cipreste", q, N.Yaw(i * 37f), c.Range(0.8f, 1.25f), c.Range(0.88f, 1.08f));
            }
        }

        public static string Generate() { MapAssets.ClearCache(); return MapBuilder.Build(Create()); }
    }
}
