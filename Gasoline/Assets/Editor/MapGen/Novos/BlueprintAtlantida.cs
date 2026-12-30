using System.Collections.Generic;
using UnityEngine;
using Gasoline.Proposals;
using K = Gasoline.EditorTools.ProposalKit;
using N = Gasoline.EditorTools.NovosKit;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// ATLÂNTIDA (protótipo). Cidade no fundo do mar: anel de fora com gêiseres de bolha e túnel de vidro, anel de dentro em
    /// volta do templo, onde um polvo com cone de trânsito na cabeça bate os tentáculos. Na volta 2 ele quebra o túnel e o mar entra. Traçado: tracks5.py.
    /// </summary>
    public static class BlueprintAtlantida
    {
        private const float Ground = -0.6f;
        private static NovosKit k;
        private static Paint p;
        private static MapBuildContext c;

        public static MapBlueprint Create()
        {
            MapBlueprint bp = new MapBlueprint();
            bp.trackId = "atlantida"; bp.displayName = "Atlântida"; bp.sceneName = "GS_Map_12_Atlantida";
            bp.signatureEvent = "O polvo quebra o túnel e o mar entra";
            bp.description = "Corra na cidade do fundo do mar: gêiseres de bolha, túnel de vidro e um polvo de mau humor.";
            bp.controlPoints = NovosTrackData.Atlantida;
            bp.laps = 3; bp.gridSize = 6; bp.roadWidth = 20f; bp.nodeSpacing = 6f;
            bp.shoulderWidth = 2f; bp.shoulderDrop = 0.05f; bp.wallHeight = 12f; bp.checkpointCount = 16; bp.randomSeed = 2077;
            bp.shoulderColor = N.C(0xd9c48a); bp.wallColor = N.C(0x8fd8d2); bp.groundColor = N.C(0x4f8f96);
            bp.groundSize = 1600f; bp.groundY = Ground;
            bp.sunEuler = new Vector3(62f, 30f, 0f); bp.sunColor = N.C(0xb8f4ff); bp.sunIntensity = 0.62f;
            bp.ambientColor = N.C(0xa2cddc); bp.fogColor = N.C(0x1f7fa6); bp.fogDensity = 0.0042f;
            bp.boostPads.Add(K.TNear(bp, new Vector3(-178f, 2f, -50f)));
            bp.dressSet = Dress;
            bp.buildEvents = N.Combat;
            return bp;
        }

        private static float Floor(float x, float z)
        {
            float d = c.MinDistanceToRoads(new Vector3(x, 0f, z));
            return Ground + Mathf.SmoothStep(0f, 1f, (d - 18f) / 40f) * (2.6f + Paint.Fbm(x, z, 72f, 5, 9f) * 7.5f) + Mathf.Max(0f, new Vector2(x, z).magnitude - 270f) * 0.22f;
        }

        private static void Dress(MapBuildContext ctx)
        {
            c = ctx; k = new NovosKit(ctx, 1.6f, 0.45f, "AtlantidaKit", "AT"); p = k.p; Paint.Rich(k.mat, 0.95f, 0.9f, 0.22f, 0.9f); k.skirtTex = Paint.Cantaria; k.roadSea = 0.42f; k.depth = 0.4f; k.roadDust = new Color(0.82f, 0.73f, 0.50f, 0.62f); k.roadCrack = 0.45f;
            K.HideGantry(ctx);
            k.Sky("Gasoline/DeepSky", N.C(0xa8f4f8), N.C(0x2f9dbd), ctx.blueprint.fogColor, "_SunDir", new Vector3(0.2f, 1f, 0.1f)); RenderSettings.skybox.SetTexture("_Noise", Paint.Noise());
            k.HideGround();
            k.Land(-420f, -420f, 70, 70, 12f, Floor, (q, up) => Color.Lerp(N.C(0xcdb98a), N.C(0x4f9a92), Mathf.Clamp01(0.5f + Paint.Fbm(q.x, q.z, 60f, 5, 2f) * 1.4f + (1f - up) * 3f)), null, (q, up) => up < 0.90f ? Paint.Rocha : Paint.Areia);
            k.roadGlow = 0.8f;
            Marks();
            k.SkirtAll(q => Mathf.Max(Ground, q.y - 2f), 0f, N.C(0xe3d3a2), N.C(0x9c9470), 0f, true);
            k.Pillars(ctx.points, 24f, Ground, N.C(0xe9dcb4), new Vector3(4f, 0f, 4f));
            int t0 = ctx.NodeNear(new Vector3(75f, 0f, 170f)), t1 = ctx.NodeNear(new Vector3(-90f, 0f, 170f));
            Glass(t0, t1);
            k.Start(N.C(0xe9dcb4), N.C(0xf4fbf4), N.C(0x16706f), Paint.Marmore);
            Octopus(); Geysers(); Chests(); Wreck(new Vector3(-250f, 0f, 60f)); City(); Life();
            Deep();
            k.Finish();
        }

        /// <summary>O que faz parecer fundo do mar: fachos descendo da superfície, partículas soltas, colunas de bolha e a câmera molhada.</summary>
        private static void Deep()
        {
            List<NovosLight.Beam> all = new List<NovosLight.Beam>(); Vector3 up = new Vector3(0.2f, 1f, 0.1f).normalized;
            for (int i = 0; i < c.NodeCount; i += 5) { Vector3 q = c.SidePoint(i, (i % 2 == 0 ? -1f : 1f) * c.Range(14f, 34f)); all.Add(new NovosLight.Beam { foot = q - up * 4f, axis = up, length = c.Range(48f, 74f), width = c.Range(3.5f, 8f), phase = i * 1.3f }); }
            for (int i = 0; i < 26; i++) { Vector3 q = N.Yaw(i * 137.5f) * new Vector3(0f, 0f, 40f + i * 9f); all.Add(new NovosLight.Beam { foot = q - up * 4f, axis = up, length = 80f, width = c.Range(5f, 11f), phase = i * 2.1f }); }
            NovosLight.Beams(k, all, new Color(0.55f, 0.95f, 1f), 0.32f, 0.5f, 210f);
            ParticleSystem m = k.Bubbles("Motes", 0.2f, 0.35f, 2.6f, 40f, 1f, Vector3.zero, k.root, 160);
            ParticleSystem.MainModule mm = m.main; mm.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.24f); mm.simulationSpace = ParticleSystemSimulationSpace.World; mm.gravityModifier = 0f; mm.startColor = new Color(0.8f, 1f, 0.98f, 0.55f);
            ParticleSystem.ShapeModule sh = m.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(44f, 18f, 42f);
            m.gameObject.AddComponent<DeepWaterMotes>();
            for (int i = 0; i < 9; i++) { int n = i * c.NodeCount / 9 + 3; Vector3 q = c.SidePoint(n, (i % 2 == 0 ? 1f : -1f) * (k.edge + 7f)); q.y = Floor(q.x, q.z); ParticleSystem v = k.Bubbles("Vent_" + i, 0.8f, 5f, 3.2f, 7f, 0.8f, q, k.root, 26); ParticleSystem.MainModule vm = v.main; vm.playOnAwake = true; }
            DeepWaterFX fx = NovosLight.Get<DeepWaterFX>(NovosLight.Grade(k, -3f, 12f, 10f, 1.0f)); fx.enabled.Override(true); fx.wave.Override(0.0045f); fx.rays.Override(0.5f); fx.edge.Override(0.75f); UnityEditor.EditorUtility.SetDirty(fx);
        }

        private static void Rings(Paint into, int from, int to, string name, Transform parent = null)
        {
            k.Tunnel(from, to, k.edge + 1.2f, 10.5f, false, 3, Color.white, Color.white, N.C(0x8ff3ff), 0.75f, into);
            // o vidro entre os aros, e as longarinas correndo exatamente em cima dele
            Paint pane = new Paint { shade = 0f }; const int n = 12;
            for (int i = from; i < to; i++)
                for (int j = 0; j < n; j++)
                {
                    float a = Mathf.PI * j / n, b = Mathf.PI * (j + 1) / n; float up = Mathf.Sin((a + b) * 0.5f); Color g = new Color(0.55f + 0.35f * up, 0.92f, 1f, 1f);
                    pane.Quad(k.Vault(i, a, k.edge + 1.2f, 10.5f), k.Vault(i, b, k.edge + 1.2f, 10.5f), k.Vault(i + 1, b, k.edge + 1.2f, 10.5f), k.Vault(i + 1, a, k.edge + 1.2f, 10.5f), g);
                    if (j == 3 || j == 6 || j == 9) into.Bar(k.Vault(i, a, k.edge + 1.2f, 10.5f), k.Vault(i + 1, a, k.edge + 1.2f, 10.5f), 0.3f, N.C(0xd7fbff));
                }
            Material m = ToyBatcher.Mat("Assets/Generated/Maps/Materials/", "NV_atlantida_Glass", "Gasoline/Bubble"); m.mainTexture = null; m.color = new Color(0.62f, 0.95f, 1f, 0.17f);
            k.Loose(pane, name, Vector3.zero, Quaternion.identity, parent).GetComponent<MeshRenderer>().sharedMaterial = m;
        }

        /// <summary>Túnel de vidro. Na volta 2 um tentáculo enorme cai no meio dele: o vidro estoura e a água leva quem passa por baixo do rombo.</summary>
        private static void Glass(int t0, int t1)
        {
            int m0 = (t0 + t1) / 2 - 5, m1 = m0 + 9, mid = m0 + 4;
            Rings(p, t0, m0, "GlassA"); Rings(p, m1, t1, "GlassB");
            Paint whole = new Paint(); GameObject glass = c.PlaceEmpty("TunnelWhole", Vector3.zero, Quaternion.identity, k.root); Rings(whole, m0, m1, "GlassWhole", glass.transform);
            k.Loose(whole, "TunnelRings", Vector3.zero, Quaternion.identity, glass.transform);
            // o que sobra: tocos tortos de aro nas beiradas
            Paint rest = new Paint(); rest.glow = 0.6f;
            for (int i = m0; i <= m1; i += 2) foreach (float s in new[] { -1f, 1f })
            {
                Vector3 q = c.SidePoint(i, s * (k.edge + 1f)); float h = 2.5f + (i * 7 % 5);
                rest.Bar(q, q + Vector3.up * h + c.NodeRight(i) * s * h * 0.25f, 0.8f, N.C(0x8ff3ff), 0.3f);
            }
            GameObject broken = k.Loose(rest, "TunnelBroken", Vector3.zero, Quaternion.identity); broken.SetActive(false);

            GameObject ev = c.PlaceEmpty("GrandEvent", c.NodePos(mid), Quaternion.identity, k.root);
            Vector3 inward = K.Flat(new Vector3(0f, 0f, 0f) - c.NodePos(mid)), at = c.NodePos(mid) + inward * 40f + Vector3.up * 9.5f;
            // o braço vem do corpo do polvo: passa em arco por cima do anel de dentro, mergulha e dobra na frente do túnel
            System.Func<float, float, float, Vector3> pol = (ang, r, y) => new Vector3(Mathf.Cos(ang * Mathf.Deg2Rad) * r, y, Mathf.Sin(ang * Mathf.Deg2Rad) * r);
            k.Hose("ArmArch", new[] { pol(67f, 6f, 15f), pol(67f, 20f, 21f), pol(68f, 38f, 31f), pol(70f, 62f, 37f), pol(75f, 88f, 34f), pol(82f, 110f, 23f), at - inward * -9f + Vector3.up * 3.5f, at }, new[] { 6.2f, 6.2f, 6f, 5.7f, 5.4f, 5f, 4.6f, 4.4f }, Pink, Spot, Belly, Skin(), 4, true);
            Color skin = Pink, belly = Belly;
            GameObject root = c.PlaceEmpty("GiantArm", at, Quaternion.LookRotation(-inward), ev.transform);
            Tentacle arm = k.Limb("LimbGiant", root.transform, 74f, 4.4f, 0.7f, 14, skin, Spot, belly, Skin(), 9);
            arm.raised = -82f; arm.sway = 7f; arm.speed = 1.1f; arm.flatRoot = -6f;

            // a água: uma faixa rápida do lado de fora
            int end = t1 + 16;
            GameObject tor = c.PlaceEmpty("Torrent", c.NodePos(mid), Quaternion.identity, ev.transform);
            Torrent t = tor.AddComponent<Torrent>();
            List<Vector3> path = new List<Vector3>(); for (int i = mid - 1; i <= end; i++) path.Add(c.NodePos(i));
            t.path = path.ToArray(); t.lane = 4.8f; t.halfWidth = 5.6f; t.flow = 60f; t.grab = 1.1f; t.swirl = 5f; t.floatSpeed = 24f; t.sideLane = 0.5f;
            t.splash = k.Bubbles("Splash", 1.5f, 9f, 0.7f, 0f, 1.6f, path[0], tor.transform, 90);
            GameObject flow = Flow(mid - 1, end, 4.8f, 5.6f, ev.transform); flow.SetActive(false);
            ParticleSystem jet = k.Bubbles("Jet", 3.4f, 26f, 0.8f, 60f, 3.4f, c.SidePoint(mid, 5f, 15f), ev.transform, 60); jet.transform.rotation = Quaternion.LookRotation(Vector3.down);
            ParticleSystem shards = k.Puff("Shards", N.C(0xd8fbff), 1.1f, 20f, 1.4f, 0f, 7f, 2.2f, c.NodePos(mid) + Vector3.up * 9f, ev.transform);
            Burst(shards, 50);

            GrandEvent g = ev.AddComponent<GrandEvent>();
            g.track = c.track; g.lap = 2; g.fraction = Mathf.Max(0.01f, mid / (float)c.NodeCount - 0.095f);
            g.tentacle = arm; g.tentaclePose = new AnimationCurve(new Keyframe(0f, 0.25f), new Keyframe(1.5f, 0f), new Keyframe(1.7f, 0f), new Keyframe(1.95f, 1f), new Keyframe(3.1f, 1f), new Keyframe(5f, 0.2f));
            g.torrent = t; g.torrentAt = 2.1f; g.waveAt = 1.97f; g.waveCenter = c.NodePos(mid); g.waveReach = 30f; g.wavePush = 7f; g.waveLift = 3f;
            g.cues = new[] { new GrandEvent.Cue { at = 1.96f, off = new[] { glass }, on = new[] { broken, flow }, play = new[] { shards, jet }, shake = 1f, shakeSeconds = 0.9f, shakeReach = 160f } };
        }

        public static void Burst(ParticleSystem ps, int count)
        {
            ParticleSystem.MainModule m = ps.main; m.loop = false; m.duration = 1f;
            ParticleSystem.EmissionModule e = ps.emission; e.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
        }

        private static GameObject Flow(int from, int to, float lane, float half, Transform parent)
        {
            List<Vector3> v = new List<Vector3>(); List<int> t = new List<int>();
            for (int i = from; i <= to; i++)
            {
                float w = half * Mathf.Clamp01((i - from + 1) / 3f) * Mathf.Clamp01((to - i + 1) / 5f);
                v.Add(c.SidePoint(i, lane - w, 0.14f)); v.Add(c.SidePoint(i, lane + w, 0.14f));
                if (i == to) break;
                int a = (i - from) * 2; foreach (int x in new[] { a, a + 2, a + 3, a, a + 3, a + 1 }) t.Add(x);
            }
            Mesh m = new Mesh(); m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            Material w2 = ToyBatcher.Mat("Assets/Generated/Maps/Materials/", "NV_atlantida_Flow", "Gasoline/SimpleSea");
            w2.SetColor("_Deep", N.C(0x35c4e6)); w2.SetColor("_Far", N.C(0xb8f6ff)); w2.SetFloat("_Glint", 0.9f); w2.SetFloat("_Scale", 0.55f);
            return ToyBatcher.Renderer("Flow", MapAssets.SaveMesh(m, "atlantida", "Flow"), w2, parent);
        }

        private static readonly Color Pink = N.C(0xff5596), Spot = N.C(0xd8307c), Belly = N.C(0xffb0d0);

        /// <summary>Pele do polvo inteiro: corpo, braços parados e braços que mexem usam o mesmo material e as mesmas manchas.</summary>
        private static Material Skin()
        {
            Material m = ToyBatcher.Mat(N.Art, "AT_Skin", "Gasoline/ToyMat"); Paint.Rich(m, 0.75f, 1.1f, 0.16f, 0.5f);
            m.SetFloat("_Gloss", 1.5f); m.SetFloat("_Rim", 0.55f); m.SetFloat("_Wind", 0f); m.SetColor("_EnvHigh", N.C(0xe4fbff)); m.SetColor("_EnvLow", N.C(0x6a2a72));
            return m;
        }

        /// <summary>Faixas de luz no asfalto, para ler a curva debaixo d'água.</summary>
        private static void Marks()
        {
            p.glow = 0.5f;
            for (int i = 0; i < c.NodeCount; i += 2)
            {
                Vector3 r = c.NodeRight(i) * 0.3f, u = Vector3.up * 0.06f;
                p.Face(c.NodePos(i) - r + u, c.NodePos(i) + r + u, Vector3.Lerp(c.NodePos(i), c.NodePos(i + 1), 0.6f) + r + u, Vector3.Lerp(c.NodePos(i), c.NodePos(i + 1), 0.6f) - r + u, Vector3.up, N.C(0x9ff5e6), N.C(0x9ff5e6));
            }
            p.glow = 0f;
        }

        private static void Octopus()
        {
            Color skin = Pink, belly = Belly, stone = N.C(0xe9dcb4); float[] angles = { 150f, 95f, 40f, -20f, -75f, -130f, 190f };
            k.Take(Vector3.zero, 74f);
            for (int i = 0; i < 4; i++) { p.tex = Paint.Marmore; p.Cone(new Vector3(0f, Ground + i * 3f, 0f), 52f - i * 9f, 52f - i * 9f, 3f, 32, k.Shade(stone, 0.05f)); p.Cone(new Vector3(0f, Ground + i * 3f + 2.5f, 0f), 52.7f - i * 9f, 52.7f - i * 9f, 0.55f, 32, k.Shade(stone, 0.03f)); p.tex = 0; }
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f; Vector3 q = N.Yaw(a) * new Vector3(0f, Ground + 5.9f, 38.5f); bool busy = Mathf.Abs(Mathf.DeltaAngle(90f - a, 67f)) < 13f;
                foreach (float w in angles) busy |= Mathf.Abs(Mathf.DeltaAngle(90f - a, w)) < 11f;   // onde passa um braço não tem coluna
                if (!busy) p.Piece(i % 3 == 1 ? "Coluna_B" : "Coluna_A", q, N.Yaw(a), 1.05f);
            }
            GameObject go = c.PlaceEmpty("Octopus", new Vector3(0f, 12f, 0f), Quaternion.identity, k.root);
            OctopusBoss boss = go.AddComponent<OctopusBoss>();

            GameObject head = k.kitLoose("PolvoCabeca", go.transform.position, Quaternion.identity, go.transform, "Head"); head.GetComponent<MeshRenderer>().sharedMaterial = Skin();
            GameObject web = k.kitLoose("PolvoSaia", go.transform.position, Quaternion.identity, go.transform, "Web"); web.GetComponent<MeshRenderer>().sharedMaterial = Skin();
            Paint e = new Paint();
            foreach (float s in new[] { -1f, 1f }) { e.Ball(new Vector3(s * 6.9f, 0f, 0f), new Vector3(1.8f, 3.1f, 0.8f), N.C(0x1a1020), 16, 9); e.glow = 0.9f; e.Ball(new Vector3(s * 6.9f + 0.7f, 1.3f, 0.65f), new Vector3(0.5f, 0.75f, 0.25f), Color.white, 9, 6); e.glow = 0f; }
            GameObject pupils = k.Loose(e, "Pupils", head.transform.position + new Vector3(0f, 12.4f, 12.75f), Quaternion.identity, head.transform);
            boss.head = head.transform; boss.pupils = pupils.transform;

            // tentáculos: três batem na pista, os outros só balançam
            boss.arms = new OctopusBoss.Arm[angles.Length];
            Material shadow = ToyBatcher.Mat("Assets/Generated/Maps/Materials/", "NV_atlantida_Shadow", "Gasoline/Bubble"); shadow.mainTexture = null; shadow.color = new Color(0.10f, 0.03f, 0.16f, 0.55f);
            for (int i = 0; i < angles.Length; i++)
            {
                bool slam = i < 3;
                float a = angles[i] * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 road = c.NodePos(NearRing(dir * 92f));
                float baseR = slam ? 60f : 40f;
                GameObject root = c.PlaceEmpty("Arm_" + i, new Vector3(dir.x * baseR, slam ? road.y + 0.9f : 7.6f, dir.z * baseR), Quaternion.LookRotation(dir), go.transform);
                OctopusBoss.Arm arm = new OctopusBoss.Arm { root = root.transform, length = 40f };
                arm.tentacle = k.Limb(slam ? "LimbSlam" + i : "Limb" + i, root.transform, slam ? 42f : 34f, slam ? 3.1f : 2.7f, 0.45f, 12, skin, Spot, belly, Skin(), i);
                // parte parada do braço: sai da membrana do corpo, desce os degraus do templo e termina na junta que se mexe
                System.Func<float, float, Vector3> on = (r, y) => new Vector3(dir.x * r, y, dir.z * r); Vector3 joint = root.transform.position;
                if (slam) k.Hose("ArmBase" + i, new[] { on(18f, 15f), on(24f, 14.4f), on(31f, 12.6f), on(39f, 9.6f), on(48f, 6f), on(55f, (joint.y + 4f) * 0.5f), joint }, new[] { 4.7f, 4.6f, 4.4f, 4.1f, 3.7f, 3.35f, 3.1f }, skin, Spot, belly, Skin(), i, false);
                else k.Hose("ArmBase" + i, new[] { on(18f, 15f), on(24f, 14.2f), on(30f, 12.4f), on(35.5f, 9.8f), joint }, new[] { 4.6f, 4.3f, 3.7f, 3.1f, 2.7f }, skin, Spot, belly, Skin(), i, false);
                arm.tentacle.raised = slam ? -76f : -52f; arm.tentacle.sway = slam ? 8f : 12f;
                if (slam)
                {
                    // aviso no chão: a sombra do próprio tentáculo, com tracejado aceso em volta, crescendo antes da batida
                    Vector3 mid = new Vector3(dir.x * 90f, road.y + 0.12f, dir.z * 90f);
                    GameObject holder = c.PlaceEmpty("MarkRoot_" + i, mid, Quaternion.LookRotation(dir), go.transform);
                    System.Func<float, float> wide = z => Mathf.Lerp(3.5f, 1.7f, (z + 12f) / 24f) + 0.12f * Mathf.Sin(z * 1.7f);
                    // sombra fixa, contorno que pisca, miolo que enche do pé até a ponta e uma cortina de luz para ver de longe
                    Paint dark = new Paint { shade = 0f }, line = new Paint { shade = 0f }, full = new Paint { shade = 0f }, wall = new Paint { shade = 0f };
                    Color clear = new Color(1f, 1f, 1f, 0f);
                    for (float z = -12f; z < 11.9f; z += 1.5f)
                    {
                        float w0 = wide(z), w1 = wide(z + 1.5f);
                        dark.Quad(new Vector3(-w0, 0f, z), new Vector3(-w1, 0f, z + 1.5f), new Vector3(w1, 0f, z + 1.5f), new Vector3(w0, 0f, z), Color.white);
                        full.Quad(new Vector3(-w0, 0f, z + 12f), new Vector3(-w1, 0f, z + 13.5f), new Vector3(w1, 0f, z + 13.5f), new Vector3(w0, 0f, z + 12f), Color.white);
                        foreach (float x in new[] { -1f, 1f }) wall.Quad(new Vector3(x * w0, 0f, z), new Vector3(x * w0 * 0.8f, 9f, z), new Vector3(x * w1 * 0.8f, 9f, z + 1.5f), new Vector3(x * w1, 0f, z + 1.5f), Color.white, clear, clear, Color.white);
                    }
                    for (int j = 0; j < 11; j++) foreach (float x in new[] { -1f, 1f }) { float z = -12f + j * 2.2f, w0 = wide(z) + 0.3f, w1 = wide(z + 1.5f) + 0.3f; line.Face(new Vector3(x * w0, 0f, z), new Vector3(x * (w0 + 0.7f), 0f, z), new Vector3(x * (w1 + 0.7f), 0f, z + 1.5f), new Vector3(x * w1, 0f, z + 1.5f), Vector3.up, Color.white, Color.white); }
                    for (int j = 0; j < 4; j++) { float z = -8f + j * 5f; foreach (float x in new[] { -1f, 1f }) line.Face(new Vector3(0f, 0f, z + 1.7f), new Vector3(0f, 0f, z + 0.8f), new Vector3(x * 1.3f, 0f, z - 0.5f), new Vector3(x * 1.3f, 0f, z + 0.4f), Vector3.up, Color.white, Color.white); }
                    Material sign = ToyBatcher.Mat("Assets/Generated/Maps/Materials/", "NV_atlantida_Sign", "Gasoline/Bubble"); sign.mainTexture = null; sign.color = Color.white;
                    System.Func<Paint, string, float, float, Material, GameObject> lay = (q, name, up, z, m) => { GameObject o = k.Loose(q, name + i, mid + Vector3.up * up + dir * z, holder.transform.rotation, holder.transform); o.GetComponent<MeshRenderer>().sharedMaterial = m; return o; };
                    lay(dark, "Shadow_", 0f, 0f, shadow);
                    arm.sign = new WarnSign { along = true, fill = lay(full, "Fill_", 0.04f, -12f, sign).transform, ring = lay(line, "Dashes_", 0.08f, 0f, sign).GetComponent<Renderer>(), beam = lay(wall, "Curtain_", 0.02f, 0f, sign).GetComponent<Renderer>() };
                    arm.mark = holder.transform; holder.SetActive(false);
                }
                boss.arms[i] = arm;
            }
        }

        /// <summary>Baús do tesouro: parados num monte de areia rente à mureta, sempre no lado de fora de quem faz a curva. Bater abre e solta moedas.</summary>
        private static void Chests()
        {
            GameObject go = c.PlaceEmpty("Treasure", Vector3.zero, Quaternion.identity, k.root); TreasureChest t = go.AddComponent<TreasureChest>();
            int[][] spots = { new[] { 24, -1 }, new[] { 52, -1 }, new[] { 57, 1 }, new[] { 84, -1 }, new[] { 103, 1 }, new[] { 126, -1 } };
            int n = spots.Length; t.chests = new Transform[n]; t.lids = new Transform[n]; t.glow = new GameObject[n];
            Paint ray = new Paint { shade = 0f }; Color no = new Color(1f, 0.85f, 0.35f, 0f), yes = new Color(1f, 0.82f, 0.3f, 0.5f);
            for (int i = 0; i < 4; i++) { Vector3 u = N.Yaw(i * 45f) * Vector3.right; ray.Quad(-u * 0.9f, -u * 2.2f + Vector3.up * 5f, u * 2.2f + Vector3.up * 5f, u * 0.9f, yes, no, no, yes); }
            GameObject body = null, lid = null, rays = null;
            for (int i = 0; i < n; i++)
            {
                float s = spots[i][1]; Vector3 at = c.SidePoint(spots[i][0], s * (c.HalfWidth - 1.6f)); Quaternion q = c.NodeRot(spots[i][0]) * N.Yaw(s * 58f + 180f);
                if (body == null)
                {
                    body = k.kitLoose("Bau", at, q, go.transform, "Chest"); lid = k.kitLoose("BauTampa", at, q, body.transform, "Lid"); lid.transform.localPosition = new Vector3(0f, 1.42f, -0.98f);
                    rays = k.Loose(ray, "ChestRays", at, q, body.transform); rays.transform.localPosition = Vector3.up * 1.2f; Material m = ToyBatcher.Mat("Assets/Generated/Maps/Materials/", "NV_atlantida_Sign", "Gasoline/Bubble"); rays.GetComponent<MeshRenderer>().sharedMaterial = m;
                    t.chests[i] = body.transform; t.lids[i] = lid.transform; t.glow[i] = rays;
                }
                else { Transform b = Object.Instantiate(body, go.transform).transform; b.name = "Chest_" + i; b.SetPositionAndRotation(at, q); t.chests[i] = b; t.lids[i] = b.GetChild(0); t.glow[i] = b.GetChild(1).gameObject; }
            }
            foreach (GameObject g in t.glow) g.SetActive(false);
            Paint coin = new Paint { shade = 0f }; coin.Cone(Vector3.down * 0.06f, 0.5f, 0.5f, 0.12f, 10, N.C(0xffc93a)); coin.Box(Vector3.zero, new Vector3(0.3f, 0.16f, 0.3f), 45f, N.C(0xfff0a0));
            GameObject mould = k.Loose(coin, "Coin", Vector3.zero, Quaternion.identity, go.transform); Mesh mesh = mould.GetComponent<MeshFilter>().sharedMesh; Object.DestroyImmediate(mould);
            ParticleSystem ps = k.Puff("Coins", Color.white, 1f, 13f, 1.5f, 0f, 0.8f, 2.4f, Vector3.zero, go.transform);
            ParticleSystem.MainModule pm = ps.main; pm.startRotation3D = true; pm.startRotationX = pm.startRotationY = pm.startRotationZ = new ParticleSystem.MinMaxCurve(0f, 6.28f); pm.startSize = new ParticleSystem.MinMaxCurve(0.7f, 1.1f);
            ParticleSystem.RotationOverLifetimeModule rot = ps.rotationOverLifetime; rot.enabled = true; rot.separateAxes = true; rot.x = 9f; rot.y = 5f; rot.z = 3f; ParticleSystem.SizeOverLifetimeModule sz = ps.sizeOverLifetime; sz.enabled = false; ParticleSystem.ShapeModule sh = ps.shape; sh.angle = 34f;
            ParticleSystemRenderer pr = ps.GetComponent<ParticleSystemRenderer>(); pr.renderMode = ParticleSystemRenderMode.Mesh; pr.mesh = mesh; pr.sharedMaterial = ToyBatcher.Mat("Assets/Generated/Maps/Materials/", "NV_atlantida_Sign", "Gasoline/Bubble"); t.coins = ps;
        }

        private static int NearRing(Vector3 q)
        {
            int best = 0; float d = 1e9f;
            for (int i = c.NodeCount / 2; i < c.NodeCount; i++) { Vector3 v = c.points[i] - q; v.y = 0f; if (v.sqrMagnitude < d) { d = v.sqrMagnitude; best = i; } }
            return best;
        }

        private static void Geysers()
        {
            Paint b = new Paint { wind = 0.5f, glow = 0.94f, shade = 0f };
            b.Ball(Vector3.zero, new Vector3(3.3f, 2.2f, 3.3f), N.C(0xd9fbff), 18, 6, null, 0f, 0.5f);
            Mesh quad = new Mesh(); quad.vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f), new Vector3(0.5f, -0.5f) }; quad.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            quad.colors = new[] { Color.white, Color.white, Color.white, Color.white }; quad.triangles = new[] { 0, 1, 2, 0, 2, 3 }; quad.RecalculateBounds(); quad = MapAssets.SaveMesh(quad, "atlantida", "BubbleQuad");
            // aviso: anel tracejado, disco que enche e facho de luz; a cor vem do Geyser.cs
            Paint dash = new Paint { shade = 0f }, disc = new Paint { shade = 0f }, pole = new Paint { shade = 0f };
            for (int i = 0; i < 16; i++) { float a0 = i * 22.5f, a1 = a0 + 15f; for (int e = 0; e < 2; e++) { Vector3 u0 = N.Yaw(Mathf.Lerp(a0, a1, e * 0.5f)) * Vector3.forward, u1 = N.Yaw(Mathf.Lerp(a0, a1, e * 0.5f + 0.5f)) * Vector3.forward; dash.Quad(u0 * 4.6f, u0 * 5.5f, u1 * 5.5f, u1 * 4.6f, Color.white); } }
            for (int i = 0; i < 28; i++) { Vector3 u0 = N.Yaw(i * 360f / 28f) * Vector3.forward, u1 = N.Yaw((i + 1) * 360f / 28f) * Vector3.forward; Color rim = new Color(1f, 0.55f, 0.25f, 0.62f), core = new Color(1f, 0.75f, 0.3f, 0.22f); disc.Quad(Vector3.zero, u0 * 4.5f, u1 * 4.5f, Vector3.zero, core, rim, rim, core); }
            for (int i = 0; i < 18; i++) { Vector3 u0 = N.Yaw(i * 20f) * Vector3.forward, u1 = N.Yaw((i + 1) * 20f) * Vector3.forward; Color no = new Color(1f, 1f, 1f, 0f); pole.Quad(u0 * 4.6f, u0 * 4.2f + Vector3.up * 17f, u1 * 4.2f + Vector3.up * 17f, u1 * 4.6f, Color.white, no, no, Color.white); }
            Material sign = ToyBatcher.Mat("Assets/Generated/Maps/Materials/", "NV_atlantida_Sign", "Gasoline/Bubble"); sign.mainTexture = null; sign.color = Color.white;
            GameObject[] mould = null; GameObject first = null;
            int n = 0;
            foreach (int[] g in new[] { new[] { 10, -5 }, new[] { 17, 5 }, new[] { 96, 4 }, new[] { 110, -5 }, new[] { 118, 5 } })
            {
                Vector3 at = c.SidePoint(g[0], g[1]);
                GameObject go = c.PlaceEmpty("Geyser_" + n, at, c.NodeRot(g[0]), k.root);
                // boca do gêiser: anel de pedra raso com fundo escuro, no nível do asfalto
                for (int i = 0; i < 14; i++) { float e = i * Mathf.PI / 7f; Vector3 d = new Vector3(Mathf.Cos(e), 0f, Mathf.Sin(e)); p.tex = Paint.Rocha; p.Rock(at + d * 3.5f, new Vector3(0.95f, 0.16f, 0.75f), k.Shade(N.C(0x8f7f63), 0.12f), i * 2.3f + n, 0.35f, 7, 4, N.Yaw(-e * Mathf.Rad2Deg)); } p.tex = 0;
                p.Cone(at + Vector3.up * 0.03f, 3.3f, 3.2f, 0.04f, 18, N.C(0x12495c)); p.glow = 0.5f; p.Cone(at + Vector3.up * 0.06f, 2.1f, 1.9f, 0.03f, 16, N.C(0x3fd4dc)); p.glow = 0f;
                GameObject dome;
                if (first == null) { dome = first = k.Loose(b, "Dome", at, Quaternion.identity, go.transform); dome.GetComponent<MeshRenderer>().sharedMaterial = N.DomeMat(); }
                else { dome = Object.Instantiate(first, go.transform); dome.transform.SetPositionAndRotation(at, Quaternion.identity); }
                Geyser y = go.AddComponent<Geyser>();
                y.phase = n * 1.3f; y.dome = dome.transform;
                GameObject[] mark = new GameObject[3];
                for (int i = 0; i < 3; i++)
                {
                    if (mould == null) { mark[i] = k.Loose(i == 0 ? dash : i == 1 ? disc : pole, "Sign" + i, at, c.NodeRot(g[0]), go.transform); mark[i].GetComponent<MeshRenderer>().sharedMaterial = sign; }
                    else { mark[i] = Object.Instantiate(mould[i], go.transform); mark[i].transform.SetPositionAndRotation(at, c.NodeRot(g[0])); }
                    mark[i].transform.position += mark[i].transform.up * (i == 0 ? 0.13f : i == 1 ? 0.10f : 0.05f);
                }
                if (mould == null) mould = mark;
                y.ring = mark[0].GetComponent<Renderer>(); y.fill = mark[1].transform; y.beam = mark[2].GetComponent<Renderer>(); y.ring.enabled = y.beam.enabled = false; mark[1].SetActive(false);
                y.simmer = k.Bubbles("Simmer", 0.9f, 4f, 1f, 16f, 2.4f, at, go.transform, 20);
                y.bubbles = k.Bubbles("Bubbles", 3f, 21f, 1.15f, 34f, 1.5f, at, go.transform, 44);
                y.pop = k.Bubbles("Pop", 1.1f, 11f, 0.6f, 0f, 1.5f, at, go.transform, 40); ParticleSystem.ShapeModule all = y.pop.shape; all.shapeType = ParticleSystemShapeType.Sphere;
                y.wrap = ToyBatcher.Renderer("Wrap", quad, N.BubbleMat(), go.transform).transform; y.wrap.gameObject.isStatic = false;
                n++;
            }
        }

        /// <summary>Cidade e recife com o kit procedural (ArtSource/NovosMapas/atlantida.py): construções longe, coral perto da pista.</summary>
        private static void City()
        {
            string[] big = { "Templo_A", "Torre_A", "Templo_B", "Torre_B", "Torre_C", "Templo_C", "Torre_A" };
            for (int i = 0; i < 260; i++)
            {
                Vector3 q = N.Yaw(c.Range(0f, 360f)) * new Vector3(0f, 0f, c.Range(100f, 330f)); string name = big[i % 7]; float size = name[1] == 'e' ? 13f : 6.5f;
                if (!k.Free(q, size, 5.5f)) continue;
                k.Take(q, size + 3f); q.y = Floor(q.x, q.z) - 0.5f; p.Piece(name, q, N.Yaw(Mathf.Atan2(-q.x, -q.z) * Mathf.Rad2Deg + c.Range(-35f, 35f)), c.Range(0.95f, 1.3f), c.Range(0.94f, 1.06f));
            }
            for (int i = 0; i < 60; i++)
            {
                Vector3 q = N.Yaw(i * 137.5f) * new Vector3(0f, 0f, 70f + i * 4.4f); if (!k.Free(q, 11f, 4f)) continue;
                k.Take(q, 11f); q.y = Floor(q.x, q.z) - 1f; p.Piece(i % 2 == 0 ? "Arco_A" : "Arco_B", q, N.Yaw(i * 73f), c.Range(1f, 1.5f));
            }
            // recife: tufos de uma mesma família, com pedra no meio, mais denso na beira da pista
            string[][] reef = { new[] { "Galho_A", "Leque_A", "Anemona_A", "Cerebro_B" }, new[] { "Galho_B", "Leque_C", "Esponja_B", "Mesa" }, new[] { "Galho_C", "Leque_B", "Esponja_A", "Cerebro_A" }, new[] { "Alga_A", "Alga_C", "Alga_B", "Alga_A" } };
            for (int i = 0; i < 430; i++)
            {
                bool rim = i < 260; Vector3 q = rim ? c.SidePoint(c.rng.Next(c.NodeCount), (c.Chance(0.5f) ? 1f : -1f) * (k.edge + c.Range(4.5f, 20f))) : N.Yaw(c.Range(0f, 360f)) * new Vector3(0f, 0f, c.Range(60f, 300f));
                if (!k.Free(q, 3.2f, 2.5f)) continue;
                k.Take(q, 3.6f); string[] set = reef[i % 4]; float far = c.MinDistanceToRoads(q); if (far > 46f) set = reef[3];
                if (i % 3 == 0) p.Piece(i % 2 == 0 ? "Rocha_A" : "Rocha_B", new Vector3(q.x, Floor(q.x, q.z) - 0.4f, q.z), N.Yaw(i * 41f), c.Range(0.7f, 1.2f));
                int many = far > 46f ? 1 : 3;
                for (int j = 0; j < many; j++)
                {
                    Vector3 o = q + N.Yaw(j * 120f + i * 31f) * new Vector3(0f, 0f, j == 0 ? 0f : c.Range(1.8f, 3.1f)); o.y = Floor(o.x, o.z) - 0.15f; float up = j == 0 && i % 3 == 0 ? 1.4f : 0f;
                    p.Piece(set[(i / 4 + j) % 4], o + Vector3.up * up, N.Yaw(c.Range(0f, 360f)), c.Range(0.75f, 1.35f) * (j == 0 ? 1.25f : 0.9f), c.Range(0.9f, 1.1f));
                }
            }
            for (int i = 0; i < 40; i++)
            {
                Vector3 q = c.SidePoint(c.rng.Next(c.NodeCount), (i % 2 == 0 ? 1f : -1f) * (k.edge + c.Range(3.5f, 8f))); if (!k.Free(q, 1.8f, 2f)) continue;
                k.Take(q, 2.4f); q.y = Floor(q.x, q.z); p.Piece(i % 3 == 0 ? "Concha" : i % 3 == 1 ? "Estrela" : "Coluna_B", q, N.Yaw(i * 77f), i % 3 == 2 ? 0.8f : c.Range(0.9f, 1.5f));
            }
        }

        private static void Life()
        {
            for (int g = 0; g < 9; g++)
            {
                Paint b = k.New(); string kind = "Peixe_" + "ABC"[g % 3];
                for (int i = 0; i < 9; i++) b.Piece(kind, new Vector3(Mathf.Sin(i * 2.1f) * 4.6f, Mathf.Cos(i * 1.7f) * 2.8f, i * 2f - 8f), N.Yaw(Mathf.Sin(i * 3.3f) * 9f), 0.85f + i % 4 * 0.16f);
                float r = 60f + g * 24f, y = 17f + g % 3 * 6f; Vector3 at = N.Yaw(g * 77f) * new Vector3(r, y, 0f);
                // cada cardume dá a volta olhando para a frente (tangente do círculo)
                k.Move(k.Loose(b, "Fish_" + g, at, N.Yaw(g * 77f + 180f)), SceneryMotion.Kind.Orbit, 9f + g % 4 * 3f, 0.6f, g, new Vector3(0f, y, 0f), 2f);
            }
            k.Move(k.kitLoose("Baleia", new Vector3(150f, 58f, 0f), N.Yaw(180f), null, "Whale"), SceneryMotion.Kind.Orbit, 5f, 0.5f, 0f, new Vector3(0f, 58f, 0f), 6f);
        }

        private static void Wreck(Vector3 q) { k.Take(q, 24f); q.y = Floor(q.x, q.z) - 1.5f; p.Piece("Naufragio", q, Quaternion.Euler(-7f, 40f, 17f), 1.1f); }

        public static string Generate() { MapAssets.ClearCache(); return MapBuilder.Build(Create()); }
    }
}
