using System.Collections.Generic;
using UnityEngine;
using Gasoline.Core;
using Gasoline.Proposals;
using K = Gasoline.EditorTools.ProposalKit;
using N = Gasoline.EditorTools.NovosKit;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// BASE NA LUA (protótipo). Gravidade baixa só nesta cena: as lombadas viram voos que pousam sempre em reta. Na volta 2
    /// um meteoro gigante cresce no céu, cai no meio da pista e a cratera vira um caminho novo. Uma vaca de capacete passa em órbita. Traçado: ArtSource/NovosMapas/tracks5.py.
    /// </summary>
    public static class BlueprintLua
    {
        private const float Ground = -0.6f;
        private static NovosKit k;
        private static Paint p;
        private static MapBuildContext c;

        public static MapBlueprint Create()
        {
            MapBlueprint bp = new MapBlueprint();
            bp.trackId = "lua"; bp.displayName = "Base na Lua"; bp.sceneName = "GS_Map_13_Lua";
            bp.signatureEvent = "O meteoro abre uma cratera e muda o caminho";
            bp.description = "Tudo flutua: use as lombadas para voar longe e fique de olho no céu: o meteoro grande abre um caminho por dentro.";
            bp.controlPoints = NovosTrackData.Lua;
            bp.laps = 3; bp.gridSize = 6; bp.roadWidth = 22f; bp.nodeSpacing = 6f;
            bp.shoulderWidth = 2f; bp.shoulderDrop = 0.05f; bp.wallHeight = 14f; bp.checkpointCount = 14; bp.randomSeed = 1969;
            bp.shoulderColor = N.C(0xb9bcc6); bp.wallColor = N.C(0xd0d4de); bp.groundColor = N.C(0x8b8f9c);
            bp.groundSize = 1600f; bp.groundY = -9.5f;
            bp.sunEuler = new Vector3(24f, 55f, 0f); bp.sunColor = N.C(0xfff6e4); bp.sunIntensity = 0.95f;
            bp.ambientColor = N.C(0x7a82a4); bp.fog = false; bp.fogColor = N.C(0x0a0d1a); bp.fogDensity = 0f;
            N.Detour(bp, "cratera", 14f, new Vector3(-25f, 8f, 150f), new Vector3(-236f, 0f, -75f), NovosTrackData.LuaCratera);
            bp.boostPads.Add(K.TNear(bp, new Vector3(-60f, 0f, 105f)));
            bp.dressSet = Dress;
            bp.buildEvents = ctx =>
            {
                N.Combat(ctx);
                ctx.director.offTrackSeconds = 4f;   // um voo longo não é "caiu da pista"
                ctx.systemsRoot.gameObject.AddComponent<WorldGravity>();
            };
            return bp;
        }

        private static readonly Vector3 Hit = new Vector3(-112f, 0f, 20f);
        private const float HitRadius = 66f;
        private static readonly List<Vector3> Craters = new List<Vector3>();   // x, z, raio

        private static float Floor(float x, float z)
        {
            float d = c.MinDistanceToRoads(new Vector3(x, 0f, z)), r = new Vector2(x, z).magnitude;
            float h = (Paint.Fbm(x, z, 84f, 5, 3f) * 0.75f + 0.15f) * 16f - Mathf.Abs(Paint.Fbm(x, z, 34f, 3, 21f)) * 4.5f + Mathf.Max(0f, r - 290f) * 0.35f * Mathf.PerlinNoise(x * 0.02f, z * 0.02f) * 1.8f;
            foreach (Vector3 q in Craters)
            {
                float t = Vector2.Distance(new Vector2(x, z), new Vector2(q.x, q.y)) / q.z;
                if (t < 1.5f) h += t < 1f ? Mathf.Lerp(-0.42f, 0.2f, t * t) * q.z : 0.2f * q.z * (1f - (t - 1f) * 2f);
            }
            return Ground + h * Mathf.SmoothStep(0f, 1f, (d - 30f) / 32f);
        }

        private static Color Dust(Vector3 q, float up) { return Color.Lerp(N.C(0x6f7484), N.C(0x9ba0ae), Mathf.Clamp01(0.35f + Paint.Fbm(q.x, q.z, 40f, 5, 5f) * 1.1f + up * 0.3f)); }

        private static float FromHit(float x, float z) { return new Vector2(x - Hit.x, z - Hit.z).magnitude; }

        /// <summary>O chão depois do impacto: a tigela da cratera, a borda, e a vala por onde a rota sai.</summary>
        private static float Struck(float x, float z)
        {
            float h = Floor(x, z), d = FromHit(x, z);
            if (d < HitRadius) h = Mathf.Min(h, Ground + (-7.4f + 7.4f * (d / HitRadius) * (d / HitRadius)));
            float near; float road = N.Near(c.detourCorridors[0].points, x, z, out near);
            return near < 17f ? Mathf.Min(h, Mathf.Max(road - 0.7f, -8.6f)) : h;
        }

        private static void Dress(MapBuildContext ctx)
        {
            c = ctx; k = new NovosKit(ctx, 0f, 0.06f, "LuaKit", "LU"); p = k.p; p.shade = 0.3f; k.depth = 0.5f; Paint.Rich(k.mat, 0.8f, 1.2f, 0.18f); k.Env(N.C(0xbcd0ff), N.C(0x3a3f58)); k.skirtTex = Paint.Reboco; k.roadDust = new Color(0.62f, 0.64f, 0.70f, 0.75f); k.roadCrack = 0f; k.roadGloss = 0.08f; k.roadSheen = 0.08f;
            K.HideGantry(ctx);
            k.Sky("Gasoline/SpaceSky", N.C(0x02030a), N.C(0x3b2c6e), N.C(0xd9907f)).SetTexture("_Noise", Paint.Noise());
            k.HideGround();
            Craters.Clear();
            for (int i = 0; i < 300 && Craters.Count < 26; i++)
            {
                Vector3 q = new Vector3(ctx.Range(-360f, 360f), 0f, ctx.Range(-320f, 380f));
                float r = ctx.Range(12f, 40f);
                if (ctx.MinDistanceToRoads(q) < r * 1.2f + 26f || FromHit(q.x, q.z) < HitRadius + r * 1.5f || Craters.Exists(o => Vector2.Distance(new Vector2(o.x, o.y), new Vector2(q.x, q.z)) < o.z + r)) continue;
                Craters.Add(new Vector3(q.x, q.z, r));
            }
            k.Land(-468f, -468f, 117, 117, 8f, Struck, (q, up) => Dust(q, up)
                * Color.Lerp(N.C(0x4a3a3a), Color.white, Mathf.SmoothStep(0f, 1f, (FromHit(q.x, q.z) - 14f) / (HitRadius - 8f))), null, (q, up) => Paint.Reboco);
            k.roadGlow = 0.9f; k.Noses(N.C(0xff7a2f), N.C(0xf2f4fa));
            k.SkirtAll(q => Mathf.Min(Struck(q.x, q.z), q.y - 0.4f), 1.1f, N.C(0x9a9fac), N.C(0x858a98));
            Marks();
            k.Start(N.C(0xe8ebf2), N.C(0xff7a2f), N.C(0x23283c));
            Impact(); Base(); Earth(); Cow(); Meteors(); Lander(new Vector3(20f, 0f, -90f)); Rocket(new Vector3(-150f, 0f, 160f)); Rocks(); Lights();
            k.Finish();
            NovosLight.Beams(k, beams, new Color(0.72f, 0.86f, 1f), 0.42f, 0.6f, 230f);
            NovosLight.Grade(k, -4f, 12f, 14f, 0.95f);
        }

        private static void Marks()
        {
            p.glow = 0.75f;
            for (int i = 0; i < c.NodeCount; i += 3)
                foreach (float s in new[] { -1f, 1f })
                {
                    if (k.web.ToSide(c.SidePoint(i, s * c.HalfWidth)) < 3f) continue;
                    Vector3 a = c.SidePoint(i, s * (c.HalfWidth - 0.4f), 0.06f), r = c.NodeRight(i) * 0.35f, f = c.NodeFwd(i) * 2.4f;
                    p.Face(a - r, a + r, a + r + f, a - r + f, Vector3.up, N.C(0x6fe3ff), N.C(0x6fe3ff));
                }
            p.glow = 0f;
        }

        /// <summary>O meteoro gigante: cresce no céu, bate no miolo da pista, leva a tampa de chão e libera a rota da cratera.</summary>
        private static void Impact()
        {
            Color ground = N.C(0x858a99), hot = N.C(0xff7a22), rock = N.C(0x574238);
            // o chão inteiro, de antes: cobre a tigela até a batida
            Paint lid = k.New(); const float step = 7f; int n = Mathf.CeilToInt((HitRadius + 12f) / step);
            System.Func<float, float, Vector3> at = (x, z) => new Vector3(x, Floor(x, z) + 0.12f, z);
            System.Func<float, float, Vector3> nor = (x, z) => new Vector3(Floor(x - 4f, z) - Floor(x + 4f, z), 8f, Floor(x, z - 4f) - Floor(x, z + 4f)).normalized;
            for (int i = -n; i < n; i++)
                for (int j = -n; j < n; j++)
                {
                    float x = Hit.x + i * step, z = Hit.z + j * step;
if (FromHit(x + step * 0.5f, z + step * 0.5f) >= HitRadius + 5f) continue; Vector3 q0 = at(x, z), q1 = at(x, z + step), q2 = at(x + step, z + step), q3 = at(x + step, z);
                    lid.tex = Paint.Reboco; lid.Soft(q0, q1, q2, q3, nor(x, z), nor(x, z + step), nor(x + step, z + step), nor(x + step, z), Dust(q0, 1f), Dust(q1, 1f), Dust(q2, 1f), Dust(q3, 1f));
                }
            GameObject cover = k.Baked(k.Loose(lid, "CraterLid", Vector3.zero, Quaternion.identity));
            GameObject gate = k.Gate("cratera", k.Mouth(0), 1f, N.C(0xff7a2f), N.C(0xf2f4fa));

            // o que sobra: borda levantada, pedaços em brasa e rachaduras acesas, longe da rota
            Paint left = k.New();
            for (int i = 0; i < 54; i++)
            {
                float a = i * 137.5f, d = i < 34 ? HitRadius + c.Range(-3f, 5f) : c.Range(24f, 58f), r = c.Range(1.6f, 5f);
                Vector3 q = Hit + N.Yaw(a) * Vector3.forward * d; float y; if (MapBuildContext.DistanceToPolyline(c.detourCorridors[0].points, q, out y) < 13f + r || c.MinDistanceToRoads(q) < k.edge + r) continue;
                q.y = Struck(q.x, q.z);
                if (i % 3 == 0) { left.Piece("Lasca", q, N.Yaw(i * 50f), r); continue; }
                left.tex = Paint.Reboco; left.Rock(q, new Vector3(r, r * 0.8f, r * 1.1f), i % 3 == 0 ? rock : k.Shade(ground, 0.12f), i * 2.1f, 0.45f, 9, 6, N.Yaw(i * 50f));
                left.tex = 0;
            }
            // borda erguida, aberta onde a rota passa
            System.Func<float, float, Vector3> rim = (a, u) =>
            {
                Vector3 d = N.Yaw(a) * Vector3.forward, q = Hit + d * (HitRadius - 7f + u * 26f); float y, w = MapBuildContext.DistanceToPolyline(c.detourCorridors[0].points, q, out y);
                float open = Mathf.Clamp01((Mathf.Min(w, c.MinDistanceToRoads(q)) - 13f) / 12f); q.y = Struck(q.x, q.z) - 0.3f + Mathf.Sin(u * Mathf.PI) * (7f + 2.5f * Mathf.Sin(a * 0.13f)) * open; return q;
            };
            left.tex = Paint.Reboco; System.Func<float, float, Color> tone = (a, u) => u < 0.4f ? Color.Lerp(N.C(0x4a3c3e), N.C(0x6d6468), u * 2.5f) : Dust(rim(a, u), 0.7f);
            for (int i = 0; i < 60; i++) for (int j = 0; j < 5; j++) left.Quad(rim(i * 6f, j / 5f), rim(i * 6f, (j + 1) / 5f), rim(i * 6f + 6f, (j + 1) / 5f), rim(i * 6f + 6f, j / 5f), tone(i * 6f, j / 5f), tone(i * 6f, (j + 1) / 5f), tone(i * 6f + 6f, (j + 1) / 5f), tone(i * 6f + 6f, j / 5f));
            left.tex = 0; left.glow = 0.85f;
            for (int i = 0; i < 16; i++)
            {
                Vector3 u = N.Yaw(i * 22.5f + 6f) * Vector3.forward, o = Hit + u * 20f;
                for (int s = 0; s < 4; s++)
                {
                    Vector3 v = Hit + u * (31f + s * 11f) + N.Right(u) * ((s % 2 == 0 ? 1f : -1f) * 2.2f), w = N.Right(u) * (1.1f - s * 0.22f); o.y = Struck(o.x, o.z) + 0.15f; v.y = Struck(v.x, v.z) + 0.15f; float y;
                    if (MapBuildContext.DistanceToPolyline(c.detourCorridors[0].points, v, out y) > 11f && MapBuildContext.DistanceToPolyline(c.detourCorridors[0].points, o, out y) > 11f) left.Face(o - w, o + w, v + w * 0.8f, v - w * 0.8f, Vector3.up, hot, N.C(0xffc14a));
                    o = v;
                }
            }
            left.glow = 0f;
            GameObject after = k.Loose(left, "CraterLeft", Vector3.zero, Quaternion.identity); after.SetActive(false);

            Vector3 sky = new Vector3(-980f, 380f, 420f), way = (Hit - sky).normalized;
            GameObject meteor = c.PlaceEmpty("GiantMeteor", sky, Quaternion.identity, k.root); meteor.transform.localScale = Vector3.one * 1.7f;
            Rock("CometaGrande", 0.011f, meteor.transform, way);
            // o rastro acompanha sem girar com a rocha
            GameObject fire0 = Tail("GiantTail", 21f, 190f, null); fire0.transform.SetPositionAndRotation(sky, Quaternion.LookRotation(way)); fire0.transform.localScale = Vector3.one * 1.7f;
            Material big = ToyBatcher.Mat(Mats, "NV_lua_TailBig", "Gasoline/CometTail"); big.SetTexture("_Noise", Paint.Noise()); big.SetFloat("_Power", 2.6f); big.SetFloat("_Flow", 0.35f); big.SetFloat("_Fill", 0.55f); big.SetVector("_Tile", new Vector4(1f, 0.35f, 0f, 0f)); fire0.GetComponent<MeshRenderer>().sharedMaterial = big;
            ParticleSystem tail = k.Puff("Tail", N.C(0xff9a3c), 30f, 6f, 1.9f, 24f, 14f, 0f, meteor.transform.position, meteor.transform);

            GameObject ev = c.PlaceEmpty("GrandEvent", Hit, Quaternion.identity, k.root);
            ParticleSystem dust = k.Puff("Blast", N.C(0xc3c7d3), 20f, 52f, 3f, 0f, 24f, 0.5f, Hit, ev.transform), fire = k.Puff("Fire", N.C(0xff8a2a), 15f, 40f, 1.6f, 0f, 16f, 0.5f, Hit, ev.transform);
            BlueprintAtlantida.Burst(dust, 80); BlueprintAtlantida.Burst(fire, 45);
            K.Chooser(c, "cratera", c.track.branches[0].entryNode, 0f);
            GrandEvent g = ev.AddComponent<GrandEvent>(); const float hit = 6.5f;
            g.track = c.track; g.lap = 2; g.fraction = c.NodeNear(new Vector3(235f, 0f, 120f)) / (float)c.NodeCount;
            g.actors = new[] { new GrandEvent.Actor { what = meteor.transform, at = new[] { 0f, hit }, pos = new[] { sky, Hit }, euler = new[] { Vector3.zero, new Vector3(0f, 200f, 90f) }, ease = new[] { 1.35f }, spin = new Vector3(20f, 34f, 0f), hiddenBefore = true, hiddenAfter = true },
                new GrandEvent.Actor { what = fire0.transform, at = new[] { 0f, hit }, pos = new[] { sky, Hit }, euler = new[] { fire0.transform.eulerAngles, fire0.transform.eulerAngles }, ease = new[] { 1.35f }, spin = Vector3.zero, hiddenBefore = true, hiddenAfter = true } };
            g.waveAt = hit; g.waveCenter = Hit; g.waveReach = 210f; g.waveSpeed = 95f; g.wavePush = 6f; g.waveLift = 4f;
            g.chooser = k.ChooserOf("cratera"); g.routeAt = hit; g.botChance = 0.55f;
            g.cues = new[]
            {
                new GrandEvent.Cue { at = 0f, play = new[] { tail }, shake = 0.25f, shakeSeconds = 1.2f },
                new GrandEvent.Cue { at = hit, on = new[] { after }, off = new[] { cover, gate }, play = new[] { dust, fire }, shake = 1f, shakeSeconds = 1.6f },
            };
        }

        /// <summary>Rocha de cometa: casca do kit com o material de fendas de lava. way = para onde ela voa.</summary>
        private static GameObject Rock(string piece, float scale, Transform parent, Vector3 way)
        {
            GameObject g = k.kitLoose(piece, parent.position, parent.rotation, parent, "Rock"); g.transform.localScale = Vector3.one;
            Material m = ToyBatcher.Mat(Mats, "NV_lua_" + piece, "Gasoline/Comet"); m.SetTexture("_Noise", Paint.Noise()); m.SetFloat("_Scale", scale); m.SetVector("_Dir", way); g.GetComponent<MeshRenderer>().sharedMaterial = m; return g;
        }
        private const string Mats = "Assets/Generated/Maps/Materials/";

        /// <summary>Rastro de fogo: três tubos abertos, um dentro do outro. A cabeça fica na origem, o rabo vai para -Z.</summary>
        private static GameObject Tail(string name, float r, float len, Transform parent)
        {
            List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); List<Vector2> uv = new List<Vector2>(); List<int> t = new List<int>(); const int sides = 16, rings = 9;
            for (int shell = 0; shell < 3; shell++)
            {
                float wide = r * (1.28f - shell * 0.27f), far = len * (0.62f + shell * 0.19f);
                int o = v.Count;
                for (int i = 0; i <= rings; i++) for (int j = 0; j <= sides; j++)
                {
                    float y = i / (float)rings, a = j * Mathf.PI * 2f / sides, w = wide * (i == 0 ? 0.55f : Mathf.Pow(1f - y, 0.55f) * 1.06f + 0.02f), z = i == 0 ? r * 0.95f : r * 0.4f - y * far;
                    Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f); v.Add(d * w + Vector3.forward * z); n.Add(d); uv.Add(new Vector2(j / (float)sides + shell * 0.31f, y));
                }
                for (int i = 0; i < rings; i++) for (int j = 0; j < sides; j++) { int q = o + i * (sides + 1) + j; t.AddRange(new[] { q, q + sides + 1, q + 1, q + 1, q + sides + 1, q + sides + 2 }); }
            }
            Mesh m = new Mesh(); m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds();
            Material fire = ToyBatcher.Mat(Mats, "NV_lua_Tail", "Gasoline/CometTail"); fire.SetTexture("_Noise", Paint.Noise()); fire.SetFloat("_Power", 1.5f); fire.SetFloat("_Flow", 1.1f); fire.SetVector("_Tile", new Vector4(2f, 0.8f, 0f, 0f));
            GameObject go = ToyBatcher.Renderer(name, MapAssets.SaveMesh(m, k.id, name), fire, parent != null ? parent : k.root); go.isStatic = false; return go;
        }

        private static readonly List<NovosLight.Beam> beams = new List<NovosLight.Beam>();

        /// <summary>Poça de luz no chão: disco claro, somado, acompanhando o relevo.</summary>
        private static Paint pool;
        private static void Pool(Vector3 q, float r, Color col, float power)
        {
            Color a = col, z = col; a.a = power; z.a = 0f; const int n = 20;
            System.Func<Vector3, float, Vector3> at = (d, m) => { Vector3 w = q + d * m; w.y = Mathf.Max(Struck(w.x, w.z), Floor(w.x, w.z)) + 0.18f; return w; };
            for (int i = 0; i < n; i++)
            {
                Vector3 d = N.Yaw(i * 360f / n) * Vector3.forward, e = N.Yaw((i + 1) * 360f / n) * Vector3.forward; Color m = Color.Lerp(z, a, 0.42f), h = Color.Lerp(z, a, 0.12f);
                pool.Quad(at(d, 0f), at(d, r * 0.33f), at(e, r * 0.33f), at(e, 0f), a, m, m, a); pool.Quad(at(d, r * 0.33f), at(d, r * 0.66f), at(e, r * 0.66f), at(e, r * 0.33f), m, h, h, m); pool.Quad(at(d, r * 0.66f), at(d, r), at(e, r), at(e, r * 0.66f), h, z, z, h);
            }
        }

        /// <summary>Balizas correndo na borda da pista, torres de refletor nas curvas e cristais acesos nas encostas.</summary>
        private static void Lights()
        {
            beams.Clear(); pool = new Paint { shade = 0f }; Paint run = new Paint { shade = 0f }; Color ice = N.C(0x6fe3ff), amber = N.C(0xffb04a);
            for (int i = 0; i < c.NodeCount; i += 2)
                foreach (float s in new[] { -1f, 1f })
                {
                    Vector3 q = c.SidePoint(i, s * (k.edge + 0.75f), 1.2f); if (k.Open(c.SidePoint(i, s * k.edge))) continue;
                    run.wind = Mathf.Repeat(i * 0.03125f, 1f); run.glow = 0f; run.Ball(q, new Vector3(0.36f, 0.42f, 0.36f), s < 0f ? ice : amber, 5, 4);
                }
            for (int i = 6; i < c.NodeCount; i += 16)
            {
                float s = i / 16 % 2 == 0 ? 1f : -1f; Vector3 q = c.SidePoint(i, s * (k.edge + 8f)); if (!k.Free(q, 2.5f, 3f)) continue;
                q.y = Struck(q.x, q.z); k.Take(q, 3f); Vector3 to = K.Flat(c.NodePos(i) - q); p.Piece("Poste", q, Quaternion.LookRotation(to), 1.15f);
                Vector3 head = q + Vector3.up * 15f + to * 1f, aim = (c.NodePos(i) - head).normalized;
                foreach (float x in new[] { -2.2f, 0f, 2.2f }) beams.Add(new NovosLight.Beam { foot = head + N.Right(to) * x + aim * 17f, axis = -aim, length = 17f, width = 2.6f, phase = i + x });
            }
            // cristais em veios, com a luz deles no chão
            for (int i = 0; i < 90; i++)
            {
                Vector3 q = new Vector3(c.Range(-330f, 330f), 0f, c.Range(-290f, 350f)); if (c.MinDistanceToRoads(q) > 75f || !k.Free(q, 5f, 5f) || FromHit(q.x, q.z) < HitRadius + 16f) continue;
                bool blue = Paint.Fbm(q.x, q.z, 120f, 2, 40f) > 0f; q.y = Floor(q.x, q.z); k.Take(q, 7f); float s = c.Range(0.9f, 1.9f);
                p.Piece(blue ? "Cristal_A" : "Cristal_B", q, N.Yaw(i * 77f), s); if (i % 2 == 0) { Vector3 e = q + N.Yaw(i * 41f) * Vector3.forward * 4f * s; e.y = Floor(e.x, e.z); p.Piece(blue ? "Cristal_A" : "Cristal_B", e, N.Yaw(i * 31f), s * 0.55f); }
                Pool(q, 13f * s, blue ? N.C(0x2fa8ff) : N.C(0xa04dff), 0.42f);
            }
            Material mq = ToyBatcher.Mat(Mats, "NV_lua_Marquee", "Gasoline/Marquee"); mq.SetFloat("_Speed", 0.9f); mq.SetFloat("_Low", 0.4f);
            k.Loose(run, "Beacons", Vector3.zero, Quaternion.identity).GetComponent<MeshRenderer>().sharedMaterial = mq;
            k.Loose(pool, "Pools", Vector3.zero, Quaternion.identity).GetComponent<MeshRenderer>().sharedMaterial = Sign();
        }

        private static Material Sign() { Material m = ToyBatcher.Mat(Mats, "NV_lua_Sign", "Gasoline/Bubble"); m.mainTexture = null; m.color = Color.white; return m; }

        private static Vector3 Foot(Vector3 q) { q.y = Floor(q.x, q.z); return q; }

        /// <summary>A base: domo central ligado a outros quatro por corredores, painéis, antenas e jipes, tudo aceso por dentro.</summary>
        private static void Base()
        {
            Vector3 mid = Foot(new Vector3(95f, 0f, 10f)); float y = mid.y - 0.4f; mid.y = y; k.Take(mid, 23f); p.Piece("Domo", mid, N.Yaw(-90f), 1.35f);
            Vector3[] at = { new Vector3(52f, 0f, 48f), new Vector3(138f, 0f, -30f), new Vector3(55f, 0f, -45f), new Vector3(130f, 0f, 80f) };
            foreach (Vector3 a in at)
            {
                Vector3 q = Foot(a); if (c.MinDistanceToRoads(q) < 32f) continue; q.y -= 0.4f; Vector3 d = q - mid; float len = d.magnitude; Vector3 u = d / len; k.Take(q, 16f);
                p.Piece("Domo", q, Quaternion.LookRotation(K.Flat(d)), 0.85f);
                float from = 17f, to = len - 10.5f; if (to - from < 6f) continue; Vector3 m = mid + u * ((from + to) * 0.5f); p.Piece("Tubo", m, Quaternion.LookRotation(u), new Vector3(1f, 1f, (to - from) / 20f));
                for (float s = from; s < to; s += 9f) k.Take(mid + u * s, 4f);
            }
            foreach (Vector3 a in new[] { new Vector3(-295f, 0f, -60f), new Vector3(292f, 0f, 60f), new Vector3(20f, 0f, 262f) }) { Vector3 q = Foot(a); if (c.MinDistanceToRoads(q) < 30f) continue; q.y -= 0.6f; k.Take(q, 15f); p.Piece("Domo", q, Quaternion.LookRotation(K.Flat(c.NodePos(c.NodeNear(q)) - q)), 0.95f); }
            for (int i = 0; i < 12; i++) { Vector3 q = Foot(new Vector3(152f - i % 6 * 15f, 0f, -104f + i / 6 * 17f)); if (!k.Free(q, 6f, 4f)) continue; p.Piece("Painel", q, N.Yaw(200f)); k.Take(q, 7f); }
            foreach (Vector4 a in new[] { new Vector4(170f, 40f, 1.5f, 200f), new Vector4(16f, 14f, 1.1f, 150f), new Vector4(-70f, -200f, 1.4f, 40f), new Vector4(275f, -20f, 1.7f, 250f), new Vector4(60f, 160f, 1.2f, 190f) }) { Vector3 q = Foot(new Vector3(a.x, 0f, a.y)); if (!k.Free(q, 9f, 4f)) continue; k.Take(q, 9f); p.Piece("Antena", q, N.Yaw(a.w), a.z); }
            foreach (Vector3 a in new[] { new Vector3(85f, 60f, -110f), new Vector3(110f, 60f, -92f), new Vector3(-60f, 120f, -118f), new Vector3(200f, 20f, 120f), new Vector3(-190f, 140f, 150f) }) { Vector3 q = Foot(new Vector3(a.x, 0f, a.z)); if (!k.Free(q, 4f, 3f)) continue; k.Take(q, 5f); p.Piece("Rover", q + Vector3.up * 0.1f, N.Yaw(a.y), 1.25f); }
        }

        /// <summary>A Terra no céu: esfera com oceano, terra, nuvens e o lado da noite.</summary>
        private static void Earth()
        {
            List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); List<Vector2> uv = new List<Vector2>(); List<int> t = new List<int>(); const int a = 48, b = 24;
            for (int j = 0; j <= b; j++) for (int i = 0; i <= a; i++) { float la = Mathf.PI * (j / (float)b - 0.5f), lo = 2f * Mathf.PI * i / a; Vector3 d = new Vector3(Mathf.Cos(lo) * Mathf.Cos(la), Mathf.Sin(la), Mathf.Sin(lo) * Mathf.Cos(la)); v.Add(d * 105f); n.Add(d); uv.Add(new Vector2(-i / (float)a, j / (float)b)); }
            for (int j = 0; j < b; j++) for (int i = 0; i < a; i++) { int o = j * (a + 1) + i; t.AddRange(new[] { o, o + a + 1, o + 1, o + 1, o + a + 1, o + a + 2 }); }
            Mesh m = new Mesh(); m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds();
            Material mat = ToyBatcher.Mat(Mats, "NV_lua_Earth", "Gasoline/Planet"); mat.mainTexture = ToyBake.Texture(N.Art + "LU_Terra.png"); mat.SetVector("_Sun", new Vector4(-0.75f, 0.45f, -0.5f, 0f));
            GameObject go = ToyBatcher.Renderer("Earth", MapAssets.SaveMesh(m, k.id, "Earth"), mat, k.root); go.transform.SetPositionAndRotation(new Vector3(330f, 210f, 760f), Quaternion.Euler(0f, 25f, 23f));
        }

        /// <summary>Vaca astronauta em órbita baixa, girando sem pressa.</summary>
        private static void Cow()
        {
            GameObject cow = k.kitLoose("Vaca", new Vector3(120f, 34f, 0f), Quaternion.Euler(12f, 0f, 24f)); cow.transform.localScale = Vector3.one * 1.6f;
            k.Move(cow, SceneryMotion.Kind.Orbit, 11f, 0.7f, 0f, new Vector3(60f, 34f, 30f), 5f);
        }

        private static void Meteors()
        {
            GameObject go = c.PlaceEmpty("Meteors", Vector3.zero, Quaternion.identity, k.root); MeteorShower m = go.AddComponent<MeteorShower>(); m.track = c.track; float r = m.hitRadius; Material sign = Sign();
            // alvo: contorno que pisca, disco que enche do meio para a borda, facho e quatro setas apontando para dentro
            Paint ring = new Paint { shade = 0f }, disc = new Paint { shade = 0f }, pole = new Paint { shade = 0f }; Color no = new Color(1f, 1f, 1f, 0f), rim = new Color(1f, 1f, 1f, 0.85f), core = new Color(1f, 1f, 1f, 0.35f);
            for (int i = 0; i < 16; i++) for (int e = 0; e < 2; e++) { Vector3 u = N.Yaw(i * 22.5f + e * 7.5f) * Vector3.forward, w = N.Yaw(i * 22.5f + e * 7.5f + 7.5f) * Vector3.forward; ring.Quad(u * r, u * (r + 0.9f), w * (r + 0.9f), w * r, Color.white); }
            for (int i = 0; i < 4; i++) { Quaternion q = N.Yaw(i * 90f + 45f); foreach (float s in new[] { -1f, 1f }) ring.Face(q * new Vector3(0f, 0f, r + 1.5f), q * new Vector3(0f, 0f, r + 3f), q * new Vector3(s * 1.6f, 0f, r + 4.2f), q * new Vector3(s * 1.6f, 0f, r + 2.7f), Vector3.up, Color.white, Color.white); }
            for (int i = 0; i < 32; i++)
            {
                Vector3 u = N.Yaw(i * 11.25f) * Vector3.forward, w = N.Yaw(i * 11.25f + 11.25f) * Vector3.forward; disc.Quad(Vector3.zero, u * r, w * r, Vector3.zero, core, rim, rim, core);
                if (i % 2 == 0) { Vector3 z = N.Yaw(i * 11.25f + 22.5f) * Vector3.forward; pole.Quad(u * r, u * r * 0.9f + Vector3.up * 24f, z * r * 0.9f + Vector3.up * 24f, z * r, Color.white, no, no, Color.white); }
            }
            // marca que fica: chão queimado com brasa
            Paint scar = new Paint { shade = 0f }; Color burnt = new Color(0.09f, 0.05f, 0.07f, 0.85f), hot = new Color(1f, 0.42f, 0.08f, 0.95f), out0 = new Color(0.09f, 0.05f, 0.07f, 0f);
            for (int i = 0; i < 24; i++)
            {
                System.Func<int, float> jag = j => r * (0.62f + 0.16f * Mathf.Sin(j * 2.4f) + 0.10f * Mathf.Sin(j * 5.1f)); Vector3 u = N.Yaw(i * 15f) * Vector3.forward, w = N.Yaw(i * 15f + 15f) * Vector3.forward; float a = jag(i % 24), b = jag((i + 1) % 24);
                scar.Quad(Vector3.zero, u * a * 0.5f, w * b * 0.5f, Vector3.zero, N.C(0xffd25a), hot, hot, N.C(0xffd25a)); scar.Quad(u * a * 0.5f, u * a, w * b, w * b * 0.5f, hot, burnt, burnt, hot); scar.Quad(u * a, u * a * 1.5f, w * b * 1.5f, w * b, burnt, out0, out0, burnt);
            }
            // onda de choque: aro que se abre
            Paint wave = new Paint { shade = 0f }; for (int i = 0; i < 28; i++) { Vector3 u = N.Yaw(i * 360f / 28f) * Vector3.forward, w = N.Yaw((i + 1) * 360f / 28f) * Vector3.forward; Color y = new Color(1f, 0.8f, 0.45f, 0.8f), o = new Color(1f, 0.5f, 0.15f, 0f); wave.Quad(u * r * 0.7f, u * r + Vector3.up * 0.4f, w * r + Vector3.up * 0.4f, w * r * 0.7f, o, y, y, o); wave.Quad(u * r, u * r * 1.06f + Vector3.up * 3f, w * r * 1.06f + Vector3.up * 3f, w * r, y, o, o, y); }
            const int count = 4; m.rocks = new Transform[count]; m.cores = new Transform[count]; m.marks = new Transform[count]; m.scars = new Transform[count]; m.waves = new Transform[count]; m.signs = new WarnSign[count];
            GameObject hold = c.PlaceEmpty("Meteor_0", Vector3.zero, Quaternion.identity, go.transform); Rock("Cometa", 0.055f, hold.transform, new Vector3(-0.3f, -0.85f, -0.4f).normalized); Tail("MeteorTail", 3.1f, 46f, hold.transform);
            GameObject mark = c.PlaceEmpty("Mark_0", Vector3.zero, Quaternion.identity, go.transform);
            System.Action<Paint, string, float, Transform> lay = (q, name, up, parent) => k.Loose(q, name, Vector3.up * up, Quaternion.identity, parent).GetComponent<MeshRenderer>().sharedMaterial = sign;
            lay(disc, "MarkFill", 0.10f, mark.transform); lay(ring, "MarkRing", 0.14f, mark.transform); lay(pole, "MarkPole", 0.05f, mark.transform); lay(scar, "Scar_0", 0f, go.transform); lay(wave, "Wave_0", 0f, go.transform);
            Transform sc = go.transform.Find("Scar_0"), wv = go.transform.Find("Wave_0");
            for (int i = 0; i < count; i++)
            {
                System.Func<Transform, string, Transform> dup = (x, name) => { if (i == 0) return x; Transform q = Object.Instantiate(x.gameObject, go.transform).transform; q.name = name + i; return q; };
                m.rocks[i] = dup(hold.transform, "Meteor_"); m.cores[i] = m.rocks[i].GetChild(0); m.marks[i] = dup(mark.transform, "Mark_"); m.scars[i] = dup(sc, "Scar_"); m.waves[i] = dup(wv, "Wave_");
                m.signs[i] = new WarnSign { fill = m.marks[i].GetChild(0), ring = m.marks[i].GetChild(1).GetComponent<Renderer>(), beam = m.marks[i].GetChild(2).GetComponent<Renderer>(), beamPower = 0.6f };
            }
            for (int i = 0; i < count; i++) foreach (Transform x in new[] { m.rocks[i], m.marks[i], m.scars[i], m.waves[i] }) x.gameObject.SetActive(false);
            m.dust = k.Puff("Dust", N.C(0xb9bdc9), 3.4f, 15f, 1.7f, 0f, 3f, 0.3f, Vector3.zero, go.transform); m.sparks = k.Puff("Embers", N.C(0xff9a3a), 1.1f, 24f, 0.9f, 0f, 2f, 0.8f, Vector3.zero, go.transform); ParticleSystem.ShapeModule sh = m.sparks.shape; sh.angle = 40f;
        }

        private static void Lander(Vector3 q)
        {
            if (c.MinDistanceToRoads(q) < 26f) return;
            q = Foot(q); k.Take(q, 10f); p.Piece("Pouso", q, N.Yaw(150f), 1.15f);
        }

        private static void Rocket(Vector3 q)
        {
            if (c.MinDistanceToRoads(q) < 28f) return;
            q = Foot(q); k.Take(q, 13f); p.Piece("Foguete", q + Vector3.up * 0.3f, N.Yaw(130f), 1.25f);
        }

        private static void Rocks()
        {
            for (int i = 0; i < 420; i++)
            {
                Vector3 q = new Vector3(c.Range(-340f, 340f), 0f, c.Range(-300f, 360f));
                float r = c.Range(0.8f, 4.5f);
                if (!k.Free(q, r * 1.4f, 5f)) continue;
                q.y = Floor(q.x, q.z);
                p.tex = Paint.Reboco; p.Rock(q, new Vector3(r, r * c.Range(0.6f, 1.1f), r * c.Range(0.7f, 1.2f)), k.Shade(N.C(0x8a8f9e), 0.12f), i * 1.37f, 0.5f, r > 2f ? 10 : 7, r > 2f ? 7 : 5, N.Yaw(i * 37f));
            }
            p.tex = 0;
        }

        public static string Generate() { MapAssets.ClearCache(); return MapBuilder.Build(Create()); }
    }
}
