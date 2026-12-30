using System.Collections.Generic;
using UnityEngine;
using Gasoline.Events;
using Gasoline.FX;
using Gasoline.Kaiju;
using Gasoline.MapFlow;
using Gasoline.Track;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// MAPA 6 — NEON KAIJU (Tóquio viajada). Variação separada: o Neon Touge continua intacto.
    ///
    /// Avenida, garagem de dois andares subida em drift, telhado, curva de retorno sobre a baía, ponte e
    /// descida em esses. No telhado, atrás do tapume, uma rampa secreta salta a baía e corta o retorno.
    ///
    /// EVENTO: volta 1, só os olhos do Kaiju na água. Volta 2, ele se levanta, anda até a ponte e quebra;
    /// a pista desce para o píer, entre as pernas dele. Volta 3, o raio deixa no asfalto uma faixa que
    /// enche o boost.
    ///
    /// Os pontos saem de ArtSource/TokyoKaiju/track.py e as peças de kit.py.
    /// </summary>
    public static class BlueprintKaiju
    {
        private static readonly Vector3 Fork = new Vector3(210f, 9f, 385f);
        private static readonly Vector3 Merge = new Vector3(-25f, 5f, 385f);
        private const float Size = 1.3f;   // o modelo tem 62 m; na cena, 81 m
        private const float DeckY = 13.86f;

        private static KaijuDresser _dresser;

        public static MapBlueprint Create()
        {
            MapBlueprint bp = new MapBlueprint();
            bp.trackId = "neonkaiju";
            bp.displayName = "Neon Kaiju";
            bp.sceneName = "GS_Map_06_NeonKaiju";
            bp.signatureEvent = "O Kaiju sai da baía e quebra a ponte";
            bp.description = "Tóquio viajada: garagem de dois andares em drift, telhado com segredo e um Kaiju na baía.";

            bp.controlPoints = new Vector3[]
            {
                // largada
                new Vector3(  -60.0f,  0.00f,    0.0f),
                // avenida
                new Vector3(  -43.6f,  0.00f,    0.0f),
                new Vector3(  -27.1f,  0.00f,    0.0f),
                new Vector3(  -10.7f,  0.00f,    0.0f),
                new Vector3(    5.7f,  0.00f,    0.0f),
                new Vector3(   22.1f,  0.00f,    0.0f),
                new Vector3(   38.6f,  0.00f,    0.0f),
                new Vector3(   55.0f,  0.00f,    0.0f),
                new Vector3(   71.4f,  0.00f,    0.0f),
                new Vector3(   87.9f,  0.00f,    0.0f),
                new Vector3(  104.3f,  0.00f,    0.0f),
                new Vector3(  120.7f,  0.00f,    0.0f),
                new Vector3(  137.1f,  0.00f,    0.0f),
                new Vector3(  153.6f,  0.00f,    0.0f),
                new Vector3(  170.0f,  0.00f,    0.0f),
                // esquina
                new Vector3(  185.3f,  0.00f,    3.0f),
                new Vector3(  198.3f,  0.00f,   11.7f),
                new Vector3(  207.0f,  0.00f,   24.7f),
                new Vector3(  210.0f,  0.00f,   40.0f),
                // entrada
                new Vector3(  210.0f,  0.00f,   57.5f),
                new Vector3(  210.0f,  0.00f,   75.0f),
                new Vector3(  210.0f,  0.00f,   92.5f),
                new Vector3(  210.0f,  0.00f,  110.0f),
                // terreo
                new Vector3(  210.0f,  0.00f,  125.3f),
                new Vector3(  210.0f,  0.00f,  140.7f),
                new Vector3(  210.0f,  0.00f,  156.0f),
                // curva norte 1
                new Vector3(  206.2f,  0.00f,  170.0f),
                new Vector3(  196.0f,  0.00f,  180.2f),
                new Vector3(  182.0f,  0.00f,  184.0f),
                new Vector3(  168.0f,  0.00f,  180.2f),
                new Vector3(  157.8f,  0.00f,  170.0f),
                new Vector3(  154.0f,  0.39f,  156.0f),
                // rampa 1
                new Vector3(  154.0f,  1.42f,  140.7f),
                new Vector3(  154.0f,  2.82f,  125.3f),
                new Vector3(  154.0f,  4.34f,  110.0f),
                // curva sul 1
                new Vector3(  157.8f,  5.67f,   96.0f),
                new Vector3(  168.0f,  6.63f,   85.8f),
                new Vector3(  182.0f,  7.00f,   82.0f),
                new Vector3(  196.0f,  7.00f,   85.8f),
                new Vector3(  206.2f,  7.00f,   96.0f),
                new Vector3(  210.0f,  7.00f,  110.0f),
                // andar 1
                new Vector3(  210.0f,  7.00f,  125.3f),
                new Vector3(  210.0f,  7.00f,  140.7f),
                new Vector3(  210.0f,  7.00f,  156.0f),
                // curva norte 2
                new Vector3(  206.2f,  7.00f,  170.0f),
                new Vector3(  196.0f,  7.00f,  180.2f),
                new Vector3(  182.0f,  7.00f,  184.0f),
                new Vector3(  168.0f,  7.00f,  180.2f),
                new Vector3(  157.8f,  7.00f,  170.0f),
                new Vector3(  154.0f,  7.39f,  156.0f),
                // rampa 2
                new Vector3(  154.0f,  8.42f,  140.7f),
                new Vector3(  154.0f,  9.82f,  125.3f),
                new Vector3(  154.0f, 11.34f,  110.0f),
                // curva sul 2
                new Vector3(  157.8f, 12.67f,   96.0f),
                new Vector3(  168.0f, 13.63f,   85.8f),
                new Vector3(  182.0f, 14.00f,   82.0f),
                new Vector3(  196.0f, 14.00f,   85.8f),
                new Vector3(  206.2f, 14.00f,   96.0f),
                new Vector3(  210.0f, 14.00f,  110.0f),
                // andar 2
                new Vector3(  210.0f, 14.00f,  125.3f),
                new Vector3(  210.0f, 14.00f,  140.7f),
                new Vector3(  210.0f, 14.00f,  156.0f),
                // telhado
                new Vector3(  210.0f, 14.00f,  176.0f),
                // baia
                new Vector3(  213.0f, 14.00f,  191.3f),
                new Vector3(  221.7f, 14.00f,  204.3f),
                new Vector3(  234.7f, 14.00f,  213.0f),
                new Vector3(  250.0f, 14.00f,  216.0f),
                new Vector3(  270.0f, 14.00f,  216.0f),
                new Vector3(  290.0f, 14.00f,  216.0f),
                // retorno
                new Vector3(  304.4f, 13.94f,  218.5f),
                new Vector3(  317.0f, 13.79f,  225.8f),
                new Vector3(  326.4f, 13.54f,  237.0f),
                new Vector3(  331.4f, 13.22f,  250.7f),
                new Vector3(  331.4f, 12.84f,  265.3f),
                new Vector3(  326.4f, 12.42f,  279.0f),
                new Vector3(  317.0f, 11.97f,  290.2f),
                new Vector3(  304.4f, 11.50f,  297.5f),
                new Vector3(  290.0f, 11.04f,  300.0f),
                new Vector3(  270.0f, 10.43f,  300.0f),
                new Vector3(  250.0f,  9.88f,  300.0f),
                new Vector3(  234.7f,  9.52f,  303.0f),
                new Vector3(  221.7f,  9.24f,  311.7f),
                new Vector3(  213.0f,  9.06f,  324.7f),
                new Vector3(  210.0f,  9.00f,  340.0f),
                // pouso
                new Vector3(  210.0f,  9.00f,  356.0f),
                new Vector3(  210.0f,  9.00f,  372.0f),
                new Vector3(  210.0f,  9.00f,  388.0f),
                new Vector3(  210.0f,  9.00f,  404.0f),
                new Vector3(  210.0f,  9.00f,  420.0f),
                // ponte
                new Vector3(  208.5f,  9.00f,  433.4f),
                new Vector3(  204.1f,  9.00f,  446.0f),
                new Vector3(  196.9f,  9.00f,  457.4f),
                new Vector3(  187.4f,  9.00f,  466.9f),
                new Vector3(  176.0f,  9.00f,  474.1f),
                new Vector3(  163.4f,  9.00f,  478.5f),
                new Vector3(  150.0f,  9.00f,  480.0f),
                new Vector3(  135.0f,  9.00f,  480.0f),
                new Vector3(  120.0f,  9.00f,  480.0f),
                new Vector3(  105.0f,  9.00f,  480.0f),
                new Vector3(   90.0f,  9.00f,  480.0f),
                new Vector3(   75.0f,  8.88f,  480.0f),
                new Vector3(   60.0f,  8.56f,  480.0f),
                new Vector3(   45.0f,  8.10f,  480.0f),
                new Vector3(   30.0f,  7.54f,  480.0f),
                // descida
                new Vector3(   15.8f,  6.95f,  478.1f),
                new Vector3(    2.5f,  6.37f,  472.6f),
                new Vector3(   -8.9f,  5.84f,  463.9f),
                new Vector3(  -17.6f,  5.40f,  452.5f),
                new Vector3(  -23.1f,  5.11f,  439.2f),
                new Vector3(  -25.0f,  5.00f,  425.0f),
                new Vector3(  -25.0f,  5.00f,  409.0f),
                new Vector3(  -25.0f,  5.00f,  393.0f),
                new Vector3(  -25.0f,  5.00f,  377.0f),
                new Vector3(  -25.0f,  4.96f,  361.0f),
                new Vector3(  -25.0f,  4.89f,  345.0f),
                new Vector3(  -28.0f,  4.79f,  329.7f),
                new Vector3(  -36.7f,  4.66f,  316.7f),
                new Vector3(  -49.7f,  4.51f,  308.0f),
                new Vector3(  -65.0f,  4.34f,  305.0f),
                new Vector3(  -80.0f,  4.16f,  305.0f),
                new Vector3(  -95.0f,  3.96f,  305.0f),
                new Vector3( -110.0f,  3.74f,  305.0f),
                new Vector3( -125.3f,  3.51f,  302.0f),
                new Vector3( -138.3f,  3.26f,  293.3f),
                new Vector3( -147.0f,  3.01f,  280.3f),
                new Vector3( -150.0f,  2.75f,  265.0f),
                // ess
                new Vector3( -150.0f,  2.46f,  247.5f),
                new Vector3( -150.0f,  2.17f,  230.0f),
                new Vector3( -148.3f,  1.95f,  217.1f),
                new Vector3( -143.3f,  1.74f,  205.0f),
                new Vector3( -135.4f,  1.54f,  194.6f),
                new Vector3( -127.4f,  1.34f,  184.3f),
                new Vector3( -122.4f,  1.15f,  172.2f),
                new Vector3( -120.7f,  0.97f,  159.3f),
                new Vector3( -122.4f,  0.80f,  146.3f),
                new Vector3( -127.4f,  0.64f,  134.3f),
                new Vector3( -135.4f,  0.49f,  123.9f),
                new Vector3( -143.3f,  0.37f,  113.6f),
                new Vector3( -148.3f,  0.25f,  101.5f),
                new Vector3( -150.0f,  0.16f,   88.6f),
                new Vector3( -150.0f,  0.07f,   72.4f),
                new Vector3( -150.0f,  0.02f,   56.2f),
                new Vector3( -150.0f,  0.00f,   40.0f),
                // ultima
                new Vector3( -147.0f,  0.00f,   24.7f),
                new Vector3( -138.3f,  0.00f,   11.7f),
                new Vector3( -125.3f,  0.00f,    3.0f),
                new Vector3( -110.0f,  0.00f,   -0.0f),
                // chegada
                new Vector3(  -93.3f,  0.00f,   -0.0f),
                new Vector3(  -76.7f,  0.00f,   -0.0f),
            };
            bp.roadWidth = 21f;
            bp.nodeSpacing = 6f;
            bp.shoulderWidth = 3f;
            bp.shoulderDrop = 0.12f;
            bp.wallHeight = 5.5f;       // andares a 7 m: parede mais alta furaria o piso de cima
            bp.checkpointCount = 14;
            bp.laps = 3;
            bp.gridSize = 6;
            bp.sidewalkWidth = 0f;
            bp.randomSeed = 1954;

            bp.roadColor = new Color(0.15f, 0.15f, 0.18f);
            bp.shoulderColor = new Color(0.2f, 0.2f, 0.24f);
            bp.groundColor = new Color(0.10f, 0.10f, 0.15f);
            bp.groundSize = 1900f;
            bp.groundCenter = new Vector2(90f, 240f);
            bp.groundY = -0.8f;

            // mais viajado que o Neon Touge: céu e névoa puxados para magenta e turquesa
            bp.sunEuler = new Vector3(34f, 160f, 0f);
            bp.sunColor = new Color(0.55f, 0.85f, 1f);
            bp.sunIntensity = 0.8f;
            bp.ambientColor = new Color(0.36f, 0.28f, 0.50f);
            bp.fogColor = new Color(0.24f, 0.10f, 0.32f);
            bp.fogDensity = 0.0021f;

            float sp = bp.nodeSpacing;
            bp.chunkedSegments.Add(new SegmentRange(TNear(bp.controlPoints, sp, new Vector3(130f, 9f, 480f)),
                                                    TNear(bp.controlPoints, sp, new Vector3(60f, 8.6f, 480f))));

            DetourSpec pier = new DetourSpec();
            pier.routeId = "pier";
            pier.entryT = TNear(bp.controlPoints, sp, Fork);
            pier.exitT = TNear(bp.controlPoints, sp, Merge);
            pier.controlPoints = new Vector3[]
            {
                new Vector3(205f, 7.6f, 405f), new Vector3(191f, 5.4f, 425f), new Vector3(170f, 3.4f, 437f), new Vector3(145f, 2f, 440f),
                new Vector3(95f, 2f, 440f), new Vector3(45f, 2f, 440f), new Vector3(15f, 3f, 432f), new Vector3(-10f, 4.4f, 412f)
            };
            pier.width = 14f;
            pier.checkpoints = 2;
            bp.detours.Add(pier);

            // saída do telhado: a parede da curva abre só na altura do telhado
            bp.wallGaps.Add(new Bounds(new Vector3(210f, 14f, 209f), new Vector3(21f, 4f, 34f)));

            bp.boostPads.Add(TNear(bp.controlPoints, sp, new Vector3(95f, 0f, 0f)));
            bp.boostPads.Add(TNear(bp.controlPoints, sp, new Vector3(-150f, 2.5f, 250f)));

            bp.dressSet = DressSet;
            bp.buildEvents = BuildEvents;
            return bp;
        }

        private static float TNear(Vector3[] controls, float spacing, Vector3 p)
        {
            List<Vector3> pts, tans;
            Gasoline.Util.TrackSpline.Sample(controls, spacing, out pts, out tans);
            int best = 0;
            for (int i = 1; i < pts.Count; i++)
                if ((pts[i] - p).sqrMagnitude < (pts[best] - p).sqrMagnitude) best = i;
            return (float)best / Mathf.Max(1, pts.Count);
        }

        private static void DressSet(MapBuildContext ctx)
        {
            KaijuKit.EnsureImport();
            Material sky = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(TokyoBatcher.ArtDir + "TK_Sky.mat");
            if (sky != null) RenderSettings.skybox = sky;
            ctx.sun.shadowStrength = 0.6f;
            Transform start = ctx.trackRoot.Find("StartGantry");
            if (start != null) start.gameObject.SetActive(false);

            _dresser = new KaijuDresser(ctx);
            _dresser.Dress();
            KaijuDresser.BakeReflection(new Vector3(100f, 12f, 60f));
        }

        // ------------------------------------------------------------------
        // Eventos
        // ------------------------------------------------------------------

        private static void BuildEvents(MapBuildContext ctx)
        {
            RoofJumpSetup(ctx);
            KaijuShow show = BuildKaiju(ctx);
            EnergyStrip strip = BuildStrip(ctx, show);
            show.strip = strip;

            // ---------- Volta 2: a ponte ----------
            AudioSource audio = EventAudio(ctx, "Audio_Kaiju", new Vector3(120f, 30f, 400f));
            KaijuCueAction rise = Cue(ctx, "Action_KaijuRise", show, KaijuCueAction.Cue.Rise);
            AudioCueAction roar = ctx.NewAction<AudioCueAction>("Action_Audio_Roar");
            roar.source = audio;
            roar.delay = 3f;
            roar.missingSoundNote = "rugido de kaiju, grave e meio cômico, 2 s, 3D";
            AnnounceAction riseSay = Say(ctx, "Action_Announce_Rise", "kaiju_rise", "TEM ALGO ENORME NA BAÍA...", 0.3f);

            KaijuCueAction smash = Cue(ctx, "Action_KaijuSmash", show, KaijuCueAction.Cue.SmashBridge);
            AnnounceAction smashSay = Say(ctx, "Action_Announce_Smash", "kaiju_smash", "PASSE ENTRE AS PERNAS DELE!", 0.3f);
            ToggleRouteAction open = ctx.NewAction<ToggleRouteAction>("Action_OpenPier");
            open.track = ctx.track;
            open.routeId = "pier";
            open.open = true;
            Transform gate = FindDeep(ctx.trackRoot, "Gate");
            if (gate != null)
            {
                for (int i = gate.childCount - 1; i >= 0; i--)
                    if (ctx.InsideMainRoad(gate.GetChild(i).position, 1.5f)) Object.DestroyImmediate(gate.GetChild(i).gameObject);
                open.unblockers = new GameObject[] { gate.gameObject };
            }
            open.blockers = new GameObject[] { Blockade(ctx) };

            // disparadas pelo golpe, não por gatilho
            Vector3 hit = new Vector3(95f, 9f, 480f);
            Transform hitPoint = ctx.PlaceEmpty("Event_BridgeHit", hit, Quaternion.identity, ctx.eventsRoot).transform;
            CollapseStructureAction fall = ctx.NewAction<CollapseStructureAction>("Action_BridgeFalls");
            fall.chunks = ctx.ChunkTransforms(0);
            fall.epicenter = hitPoint;
            fall.hideObjects = new GameObject[] { _dresser.BridgeSection.gameObject };
            fall.explosionForce = 1500f;
            fall.cameraShakeStrength = 1.2f;
            fall.cameraShakeDuration = 1.6f;
            GameObject boomFx = MapFX.Place("FX_Explosion_Tanker", hit + Vector3.up * 2f, Quaternion.identity, ctx.eventsRoot, false);
            PlayFXAction boom = ctx.NewAction<PlayFXAction>("Action_BridgeFX");
            boom.fxRoot = boomFx;
            boom.disableAfter = 7f;
            LightPulseAction flash = ctx.NewAction<LightPulseAction>("Action_BridgeFlash");
            flash.sun = ctx.sun;
            flash.flashColor = new Color(0.4f, 1f, 0.95f);
            flash.addIntensity = 1.2f;
            flash.release = 0.6f;
            AudioCueAction crash = ctx.NewAction<AudioCueAction>("Action_Audio_BridgeCrash");
            crash.source = audio;
            crash.missingSoundNote = "ponte de concreto e aço desabando na água, 4 s, 3D";
            show.smashActions.Add(fall);
            show.smashActions.Add(boom);
            show.smashActions.Add(flash);
            show.smashActions.Add(crash);

            // ---------- Volta 3: o raio ----------
            KaijuCueAction beam = Cue(ctx, "Action_KaijuBeam", show, KaijuCueAction.Cue.Beam);
            AnnounceAction beamSay = Say(ctx, "Action_Announce_Beam", "kaiju_beam", "RAIO DO KAIJU! PISE NA FAIXA!", 0.2f);
            AudioCueAction zap = ctx.NewAction<AudioCueAction>("Action_Audio_Beam");
            zap.source = audio;
            zap.delay = show.chargeSeconds;
            zap.missingSoundNote = "raio de energia contínuo, 1,5 s, 3D";

            // ---------- Gatilhos: sempre pelo líder, à frente dele ----------
            Transform fork = ctx.EventPointOnNode("Event_PierFork", _dresser.Nearest3D(Fork));
            Transform bay = ctx.EventPointOnNode("Event_BeamRoad", _dresser.Nearest3D(new Vector3(288f, 11f, 300f)));
            ctx.NewDistanceTrigger("Trigger_KaijuRise", "kaiju_wake", 2, fork, 640f, 0f);
            ctx.NewDistanceTrigger("Trigger_KaijuSmash", "kaiju_walk", 2, fork, 430f, 0f);
            // antes da saída do telhado: quem salta passa por baixo do raio
            ctx.NewDistanceTrigger("Trigger_KaijuBeam", "kaiju_charge", 3, bay, 250f, 0f);
            MapFX.AddPrewarm(ctx.systemsRoot, boomFx);

            // ---------- Fases ----------
            MapPhaseDefinition clean = ctx.mapStates.phases[0];
            clean.designerNotes = "Volta 1: aprende a garagem. O Kaiju nada só com os olhos de fora.";
            Go(clean, "kaiju_wake", "Rise");
            MapPhaseDefinition a = Phase(ctx, "Rise", "O Kaiju levanta", "Líder na garagem: ele sai da água até o peito, na altura do telhado.");
            a.enterActions.Add(rise); a.enterActions.Add(roar); a.enterActions.Add(riseSay);
            Go(a, "kaiju_walk", "Smash");
            MapPhaseDefinition b = Phase(ctx, "Smash", "A ponte cai", "Líder saindo do telhado: o píer abre, a ponte fecha e ele quebra o vão.");
            b.enterActions.Add(open); b.enterActions.Add(smash); b.enterActions.Add(smashSay);
            Go(b, "kaiju_charge", "Beam");
            MapPhaseDefinition c = Phase(ctx, "Beam", "Raio", "Última volta: o raio pinta a faixa de boost no retorno. Recompensa quem não pega o atalho.");
            c.enterActions.Add(beam); c.enterActions.Add(beamSay); c.enterActions.Add(zap);

            BoostCombatSetup.InstallCombat(ctx.root);
            Debug.Log(NightGlowSetup.Install(ctx.root));
            _dresser.InstallFloors();
        }

        // ---------- Salto do telhado ----------

        private static void RoofJumpSetup(MapBuildContext ctx)
        {
            Transform root = ctx.PlaceEmpty("RoofJump", Vector3.zero, Quaternion.identity, ctx.eventsRoot).transform;
            // piso e muros da saída
            Solid(root, "Deck", new Vector3(210f, DeckY - 0.6f, 215.7f), new Vector3(22.4f, 1.2f, 51.6f));
            Solid(root, "WallL", new Vector3(198.1f, 16.6f, 218f), new Vector3(1.6f, 5.5f, 47f));
            Solid(root, "WallR", new Vector3(221.9f, 16.6f, 231.5f), new Vector3(1.6f, 5.5f, 20f));

            Vector3 before, after;
            _dresser.RoofGap(out before, out after);
            Span(root, "JoinL", before, KaijuDresser.RoofLeft);
            Span(root, "JoinR", KaijuDresser.RoofRight, after);

            GameObject kicker = KaijuKit.Loose("KJ_Kicker", new Vector3(210f, DeckY, 232f), Quaternion.identity, 1f, root);
            kicker.transform.localScale = new Vector3(1.27f, 1f, 1f);   // de muro a muro: sem vão que prenda carro
            kicker.AddComponent<MeshCollider>().sharedMesh = KaijuKit.Mesh("KJ_Kicker");

            GameObject boards = ctx.PlaceEmpty("SecretBoards", new Vector3(210f, DeckY, 221f), Quaternion.identity, root);
            BoxCollider hit = boards.AddComponent<BoxCollider>();
            hit.isTrigger = true;
            hit.center = new Vector3(0f, 2.5f, -2.5f);
            hit.size = new Vector3(22f, 6f, 2.5f);
            BreakableBoards br = boards.AddComponent<BreakableBoards>();
            br.boards = new Transform[5];
            for (int i = 0; i < 5; i++)
                br.boards[i] = KaijuKit.Loose("KJ_Poster" + (i + 1), new Vector3(210f + (i - 2) * 4.3f, DeckY, 221f), Quaternion.Euler(0f, 180f, 0f), 0.935f, boards.transform).transform;

            GameObject lip = ctx.PlaceEmpty("Lip", new Vector3(210f, DeckY + 5f, 243f), Quaternion.identity, root);
            lip.AddComponent<BoxCollider>().size = new Vector3(21.5f, 9f, 2f);
            RoofJump jump = lip.AddComponent<RoofJump>();
            jump.landing = ctx.PlaceEmpty("Landing", new Vector3(210f, 9f, 346f), Quaternion.identity, root).transform;
        }

        /// <summary>Parede invisível de a até b, para fora da pista (à esquerda de quem anda de a para b).</summary>
        private static void Span(Transform parent, string name, Vector3 a, Vector3 b)
        {
            Quaternion q = Quaternion.LookRotation(b - a);
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation((a + b) * 0.5f + q * Vector3.left * 0.8f + Vector3.up * 2.6f, q);
            go.AddComponent<BoxCollider>().size = new Vector3(1.6f, 5.5f, Vector3.Distance(a, b) + 0.6f);
        }

        private static void Solid(Transform parent, string name, Vector3 center, Vector3 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.AddComponent<BoxCollider>().size = size;
        }

        // ---------- Kaiju ----------

        private static KaijuShow BuildKaiju(MapBuildContext ctx)
        {
            Transform root = ctx.PlaceEmpty("KAIJU", Vector3.zero, Quaternion.identity, ctx.eventsRoot).transform;
            KaijuRig rig = KaijuModel.Build(root, ctx.blueprint.trackId);
            Transform mouth = ctx.PlaceEmpty("Mouth", new Vector3(0f, 50.5f, 12f), Quaternion.identity, rig.head).transform;

            root.localScale = Vector3.one * Size;

            KaijuShow show = root.gameObject.AddComponent<KaijuShow>();
            show.rig = rig;
            show.mouth = mouth;
            show.swimCenter = new Vector3(100f, -72.5f, 330f);   // linha d'água no meio dos olhos
            show.swimRadius = new Vector2(48f, 52f);
            root.position = show.swimCenter;
            show.risePoint = Point(ctx, "Kaiju_Rise", new Vector3(138f, -50f, 300f), 90f);
            show.smashPoint = Point(ctx, "Kaiju_Smash", new Vector3(95f, -14f, 418f), 0f);
            show.standPoint = Point(ctx, "Kaiju_Stand", new Vector3(95f, -3f, 440f), 90f);

            // raio: cilindro facetado de 1 m
            KaijuKit.Quads q = new KaijuKit.Quads();
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f, b = (i + 1) / 8f * Mathf.PI * 2f;
                Vector3 p = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.5f, r = new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0f) * 0.5f;
                q.Both(p, p + Vector3.forward, r + Vector3.forward, r, i % 2 == 0 ? KaijuKit.Cyan : KaijuKit.NeonWhite, Color.white);
            }
            show.beam = KaijuKit.Object("KaijuBeam", q.Save(ctx.blueprint.trackId, "Beam"), KaijuKit.LooseMat, ctx.eventsRoot).transform;

            // espuma: anel irregular na linha d'água
            KaijuKit.Quads f = new KaijuKit.Quads();
            const int N = 28;
            for (int i = 0; i < N; i++)
            {
                float a = i / (float)N * Mathf.PI * 2f, b = (i + 0.8f) / N * Mathf.PI * 2f, outer = 25f + (i * 7 % 5) * 1.3f;
                Vector3 da = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), db = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b));
                f.Both(da * 20f, da * outer, db * outer, db * 20f, KaijuKit.White, new Color(0.9f, 1.2f, 1.4f));
            }
            show.foam = KaijuKit.Object("KaijuFoam", f.Save(ctx.blueprint.trackId, "Foam"), KaijuKit.LooseMat, ctx.eventsRoot).transform;
            show.foam.position = new Vector3(100f, -0.2f, 330f);
            return show;
        }

        private static EnergyStrip BuildStrip(MapBuildContext ctx, KaijuShow show)
        {
            int from = _dresser.Nearest3D(new Vector3(290f, 11f, 300f)), to = _dresser.Nearest3D(new Vector3(250f, 9.9f, 300f));
            Vector3 a = ctx.NodePos(from), b = ctx.NodePos(to);
            show.beamFrom = Point(ctx, "Beam_From", a, 0f);
            show.beamTo = Point(ctx, "Beam_To", b, 0f);

            GameObject go = ctx.PlaceEmpty("EnergyStrip", (a + b) * 0.5f, Quaternion.LookRotation(b - a), ctx.eventsRoot);
            BoxCollider box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = Vector3.up * 1.5f;
            box.size = new Vector3(10f, 6f, Vector3.Distance(a, b));
            EnergyStrip strip = go.AddComponent<EnergyStrip>();
            List<Renderer> pieces = new List<Renderer>();
            for (int i = from; i < to; i++)
            {
                KaijuKit.Quads q = new KaijuKit.Quads();
                Vector3 up = Vector3.up * 0.09f;
                q.Add(ctx.SidePoint(i, -4.5f) + up, ctx.SidePoint(i + 1, -4.5f) + up, ctx.SidePoint(i + 1, 4.5f) + up, ctx.SidePoint(i, 4.5f) + up, KaijuKit.Arrow, Color.white);
                GameObject piece = KaijuKit.Object("Piece_" + (i - from), q.Save(ctx.blueprint.trackId, "Strip_" + (i - from)), KaijuKit.LooseMat, go.transform);
                piece.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                pieces.Add(piece.GetComponent<Renderer>());
            }
            strip.pieces = pieces.ToArray();
            return strip;
        }

        // ---------- Bifurcação ----------

        /// <summary>Barreira lisa pela borda direita do píer: fecha a ponte e conduz para dentro da rota.</summary>
        private static GameObject Blockade(MapBuildContext ctx)
        {
            Transform block = ctx.PlaceEmpty("BridgeBlockade", Vector3.zero, Quaternion.identity, ctx.eventsRoot).transform;
            List<Vector3> pier = ctx.detourCorridors[0].points;
            float half = ctx.detourCorridors[0].halfWidth;
            List<Vector3> line = new List<Vector3>();
            line.Add(pier[0] + new Vector3(13.5f, 0f, -12f));
            int past = 0;
            for (int i = 1; i < pier.Count - 1 && past < 3; i++)
            {
                Vector3 t = (pier[i + 1] - pier[i - 1]).normalized;
                Vector3 p = pier[i] + Vector3.Cross(Vector3.up, t).normalized * (half - 0.4f);
                line.Add(p);
                if (!ctx.InsideMainRoad(p, 0f)) past++;
            }
            for (int i = 0; i < line.Count - 1; i++)
            {
                Vector3 along = line[i + 1] - line[i], mid = (line[i] + line[i + 1]) * 0.5f;
                Quaternion q = Quaternion.LookRotation(along.normalized, Vector3.up);
                Vector3 right = q * Vector3.right;
                GameObject slide = ctx.PlaceEmpty("SlideWall_" + i, mid + right * 0.8f + Vector3.up * 2.5f, q, block);
                slide.AddComponent<BoxCollider>().size = new Vector3(1.6f, 6f, along.magnitude + 0.6f);
                if (i >= line.Count - 1 - past) continue;
                GameObject sign = _dresser.Kit.Loose("TK_Chevron", mid + right * 0.6f, Quaternion.LookRotation(-along.normalized - right * 0.9f, Vector3.up), 1.1f, block, "Chevron_" + i);
                sign.transform.localScale = new Vector3(-1.1f, 1.1f, 1.1f);   // seta para a esquerda
            }
            block.gameObject.SetActive(false);
            return block.gameObject;
        }

        // ---------- Atalhos ----------

        private static Transform Point(MapBuildContext ctx, string name, Vector3 p, float yaw)
        {
            return ctx.PlaceEmpty(name, p, Quaternion.Euler(0f, yaw, 0f), ctx.eventsRoot).transform;
        }

        private static KaijuCueAction Cue(MapBuildContext ctx, string name, KaijuShow show, KaijuCueAction.Cue cue)
        {
            KaijuCueAction a = ctx.NewAction<KaijuCueAction>(name);
            a.show = show;
            a.cue = cue;
            return a;
        }

        private static AnnounceAction Say(MapBuildContext ctx, string name, string id, string message, float shake)
        {
            AnnounceAction a = ctx.NewAction<AnnounceAction>(name);
            a.eventId = id;
            a.message = message;
            a.shakeStrength = shake;
            return a;
        }

        private static AudioSource EventAudio(MapBuildContext ctx, string name, Vector3 pos)
        {
            AudioSource a = ctx.PlaceEmpty(name, pos, Quaternion.identity, ctx.eventsRoot).AddComponent<AudioSource>();
            a.playOnAwake = false;
            a.spatialBlend = 1f;
            a.rolloffMode = AudioRolloffMode.Linear;
            a.minDistance = 40f;
            a.maxDistance = 600f;
            return a;
        }

        private static Transform FindDeep(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }

        private static MapPhaseDefinition Phase(MapBuildContext ctx, string id, string name, string notes)
        {
            MapPhaseDefinition p = new MapPhaseDefinition();
            p.id = id;
            p.displayName = name;
            p.designerNotes = notes;
            p.gripMultiplier = 1f;
            ctx.mapStates.phases.Add(p);
            return p;
        }

        private static void Go(MapPhaseDefinition from, string eventId, string to)
        {
            MapTransition t = new MapTransition();
            t.condition = MapTransitionCondition.TrackEvent;
            t.eventId = eventId;
            t.toPhase = to;
            from.transitions.Add(t);
        }

        /// <summary>Sem diálogo, para poder rodar por script. Só mexe na cena do Neon Kaiju.</summary>
        public static string Generate()
        {
            MapAssets.ClearCache();
            return MapBuilder.Build(Create());
        }

        [UnityEditor.MenuItem("Gasoline/Mapas/Gerar só o Mapa 6 - Neon Kaiju", false, 25)]
        public static void GenerateFromMenu()
        {
            if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Generate();
        }
    }
}
