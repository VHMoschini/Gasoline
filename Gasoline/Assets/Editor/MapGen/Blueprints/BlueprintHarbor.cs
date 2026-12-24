using UnityEngine;
using Gasoline.Events;
using Gasoline.MapFlow;
using Gasoline.Track;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// MAPA 2 — DOCA SUL
    ///
    /// Circuito técnico no porto: reta longa no cais, corredor de contêineres,
    /// chicane apertada e um grampo entre os galpões. Mais lento e mais de linha
    /// que o Centro.
    ///
    /// EVENTO: na volta 2 o guindaste de contêineres perde a carga sobre a pista.
    /// Contêineres caem no corredor, a passagem é bloqueada e o atalho pelo galpão
    /// abre. Poças de óleo ficam no asfalto depois.
    /// </summary>
    public static class BlueprintHarbor
    {
        /// <summary>Linha do cais: onde a terra acaba e começa a água.</summary>
        private const float QuayZ = -210f;

        public static MapBlueprint Create()
        {
            MapBlueprint bp = new MapBlueprint();

            bp.trackId = "harbor";
            bp.displayName = "Doca Sul";
            bp.sceneName = "GS_Map_02_Harbor";
            bp.signatureEvent = "O guindaste derruba a carga na pista";
            bp.description = "Porto industrial, corredor de contêineres e chicane. A carga do guindaste muda o caminho.";

            bp.controlPoints = new Vector3[]
            {
                new Vector3(-200f, 0f, -120f),   // 0 - LARGADA (cais, rumo leste)
                new Vector3( -60f, 0f, -132f),   // 1
                new Vector3(  80f, 0f, -126f),   // 2
                new Vector3( 200f, 0f,  -96f),   // 3
                new Vector3( 286f, 0f,  -20f),   // 4 - curva norte
                new Vector3( 300f, 0f,   82f),   // 5
                new Vector3( 254f, 0f,  166f),   // 6 - entrada do corredor
                new Vector3( 158f, 0f,  206f),   // 7 - CORREDOR DE CONTÊINERES
                new Vector3(  54f, 0f,  190f),   // 8 - chicane
                new Vector3( -18f, 0f,  132f),   // 9
                new Vector3( -92f, 0f,  176f),   // 10 - grampo dos galpões
                new Vector3(-200f, 0f,  166f),   // 11
                new Vector3(-280f, 0f,   70f),   // 12
                new Vector3(-276f, 0f,  -46f)    // 13
            };

            bp.roadWidth = 18f;
            bp.nodeSpacing = 6.5f;
            bp.shoulderWidth = 2.5f;
            bp.shoulderDrop = 0.2f;
            bp.wallHeight = 2.2f;
            bp.checkpointCount = 14;
            bp.laps = 3;
            bp.gridSize = 6;
            bp.randomSeed = 54321;

            // Apron de concreto onde o asfalto acaba. Um cais não tem calçada, mas
            // tem exatamente isto: o piso continua e a pista termina numa borda.
            bp.sidewalkWidth = 4f;
            bp.curbHeight = 0.16f;
            bp.sidewalkColor = new Color(0.60f, 0.60f, 0.57f);

            bp.roadColor = new Color(0.19f, 0.19f, 0.20f);
            bp.groundColor = new Color(0.40f, 0.40f, 0.38f);
            bp.ambientColor = new Color(0.46f, 0.50f, 0.56f);
            bp.sunEuler = new Vector3(35f, 25f, 0f);
            bp.sunColor = new Color(1f, 0.93f, 0.82f);
            bp.fogColor = new Color(0.70f, 0.76f, 0.82f);
            bp.fogDensity = 0.0022f;

            // Chão quase na cota da pista: num pátio plano tudo que fica além do apron
            // apoia no chão, e meio metro de degrau faria contêiner e galpão flutuarem.
            bp.groundY = -0.3f;

            // A terra ACABA no cais, em z = -210, e depois é água. Um quadrado gigante
            // centrado na origem cobriria o mar inteiro — foi o que escondia a água
            // deste mapa até agora.
            bp.groundCenter = new Vector2(10f, 270f);
            bp.groundSizeXZ = new Vector2(2600f, 960f);

            // Atalho pelo galpão: fechado até a carga cair
            DetourSpec detour = new DetourSpec();
            detour.routeId = "galpao_atalho";
            detour.entryT = 0.40f;
            detour.exitT = 0.60f;
            detour.width = 14f;
            detour.openAtStart = false;
            detour.checkpoints = 2;
            detour.gateAtEntry = true;
            detour.controlPoints = new Vector3[]
            {
                new Vector3( 215f, 0f, 250f),
                new Vector3( 120f, 0f, 285f),
                new Vector3(  30f, 0f, 250f)
            };
            bp.detours.Add(detour);

            bp.boostPads.Add(0.05f);
            bp.boostPads.Add(0.30f);
            bp.boostPads.Add(0.86f);

            AddPort(bp);
            AddDecor(bp);

            bp.dressSet = DressSet;
            bp.buildEvents = BuildEvents;

            return bp;
        }

        // ------------------------------------------------------------------

        /// <summary>
        /// O porto propriamente dito: cais, fileiras coladas na pista e pátios em
        /// grade atrás delas.
        ///
        /// O que estava errado antes: pilha de contêiner espalhada a cada 20 m com
        /// jitter de 3 m e 20% de buraco, cada uma girada para a tangente da curva.
        /// Porto é o oposto disso — é fileira: pilha encostada em pilha, lote
        /// encostado em lote, tudo no mesmo ângulo. O alinhamento é o assunto.
        ///
        /// As camadas, da pista para fora:
        ///   borda de concreto (0,6 m) → mastros de 30 m (3 m) → contêineres (12 m)
        ///   → galpões (44 m) → pátios em grade (72 m+)
        /// </summary>
        private static void AddPort(MapBlueprint bp)
        {
            float curb = bp.curbHeight;

            // ---------- Cais ----------
            QuaySpec quay = new QuaySpec();
            quay.name = "Quay";
            quay.from = new Vector2(-1290f, QuayZ);
            quay.to = new Vector2(1310f, QuayZ);
            quay.landDirection = new Vector2(0f, 1f);     // terra ao norte da linha
            quay.wallDepth = 8f;
            quay.wallThickness = 3f;
            quay.lipHeight = 0.4f;
            quay.concrete = new Color(0.54f, 0.54f, 0.51f);
            quay.waterPrefab = MapBuilder.Racer("Environments/SM_Env_Sea_Plane_01");
            quay.waterY = -3.2f;
            quay.waterSize = 4000f;
            quay.waterColor = new Color(0.14f, 0.30f, 0.40f);
            quay.bollardPrefabs = new string[]
            {
                MapBuilder.Racer("Environments/SM_Env_PortEdge_Post_01"),
                MapBuilder.Racer("Environments/SM_Env_PortEdge_Corner_Tyre_01"),
                MapBuilder.Racer("Props/SM_Prop_Barrier_Bollard_01")
            };
            quay.bollardSpacing = 16f;
            bp.quays.Add(quay);

            // ---------- Borda de concreto, colada na curva ----------
            PropRowSpec edge = new PropRowSpec();
            edge.name = "TrackEdge";
            edge.follow = RowFollow.Ribbon;   // peça fina: tem que acompanhar o arco
            edge.prefabs = new string[]
            {
                MapBuilder.Racer("Props/SM_Prop_Barrier_Concrete_01_Striped_01"),
                MapBuilder.Racer("Props/SM_Prop_Barrier_Concrete_01"),
                MapBuilder.Racer("Props/SM_Prop_Barrier_Concrete_01_Striped_02")
            };
            edge.offsetFromEdge = 0.7f;
            edge.yOffset = curb;
            edge.gap = 0.05f;
            edge.gapChance = 0.10f;
            edge.gapLength = 9f;
            edge.maxHeightAboveGround = 4f;
            bp.propRows.Add(edge);

            // ---------- Mastros de iluminação ----------
            // 30 m de altura com a luminária no topo. São eles que dão ritmo vertical
            // ao pátio: sem nada alto e regular, a doca lia como um campo de caixas.
            PropRowSpec masts = new PropRowSpec();
            masts.name = "FloodMasts";
            masts.follow = RowFollow.Ribbon;
            masts.prefabs = new string[] { MapBuilder.Racer("Props/SM_Prop_Pole_Large_01") };
            masts.topPrefabs = new string[]
            {
                MapBuilder.Racer("Props/SM_Prop_Pole_Large_Lights_01"),
                MapBuilder.Racer("Props/SM_Prop_Pole_Large_Lights_02")
            };
            masts.topDrop = 0.6f;
            masts.pitch = 68f;
            masts.offsetFromEdge = 3f;
            masts.yOffset = curb;
            masts.maxHeightAboveGround = 4f;
            bp.propRows.Add(masts);

            // ---------- Contêineres: a parede da pista ----------
            PropRowSpec containers = new PropRowSpec();
            containers.name = "ContainerRows";
            containers.follow = RowFollow.Runs;   // caixa grande: alinhada com a vizinha
            containers.prefabs = new string[]
            {
                MapBuilder.Racer("Props/SM_Prop_Container_Stack_01"),
                MapBuilder.Racer("Props/SM_Prop_Container_Stack_02"),
                MapBuilder.Racer("Props/SM_Prop_Container_Stack_03"),
                MapBuilder.Racer("Props/SM_Prop_Container_Stack_04"),
                MapBuilder.Racer("Props/SM_Prop_Container_Large_Stack_03"),
                MapBuilder.Racer("Props/SM_Prop_Container_Large_Stack_06")
            };
            containers.offsetFromEdge = 12f;
            containers.snapToGround = true;
            containers.gap = 1.2f;
            containers.gapChance = 0.26f;
            containers.gapLength = 22f;
            containers.roadClearance = 15f;
            containers.maxTurnPerRun = 14f;
            containers.minRunLength = 20f;
            containers.maxHeightAboveGround = 3f;
            // largada aberta: arquibancada e grid precisam de vista
            containers.skipRanges.Add(new SegmentRange(0.92f, 0.08f));
            bp.propRows.Add(containers);

            // ---------- Galpões ----------
            PropRowSpec sheds = new PropRowSpec();
            sheds.name = "WarehouseRows";
            sheds.follow = RowFollow.Runs;
            sheds.prefabs = new string[]
            {
                MapBuilder.Racer("Buildings/SM_Bld_Warehouse_01"),
                MapBuilder.Racer("Buildings/SM_Bld_RepairShop_Large_01"),
                MapBuilder.Racer("Buildings/SM_Bld_RepairShop_Medium_01"),
                MapBuilder.Racer("Buildings/SM_Bld_Shelter_01"),
                MapBuilder.Racer("Buildings/SM_Bld_Shelter_02")
            };
            sheds.offsetFromEdge = 44f;
            sheds.snapToGround = true;
            sheds.gap = 7f;
            sheds.gapChance = 0.30f;
            sheds.gapLength = 26f;
            sheds.roadClearance = 40f;
            sheds.maxTurnPerRun = 17f;
            sheds.minRunLength = 26f;
            sheds.maxHeightAboveGround = 3f;
            bp.propRows.Add(sheds);

            // ---------- Pátios em grade ----------
            YardSpec yard = new YardSpec();
            yard.name = "ContainerYard";
            yard.center = new Vector2(10f, 250f);
            yard.size = new Vector2(1320f, 740f);
            yard.lotSize = 54f;
            yard.aisleWidth = 16f;
            yard.slabHeight = 0.16f;
            yard.slabColor = new Color(0.45f, 0.45f, 0.43f);
            // deixa o corredor das fileiras acima livre: pista → contêiner → galpão
            // → pátio, cada camada com o seu espaço
            yard.roadClearance = 72f;
            yard.rowPrefabs = new string[]
            {
                MapBuilder.Racer("Props/SM_Prop_Container_Stack_02"),
                MapBuilder.Racer("Props/SM_Prop_Container_Stack_03"),
                MapBuilder.Racer("Props/SM_Prop_Container_Stack_05"),
                MapBuilder.Racer("Props/SM_Prop_Container_Stack_09"),
                MapBuilder.Racer("Props/SM_Prop_Container_Large_Stack_03"),
                MapBuilder.Racer("Props/SM_Prop_Container_Large_Stack_04")
            };
            yard.bigPrefabs = new string[]
            {
                MapBuilder.Racer("Buildings/SM_Bld_Warehouse_01"),
                MapBuilder.Racer("Buildings/SM_Bld_RepairShop_Large_01"),
                MapBuilder.Racer("Buildings/SM_Bld_Shelter_01"),
                MapBuilder.Racer("Buildings/SM_Bld_Shelter_02")
            };
            yard.farPrefabs = new string[]
            {
                MapBuilder.Racer("Environments/SM_Env_Silo_Grain_01"),
                MapBuilder.Racer("Environments/SM_Env_Silo_Grain_02"),
                MapBuilder.Racer("Buildings/SM_Bld_Warehouse_01")
            };
            yard.clutterPrefabs = new string[]
            {
                MapBuilder.Racer("Props/SM_Prop_Pallet_Stack_01"),
                MapBuilder.Racer("Props/SM_Prop_Pallet_Stack_02"),
                MapBuilder.Racer("Props/SM_Prop_Crate_02"),
                MapBuilder.Racer("Props/SM_Prop_Barrier_Barrel_01"),
                MapBuilder.Racer("Props/SM_Prop_TyreStack_01")
            };
            yard.bigLotChance = 0.30f;
            yard.emptyLotChance = 0.14f;
            yard.farDistance = 300f;
            yard.farEmptyBonus = 0.30f;
            yard.maxPiecesPerLot = 20;
            yard.rowGap = 1.4f;
            yard.laneGap = 3.5f;
            bp.yards.Add(yard);
        }

        // ------------------------------------------------------------------

        /// <summary>
        /// Miudezas de doca: são elas que deixam o chão do pátio com história. O que
        /// era prédio e contêiner saiu daqui e virou fileira em <see cref="AddPort"/>.
        /// </summary>
        private static void AddDecor(MapBlueprint bp)
        {
            float curb = bp.curbHeight;

            DecorSpec clutter = new DecorSpec();
            clutter.name = "DockClutter";
            clutter.prefabs = new string[]
            {
                MapBuilder.Racer("Props/SM_Prop_Pallet_Stack_01"),
                MapBuilder.Racer("Props/SM_Prop_Crate_01"),
                MapBuilder.Racer("Props/SM_Prop_Crate_02"),
                MapBuilder.Racer("Props/SM_Prop_Barrier_Barrel_01"),
                MapBuilder.Racer("Props/SM_Prop_TyreStack_01"),
                MapBuilder.Racer("Props/SM_Prop_GasCan_01"),
                MapBuilder.Racer("Props/SM_Prop_Anchor_01")
            };
            clutter.spacing = 14f;
            clutter.offsetFromEdge = 5.5f;
            clutter.yOffset = curb;
            clutter.randomYaw = 180f;
            clutter.faceTrack = false;
            clutter.skipChance = 0.48f;
            bp.decor.Add(clutter);

            DecorSpec signs = new DecorSpec();
            signs.name = "DockSigns";
            signs.prefabs = new string[]
            {
                MapBuilder.Racer("Props/SM_Prop_Sign_Caution_01"),
                MapBuilder.Racer("Props/SM_Prop_Barrier_HazzardSign_01"),
                MapBuilder.Racer("Props/SM_Prop_Sign_Arrow_Corner_01"),
                MapBuilder.Racer("Props/SM_Prop_Barrier_Booth_01")
            };
            signs.spacing = 46f;
            signs.offsetFromEdge = 2.2f;
            signs.yOffset = curb;
            signs.faceTrack = true;
            signs.skipChance = 0.42f;
            bp.decor.Add(signs);

            DecorSpec barriers = new DecorSpec();
            barriers.name = "TrackBarriers";
            barriers.prefabs = new string[]
            {
                MapBuilder.Racer("Props/SM_Prop_Barrier_Tyre_StackB_01"),
                MapBuilder.Racer("Props/SM_Prop_Barrier_Tyre_StackC_02"),
                MapBuilder.Racer("Props/SM_Prop_Barrier_CrashBarrel_01"),
                MapBuilder.Racer("Props/SM_Prop_Barrier_Cone_02")
            };
            barriers.spacing = 13f;
            barriers.offsetFromEdge = 0.3f;
            barriers.yOffset = curb;
            barriers.faceTrack = true;
            barriers.skipChance = 0.42f;
            bp.decor.Add(barriers);

            DecorSpec crowd = new DecorSpec();
            crowd.name = "DockWorkers";
            crowd.prefabs = new string[]
            {
                MapBuilder.Racer("Characters/SM_Chr_HighVis_Female_01"),
                MapBuilder.Racer("Characters/SM_Chr_Mechanic_Male_01"),
                MapBuilder.Racer("Characters/SM_Chr_Fisherman_Male_01"),
                MapBuilder.Racer("Characters/SM_Chr_Mechanic_Female_01")
            };
            crowd.spacing = 8f;
            crowd.offsetFromEdge = 3.2f;
            crowd.yOffset = curb;
            crowd.faceTrack = true;
            crowd.skipChance = 0.5f;
            crowd.onlyBetween = new SegmentRange(0.9f, 0.1f);
            bp.decor.Add(crowd);
        }

        // ------------------------------------------------------------------

        private static void DressSet(MapBuildContext ctx)
        {
            MapBlueprint bp = ctx.blueprint;

            // A água e a borda do cais são do QuaySpec. Aqui entra o que fica NA
            // água e o que define a silhueta do porto.
            Transform sea = ctx.PlaceEmpty("Harbor", Vector3.zero, Quaternion.identity, ctx.decorRoot).transform;

            const float WaterLine = -3.0f;

            ctx.Place(MapBuilder.Racer("Vehicles/Other/SM_Veh_ContainerShip_01"),
                      new Vector3(40f, WaterLine, QuayZ - 65f), Quaternion.Euler(0f, 90f, 0f), sea, 1f, "ContainerShip");
            ctx.Place(MapBuilder.Racer("Vehicles/Other/SM_Veh_Barge_01"),
                      new Vector3(-180f, WaterLine, QuayZ - 42f), Quaternion.Euler(0f, 86f, 0f), sea, 1f, "Barge");
            ctx.Place(MapBuilder.Racer("Vehicles/Other/SM_Veh_Tugboat_01"),
                      new Vector3(-300f, WaterLine, QuayZ - 30f), Quaternion.Euler(0f, 70f, 0f), sea, 1f, "Tugboat");

            // Guindastes de pórtico: 75 m de altura com a lança passando por cima da
            // água. São a assinatura do mapa — a única coisa visível de qualquer ponto
            // da volta, e o que diz "porto" antes de qualquer outro detalhe.
            //
            // Girados 180°, a peça vai de 69 m ao sul do pivó (sobre o mar) a 46 m ao
            // norte (no pátio). Com o pivó em z = -195 ela para a 5 m da borda da
            // pista, que é de onde sai esse número.
            Transform cranes = ctx.PlaceEmpty("PortCranes", Vector3.zero, Quaternion.identity, ctx.decorRoot).transform;
            float[] craneX = new float[] { -150f, 20f, 190f };

            for (int i = 0; i < craneX.Length; i++)
            {
                ctx.Place(MapBuilder.Racer("Buildings/SM_Bld_Crane_01"),
                          new Vector3(craneX[i], bp.groundY, QuayZ + 15f),
                          Quaternion.Euler(0f, 180f, 0f), cranes, 1f, "Crane_" + i);
            }

            ctx.Place(MapBuilder.Racer("Vehicles/Other/SM_Veh_StraddleCarrier_01"),
                      new Vector3(255f, bp.groundY, 95f), Quaternion.Euler(0f, 200f, 0f), ctx.decorRoot, 1f, "StraddleCarrier");

            // Poças de óleo: pista escorregadia em pontos fixos
            Transform oilRoot = ctx.PlaceEmpty("OilSlicks", Vector3.zero, Quaternion.identity, ctx.decorRoot).transform;
            float[] oilSpots = new float[] { 0.47f, 0.68f, 0.78f };

            for (int i = 0; i < oilSpots.Length; i++)
            {
                int node = ctx.NodeAt(oilSpots[i]);
                float lateral = ctx.Range(-5f, 5f);
                Vector3 pos = ctx.SidePoint(node, lateral, 0.05f);

                ctx.Place(MapBuilder.Racer("Props/SM_Prop_OilSpill_0" + ((i % 3) + 1)),
                          pos, ctx.NodeRot(node), oilRoot, 1.6f, "OilDecal_" + i);

                GameObject zone = ctx.PlaceEmpty("OilZone_" + i, pos + Vector3.up * 1.5f, ctx.NodeRot(node), oilRoot);
                BoxCollider box = zone.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = new Vector3(9f, 4f, 9f);

                SurfaceZone surface = zone.AddComponent<SurfaceZone>();
                surface.gripMultiplier = 0.4f;
                surface.speedMultiplier = 1f;
            }
        }

        // ------------------------------------------------------------------

        private static void BuildEvents(MapBuildContext ctx)
        {
            MapBlueprint bp = ctx.blueprint;

            // Guindaste sobre o corredor de contêineres.
            // A carga cai DEPOIS do ponto em que o atalho se separa do corredor (nó ~0.48):
            // antes, os pontos 0.45-0.47 ficavam no trecho em que as duas pistas ainda
            // correm lado a lado, e o primeiro contêiner podia cair no próprio atalho.
            int craneNode = ctx.NodeAt(0.53f);
            Vector3 cranePos = ctx.SidePoint(craneNode, 34f, 0f);

            GameObject crane = ctx.Place(MapBuilder.Racer("Vehicles/Other/SM_Veh_ContainerCrane_01"),
                                         cranePos, ctx.NodeRot(craneNode) * Quaternion.Euler(0f, -90f, 0f),
                                         ctx.eventsRoot, 1f, "ContainerCrane");

            // Pontos de queda da carga, atravessados na pista
            Transform dropRoot = ctx.PlaceEmpty("CargoDropPoints", Vector3.zero, Quaternion.identity, ctx.eventsRoot).transform;
            Transform[] dropPoints = new Transform[5];

            for (int i = 0; i < dropPoints.Length; i++)
            {
                int node = ctx.NodeAt(0.505f + i * 0.012f);
                float lateral = -6f + i * 3f;
                dropPoints[i] = ctx.PlaceEmpty("Drop_" + i, ctx.SidePoint(node, lateral, 0f),
                                               ctx.NodeRot(node), dropRoot).transform;
            }

            SpawnHazardAction drop = ctx.NewAction<SpawnHazardAction>("Action_DropCargo");
            drop.hazardPrefabs = new GameObject[0];
            drop.spawnPoints = dropPoints;
            drop.count = 9;
            drop.interval = 0.35f;
            drop.spawnHeight = 34f;
            drop.scatterRadius = 4f;
            drop.mass = 2200f;
            drop.downwardImpulse = 2600f;
            drop.shakePerImpact = 0.9f;
            drop.hazardPrefabs = MapAssets.Prefabs(
                MapBuilder.Racer("Props/SM_Prop_Container_01"),
                MapBuilder.Racer("Props/SM_Prop_Container_Small_01"),
                MapBuilder.Racer("Props/SM_Prop_Container_Doors_01"),
                MapBuilder.Racer("Props/SM_Prop_Crate_01"));

            // Lança do guindaste despencando (drama antes da carga cair)
            MoveObjectAction boom = null;
            if (crane != null)
            {
                boom = ctx.NewAction<MoveObjectAction>("Action_CraneBoomDrop");
                boom.target = crane.transform;
                boom.rotationOffset = new Vector3(0f, 0f, -7f);
                boom.positionOffset = new Vector3(0f, -1.2f, 0f);
                boom.duration = 1.6f;
                boom.shakeStrength = 1.1f;
                boom.duration = 2.4f;   // balança durante o aviso; a carga cai pelo gatilho
            }

            // Bloqueio do corredor + abertura do atalho
            Transform blockRoot = ctx.PlaceEmpty("CorridorBlockade", Vector3.zero, Quaternion.identity, ctx.eventsRoot).transform;
            // tapumes já depois da separação: no trecho compartilhado eles fechavam o atalho também
            int blockNode = ctx.NodeAt(0.49f);
            for (int i = -1; i <= 1; i++)
            {
                GameObject block = ctx.Place(MapBuilder.Racer("Props/SM_Prop_Barrier_Roadblock_01"),
                                             ctx.SidePoint(blockNode, i * 5.5f, 0.2f),
                                             ctx.NodeRot(blockNode), blockRoot, 1f, "Roadblock_" + (i + 1));
                if (block == null)
                    MeshKit.BuildBox("Roadblock_" + (i + 1), ctx.SidePoint(blockNode, i * 5.5f, 1.2f),
                                     new Vector3(5f, 2.4f, 1f), ctx.NodeRot(blockNode),
                                     ctx.concreteMaterial, blockRoot);
            }
            blockRoot.gameObject.SetActive(false);

            ToggleRouteAction openShortcut = ctx.NewAction<ToggleRouteAction>("Action_OpenWarehouseShortcut");
            openShortcut.track = ctx.track;
            openShortcut.routeId = "galpao_atalho";
            openShortcut.open = true;
            openShortcut.delay = 0f;   // abre no AVISO, ~3 s antes de o líder chegar à entrada do atalho
            openShortcut.blockers = new GameObject[] { blockRoot.gameObject };

            Transform gate = FindDeep(ctx.trackRoot, "Gate");
            if (gate != null) openShortcut.unblockers = new GameObject[] { gate.gameObject };

            AnnounceAction warn = ctx.NewAction<AnnounceAction>("Action_Announce_CraneWarning");
            warn.eventId = "crane_warning";
            warn.message = "O GUINDASTE ESTÁ PERDENDO A CARGA! ATALHO PELO GALPÃO À DIREITA!";
            warn.shakeStrength = 0.5f;

            AnnounceAction blocked = ctx.NewAction<AnnounceAction>("Action_Announce_CorridorBlocked");
            blocked.eventId = "corridor_blocked";
            blocked.message = "CORREDOR BLOQUEADO! ATALHO PELO GALPÃO ABERTO!";
            blocked.delay = 0.6f;
            blocked.shakeStrength = 0.8f;

            // ---------- Telégrafo: anéis vermelhos onde cada contêiner vai cair ----------
            Transform ringsRoot = ctx.PlaceEmpty("DangerRings", Vector3.zero, Quaternion.identity, ctx.eventsRoot).transform;
            GameObject[] rings = new GameObject[dropPoints.Length];
            Vector3 dropCenter = Vector3.zero;
            for (int i = 0; i < dropPoints.Length; i++)
            {
                rings[i] = MapFX.DangerRing(dropPoints[i].position, 9f, ringsRoot, "DangerRing_Drop_" + i);
                dropCenter += dropPoints[i].position / dropPoints.Length;
            }
            Transform dropFocus = ctx.PlaceEmpty("Event_CargoFocus", dropCenter + Vector3.up * 12f, Quaternion.identity, ctx.eventsRoot).transform;

            TelegraphAction telegraph = ctx.NewAction<TelegraphAction>("Action_CargoTelegraph");
            telegraph.duration = 2.2f;
            telegraph.markers = rings;
            telegraph.cameraFocus = dropFocus;
            telegraph.cameraAssistExtra = 2.5f;   // segue olhando enquanto a carga cai
            telegraph.flashRenderers = crane != null ? crane.GetComponentsInChildren<Renderer>(true) : new Renderer[0];

            // ---------- Gatilhos por distância no traçado (ver EVENTOS_DE_PISTA.md) ----------
            // Antes: "jogador entra na volta 2" (LapCompleted), com a carga a ~500 m e atrás
            // de galpões. Agora, medidos pelo LÍDER até o ponto do atalho que passa ao lado
            // da zona de queda (velocidade medida ali: ~60 m/s):
            //   AVISO     ~7 s antes: lança balança, atalho abre, tapumes fecham o corredor;
            //   TELÉGRAFO ~4,3 s antes: anéis nos pontos de queda, guindaste pisca;
            //   IMPACTO   ~2,2 s antes: a carga cai 100-200 m à frente, à esquerda.
            Transform passPoint = ctx.EventPointOnDetour("Event_CargoPass", 0, dropCenter);
            TrackEventTrigger warnTrigger = ctx.NewDistanceTrigger("Trigger_CraneWarning", "crane_loose", 2, passPoint, 420f, 7f);
            TrackEventTrigger telegraphTrigger = ctx.NewDistanceTrigger("Trigger_CargoTelegraph", "cargo_telegraph", 2, passPoint, 260f, 4.3f);
            telegraphTrigger.actions.Add(telegraph);
            TrackEventTrigger dropTrigger = ctx.NewDistanceTrigger("Trigger_CargoDrop", "cargo_drop", 2, passPoint, 130f, 2.2f);
            drop.delay = 0f;
            dropTrigger.actions.Add(drop);
            dropTrigger.actions.Add(blocked);

            // ---------- Fases ----------
            MapPhaseDefinition chaos = new MapPhaseDefinition();
            chaos.id = "Chaos";
            chaos.displayName = "Carga solta";
            chaos.designerNotes = "Volta 2, gatilho do líder (Trigger_CraneWarning): a lança balança, o atalho do galpão abre " +
                                  "e o corredor fecha. A carga cai pelo Trigger_CargoDrop.";
            chaos.gripMultiplier = 1f;
            chaos.enterActions.Add(warn);
            if (boom != null) chaos.enterActions.Add(boom);
            chaos.enterActions.Add(openShortcut);

            MapTransition toAftermath = new MapTransition();
            toAftermath.condition = MapTransitionCondition.TrackEvent;
            toAftermath.eventId = "cargo_drop";
            toAftermath.toPhase = "Aftermath";
            chaos.transitions.Add(toAftermath);

            MapPhaseDefinition aftermath = new MapPhaseDefinition();
            aftermath.id = "Aftermath";
            aftermath.displayName = "Doca entulhada";
            aftermath.designerNotes = "Contêineres caídos continuam na pista. Traçado pelo atalho até o fim.";
            aftermath.gripMultiplier = 0.95f;

            MapPhaseDefinition clean = ctx.mapStates.phases[0];
            clean.designerNotes = "Volta 1: corredor livre, atalho fechado pelo portão.";
            MapTransition toChaos = new MapTransition();
            toChaos.condition = MapTransitionCondition.TrackEvent;
            toChaos.eventId = "crane_loose";
            toChaos.toPhase = "Chaos";
            clean.transitions.Add(toChaos);

            ctx.mapStates.phases.Add(chaos);
            ctx.mapStates.phases.Add(aftermath);

            // Gatilho de zona: aviso ao entrar no corredor na volta 1
            TrackEventTrigger corridorTrigger = ctx.NewTrigger("Trigger_CorridorEntered");
            corridorTrigger.eventId = "corridor_entered";
            corridorTrigger.hudMessage = "CORREDOR DE CONTÊINERES — CUIDADO COM O GUINDASTE";
            corridorTrigger.mode = TrackTriggerMode.OnZoneEnter;
            corridorTrigger.zoneRequiresPlayer = true;

            int zoneNode = ctx.NodeAt(0.41f);
            corridorTrigger.transform.SetPositionAndRotation(ctx.SidePoint(zoneNode, 0f, 3f), ctx.NodeRot(zoneNode));
            BoxCollider zoneBox = corridorTrigger.gameObject.AddComponent<BoxCollider>();
            zoneBox.isTrigger = true;
            zoneBox.size = new Vector3(bp.roadWidth + 10f, 10f, 4f);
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
