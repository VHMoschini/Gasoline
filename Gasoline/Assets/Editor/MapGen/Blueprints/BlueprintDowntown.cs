using UnityEngine;
using Gasoline.Events;
using Gasoline.MapFlow;
using Gasoline.Track;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// MAPA 1 — CIRCUITO CENTRO
    ///
    /// Anel urbano com um viaduto elevado no lado leste/norte e o lado oeste
    /// técnico, feito para drift: cotovelo noroeste (R ~45 m), chicane em S no
    /// oeste (R ~45 m) e cotovelo sudoeste (R ~60 m). Os raios saem das métricas
    /// medidas do carro (Assets/Docs/METRICAS_CARRO.md): abaixo de ~80 m o carro
    /// desliza de lado; acima de ~150 m a curva é de pé embaixo.
    ///
    /// EVENTO: no fim da volta 1 o COLOSSO aparece; no começo da volta 2 ele derruba
    /// o vão do viaduto na frente do jogador. O trecho principal é bloqueado e o
    /// desvio pela rua de baixo abre antes de o jogador chegar na bifurcação.
    /// </summary>
    public static class BlueprintDowntown
    {
        public static MapBlueprint Create()
        {
            MapBlueprint bp = new MapBlueprint();

            bp.trackId = "downtown";
            bp.displayName = "Circuito Centro";
            bp.sceneName = "GS_Map_01_Downtown";
            bp.signatureEvent = "O Colosso derruba o viaduto";
            bp.description = "Anel urbano com viaduto elevado. Na volta 2 o traçado muda para sempre.";

            bp.controlPoints = new Vector3[]
            {
                new Vector3( -20f,  0f,  -98f),   // 0  - LARGADA (reta sul, rumo leste)
                new Vector3(  80f,  0f, -104f),   // 1
                new Vector3( 175f,  0f,  -78f),   // 2  - curva longa (R ~130 m, de pé embaixo)
                new Vector3( 240f,  1.5f, -5f),   // 3  - pé da rampa (o desvio sai logo antes)
                new Vector3( 262f,  8f,   80f),   // 4  - rampa de subida
                new Vector3( 235f, 12f,  190f),   // 5  - VIADUTO
                new Vector3( 160f, 12f,  262f),   // 6  - VIADUTO
                new Vector3(  60f,  4f,  284f),   // 7  - descida em reta (curva só depois do pouso)
                new Vector3( -40f,  0f,  276f),   // 8  - reta norte
                new Vector3(-110f,  0f,  262f),   // 9
                new Vector3(-150f,  0f,  238f),   // 10 - COTOVELO NOROESTE (drift, R ~45 m)
                new Vector3(-160f,  0f,  190f),   // 11
                new Vector3(-145f,  0f,  140f),   // 12 - CHICANE: direita (R ~45 m)
                new Vector3(-162f,  0f,   88f),   // 13 - CHICANE: esquerda (R ~50 m)
                new Vector3(-147f,  0f,   36f),   // 14
                new Vector3(-132f,  0f,  -40f),   // 15
                new Vector3( -95f,  0f,  -88f)    // 16 - COTOVELO SUDOESTE (drift, R ~60 m)
            };

            bp.roadWidth = 21f;
            bp.nodeSpacing = 7f;
            bp.shoulderWidth = 3f;
            // parede invisível alta: a 80 m/s o carro decola na crista da rampa e no
            // fim da descida, e com 2,6 m passava por cima e caía na rua de baixo
            bp.wallHeight = 8f;
            bp.checkpointCount = 14;
            bp.laps = 3;
            bp.gridSize = 6;
            bp.randomSeed = 20771;

            // calçada com meio-fio: dá um limite legível para o asfalto e é onde
            // postes, placas e público se apoiam
            bp.sidewalkWidth = 6f;
            bp.curbHeight = 0.22f;
            bp.sidewalkColor = new Color(0.72f, 0.71f, 0.68f);

            // chão centrado no anel e um pouco menor que o fundo de horizonte, para
            // a borda do plano ficar escondida atrás dele
            bp.groundCenter = new Vector2(55f, 92f);
            bp.groundSize = 1500f;

            bp.roadColor = new Color(0.20f, 0.20f, 0.22f);
            bp.groundColor = new Color(0.26f, 0.26f, 0.28f);
            bp.ambientColor = new Color(0.47f, 0.50f, 0.57f);
            bp.sunEuler = new Vector3(42f, -38f, 0f);
            bp.fogColor = new Color(0.70f, 0.76f, 0.84f);
            // névoa fraca: a antiga apagava a cidade a 200 m e o mapa lia como vazio
            bp.fogDensity = 0.00085f;

            // Frações do traçado calculadas por POSIÇÃO: mexer nos pontos de controle
            // não desloca mais o viaduto, o desvio e os boosts para o lugar errado.
            Vector3[] cps = bp.controlPoints;
            float spacing = bp.nodeSpacing;

            // Vão destrutível: o miolo do viaduto (as pontas ficam de pé)
            bp.chunkedSegments.Add(new SegmentRange(TNear(cps, spacing, ViaductGapStart),
                                                    TNear(cps, spacing, ViaductGapEnd)));
            bp.chunkThickness = 1.4f;

            // Desvio pela rua de baixo: fechado até o Colosso derrubar a ponte.
            // Sai no chão, ANTES da rampa (antes saía a 9 m de altura, no meio da
            // subida, e voltava para trás), e tem um cotovelo de drift no meio.
            DetourSpec detour = new DetourSpec();
            detour.routeId = "viaduto_desvio";
            detour.entryT = TNear(cps, spacing, DetourEntry);
            detour.exitT = TNear(cps, spacing, DetourExit);
            detour.width = 16f;
            detour.openAtStart = false;
            detour.checkpoints = 3;
            detour.gateAtEntry = true;
            detour.controlPoints = new Vector3[]
            {
                new Vector3( 200f, 0f,  30f),
                new Vector3( 192f, 0f, 120f),
                new Vector3( 160f, 0f, 185f),
                new Vector3(  75f, 0f, 222f)
            };
            bp.detours.Add(detour);

            bp.boostPads.Add(TNear(cps, spacing, new Vector3(105f, 0f, -101f)));   // reta de largada
            bp.boostPads.Add(TNear(cps, spacing, new Vector3( 15f, 2f,  283f)));   // reta norte, antes do cotovelo

            AddCity(bp);
            AddDecor(bp);

            bp.dressSet = DressSet;
            bp.buildEvents = BuildEvents;

            return bp;
        }

        // Pontos físicos do roteiro (independem da fração do traçado)
        private static readonly Vector3 ViaductGapStart = new Vector3(223f, 12f, 208f);
        private static readonly Vector3 ViaductGapEnd = new Vector3(166f, 12f, 258f);
        private static readonly Vector3 DetourEntry = new Vector3(214f, 0f, -43f);
        private static readonly Vector3 DetourExit = new Vector3(-27f, 0f, 278f);
        private static readonly Vector3 RampStart = new Vector3(238f, 0f, -9f);
        private static readonly Vector3 DescentEnd = new Vector3(-6f, 1f, 281f);
        private static readonly Vector3 BlockadeAt = new Vector3(250f, 2f, 18f);

        /// <summary>
        /// Fração 0..1 do traçado no nó mais próximo de um ponto. Usa a mesma
        /// amostragem do MapBuilder, então NodeAt(TNear(p)) devolve esse nó.
        /// </summary>
        private static float TNear(Vector3[] controls, float spacing, Vector3 p)
        {
            System.Collections.Generic.List<Vector3> pts;
            System.Collections.Generic.List<Vector3> tans;
            Gasoline.Util.TrackSpline.Sample(controls, spacing, out pts, out tans);

            int best = 0;
            float bestD = float.MaxValue;
            for (int i = 0; i < pts.Count; i++)
            {
                float d = (pts[i] - p).sqrMagnitude;
                if (d < bestD) { bestD = d; best = i; }
            }
            return (float)best / Mathf.Max(1, pts.Count);
        }

        // ------------------------------------------------------------------

        /// <summary>
        /// A cidade propriamente dita.
        ///
        /// A versão anterior espalhava prefabs soltos a cada 30 m ao longo da pista,
        /// cada um girado para encarar a curva. O resultado era um colar de caixas
        /// tortas num plano cinza — e metade delas eram peças modulares de 5x3x5,
        /// ou seja, um andar avulso de 3 m de altura. Aqui o kit é usado como kit:
        /// fileiras retas empilhadas colando na pista, e quarteirões alinhados aos
        /// eixos do mundo atrás delas.
        /// </summary>
        private static void AddCity(MapBlueprint bp)
        {
            // ---- fileira de prédios colada na pista ----
            StreetWallSpec wall = new StreetWallSpec();
            wall.name = "StreetWall";
            wall.sidewalkWidth = bp.sidewalkWidth;
            wall.setback = 3f;
            wall.slabHeight = bp.curbHeight;
            wall.maxTurnPerRun = 11f;
            wall.minModules = 2;
            wall.maxModules = 5;
            wall.minStacks = 1;
            wall.maxStacks = 3;
            wall.shopChance = 0.45f;
            wall.gapChance = 0.22f;
            wall.landmarkChance = 0.32f;
            wall.roadClearance = 16f;
            wall.maxHeightAboveGround = 3f;   // o viaduto fica sem muro, de propósito
            bp.streetWalls.Add(wall);

            // ---- quarteirões atrás do muro ----
            CityDistrictSpec district = new CityDistrictSpec();
            district.name = "CityDistrict";
            district.center = new Vector2(55f, 92f);     // centro do anel
            district.size = new Vector2(1040f, 1040f);
            district.blockSize = 52f;
            district.streetWidth = 20f;
            district.slabHeight = bp.curbHeight;
            district.slabColor = new Color(0.50f, 0.50f, 0.48f);
            district.roadClearance = 32f;
            district.highRiseDistance = 200f;
            district.nearDivisions = 3;   // perto da pista o quarteirão é denso
            district.farDivisions = 2;    // ao fundo, torres soltas em silhueta
            district.parkChance = 0.10f;
            district.emptyLotChance = 0.12f;
            bp.districts.Add(district);

            // ---- fundo ----
            SkylineSpec skyline = new SkylineSpec();
            skyline.center = new Vector2(55f, 92f);
            skyline.scale = 2.9f;         // o prefab tem 476 m: vira um anel de ~1380 m
            skyline.heightScale = 1.8f;
            skyline.clouds = true;
            skyline.cloudHeight = 280f;
            bp.skyline = skyline;
        }

        private static void AddDecor(MapBlueprint bp)
        {
            float curb = bp.curbHeight;

            // Postes contínuos: ritmo regular é o que dá leitura de rua. Sem
            // skipChance de propósito — buraco em fila de poste salta aos olhos.
            DecorSpec lights = new DecorSpec();
            lights.name = "LightPoles";
            lights.prefabs = new string[] { MapBuilder.City("Props/SM_Prop_LightPole_Base_01") };
            lights.spacing = 32f;
            lights.offsetFromEdge = 1.2f;
            lights.yOffset = curb;
            lights.faceTrack = true;
            bp.decor.Add(lights);

            DecorSpec trees = new DecorSpec();
            trees.name = "StreetTrees";
            trees.prefabs = new string[]
            {
                MapBuilder.City("Environments/SM_Env_Tree_01"),
                MapBuilder.City("Environments/SM_Env_Tree_02"),
                MapBuilder.City("Environments/SM_Env_Tree_03")
            };
            trees.spacing = 16f;
            trees.offsetFromEdge = 4.2f;
            trees.yOffset = curb;
            trees.randomYaw = 180f;
            trees.faceTrack = false;
            trees.skipChance = 0.38f;
            trees.scaleRange = new Vector2(1.1f, 1.6f);
            bp.decor.Add(trees);

            DecorSpec street = new DecorSpec();
            street.name = "StreetProps";
            street.prefabs = new string[]
            {
                MapBuilder.City("Props/SM_Prop_TrafficLight_01"),
                MapBuilder.City("Props/SM_Prop_Hydrant_01"),
                MapBuilder.City("Props/SM_Prop_Trashbin_01"),
                MapBuilder.City("Props/SM_Prop_ParkBench_01"),
                MapBuilder.City("Props/SM_Prop_BusStop_01"),
                MapBuilder.City("Props/SM_Prop_Phones_01"),
                MapBuilder.City("Props/SM_Prop_HotdogStand_01")
            };
            street.spacing = 20f;
            street.offsetFromEdge = 2.4f;
            street.yOffset = curb;
            street.faceTrack = true;
            street.skipChance = 0.42f;
            bp.decor.Add(street);

            // Barreiras de prova rentes ao meio-fio: é o que transforma a rua num
            // circuito de rua em vez de uma avenida qualquer.
            DecorSpec barriers = new DecorSpec();
            barriers.name = "TrackBarriers";
            barriers.prefabs = new string[]
            {
                MapBuilder.Racer("Props/SM_Prop_Barrier_Concrete_01_Striped_01"),
                MapBuilder.Racer("Props/SM_Prop_Barrier_Tyre_StackA_01"),
                MapBuilder.Racer("Props/SM_Prop_Barrier_Cone_01")
            };
            barriers.spacing = 11f;
            barriers.offsetFromEdge = 0.25f;
            barriers.yOffset = curb;
            barriers.faceTrack = true;
            barriers.skipChance = 0.28f;
            bp.decor.Add(barriers);

            DecorSpec crowd = new DecorSpec();
            crowd.name = "Crowd";
            crowd.prefabs = new string[]
            {
                MapBuilder.Racer("Characters/SM_Chr_RacerFan_Female_01"),
                MapBuilder.Racer("Characters/SM_Chr_BoyRacer_Male_01"),
                MapBuilder.Racer("Characters/SM_Chr_Hoodie_Male_01"),
                MapBuilder.Racer("Characters/SM_Chr_CoolChick_Female_01")
            };
            crowd.spacing = 7f;
            crowd.offsetFromEdge = 3.4f;
            crowd.yOffset = curb;
            crowd.faceTrack = true;
            crowd.skipChance = 0.45f;
            crowd.onlyBetween = new SegmentRange(0.93f, 0.12f); // arquibancada da largada
            bp.decor.Add(crowd);
        }

        // ------------------------------------------------------------------

        private static void DressSet(MapBuildContext ctx)
        {
            // Pilares sob o viaduto
            Transform pillars = ctx.PlaceEmpty("ViaductPillars", Vector3.zero, Quaternion.identity, ctx.decorRoot).transform;

            int from = ctx.NodeNear(RampStart);
            int to = ctx.NodeNear(DescentEnd);
            int step = Mathf.Max(1, Mathf.RoundToInt(18f / ctx.blueprint.nodeSpacing));

            int cursor = from;
            int guard = 0;
            while (cursor != to && guard++ < ctx.NodeCount)
            {
                Vector3 top = ctx.NodePos(cursor);
                if (top.y > 3f)
                {
                    Vector3 basePos = new Vector3(top.x, ctx.blueprint.groundY, top.z);
                    MeshKit.BuildBox("Pillar_" + cursor, basePos + Vector3.up * (top.y * 0.5f),
                                     new Vector3(3.5f, top.y, 3.5f), ctx.NodeRot(cursor),
                                     ctx.concreteMaterial, pillars);
                }

                for (int s = 0; s < step && cursor != to; s++)
                    cursor = ctx.Wrap(cursor + 1);
            }

            // Guindaste no canteiro de obras, perto do viaduto
            ctx.Place(MapBuilder.Racer("Buildings/SM_Bld_Crane_01"),
                      new Vector3(330f, ctx.blueprint.groundY, 150f),
                      Quaternion.Euler(0f, -120f, 0f), ctx.decorRoot, 1f, "Crane_Construction");
        }

        // ------------------------------------------------------------------

        /// <summary>
        /// Tech art do E1 (TECHART_GAMEFEEL_EVENTOS.md): telégrafo no viaduto durante a
        /// caminhada do Colosso (anéis de perigo no tabuleiro e pilares piscando),
        /// poeira dos passos, nuvem de poeira e lascas no desabamento, flash de luz sem
        /// luz real e tremor atenuado pela distância. Os sons ficam com o campo pronto.
        /// </summary>
        private static void AddColossusFX(MapBuildContext ctx, GameObject giant, Transform impactPoint,
                                          CollapseStructureAction collapse, GiantRampageAction rampage,
                                          MapPhaseDefinition chaos, TrackEventTrigger telegraphTrigger, Transform focus)
        {
            MapBlueprint bp = ctx.blueprint;
            Vector3 gapMid = (ViaductGapStart + ViaductGapEnd) * 0.5f;

            // poeira dos passos (a ação reposiciona no pé e dá Play)
            GameObject step = MapFX.Place("FX_DustPuff", impactPoint.position, Quaternion.identity, ctx.eventsRoot, true);
            if (step != null) rampage.stepDust = step.GetComponent<ParticleSystem>();

            // nuvem do desabamento, no vão
            GameObject dust = MapFX.Place("FX_CollapseDust", gapMid, Quaternion.LookRotation(Flat(ViaductGapEnd - ViaductGapStart), Vector3.up),
                                          ctx.eventsRoot, true);
            if (dust != null) collapse.dust = dust.GetComponentsInChildren<ParticleSystem>(true);

            // o tremor agora é local ao impacto (some com a distância)
            collapse.cameraShakeStrength = 0f;
            rampage.impactShakeStrength = 0f;
            rampage.stepShakeStrength = 0.35f;

            CameraImpulseAction impulse = ctx.NewAction<CameraImpulseAction>("Action_CollapseImpulse");
            impulse.origin = impactPoint;
            impulse.trauma = 1f;
            impulse.radius = 450f;
            impulse.duration = 2f;
            rampage.impactActions.Add(impulse);

            LightPulseAction flash = ctx.NewAction<LightPulseAction>("Action_CollapseFlash");
            flash.sun = ctx.sun;
            flash.flashColor = new Color(0.95f, 0.85f, 0.7f);
            flash.addIntensity = 0.5f;
            flash.ambientBlend = 0.35f;
            flash.release = 0.6f;
            rampage.impactActions.Add(flash);

            // telégrafo: disparado pelo Trigger_ViaductTelegraph (~3,6 s antes de o líder passar
            // ao lado do vão); dura até o impacto (~1,9 s) e a câmera olha para o vão
            Transform ringsRoot = ctx.PlaceEmpty("DangerRings", Vector3.zero, Quaternion.identity, ctx.eventsRoot).transform;
            GameObject r1 = MapFX.DangerRing(Vector3.Lerp(ViaductGapStart, ViaductGapEnd, 0.3f), bp.roadWidth + 4f, ringsRoot, "DangerRing_Gap_A");
            GameObject r2 = MapFX.DangerRing(Vector3.Lerp(ViaductGapStart, ViaductGapEnd, 0.7f), bp.roadWidth + 4f, ringsRoot, "DangerRing_Gap_B");

            TelegraphAction telegraph = ctx.NewAction<TelegraphAction>("Action_ViaductTelegraph");
            telegraph.duration = 1.9f;
            telegraph.cameraFocus = focus;
            telegraph.cameraAssistExtra = 2f;   // segue olhando durante o impacto
            telegraph.markers = new GameObject[] { r1, r2 };
            System.Collections.Generic.List<Renderer> flashing = new System.Collections.Generic.List<Renderer>();
            for (int i = 0; i < collapse.hideObjects.Length; i++)
                if (collapse.hideObjects[i] != null) flashing.AddRange(collapse.hideObjects[i].GetComponentsInChildren<Renderer>(true));
            telegraph.flashRenderers = flashing.ToArray();
            telegraphTrigger.actions.Add(telegraph);

            // sons que faltam: campos prontos
            GameObject audioGo = ctx.PlaceEmpty("Audio_Colossus", impactPoint.position + Vector3.up * 10f, Quaternion.identity, ctx.eventsRoot);
            AudioSource src = audioGo.AddComponent<AudioSource>();
            src.playOnAwake = false; src.spatialBlend = 1f; src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = 40f; src.maxDistance = 800f;

            AudioCueAction roar = ctx.NewAction<AudioCueAction>("Action_Audio_Roar");
            roar.source = src;
            roar.missingSoundNote = "rugido do Colosso, grave, 2-3 s, 3D até 800 m";
            chaos.enterActions.Add(roar);

            AudioCueAction crash = ctx.NewAction<AudioCueAction>("Action_Audio_Collapse");
            crash.source = src;
            crash.missingSoundNote = "estrondo de concreto + estalos, cauda de 4 s";
            rampage.impactActions.Add(crash);

            MapFX.AddPrewarm(ctx.systemsRoot, step, dust);
        }

        private static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude > 1e-4f ? v.normalized : Vector3.forward; }

        private static void BuildEvents(MapBuildContext ctx)
        {
            MapBlueprint bp = ctx.blueprint;

            // ---------- 1. O gigante (placeholder trocável) ----------
            // Nasce perto do viaduto, do lado de fora do anel: ele precisa chegar no
            // vão em ~4 s, antes de o líder da volta alcançar a bifurcação do desvio.
            Vector3 giantSpawn = new Vector3(290f, bp.groundY, 312f);
            Quaternion giantRot = Quaternion.Euler(0f, 229f, 0f);
            GameObject giant = ctx.Place(MapBuilder.City("Characters/Character_Male_Hoodie_01"),
                                         giantSpawn, giantRot,
                                         ctx.eventsRoot, 1f,
                                         "COLOSSO (placeholder - troque o modelo aqui)");

            if (giant == null)
            {
                giant = MeshKit.BuildBox("COLOSSO (placeholder)",
                                         giantSpawn + Vector3.up * 20f,
                                         new Vector3(14f, 40f, 10f), Quaternion.identity,
                                         ctx.concreteMaterial, ctx.eventsRoot, false);
            }
            else
            {
                giant.transform.localScale = Vector3.one * 28f;
            }

            giant.SetActive(false);

            // ---------- 2. Caminho do gigante ----------
            Transform pathRoot = ctx.PlaceEmpty("Colossus_Path", Vector3.zero, Quaternion.identity, ctx.eventsRoot).transform;

            GameObject spawn = ctx.PlaceEmpty("Spawn", giantSpawn, giantRot, pathRoot);

            GameObject wp1 = ctx.PlaceEmpty("WP_0_IMPACT", new Vector3(205f, bp.groundY, 246f), Quaternion.identity, pathRoot);
            GameObject wp2 = ctx.PlaceEmpty("WP_1_Leave", new Vector3(240f, bp.groundY, 370f), Quaternion.identity, pathRoot);
            GameObject wp3 = ctx.PlaceEmpty("WP_2_Exit", new Vector3(340f, bp.groundY, 580f), Quaternion.identity, pathRoot);

            // ---------- 3. Ações do estrago ----------
            CollapseStructureAction collapse = ctx.NewAction<CollapseStructureAction>("Action_CollapseViaduct");
            collapse.chunks = ctx.ChunkTransforms(0);
            collapse.chunkMass = 2600f;
            collapse.explosionForce = 2600f;
            collapse.explosionRadius = 60f;
            collapse.upwardsModifier = 0.25f;
            collapse.epicenter = wp1.transform;
            collapse.cameraShakeStrength = 2.4f;
            collapse.cameraShakeDuration = 3f;
            collapse.freezeChunksAfter = 8f;

            // esconde os pilares do vão que caiu
            Transform pillarsRoot = ctx.decorRoot.Find("ViaductPillars");
            if (pillarsRoot != null)
            {
                System.Collections.Generic.List<GameObject> doomed = new System.Collections.Generic.List<GameObject>();
                for (int i = 0; i < pillarsRoot.childCount; i++)
                {
                    Transform pillar = pillarsRoot.GetChild(i);
                    if (Vector3.Distance(pillar.position, wp1.transform.position) < 70f)
                        doomed.Add(pillar.gameObject);
                }
                collapse.hideObjects = doomed.ToArray();
            }

            ToggleRouteAction openDetour = ctx.NewAction<ToggleRouteAction>("Action_OpenDetour");
            openDetour.track = ctx.track;
            openDetour.routeId = "viaduto_desvio";
            openDetour.open = true;
            openDetour.delay = 0f;   // fecha o viaduto no AVISO, antes de o líder chegar à bifurcação

            // o portão do desvio sai; tapumes fecham a entrada do viaduto
            Transform gate = FindDeep(ctx.trackRoot, "Gate");
            if (gate != null) openDetour.unblockers = new GameObject[] { gate.gameObject };

            // tapumes logo depois da bifurcação, ainda no pé da rampa: quem chega vê
            // a barreira e o desvio aberto ao lado
            Transform blockRoot = ctx.PlaceEmpty("ViaductBlockade", Vector3.zero, Quaternion.identity, ctx.eventsRoot).transform;
            int blockNode = ctx.NodeNear(BlockadeAt);
            // de parede a parede: com 3 peças sobravam frestas de ~4 m nas bordas
            for (int i = -2; i <= 2; i++)
            {
                GameObject block = ctx.Place(MapBuilder.Racer("Props/SM_Prop_Barrier_Roadblock_01"),
                                             ctx.SidePoint(blockNode, i * 5.6f, 0.2f),
                                             ctx.NodeRot(blockNode), blockRoot, 1f, "Roadblock_" + (i + 2));
                if (block == null)
                    MeshKit.BuildBox("Roadblock_" + (i + 2), ctx.SidePoint(blockNode, i * 5.6f, 1.2f),
                                     new Vector3(6f, 2.4f, 1f), ctx.NodeRot(blockNode),
                                     ctx.concreteMaterial, blockRoot);
            }
            blockRoot.gameObject.SetActive(false);
            openDetour.blockers = new GameObject[] { blockRoot.gameObject };

            // zona de respawn embaixo do buraco: alinhada com o vão e estreita, para
            // não engolir o desvio que passa a ~55 m dali (a caixa de 120 x 120 m
            // antiga cobria parte da rua de baixo)
            Vector3 gapAxis = ViaductGapEnd - ViaductGapStart;
            gapAxis.y = 0f;
            GameObject pit = ctx.PlaceEmpty("RespawnZone_ViaductGap",
                                            (ViaductGapStart + ViaductGapEnd) * 0.5f + Vector3.up * (bp.groundY + 5f - 12f),
                                            Quaternion.LookRotation(gapAxis.normalized, Vector3.up), ctx.eventsRoot);
            BoxCollider pitBox = pit.AddComponent<BoxCollider>();
            pitBox.isTrigger = true;
            pitBox.size = new Vector3(40f, 11f, gapAxis.magnitude + 30f);
            RespawnZone pitZone = pit.AddComponent<RespawnZone>();
            pitZone.hudMessage = "Essa doeu. De volta ao checkpoint.";
            pit.SetActive(false);

            ActivateObjectsAction enablePit = ctx.NewAction<ActivateObjectsAction>("Action_EnablePit");
            enablePit.activate = new GameObject[] { pit };

            AnnounceAction announceImpact = ctx.NewAction<AnnounceAction>("Action_Announce_BridgeDown");
            announceImpact.eventId = "bridge_down";
            announceImpact.message = "O VIADUTO CAIU! DESVIO ABERTO!";
            announceImpact.shakeStrength = 1.2f;

            // ---------- 4. O ataque ----------
            GiantRampageAction rampage = ctx.NewAction<GiantRampageAction>("Action_ColossusRampage");
            rampage.giant = giant;
            rampage.spawnPoint = spawn.transform;
            rampage.waypoints = new Transform[] { wp1.transform, wp2.transform, wp3.transform };
            rampage.walkSpeed = 16f;     // ~108 m em ~6,8 s: a caminhada É o aviso
            rampage.releaseImpactOnEventId = "colossus_strike";   // espera o gatilho de impacto
            rampage.maxHoldSeconds = 20f;
            rampage.turnSpeed = 90f;
            rampage.stepInterval = 0.9f;
            rampage.stepShakeStrength = 0.6f;
            rampage.impactWaypointIndex = 0;
            rampage.impactShakeStrength = 2.6f;
            rampage.impactShakeDuration = 3f;
            rampage.hideAfterSeconds = 6f;
            rampage.impactActions.Add(collapse);
            rampage.impactActions.Add(enablePit);
            rampage.impactActions.Add(announceImpact);

            AnnounceAction warning = ctx.NewAction<AnnounceAction>("Action_Announce_Warning");
            warning.eventId = "colossus_incoming";
            warning.message = "O COLOSSO ESTÁ VINDO! VIADUTO FECHADO, DESVIO À ESQUERDA!";
            warning.shakeStrength = 0.4f;

            // ---------- 5. Fases do mapa ----------
            MapPhaseDefinition chaos = new MapPhaseDefinition();
            chaos.id = "Chaos";
            chaos.displayName = "O Colosso";
            chaos.designerNotes = "AVISO: o líder está a ~6 s da bifurcação do desvio (volta 2). O gigante surge e anda " +
                                  "até o viaduto, o viaduto fecha e o desvio abre. TELÉGRAFO a ~3,6 s e IMPACTO a ~1,7 s " +
                                  "do ponto em que o líder passa ao lado do vão, já no desvio, olhando o viaduto de frente.";
            chaos.gripMultiplier = 1f;
            chaos.enterActions.Add(warning);
            chaos.enterActions.Add(openDetour);
            chaos.enterActions.Add(rampage);

            MapTransition toAftermath = new MapTransition();
            toAftermath.condition = MapTransitionCondition.TrackEvent;
            toAftermath.eventId = "bridge_down";
            toAftermath.toPhase = "Aftermath";
            chaos.transitions.Add(toAftermath);

            MapPhaseDefinition aftermath = new MapPhaseDefinition();
            aftermath.id = "Aftermath";
            aftermath.displayName = "Depois do estrago";
            aftermath.designerNotes = "Viaduto no chão, desvio em uso. Pista definitiva até o fim da corrida.";
            aftermath.gripMultiplier = 1f;

            // ---------- Gatilhos por distância no traçado (ver EVENTOS_DE_PISTA.md) ----------
            // Antes: zona física no cotovelo SO da volta 1, só para o jogador. O impacto caía
            // com o jogador a ~420 m e fora da tela, e com o líder em cima do viaduto.
            // Agora os três tempos são medidos pelo LÍDER ao longo do traçado ativo:
            //   AVISO     ~6 s antes da bifurcação: gigante surge, viaduto fecha, desvio abre;
            //   TELÉGRAFO ~3,6 s antes do ponto do desvio que passa ao lado do vão (o líder está
            //             na bifurcação, com o vão ~40° à esquerda, dentro da tela);
            //   IMPACTO   ~1,7 s antes desse ponto: o vão fica ~150-190 m à frente, no centro da tela.
            // 1ª medição (telégrafo a 4,5 s / impacto a 2,1 s): o telégrafo pegava o líder ainda
            // antes da bifurcação, com o vão na borda da tela (x = 0,10) a 320 m.
            // Velocidades medidas (autopiloto, volta 2): ~70 m/s até a bifurcação, ~65 m/s no desvio.
            Vector3 gapMid = (ViaductGapStart + ViaductGapEnd) * 0.5f;
            Transform forkPoint = ctx.EventPointOnNode("Event_DetourFork", ctx.NodeNear(DetourEntry));
            Transform passPoint = ctx.EventPointOnDetour("Event_ViaductPass", 0, gapMid);
            Transform gapFocus = ctx.PlaceEmpty("Event_ViaductGapFocus", gapMid, Quaternion.identity, ctx.eventsRoot).transform;

            TrackEventTrigger wake = ctx.NewDistanceTrigger("Trigger_ColossusWake", "colossus_wake", 2, forkPoint, 420f, 6f);
            TrackEventTrigger telegraphTrigger = ctx.NewDistanceTrigger("Trigger_ViaductTelegraph", "viaduct_telegraph", 2, passPoint, 235f, 3.6f);
            TrackEventTrigger strike = ctx.NewDistanceTrigger("Trigger_ColossusStrike", "colossus_strike", 2, passPoint, 115f, 1.7f);

            MapPhaseDefinition clean = ctx.mapStates.phases[0];
            MapTransition toChaos = new MapTransition();
            toChaos.condition = MapTransitionCondition.TrackEvent;
            toChaos.eventId = "colossus_wake";
            toChaos.toPhase = "Chaos";
            clean.transitions.Add(toChaos);
            clean.designerNotes = "Volta 1: cidade intacta, o jogador aprende o traçado.";

            ctx.mapStates.phases.Add(chaos);
            ctx.mapStates.phases.Add(aftermath);

            AddColossusFX(ctx, giant, wp1.transform, collapse, rampage, chaos, telegraphTrigger, gapFocus);

            // ---------- 6. Evento secundário: aviso ao entrar no desvio ----------
            TrackEventTrigger detourTrigger = ctx.NewTrigger("Trigger_DetourEntered");
            detourTrigger.eventId = "detour_entered";
            detourTrigger.hudMessage = "DESVIO! Siga pela rua de baixo.";
            detourTrigger.mode = TrackTriggerMode.OnZoneEnter;
            detourTrigger.zoneRequiresPlayer = true;

            // dentro do desvio, depois do portão: só dispara para quem entra nele
            // (no traçado principal ele disparava já na volta 1, com o desvio fechado)
            if (ctx.detourCorridors.Count > 0)
            {
                System.Collections.Generic.List<Vector3> dpts = ctx.detourCorridors[0].points;
                int k = Mathf.Min(10, dpts.Count - 2);
                Vector3 dfwd = (dpts[k + 1] - dpts[k]).normalized;
                detourTrigger.transform.SetPositionAndRotation(dpts[k] + Vector3.up * 3f,
                                                               Quaternion.LookRotation(dfwd, Vector3.up));
            }
            BoxCollider zone = detourTrigger.gameObject.AddComponent<BoxCollider>();
            zone.isTrigger = true;
            zone.size = new Vector3(bp.roadWidth + 10f, 10f, 4f);
        }

        private static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindDeep(root.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }
    }
}
