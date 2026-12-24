using System.Collections.Generic;
using UnityEngine;
using Gasoline.Events;
using Gasoline.FX;
using Gasoline.MapFlow;
using Gasoline.Track;
using D = Gasoline.EditorTools.IslandTrackData;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// MAPA 5 — ILHA DO VULCÃO (o mapa lúdico)
    ///
    /// Versão nova da ideia da Rodovia Industrial (circuito largo com um salto). A Rodovia continua
    /// intacta. Sequência: praia, curva da concha, esses da selva, volta por fora do vulcão subindo
    /// 13 m, rampa com salto, dois grampos, descida, píer em S com o caranguejo e a curva final.
    ///
    /// EVENTO: na volta 2 o vulcão entra em erupção, a lava fecha a volta de fora e a boca de pedra
    /// abre: o caminho passa a ser por DENTRO do vulcão. Na volta 3 o céu vira cinza e brasa.
    ///
    /// Os pontos saem de ArtSource/Island/track.py; as peças, de ArtSource/Island/kit.py.
    /// </summary>
    public static class BlueprintIsland
    {
        // desvio: arco R 40, reta de 96 m pela caverna, arco R 40 (tangente nas duas pontas)
        private static readonly Vector3 Fork = new Vector3(225.26f, 0f, 259.84f);
        public static readonly Vector3 CaveA = new Vector3(207.5f, 0f, 312.4f);
        public static readonly Vector3 CaveB = new Vector3(133.2f, 0f, 360.7f);

        public static MapBlueprint Create()
        {
            MapBlueprint bp = new MapBlueprint();
            bp.trackId = "ilhavulcao";
            bp.displayName = "Ilha do Vulcão";
            bp.sceneName = "GS_Map_05_IlhaVulcao";
            bp.signatureEvent = "O vulcão acorda e o atalho passa por dentro dele";
            bp.description = "Ilha tropical: praia, selva, salto na encosta do vulcão e píer com caranguejo gigante.";
            bp.controlPoints = D.Points;
            bp.roadWidth = 21f;
            bp.nodeSpacing = 6f;
            bp.shoulderWidth = 3f;
            bp.shoulderDrop = 0.12f;
            bp.wallHeight = 14f;       // segura quem sai torto do salto
            bp.checkpointCount = 14;
            bp.laps = 3;
            bp.gridSize = 6;
            bp.randomSeed = 5505;
            bp.roadColor = new Color(0.60f, 0.55f, 0.58f);
            bp.shoulderColor = new Color(0.9f, 0.3f, 0.25f);
            bp.groundColor = new Color(0.1f, 0.4f, 0.6f);
            bp.groundSize = 1900f;
            bp.groundCenter = new Vector2(10f, 195f);
            bp.groundY = -9f;          // fundo do mar, invisível

            bp.sunEuler = new Vector3(47f, -38f, 0f);
            bp.sunColor = new Color(1f, 0.93f, 0.76f);
            bp.sunIntensity = 0.85f;
            bp.ambientColor = new Color(0.44f, 0.50f, 0.60f);
            bp.fogColor = new Color(0.70f, 0.90f, 0.98f);
            bp.fogDensity = 0.0017f;

            bp.detours.Add(Volcano(bp));
            bp.boostPads.Add(T(D.S_salto + 11f));
            bp.boostPads.Add(T(D.S_praia2 + 8f));
            bp.boostPads.Add(T(D.S_chegada + 66f));
            bp.dressSet = DressSet;
            bp.buildEvents = BuildEvents;
            return bp;
        }

        private static float T(float s) { return Mathf.Repeat(s, D.Total) / D.Total; }

        private static DetourSpec Volcano(MapBlueprint bp)
        {
            DetourSpec v = new DetourSpec();
            v.routeId = "vulcao";
            v.entryT = T(D.S_subida);
            v.exitT = T(D.S_salto + 11f);
            v.width = 15f;
            v.checkpoints = 2;
            List<Vector3> main, tans;
            Gasoline.Util.TrackSpline.Sample(bp.controlPoints, bp.nodeSpacing, out main, out tans);
            List<Vector3> p = new List<Vector3>();
            Vector2 c1 = new Vector2(188.8f, 276.9f), c2 = new Vector2(108.3f, 329.2f);
            for (int a = -10; a <= 57; a += 15) p.Add(new Vector3(c1.x + 40f * Mathf.Cos(a * Mathf.Deg2Rad), 0f, c1.y + 40f * Mathf.Sin(a * Mathf.Deg2Rad)));
            for (int k = 0; k < 5; k++) p.Add(Vector3.Lerp(new Vector3(210.6f, 0f, 310.4f), new Vector3(130.1f, 0f, 362.7f), (k + 0.5f) / 5f));
            for (int a = 65; a <= 125; a += 15) p.Add(new Vector3(c2.x + 40f * Mathf.Cos(a * Mathf.Deg2Rad), 0f, c2.y + 40f * Mathf.Sin(a * Mathf.Deg2Rad)));
            // altura: colada na pista principal nas pontas, rampa contínua no meio
            int first = -1, last = -1;
            float[] y = new float[p.Count];
            for (int i = 0; i < p.Count; i++)
            {
                float best = 9999f;
                for (int k = 0; k < main.Count; k++)
                {
                    float dx = main[k].x - p[i].x, dz = main[k].z - p[i].z, dd = Mathf.Sqrt(dx * dx + dz * dz);
                    if (dd < best) { best = dd; y[i] = main[k].y; }
                }
                if (best > 22f) { if (first < 0) first = i; last = i; }
            }
            first = Mathf.Max(1, first); last = Mathf.Min(p.Count - 2, last);
            for (int i = 0; i < p.Count; i++)
                p[i] = new Vector3(p[i].x, i > first - 1 && i < last + 1 ? Mathf.Lerp(y[first - 1], y[last + 1], Mathf.InverseLerp(first - 1, last + 1, i)) : y[i], p[i].z);
            v.controlPoints = p.ToArray();
            return v;
        }

        private static IslandDresser _d;

        private static void DressSet(MapBuildContext ctx)
        {
            Material sky = IslandBatcher.Mat("IS_Sky", "Gasoline/IslandSky");
            sky.SetVector("_SunDir", -ctx.sun.transform.forward);
            RenderSettings.skybox = sky;
            ctx.sun.shadowStrength = 0.7f;

            Transform start = ctx.trackRoot.Find("StartGantry");
            if (start != null) start.gameObject.SetActive(false);
            Transform ground = ctx.root.Find("Ground");
            if (ground != null) ground.GetComponent<Renderer>().enabled = false;

            _d = new IslandDresser(ctx);
            _d.Dress();

            // salto: impulso um pouco menor que o padrão (com o cheio o voo passava de 100 m e caía em cima
            // do grampo) e mais folga no resgate, que devolvia para trás da rampa quem voava 2 s
            BoostPad ramp = ctx.trackRoot.Find("BoostPads/BoostPad_0").GetComponent<BoostPad>();
            ramp.speedMultiplier = 1.42f; ramp.instantPush = 10f;
            ctx.director.offTrackSeconds = 3.2f;

            // caiu no mar: volta para a pista
            GameObject sea = ctx.PlaceEmpty("SeaRespawn", new Vector3(10f, -5.5f, 195f), Quaternion.identity, ctx.trackRoot);
            BoxCollider box = sea.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = new Vector3(1500f, 4f, 1500f);
            sea.AddComponent<RespawnZone>().hudMessage = "TCHIBUM!";

            IslandProps props = ctx.PlaceEmpty("IslandProps", Vector3.zero, Quaternion.identity, ctx.systemsRoot).AddComponent<IslandProps>();
            props.floaters = _d.floaters.ToArray();
            props.claws = _d.claws.ToArray();
        }

        // ------------------------------------------------------------------

        private static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++) { Transform f = FindDeep(root.GetChild(i), name); if (f != null) return f; }
            return null;
        }

        /// <summary>Parede lisa invisível ao longo de uma linha: o carro escorrega em vez de enganchar.</summary>
        private static void Slide(MapBuildContext ctx, List<Vector3> line, Transform parent, float push)
        {
            for (int i = 0; i < line.Count - 1; i++)
            {
                Vector3 along = line[i + 1] - line[i]; along.y = 0f;
                if (along.magnitude < 0.1f) continue;
                Quaternion q = Quaternion.LookRotation(along.normalized, Vector3.up);
                GameObject go = ctx.PlaceEmpty("SlideWall_" + i, (line[i] + line[i + 1]) * 0.5f + q * Vector3.right * push + Vector3.up * 4f, q, parent);
                go.AddComponent<BoxCollider>().size = new Vector3(1.6f, 12f, along.magnitude + 0.6f);
            }
        }

        private static ParticleSystem Particles(MapBuildContext ctx, string name, Vector3 pos, Transform parent, string material, Color a, Color b, float rate, int max,
                                                float life, float speed, float size, float gravity, float angle, float radius)
        {
            GameObject go = ctx.PlaceEmpty(name, pos, Quaternion.Euler(-90f, 0f, 0f), parent);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.7f, life); m.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.6f, speed);
            m.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size); m.startColor = new ParticleSystem.MinMaxGradient(a, b);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            m.maxParticles = max; m.gravityModifier = gravity; m.simulationSpace = ParticleSystemSimulationSpace.World; m.loop = true;
            ParticleSystem.EmissionModule e = ps.emission; e.rateOverTime = rate;
            ParticleSystem.ShapeModule s = ps.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = angle; s.radius = radius;
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime; col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.7f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/FX/" + material + ".mat");
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.maxParticleSize = 3f;
            return ps;
        }

        private static void BuildEvents(MapBuildContext ctx)
        {
            MapBlueprint bp = ctx.blueprint;
            IslandBatcher kit = _d.kit;
            float edge = ctx.HalfWidth + bp.shoulderWidth;
            MapBuildContext.Corridor cave = ctx.detourCorridors[0];
            Vector3 crater = IslandDresser.Volcano + Vector3.up * 68f;

            // ---------- rota ----------
            ToggleRouteAction open = ctx.NewAction<ToggleRouteAction>("Action_OpenVolcano");
            open.track = ctx.track; open.routeId = "vulcao"; open.open = true;
            Transform gate = FindDeep(ctx.trackRoot, "Gate");
            foreach (Renderer r in gate.GetComponentsInChildren<Renderer>(true)) r.enabled = false;   // quem se vê é a língua de pedra
            for (int i = gate.childCount - 1; i >= 0; i--)
                if (ctx.InsideMainRoad(gate.GetChild(i).position, 1.5f)) Object.DestroyImmediate(gate.GetChild(i).gameObject);
            // com a rota fechada, a borda da pista principal é contínua nas duas junções
            List<Vector3> run = new List<Vector3>();
            for (int i = ctx.Wrap(_d.Node(D.S_subida) - 4); i <= _d.Node(D.S_salto) + 8; i++)
            {
                Vector3 e = ctx.SidePoint(i, -edge);
                if (ctx.InsideDetour(e, 1.5f)) { run.Add(e); continue; }
                if (run.Count > 1) Slide(ctx, run, gate, -0.8f);
                run.Clear();
            }
            if (run.Count > 1) Slide(ctx, run, gate, -0.8f);
            open.unblockers = new GameObject[] { gate.gameObject };

            GameObject tongue = kit.Loose("MouthGate", _d.CaveMouth + _d.CaveDir * -1.5f + Vector3.down * 0.4f, Quaternion.LookRotation(-_d.CaveDir, Vector3.up), 1f, ctx.eventsRoot, "MouthGate");
            MoveObjectAction openMouth = ctx.NewAction<MoveObjectAction>("Action_MouthOpens");
            openMouth.target = tongue.transform; openMouth.positionOffset = Vector3.down * 13f; openMouth.duration = 1.4f; openMouth.shakeStrength = 0.25f;

            // barreira: borda direita da pista -> parede direita do desvio
            Transform block = ctx.PlaceEmpty("LavaBlockade", Vector3.zero, Quaternion.identity, ctx.eventsRoot).transform;
            List<Vector3> line = new List<Vector3>();
            int fork = ctx.NodeNear(Fork);
            line.Add(ctx.SidePoint(fork - 2, edge));
            int past = 0;
            for (int i = 1; i < cave.points.Count - 1; i++)
            {
                Vector3 t = cave.points[i + 1] - cave.points[i - 1]; t.y = 0f;
                Vector3 p = cave.points[i] + Vector3.Cross(Vector3.up, t.normalized) * (cave.halfWidth - 0.4f);
                line.Add(p);
                if (!ctx.InsideMainRoad(p, 0.5f, 30f) && ++past > 3) break;
            }
            Slide(ctx, line, block, 0.8f);
            for (int i = 1; i < line.Count - past; i++)
            {
                Vector3 along = (line[i] - line[i - 1]).normalized, right = Vector3.Cross(Vector3.up, along);
                Vector3 mid = (line[i] + line[i - 1]) * 0.5f;
                if (i % 2 == 0) { GameObject a = kit.Loose("Arrow", mid + right * 1.6f + Vector3.down * 0.2f, Quaternion.LookRotation(-along - right * 0.8f, Vector3.up), 1.3f, block, "Arrow_" + i); a.transform.localScale = new Vector3(-1.3f, 1.3f, 1.3f); }
                kit.Loose(i % 3 == 0 ? "Rock_B" : "Rock_A", mid + right * 2.8f + Vector3.down * 0.4f, Quaternion.Euler(0f, i * 77f, 0f), 1.1f, block, "Rock_" + i);
            }
            // poça de lava cobrindo a volta de fora, depois da barreira
            int l0 = _d.Node(D.S_vulcao + 14f), l1 = _d.Node(D.S_vulcao + 62f);
            List<Vector3> lv = new List<Vector3>(); List<Vector2> lu = new List<Vector2>(); List<int> lt = new List<int>();
            for (int i = l0; i <= l1; i++)
            {
                float taper = Mathf.Sin(Mathf.PI * Mathf.Clamp01((i - l0 + 0.6f) / (l1 - l0 + 1.2f)));
                lv.Add(ctx.SidePoint(i, -edge, 0.22f)); lv.Add(ctx.SidePoint(i, 0f, 0.30f)); lv.Add(ctx.SidePoint(i, Mathf.Lerp(0f, edge, Mathf.Sqrt(taper)), 0.10f));
                for (int k = 0; k < 3; k++) lu.Add(new Vector2((i - l0) * 6f, -k * edge));
                if (i > l0) for (int k = 0; k < 2; k++) { int a = lv.Count - 6 + k; lt.Add(a); lt.Add(a + 3); lt.Add(a + 4); lt.Add(a); lt.Add(a + 4); lt.Add(a + 1); }
            }
            Mesh pool = new Mesh(); pool.SetVertices(lv); pool.SetUVs(0, lu); pool.SetTriangles(lt, 0); pool.RecalculateNormals(); pool.RecalculateBounds();
            GameObject poolGo = IslandBatcher.Renderer("LavaPool", MapAssets.SaveMesh(pool, bp.trackId, "LavaPool"), _d.LavaMaterial, ctx.eventsRoot);
            poolGo.SetActive(false);
            block.gameObject.SetActive(false);
            open.blockers = new GameObject[] { block.gameObject };

            AnnounceAction warn = ctx.NewAction<AnnounceAction>("Action_Announce_Warning");
            warn.eventId = "volcano_warning"; warn.message = "O VULCÃO ACORDOU! ENTRE NA BOCA DE PEDRA!"; warn.shakeStrength = 0.4f;

            // ---------- telégrafo ----------
            int hitNode = _d.Node(D.S_vulcao + 34f);
            Vector3 hit = ctx.NodePos(hitNode);
            Transform focus = ctx.PlaceEmpty("Event_CraterFocus", crater, Quaternion.identity, ctx.eventsRoot).transform;
            Transform rings = ctx.PlaceEmpty("DangerRings", Vector3.zero, Quaternion.identity, ctx.eventsRoot).transform;
            GameObject ring = MapFX.DangerRing(hit, bp.roadWidth + 4f, rings, "DangerRing_Lava");
            AudioSource audio = ctx.PlaceEmpty("Audio_Volcano", crater, Quaternion.identity, ctx.eventsRoot).AddComponent<AudioSource>();
            audio.playOnAwake = false; audio.spatialBlend = 1f; audio.rolloffMode = AudioRolloffMode.Linear; audio.minDistance = 40f; audio.maxDistance = 600f;
            TelegraphAction tele = ctx.NewAction<TelegraphAction>("Action_VolcanoTelegraph");
            tele.duration = 1.9f; tele.cameraFocus = focus;
            tele.markers = ring != null ? new GameObject[] { ring } : new GameObject[0];
            tele.flashRenderers = new Renderer[0];
            AudioCueAction rumble = ctx.NewAction<AudioCueAction>("Action_Audio_Rumble");
            rumble.source = audio; rumble.missingSoundNote = "ronco grave de vulcão subindo, 2 s, 3D";

            // ---------- erupção ----------
            GameObject fountain = ctx.PlaceEmpty("FX_Eruption", crater, Quaternion.identity, ctx.eventsRoot);
            Particles(ctx, "LavaFountain", crater, fountain.transform, "TireSmoke_Mobile", new Color(1f, 0.80f, 0.22f), new Color(1f, 0.30f, 0.05f), 42f, 130, 3.2f, 46f, 9f, 2.2f, 17f, 6f);
            Particles(ctx, "AshColumn", crater + Vector3.up * 6f, fountain.transform, "Smoke_Dark_Mobile", new Color(0.34f, 0.24f, 0.28f, 0.85f), new Color(0.62f, 0.36f, 0.28f, 0.8f), 7f, 60, 9f, 17f, 46f, -0.02f, 13f, 9f);
            fountain.SetActive(false);
            PlayFXAction erupt = ctx.NewAction<PlayFXAction>("Action_Eruption");
            erupt.fxRoot = fountain;

            GameObject boulder = kit.Loose("LavaBoulder", crater + Vector3.down * 12f, Quaternion.identity, 1.5f, ctx.eventsRoot, "LavaBoulder");
            MoveObjectAction fall = ctx.NewAction<MoveObjectAction>("Action_BoulderFalls");
            fall.target = boulder.transform;
            fall.positionOffset = hit + Vector3.up * 2.5f - boulder.transform.position;
            fall.rotationOffset = new Vector3(170f, 40f, 95f);
            fall.duration = 1.15f;
            fall.easing = new AnimationCurve(new Keyframe(0f, 0f, 0f, 0.4f), new Keyframe(1f, 1f, 2.1f, 0f));

            GameObject boomFx = MapFX.Place("FX_Explosion_Tanker", hit + Vector3.up * 1.5f, Quaternion.identity, ctx.eventsRoot, false);
            PlayFXAction boom = ctx.NewAction<PlayFXAction>("Action_BoulderImpactFX");
            boom.fxRoot = boomFx; boom.delay = 1.1f; boom.disableAfter = 7f;
            PlayFXAction lava = ctx.NewAction<PlayFXAction>("Action_LavaPool");
            lava.fxRoot = poolGo; lava.delay = 1.1f;
            LightPulseAction flash = ctx.NewAction<LightPulseAction>("Action_VolcanoFlash");
            flash.sun = ctx.sun; flash.flashColor = new Color(1f, 0.55f, 0.25f); flash.addIntensity = 0.9f; flash.release = 0.7f; flash.delay = 1.1f;
            CameraImpulseAction impulse = ctx.NewAction<CameraImpulseAction>("Action_VolcanoImpulse");
            impulse.origin = focus; impulse.trauma = 0.9f; impulse.radius = 420f; impulse.duration = 1.2f; impulse.delay = 1.1f;
            AudioCueAction crash = ctx.NewAction<AudioCueAction>("Action_Audio_Eruption");
            crash.source = audio; crash.delay = 0.1f; crash.missingSoundNote = "explosão de vulcão com pedras caindo, 4 s, 3D";
            AnnounceAction down = ctx.NewAction<AnnounceAction>("Action_Announce_Down");
            down.eventId = "volcano_down"; down.message = "LAVA NA PISTA! O CAMINHO É POR DENTRO DO VULCÃO!"; down.delay = 1.3f; down.shakeStrength = 0f;

            // ---------- gatilhos (ver EVENTOS_DE_PISTA.md) ----------
            Transform forkPoint = ctx.EventPointOnNode("Event_VolcanoFork", fork);
            ctx.NewDistanceTrigger("Trigger_VolcanoWarning", "volcano_wake", 2, forkPoint, 380f, 7f);
            TrackEventTrigger tt = ctx.NewDistanceTrigger("Trigger_VolcanoTelegraph", "volcano_telegraph", 2, forkPoint, 230f, 4f);
            tt.actions.Add(tele); tt.actions.Add(rumble);
            ctx.NewDistanceTrigger("Trigger_VolcanoStrike", "volcano_strike", 2, forkPoint, 115f, 2f);
            MapFX.AddPrewarm(ctx.systemsRoot, boomFx, fountain);

            // ---------- volta 3: céu de cinza ----------
            GameObject embers = ctx.PlaceEmpty("FX_Embers", Vector3.zero, Quaternion.identity, ctx.eventsRoot);
            ParticleSystem em = Particles(ctx, "Embers", Vector3.up * 14f, embers.transform, "Fire_Add_Mobile", new Color(1f, 0.7f, 0.3f), new Color(1f, 0.35f, 0.1f), 26f, 90, 4f, 2f, 0.55f, 0.12f, 25f, 26f);
            CameraAttachedFX attach = embers.AddComponent<CameraAttachedFX>();
            attach.main = em;
            embers.SetActive(false);
            WeatherAction ash = ctx.NewAction<WeatherAction>("Action_Ash");
            ash.sun = ctx.sun; ash.sunIntensity = 0.62f;
            ash.ambientColor = new Color(0.56f, 0.40f, 0.42f);
            ash.gripMultiplier = 0.95f;
            ash.enableFog = true; ash.fogColor = new Color(0.90f, 0.52f, 0.34f); ash.fogDensity = 0.0024f; ash.lerpDuration = 4f;
            ash.enableFX = new GameObject[] { embers };
            AshSkyAction sky = ctx.NewAction<AshSkyAction>("Action_AshSky");
            AnnounceAction warnAsh = ctx.NewAction<AnnounceAction>("Action_Announce_Ash");
            warnAsh.eventId = "ash"; warnAsh.message = "ÚLTIMA VOLTA! CHUVA DE BRASAS!"; warnAsh.shakeStrength = 0.3f;
            Transform pierPoint = ctx.EventPointOnNode("Event_LastLap", _d.Node(D.S_concha));
            ctx.NewDistanceTrigger("Trigger_Ash", "ash_front", 3, pierPoint, 110f, 2.5f);

            // ---------- fases ----------
            MapPhaseDefinition clean = ctx.mapStates.phases[0];
            clean.designerNotes = "Volta 1: dia limpo, o jogador aprende o salto e os grampos.";
            Go(clean, "volcano_wake", "Warning");
            MapPhaseDefinition warning = Phase(ctx, "Warning", "O vulcão acorda", "Líder a ~7 s da bifurcação: a boca de pedra abre e a volta de fora fecha.");
            warning.enterActions.Add(warn); warning.enterActions.Add(open); warning.enterActions.Add(openMouth); warning.enterActions.Add(erupt);
            Go(warning, "volcano_strike", "Eruption");
            MapPhaseDefinition eruption = Phase(ctx, "Eruption", "Erupção", "Líder a ~2 s da bifurcação: a pedra de lava cai na volta de fora.");
            eruption.enterActions.Add(fall); eruption.enterActions.Add(boom); eruption.enterActions.Add(lava); eruption.enterActions.Add(flash);
            eruption.enterActions.Add(impulse); eruption.enterActions.Add(crash); eruption.enterActions.Add(down);
            Go(eruption, "ash_front", "Ash");
            MapPhaseDefinition last = Phase(ctx, "Ash", "Céu de cinza", "Última volta: luz de brasa e aderência 0,95.");
            last.gripMultiplier = 0.95f;
            last.enterActions.Add(warnAsh); last.enterActions.Add(ash); last.enterActions.Add(sky);
        }

        private static MapPhaseDefinition Phase(MapBuildContext ctx, string id, string name, string notes)
        {
            MapPhaseDefinition p = new MapPhaseDefinition();
            p.id = id; p.displayName = name; p.designerNotes = notes; p.gripMultiplier = 1f;
            ctx.mapStates.phases.Add(p);
            return p;
        }

        private static void Go(MapPhaseDefinition from, string eventId, string to)
        {
            MapTransition t = new MapTransition();
            t.condition = MapTransitionCondition.TrackEvent; t.eventId = eventId; t.toPhase = to;
            from.transitions.Add(t);
        }

        /// <summary>Sem diálogo, para poder rodar por script. Só mexe na cena da Ilha do Vulcão.</summary>
        public static string Generate()
        {
            MapAssets.ClearCache();
            return MapBuilder.Build(Create());
        }

        [UnityEditor.MenuItem("Gasoline/Mapas/Gerar só o Mapa 5 - Ilha do Vulcão", false, 24)]
        public static void GenerateFromMenu()
        {
            if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Generate();
        }
    }
}
