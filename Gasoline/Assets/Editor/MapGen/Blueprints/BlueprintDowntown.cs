using UnityEngine;
using Gasoline.Events;
using Gasoline.MapFlow;
using Gasoline.Track;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// MAPA 1 — CIRCUITO CENTRO
    ///
    /// Anel urbano com um viaduto elevado no terço norte. Curvas largas no estilo
    /// kart, uma reta longa de largada e um grampo no lado oeste.
    ///
    /// EVENTO: na volta 2 o COLOSSO atravessa a cidade e derruba o vão do viaduto.
    /// O trecho principal é bloqueado e o desvio pela rua de baixo abre — a corrida
    /// muda de traçado no meio.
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
                new Vector3(  60f,  0f, -105f),   // 0 - LARGADA (reta sul, rumo leste)
                new Vector3( 165f,  0f,  -80f),   // 1
                new Vector3( 240f,  0f,   -5f),   // 2 - pé da rampa
                new Vector3( 262f,  8f,   80f),   // 3 - rampa de subida
                new Vector3( 235f, 12f,  190f),   // 4 - VIADUTO
                new Vector3( 160f, 12f,  262f),   // 5 - VIADUTO
                new Vector3(  60f,  2f,  290f),   // 6 - rampa de descida
                new Vector3( -40f,  0f,  255f),   // 7
                new Vector3(-125f,  0f,  185f),   // 8
                new Vector3(-152f,  0f,   80f),   // 9 - grampo oeste
                new Vector3(-120f,  0f,  -15f),   // 10
                new Vector3( -45f,  0f,  -85f)    // 11
            };

            bp.roadWidth = 21f;
            bp.nodeSpacing = 7f;
            bp.shoulderWidth = 3f;
            bp.wallHeight = 2.6f;
            bp.checkpointCount = 12;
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

            // Vão destrutível: o miolo do viaduto (as pontas ficam de pé)
            bp.chunkedSegments.Add(new SegmentRange(0.345f, 0.405f));
            bp.chunkThickness = 1.4f;

            // Desvio pela rua de baixo: fechado até o Colosso derrubar a ponte
            DetourSpec detour = new DetourSpec();
            detour.routeId = "viaduto_desvio";
            detour.entryT = 0.25f;
            detour.exitT = 0.58f;
            detour.width = 16f;
            detour.openAtStart = false;
            detour.checkpoints = 3;
            detour.gateAtEntry = true;
            detour.controlPoints = new Vector3[]
            {
                new Vector3( 215f, 0f,  50f),
                new Vector3( 185f, 0f, 140f),
                new Vector3( 130f, 0f, 205f),
                new Vector3(  45f, 0f, 240f)
            };
            bp.detours.Add(detour);

            bp.boostPads.Add(0.07f);
            bp.boostPads.Add(0.72f);

            AddCity(bp);
            AddDecor(bp);

            bp.dressSet = DressSet;
            bp.buildEvents = BuildEvents;

            return bp;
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

            int from = ctx.NodeAt(0.26f);
            int to = ctx.NodeAt(0.56f);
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

        private static void BuildEvents(MapBuildContext ctx)
        {
            MapBlueprint bp = ctx.blueprint;

            // ---------- 1. O gigante (placeholder trocável) ----------
            GameObject giant = ctx.Place(MapBuilder.City("Characters/Character_Male_Hoodie_01"),
                                         new Vector3(520f, bp.groundY, 400f),
                                         Quaternion.Euler(0f, 215f, 0f),
                                         ctx.eventsRoot, 1f,
                                         "COLOSSO (placeholder - troque o modelo aqui)");

            if (giant == null)
            {
                giant = MeshKit.BuildBox("COLOSSO (placeholder)",
                                         new Vector3(520f, bp.groundY + 20f, 400f),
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

            GameObject spawn = ctx.PlaceEmpty("Spawn", new Vector3(520f, bp.groundY, 400f),
                                              Quaternion.Euler(0f, 215f, 0f), pathRoot);

            GameObject wp0 = ctx.PlaceEmpty("WP_0_Approach", new Vector3(340f, bp.groundY, 305f), Quaternion.identity, pathRoot);
            GameObject wp1 = ctx.PlaceEmpty("WP_1_IMPACT", new Vector3(215f, bp.groundY, 232f), Quaternion.identity, pathRoot);
            GameObject wp2 = ctx.PlaceEmpty("WP_2_Leave", new Vector3(70f, bp.groundY, 420f), Quaternion.identity, pathRoot);
            GameObject wp3 = ctx.PlaceEmpty("WP_3_Exit", new Vector3(-240f, bp.groundY, 600f), Quaternion.identity, pathRoot);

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
            openDetour.delay = 0.3f;

            // o portão do desvio sai; tapumes fecham a entrada do viaduto
            Transform gate = FindDeep(ctx.trackRoot, "Gate");
            if (gate != null) openDetour.unblockers = new GameObject[] { gate.gameObject };

            Transform blockRoot = ctx.PlaceEmpty("ViaductBlockade", Vector3.zero, Quaternion.identity, ctx.eventsRoot).transform;
            int blockNode = ctx.NodeAt(0.30f);
            for (int i = -1; i <= 1; i++)
            {
                GameObject block = ctx.Place(MapBuilder.Racer("Props/SM_Prop_Barrier_Roadblock_01"),
                                             ctx.SidePoint(blockNode, i * 6.5f, 0.2f),
                                             ctx.NodeRot(blockNode), blockRoot, 1f, "Roadblock_" + (i + 1));
                if (block == null)
                    MeshKit.BuildBox("Roadblock_" + (i + 1), ctx.SidePoint(blockNode, i * 6.5f, 1.2f),
                                     new Vector3(6f, 2.4f, 1f), ctx.NodeRot(blockNode),
                                     ctx.concreteMaterial, blockRoot);
            }
            blockRoot.gameObject.SetActive(false);
            openDetour.blockers = new GameObject[] { blockRoot.gameObject };

            // zona de respawn embaixo do buraco
            GameObject pit = ctx.PlaceEmpty("RespawnZone_ViaductGap",
                                            new Vector3(198f, bp.groundY + 6f, 228f),
                                            Quaternion.identity, ctx.eventsRoot);
            BoxCollider pitBox = pit.AddComponent<BoxCollider>();
            pitBox.isTrigger = true;
            pitBox.size = new Vector3(120f, 14f, 120f);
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
            rampage.waypoints = new Transform[] { wp0.transform, wp1.transform, wp2.transform, wp3.transform };
            rampage.walkSpeed = 17f;
            rampage.turnSpeed = 60f;
            rampage.stepInterval = 1.25f;
            rampage.stepShakeStrength = 0.6f;
            rampage.impactWaypointIndex = 1;
            rampage.impactShakeStrength = 2.6f;
            rampage.impactShakeDuration = 3f;
            rampage.hideAfterSeconds = 6f;
            rampage.impactActions.Add(collapse);
            rampage.impactActions.Add(openDetour);
            rampage.impactActions.Add(enablePit);
            rampage.impactActions.Add(announceImpact);

            AnnounceAction warning = ctx.NewAction<AnnounceAction>("Action_Announce_Warning");
            warning.eventId = "colossus_incoming";
            warning.message = "ALGO ENORME ESTÁ VINDO PELO NORTE...";
            warning.shakeStrength = 0.4f;

            // ---------- 5. Fases do mapa ----------
            MapPhaseDefinition chaos = new MapPhaseDefinition();
            chaos.id = "Chaos";
            chaos.displayName = "O Colosso";
            chaos.designerNotes = "Entra na volta 2. O gigante atravessa a cidade e derruba o viaduto.";
            chaos.gripMultiplier = 1f;
            chaos.enterActions.Add(warning);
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

            // Clean -> Chaos quando o jogador fecha a volta 1
            MapPhaseDefinition clean = ctx.mapStates.phases[0];
            MapTransition toChaos = new MapTransition();
            toChaos.condition = MapTransitionCondition.LapCompleted;
            toChaos.value = 2f;   // ao ENTRAR na volta 2 (cruzar a linha na largada já é volta 1)
            toChaos.toPhase = "Chaos";
            clean.transitions.Add(toChaos);
            clean.designerNotes = "Volta 1: cidade intacta, o jogador aprende o traçado.";

            ctx.mapStates.phases.Add(chaos);
            ctx.mapStates.phases.Add(aftermath);

            // ---------- 6. Evento secundário: aviso ao entrar no desvio ----------
            TrackEventTrigger detourTrigger = ctx.NewTrigger("Trigger_DetourEntered");
            detourTrigger.eventId = "detour_entered";
            detourTrigger.hudMessage = "DESVIO! Siga pela rua de baixo.";
            detourTrigger.mode = TrackTriggerMode.OnZoneEnter;
            detourTrigger.zoneRequiresPlayer = true;

            int detourNode = ctx.NodeAt(0.26f);
            detourTrigger.transform.SetPositionAndRotation(
                ctx.SidePoint(detourNode, 0f, 3f), ctx.NodeRot(detourNode));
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
