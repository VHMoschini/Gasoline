using UnityEngine;
using Gasoline.Events;
using Gasoline.MapFlow;
using Gasoline.Track;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// MAPA 3 — RODOVIA INDUSTRIAL
    ///
    /// O circuito rápido do conjunto: pista larga, curvas longas e um salto grande
    /// no topo norte. Pouco traçado técnico, muita velocidade.
    ///
    /// EVENTO: na volta 2 um caminhão-tanque explode no setor oeste. O pórtico cai
    /// sobre a pista e entulho se espalha. Na última volta cai a TEMPESTADE: chuva,
    /// névoa e aderência reduzida para todos. Aqui o evento não muda o caminho —
    /// muda as condições, para mostrar o outro tipo de evento que o sistema suporta.
    /// </summary>
    public static class BlueprintOverpass
    {
        public static MapBlueprint Create()
        {
            MapBlueprint bp = new MapBlueprint();

            bp.trackId = "overpass";
            bp.displayName = "Rodovia Industrial";
            bp.sceneName = "GS_Map_03_Overpass";
            bp.signatureEvent = "Caminhão-tanque explode e cai a tempestade";
            bp.description = "Circuito rápido com salto. Explosão na volta 2 e tempestade na última volta.";

            bp.controlPoints = new Vector3[]
            {
                new Vector3( 120f,  0f,  -80f),   // 0 - LARGADA (reta sul, rumo leste)
                new Vector3( 320f,  0f,  -35f),   // 1
                new Vector3( 350f,  0f,   60f),   // 2
                new Vector3( 365f,  0f,  150f),   // 3 - reta leste
                new Vector3( 330f,  0f,  260f),   // 4
                new Vector3( 240f,  8f,  350f),   // 5 - subida da rampa
                new Vector3( 120f, 15f,  390f),   // 6 - CRISTA DO SALTO
                new Vector3(   0f,  2f,  350f),   // 7 - pouso
                new Vector3( -90f,  0f,  265f),   // 8
                new Vector3(-125f,  0f,  150f),   // 9 - setor oeste (explosão)
                new Vector3( -95f,  0f,   40f),   // 10
                new Vector3( -10f,  0f,  -50f)    // 11
            };

            bp.roadWidth = 24f;
            bp.nodeSpacing = 8f;
            bp.shoulderWidth = 3.5f;
            bp.shoulderDrop = 0.2f;
            bp.wallHeight = 2.2f;
            bp.checkpointCount = 10;
            bp.laps = 3;
            bp.gridSize = 8;
            bp.randomSeed = 99013;

            // Faixa de concreto rasa no lugar da calçada: rodovia não tem calçada, mas
            // o asfalto precisa TERMINAR em algo. Sem isso a fita de pista morre direto
            // no chão e a rodovia não lê como rodovia.
            bp.sidewalkWidth = 2.5f;
            bp.curbHeight = 0.08f;
            bp.sidewalkColor = new Color(0.36f, 0.35f, 0.33f);

            bp.roadColor = new Color(0.20f, 0.20f, 0.22f);
            bp.groundColor = new Color(0.34f, 0.32f, 0.26f);
            bp.ambientColor = new Color(0.50f, 0.49f, 0.46f);
            bp.sunEuler = new Vector3(28f, 140f, 0f);
            bp.sunColor = new Color(1f, 0.88f, 0.72f);
            bp.sunIntensity = 1.25f;
            bp.fogColor = new Color(0.78f, 0.74f, 0.66f);

            // Era 0.0018 (~550 m de vista): apagava o distrito e o horizonte, e a
            // rodovia terminava num nada bege a meio caminho.
            bp.fogDensity = 0.0010f;

            bp.groundY = -0.3f;
            bp.groundCenter = new Vector2(120f, 155f);
            bp.groundSize = 3000f;

            bp.boostPads.Add(0.10f);
            bp.boostPads.Add(0.38f);
            bp.boostPads.Add(0.64f);
            bp.boostPads.Add(0.90f);

            AddIndustry(bp);
            AddDecor(bp);

            bp.dressSet = DressSet;
            bp.buildEvents = BuildEvents;

            return bp;
        }

        // ------------------------------------------------------------------

        /// <summary>
        /// O corredor industrial: guarda-corpo colado na curva, cerca, mastros,
        /// outdoors e pátios em grade atrás de tudo.
        ///
        /// O que estava errado antes: galpão espalhado a cada 85 m com 18 m de jitter
        /// e 35% de buraco, e guarda-corpo em peças de 8 m giradas nó por nó — numa
        /// pista de 24 m de largura e curva longa isso virava zigue-zague. Rodovia é
        /// corredor: linha contínua perto, lote alinhado longe.
        ///
        /// As camadas, da pista para fora:
        ///   guarda-corpo (0,5 m) → mastros de 30 m (8 m) → cerca (15 m)
        ///   → outdoors (22 m) → pátios em grade (62 m+)
        /// </summary>
        private static void AddIndustry(MapBlueprint bp)
        {
            float curb = bp.curbHeight;

            // ---------- Guarda-corpo ----------
            // Em fita, e com maxHeightAboveGround alto de propósito: no trecho elevado
            // do salto o guarda-corpo TEM que existir, é a beirada de 15 m.
            PropRowSpec rail = new PropRowSpec();
            rail.name = "Guardrail";
            rail.follow = RowFollow.Ribbon;
            rail.prefabs = new string[]
            {
                MapBuilder.Racer("Props/SM_Prop_Barrier_Rail_Straight_02"),
                MapBuilder.Racer("Props/SM_Prop_Barrier_Rail_Straight_01")
            };
            rail.offsetFromEdge = 0.5f;
            rail.yOffset = curb;
            rail.gap = 0f;
            rail.gapChance = 0.05f;
            rail.gapLength = 10f;
            rail.maxHeightAboveGround = 999f;
            bp.propRows.Add(rail);

            // ---------- Mastros ----------
            PropRowSpec masts = new PropRowSpec();
            masts.name = "HighwayMasts";
            masts.follow = RowFollow.Ribbon;
            masts.prefabs = new string[] { MapBuilder.Racer("Props/SM_Prop_Pole_Large_01") };
            masts.topPrefabs = new string[]
            {
                MapBuilder.Racer("Props/SM_Prop_Pole_Large_Lights_01"),
                MapBuilder.Racer("Props/SM_Prop_Pole_Large_Lights_02")
            };
            masts.topDrop = 0.6f;
            masts.pitch = 62f;
            masts.offsetFromEdge = 8f;
            masts.snapToGround = true;
            masts.leftSide = false;        // um lado só, como rodovia de verdade
            masts.maxHeightAboveGround = 3f;
            bp.propRows.Add(masts);

            // ---------- Cerca do corredor ----------
            PropRowSpec fence = new PropRowSpec();
            fence.name = "CorridorFence";
            fence.follow = RowFollow.Ribbon;
            fence.prefabs = new string[]
            {
                MapBuilder.Racer("Props/SM_Prop_Fence_Wire_01"),
                MapBuilder.Racer("Props/SM_Prop_Fence_Wire_01"),
                MapBuilder.Racer("Props/SM_Prop_Fence_Wire_Single_01")
            };
            fence.offsetFromEdge = 15f;
            fence.snapToGround = true;
            fence.gap = 0f;
            fence.gapChance = 0.12f;
            fence.gapLength = 18f;
            fence.maxHeightAboveGround = 3f;
            bp.propRows.Add(fence);

            // ---------- Outdoors ----------
            // O poste é a peça da fila; a placa vai no topo. O -90° é porque a face da
            // placa é o ±Z local dela, e sem o giro ela ficaria de perfil para quem
            // passa — vista de lado um outdoor desaparece.
            PropRowSpec boards = new PropRowSpec();
            boards.name = "Billboards";
            boards.follow = RowFollow.Ribbon;
            boards.prefabs = new string[] { MapBuilder.City("Props/SM_Prop_Billboard_Pole_01") };
            boards.topPrefabs = new string[]
            {
                MapBuilder.City("Props/SM_Prop_Billboard_Sign_01"),
                MapBuilder.City("Props/SM_Prop_Billboard_Sign_03"),
                MapBuilder.City("Props/SM_Prop_Billboard_Sign_05"),
                MapBuilder.City("Props/SM_Prop_Billboard_Sign_07")
            };
            boards.topYawOffset = -90f;
            boards.topDrop = 1.6f;
            boards.pitch = 155f;
            boards.offsetFromEdge = 22f;
            boards.snapToGround = true;
            boards.maxHeightAboveGround = 3f;
            bp.propRows.Add(boards);

            // ---------- Pátios industriais ----------
            YardSpec zone = new YardSpec();
            zone.name = "IndustrialZone";
            zone.center = new Vector2(120f, 155f);
            zone.size = new Vector2(1480f, 1300f);
            zone.lotSize = 68f;
            zone.aisleWidth = 26f;
            zone.slabHeight = 0.16f;
            zone.slabColor = new Color(0.43f, 0.42f, 0.39f);
            zone.roadClearance = 62f;
            zone.rowPrefabs = new string[]
            {
                MapBuilder.Racer("Props/SM_Prop_Container_Stack_02"),
                MapBuilder.Racer("Props/SM_Prop_Container_Stack_05"),
                MapBuilder.Racer("Props/SM_Prop_Container_Stack_09"),
                MapBuilder.Racer("Props/SM_Prop_LogPile_Preset_Large_01"),
                MapBuilder.Racer("Props/SM_Prop_LogPile_Preset_Large_03")
            };
            zone.bigPrefabs = new string[]
            {
                MapBuilder.Racer("Buildings/SM_Bld_Warehouse_01"),
                MapBuilder.Racer("Buildings/SM_Bld_RepairShop_Large_01"),
                MapBuilder.Racer("Buildings/SM_Bld_RepairShop_Medium_01"),
                MapBuilder.Racer("Buildings/SM_Bld_Shelter_01"),
                MapBuilder.Racer("Buildings/SM_Bld_SingleGarage_01")
            };
            zone.farPrefabs = new string[]
            {
                MapBuilder.Racer("Environments/SM_Env_Silo_Grain_01"),
                MapBuilder.Racer("Environments/SM_Env_Silo_Grain_02"),
                MapBuilder.Racer("Buildings/SM_Bld_Warehouse_01"),
                MapBuilder.Racer("Buildings/SM_Bld_Shelter_02")
            };
            zone.clutterPrefabs = new string[]
            {
                MapBuilder.Racer("Props/SM_Prop_Pallet_Stack_01"),
                MapBuilder.Racer("Props/SM_Prop_Crate_02"),
                MapBuilder.Racer("Props/SM_Prop_Barrier_Barrel_01"),
                MapBuilder.Racer("Props/SM_Prop_TyreStack_02"),
                MapBuilder.Racer("Props/SM_Prop_Hay_Bale_Square_01")
            };
            zone.bigLotChance = 0.42f;
            zone.emptyLotChance = 0.28f;
            zone.farDistance = 290f;
            zone.farEmptyBonus = 0.28f;
            zone.maxPiecesPerLot = 18;
            zone.rowGap = 2.5f;
            zone.laneGap = 5f;
            bp.yards.Add(zone);

            // ---------- Horizonte ----------
            // A cidade ao longe, baixa e lavada pela névoa: é o que fecha a vista sem
            // competir com o distrito. O anel tem 857 m de raio, bem além de qualquer
            // ponto da volta.
            SkylineSpec skyline = new SkylineSpec();
            skyline.center = new Vector2(120f, 155f);
            skyline.scale = 3.6f;
            skyline.heightScale = 1.1f;
            skyline.clouds = true;
            skyline.cloudHeight = 300f;
            bp.skyline = skyline;
        }

        // ------------------------------------------------------------------

        /// <summary>
        /// Mato, placas e marcação do salto. Galpão, pórtico e guarda-corpo saíram
        /// daqui e viraram fileira ou pátio em <see cref="AddIndustry"/>.
        /// </summary>
        private static void AddDecor(MapBlueprint bp)
        {
            // Jitter largo de propósito: o mato tem que cobrir a faixa inteira entre a
            // cerca (15 m) e o primeiro lote (62 m), senão sobra um anel de chão pelado
            // em volta da pista.
            DecorSpec scrub = new DecorSpec();
            scrub.name = "Scrub";
            scrub.prefabs = new string[]
            {
                MapBuilder.Racer("Generic/SM_Generic_Tree_01"),
                MapBuilder.Racer("Generic/SM_Generic_Tree_03"),
                MapBuilder.Racer("Generic/SM_Generic_TreeDead_01"),
                MapBuilder.Racer("Generic/SM_Generic_Small_Rocks_01"),
                MapBuilder.Racer("Generic/SM_Generic_Small_Rocks_02"),
                MapBuilder.Racer("Generic/SM_Generic_Grass_Patch_01"),
                MapBuilder.Racer("Generic/SM_Generic_Grass_Patch_03")
            };
            scrub.spacing = 6.5f;
            scrub.offsetFromEdge = 19f;
            scrub.randomYaw = 180f;
            scrub.faceTrack = false;
            scrub.skipChance = 0.18f;
            scrub.scaleRange = new Vector2(0.9f, 2.2f);
            scrub.lateralJitter = 44f;
            bp.decor.Add(scrub);

            // Volume no terreno. Mato rasteiro sozinho não resolve: a planície entre a
            // cerca e o primeiro lote tem 45 m de largura e, lisa, lê como mesa.
            DecorSpec earth = new DecorSpec();
            earth.name = "Earthworks";
            earth.prefabs = new string[]
            {
                MapBuilder.Racer("Environments/SM_Env_Dirt_Pile_01"),
                MapBuilder.Racer("Environments/SM_Env_Dirt_Pile_02"),
                MapBuilder.Racer("Environments/SM_Env_Dirt_Pile_03"),
                MapBuilder.Racer("Props/SM_Prop_LogPile_Preset_Small_01")
                // sem SM_Generic_Ground_03: é um morro de grama saturada, e numa
                // planície bege ele vira um cone verde que se vê de qualquer ponto
            };
            earth.spacing = 48f;
            earth.offsetFromEdge = 30f;
            earth.randomYaw = 360f;
            earth.faceTrack = false;
            earth.skipChance = 0.35f;
            earth.scaleRange = new Vector2(0.8f, 1.7f);
            earth.lateralJitter = 26f;
            bp.decor.Add(earth);

            DecorSpec signs = new DecorSpec();
            signs.name = "Signage";
            signs.prefabs = new string[]
            {
                MapBuilder.Racer("Props/SM_Prop_Sign_Arrow_Corner_01"),
                MapBuilder.Racer("Props/SM_Prop_Sign_Caution_01"),
                MapBuilder.Racer("Props/SM_Prop_Barrier_HazzardSign_01"),
                MapBuilder.Racer("Props/SM_Prop_Sign_Arrows_Large_01")
            };
            signs.spacing = 40f;
            signs.offsetFromEdge = 4.5f;
            signs.faceTrack = true;
            signs.skipChance = 0.45f;
            bp.decor.Add(signs);

            // Marcação do salto em concreto listrado e seta, não nas barreiras
            // "Futuristic" do pack: elas são neon magenta emissivo, e num deserto
            // industrial de meio-dia saltam da cena inteira. O rosa que aparecia na
            // Rodovia vinha daqui.
            DecorSpec jumpDressing = new DecorSpec();
            jumpDressing.name = "JumpMarkers";
            jumpDressing.prefabs = new string[]
            {
                MapBuilder.Racer("Props/SM_Prop_Barrier_Concrete_03_Striped_01"),
                MapBuilder.Racer("Props/SM_Prop_Barrier_Concrete_03_Striped_02"),
                MapBuilder.Racer("Props/SM_Prop_Barrier_Cone_01"),
                MapBuilder.Racer("Props/SM_Prop_Sign_Arrow_Up_01")
            };
            jumpDressing.spacing = 9f;
            jumpDressing.offsetFromEdge = 0.6f;
            jumpDressing.faceTrack = true;
            jumpDressing.onlyBetween = new SegmentRange(0.38f, 0.60f);
            bp.decor.Add(jumpDressing);
        }

        // ------------------------------------------------------------------

        private static void DressSet(MapBuildContext ctx)
        {
            MapBlueprint bp = ctx.blueprint;

            // Pilares sob a rampa do salto
            Transform pillars = ctx.PlaceEmpty("JumpSupports", Vector3.zero, Quaternion.identity, ctx.decorRoot).transform;
            int step = Mathf.Max(1, Mathf.RoundToInt(16f / bp.nodeSpacing));

            for (int i = 0; i < ctx.NodeCount; i += step)
            {
                Vector3 top = ctx.NodePos(i);
                if (top.y < 3f) continue;

                Vector3 basePos = new Vector3(top.x, bp.groundY, top.z);
                MeshKit.BuildBox("Support_" + i, basePos + Vector3.up * (top.y * 0.5f),
                                 new Vector3(4f, top.y, 4f), ctx.NodeRot(i),
                                 ctx.concreteMaterial, pillars);
            }

            // Pórticos de sinalização atravessando a pista.
            //
            // Antes era o SM_Prop_Gantry_01 solto na borda direita: um braço de 8,8 m
            // a 8 m de altura sobre uma pista de 24 m, sem apoio e sem alcançar o outro
            // lado. Aqui os dois postes do kit marcam as bordas e a viga é feita em
            // malha, porque é ela que tem que ter exatamente o vão da pista.
            Transform gantries = ctx.PlaceEmpty("SignGantries", Vector3.zero, Quaternion.identity, ctx.decorRoot).transform;
            float[] gantryT = new float[] { 0.055f, 0.235f, 0.695f, 0.865f };
            float span = bp.roadWidth * 0.5f + bp.shoulderWidth + 1.4f;
            const float PostHeight = 8.486f;      // medido no SM_Prop_Gantry_Support_01

            for (int i = 0; i < gantryT.Length; i++)
            {
                int node = ctx.NodeAt(gantryT[i]);
                if (ctx.NodePos(node).y - bp.groundY > 3f) continue;   // nada no trecho elevado

                Quaternion rot = ctx.NodeRot(node);
                Vector3 left = ctx.SidePoint(node, -span, bp.curbHeight);
                Vector3 right = ctx.SidePoint(node, span, bp.curbHeight);

                ctx.Place(MapBuilder.Racer("Props/SM_Prop_Gantry_Support_01"), left, rot, gantries, 1f, "Post_L_" + i);
                ctx.Place(MapBuilder.Racer("Props/SM_Prop_Gantry_Support_01"), right, rot, gantries, 1f, "Post_R_" + i);

                // o X local da rotação do nó já é o "de través da pista", então a viga
                // não precisa de giro extra
                Vector3 beam = (left + right) * 0.5f + Vector3.up * (PostHeight - 0.5f);
                MeshKit.BuildBox("Beam_" + i, beam,
                                 new Vector3(span * 2f + 1.3f, 0.75f, 1.1f),
                                 rot, ctx.concreteMaterial, gantries, false);

                // placas penduradas, de frente para quem chega
                Quaternion facing = rot * Quaternion.Euler(0f, 180f, 0f);
                for (int k = -1; k <= 1; k++)
                {
                    Vector3 p = beam + ctx.NodeRight(node) * (k * 6f) + Vector3.down * 1.3f;
                    ctx.Place(MapBuilder.Racer("Props/SM_Prop_Sign_Arrows_Large_01"),
                              p, facing, gantries, 1.6f, "GantrySign_" + i + "_" + (k + 1));
                }
            }

            // Pilhas de terra e rampas soltas para dar volume ao cenário
            Transform dirt = ctx.PlaceEmpty("Earthworks", Vector3.zero, Quaternion.identity, ctx.decorRoot).transform;
            float[] spots = new float[] { 0.2f, 0.48f, 0.72f, 0.95f };

            for (int i = 0; i < spots.Length; i++)
            {
                int node = ctx.NodeAt(spots[i]);
                ctx.Place(MapBuilder.Racer("Environments/SM_Env_Dirt_Pile_0" + ((i % 3) + 1)),
                          ctx.SidePoint(node, ctx.Range(28f, 48f), 0f),
                          Quaternion.Euler(0f, ctx.Range(0f, 360f), 0f), dirt, 1f, "DirtPile_" + i);
            }
        }

        // ------------------------------------------------------------------

        private static void BuildEvents(MapBuildContext ctx)
        {
            MapBlueprint bp = ctx.blueprint;

            int blastNode = ctx.NodeAt(0.77f);
            Vector3 blastCenter = ctx.SidePoint(blastNode, 16f, 0f);

            // ---------- Caminhão-tanque ----------
            GameObject tanker = ctx.Place(MapBuilder.Racer("Vehicles/Presets/SM_Veh_Truck_Preset_02"),
                                          blastCenter, ctx.NodeRot(blastNode) * Quaternion.Euler(0f, 25f, 0f),
                                          ctx.eventsRoot, 1f, "Tanker");

            GameObject epicenter = ctx.PlaceEmpty("BlastEpicenter", blastCenter + Vector3.up * 1.5f,
                                                   Quaternion.identity, ctx.eventsRoot);

            // ---------- Pórtico que cai na pista ----------
            GameObject gantry = ctx.Place(MapBuilder.Racer("Props/SM_Prop_Gantry_01"),
                                          ctx.SidePoint(ctx.NodeAt(0.79f), 0f, 0f),
                                          ctx.NodeRot(ctx.NodeAt(0.79f)),
                                          ctx.eventsRoot, 1f, "Gantry_Doomed");

            MoveObjectAction gantryFall = null;
            if (gantry != null)
            {
                gantryFall = ctx.NewAction<MoveObjectAction>("Action_GantryFalls");
                gantryFall.target = gantry.transform;
                gantryFall.rotationOffset = new Vector3(0f, 0f, -82f);
                gantryFall.positionOffset = new Vector3(0f, -1f, 0f);
                gantryFall.duration = 1.3f;
                gantryFall.shakeStrength = 1.6f;
                gantryFall.delay = 0.5f;
            }

            // ---------- Entulho espalhado ----------
            Transform debrisRoot = ctx.PlaceEmpty("DebrisDropPoints", Vector3.zero, Quaternion.identity, ctx.eventsRoot).transform;
            Transform[] debrisPoints = new Transform[4];
            for (int i = 0; i < debrisPoints.Length; i++)
            {
                int node = ctx.NodeAt(0.775f + i * 0.012f);
                debrisPoints[i] = ctx.PlaceEmpty("Debris_" + i,
                                                 ctx.SidePoint(node, -7f + i * 4.5f, 0f),
                                                 ctx.NodeRot(node), debrisRoot).transform;
            }

            SpawnHazardAction debris = ctx.NewAction<SpawnHazardAction>("Action_ScatterDebris");
            debris.spawnPoints = debrisPoints;
            debris.hazardPrefabs = MapAssets.Prefabs(
                MapBuilder.Racer("Props/SM_Prop_Barrier_Barrel_01"),
                MapBuilder.Racer("Props/SM_Prop_Barrier_CrashBarrel_01"),
                MapBuilder.Racer("Props/SM_Prop_Crate_02"),
                MapBuilder.Racer("Props/SM_Prop_TyreStack_01"));
            debris.count = 10;
            debris.interval = 0.2f;
            debris.spawnHeight = 16f;
            debris.scatterRadius = 7f;
            debris.mass = 180f;
            debris.downwardImpulse = 300f;
            debris.shakePerImpact = 0.3f;
            debris.delay = 0.4f;

            // ---------- A explosão ----------
            CollapseStructureAction blast = ctx.NewAction<CollapseStructureAction>("Action_TankerExplosion");
            blast.epicenter = epicenter.transform;
            blast.explosionForce = 3200f;
            blast.explosionRadius = 55f;
            blast.upwardsModifier = 1.1f;
            blast.chunkMass = 900f;
            blast.cameraShakeStrength = 2.8f;
            blast.cameraShakeDuration = 2.6f;
            blast.freezeChunksAfter = 10f;
            blast.chunks = tanker != null ? new Transform[] { tanker.transform } : new Transform[0];

            GameObject fire = ctx.Place(MapBuilder.Racer("FX/FX_Bomb_01"),
                                        blastCenter + Vector3.up * 1f, Quaternion.identity,
                                        ctx.eventsRoot, 1f, "FX_Explosion");
            if (fire != null)
            {
                fire.SetActive(false);
                blast.revealObjects = new GameObject[] { fire };
            }

            AnnounceAction warnBlast = ctx.NewAction<AnnounceAction>("Action_Announce_Explosion");
            warnBlast.eventId = "tanker_blast";
            warnBlast.message = "EXPLOSÃO NO SETOR OESTE! PISTA COM ENTULHO!";
            warnBlast.shakeStrength = 1f;

            // ---------- A tempestade ----------
            GameObject rain = ctx.Place(MapBuilder.Racer("FX/FX_Rain_01"),
                                        new Vector3(120f, 40f, 150f), Quaternion.identity,
                                        ctx.eventsRoot, 1f, "FX_Rain");
            if (rain != null)
            {
                rain.transform.localScale = Vector3.one * 12f;
                rain.SetActive(false);
            }

            WeatherAction storm = ctx.NewAction<WeatherAction>("Action_Storm");
            storm.sun = ctx.sun;
            storm.sunIntensity = 0.45f;
            storm.ambientColor = new Color(0.30f, 0.32f, 0.38f);
            storm.gripMultiplier = 0.72f;
            storm.enableFog = true;
            storm.fogColor = new Color(0.46f, 0.50f, 0.56f);
            storm.fogDensity = 0.012f;
            storm.lerpDuration = 4f;
            storm.enableFX = rain != null ? new GameObject[] { rain } : new GameObject[0];

            AnnounceAction warnStorm = ctx.NewAction<AnnounceAction>("Action_Announce_Storm");
            warnStorm.eventId = "storm";
            warnStorm.message = "TEMPESTADE! A PISTA ESTÁ ESCORREGADIA!";
            warnStorm.shakeStrength = 0.6f;

            // ---------- Fases ----------
            MapPhaseDefinition clean = ctx.mapStates.phases[0];
            clean.designerNotes = "Volta 1: pista seca e limpa. O jogador decora o salto.";
            MapTransition toBlast = new MapTransition();
            toBlast.condition = MapTransitionCondition.LapCompleted;
            toBlast.value = 2f;   // ao ENTRAR na volta 2
            toBlast.toPhase = "Explosion";
            clean.transitions.Add(toBlast);

            MapPhaseDefinition explosion = new MapPhaseDefinition();
            explosion.id = "Explosion";
            explosion.displayName = "Explosão";
            explosion.designerNotes = "Volta 2: o tanque explode, o pórtico cai e o entulho se espalha.";
            explosion.gripMultiplier = 1f;
            explosion.enterActions.Add(warnBlast);
            explosion.enterActions.Add(blast);
            if (gantryFall != null) explosion.enterActions.Add(gantryFall);
            explosion.enterActions.Add(debris);

            MapTransition toAftermath = new MapTransition();
            toAftermath.condition = MapTransitionCondition.TimeInPhase;
            toAftermath.value = 6f;
            toAftermath.toPhase = "Aftermath";
            explosion.transitions.Add(toAftermath);

            MapPhaseDefinition aftermath = new MapPhaseDefinition();
            aftermath.id = "Aftermath";
            aftermath.displayName = "Pista suja";
            aftermath.designerNotes = "Entulho e fogo no setor oeste. Transiciona para a tempestade na última volta.";
            aftermath.gripMultiplier = 0.95f;

            MapTransition toStorm = new MapTransition();
            toStorm.condition = MapTransitionCondition.LapCompleted;
            toStorm.value = 3f;   // última volta de 3
            toStorm.toPhase = "Storm";
            aftermath.transitions.Add(toStorm);

            MapPhaseDefinition stormPhase = new MapPhaseDefinition();
            stormPhase.id = "Storm";
            stormPhase.displayName = "Tempestade";
            stormPhase.designerNotes = "Última volta: chuva, névoa e aderência 0.72 para todos os carros.";
            stormPhase.gripMultiplier = 0.72f;
            stormPhase.enterActions.Add(warnStorm);
            stormPhase.enterActions.Add(storm);

            ctx.mapStates.phases.Add(explosion);
            ctx.mapStates.phases.Add(aftermath);
            ctx.mapStates.phases.Add(stormPhase);

            // ---------- Gatilho de zona no salto ----------
            TrackEventTrigger jumpTrigger = ctx.NewTrigger("Trigger_JumpApproach");
            jumpTrigger.eventId = "jump";
            jumpTrigger.hudMessage = "SALTO! MANTENHA O ACELERADOR";
            jumpTrigger.mode = TrackTriggerMode.OnZoneEnter;
            jumpTrigger.zoneRequiresPlayer = true;
            jumpTrigger.oneShot = false;

            int jumpNode = ctx.NodeAt(0.40f);
            jumpTrigger.transform.SetPositionAndRotation(ctx.SidePoint(jumpNode, 0f, 3f), ctx.NodeRot(jumpNode));
            BoxCollider jumpBox = jumpTrigger.gameObject.AddComponent<BoxCollider>();
            jumpBox.isTrigger = true;
            jumpBox.size = new Vector3(bp.roadWidth + 10f, 10f, 4f);
        }
    }
}
