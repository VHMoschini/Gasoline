using System.Collections.Generic;
using UnityEngine;
using Gasoline.Events;
using Gasoline.FX;
using Gasoline.MapFlow;
using Gasoline.Track;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// MAPA 4 — NEON TOUGE (Tóquio à noite)
    ///
    /// Versão nova da ideia do Circuito Centro (rua de cidade + viaduto + desvio por baixo). O Centro
    /// continua intacto. Sequência: avenida de neon, cruzamento, subida em espiral na garagem
    /// (R 32, 450 graus), via expressa a 14 m, descida de touge com dois grampos (R 30 e R 28)
    /// e a curva final que devolve para a avenida.
    ///
    /// EVENTO: quando o jogador atropela o transformador (BoostCombatSetup), a torre de letreiros do
    /// cruzamento cai e fecha a esquina; abre o beco (yokocho), estreito, por baixo da garagem.
    /// Na volta 3 chove na descida.
    ///
    /// Os pontos saem de ArtSource/Tokyo/track.py.
    /// </summary>
    public static class BlueprintTokyo
    {
        private static readonly Vector3 Fork = new Vector3(78f, 0f, 0f);
        private static readonly Vector3 Merge = new Vector3(245f, 0f, 132f);
        private static readonly Vector3 TowerBase = new Vector3(248.5f, 0f, -3.5f);

        public static MapBlueprint Create()
        {
            MapBlueprint bp = new MapBlueprint();
            bp.trackId = "neontouge";
            bp.displayName = "Neon Touge";
            bp.sceneName = "GS_Map_04_NeonTouge";
            bp.signatureEvent = "A torre de letreiros fecha o cruzamento";
            bp.description = "Tóquio à noite: avenida de neon, espiral da garagem, via expressa e descida de touge.";

            bp.controlPoints = new Vector3[]
            {
                // start
                new Vector3(  -60.0f,  0.00f,    0.0f),
                // avenida
                new Vector3(  -41.4f,  0.00f,    0.0f),
                new Vector3(  -22.9f,  0.00f,    0.0f),
                new Vector3(   -4.3f,  0.00f,    0.0f),
                new Vector3(   14.3f,  0.00f,    0.0f),
                new Vector3(   32.9f,  0.00f,    0.0f),
                new Vector3(   51.4f,  0.00f,    0.0f),
                new Vector3(   70.0f,  0.00f,    0.0f),
                new Vector3(   88.6f,  0.00f,    0.0f),
                new Vector3(  107.1f,  0.00f,    0.0f),
                new Vector3(  125.7f,  0.00f,    0.0f),
                new Vector3(  144.3f,  0.00f,    0.0f),
                new Vector3(  162.9f,  0.00f,    0.0f),
                new Vector3(  181.4f,  0.00f,    0.0f),
                new Vector3(  200.0f,  0.00f,    0.0f),
                // cruzamento
                new Vector3(  217.2f,  0.00f,    3.4f),
                new Vector3(  231.8f,  0.00f,   13.2f),
                new Vector3(  241.6f,  0.00f,   27.8f),
                new Vector3(  245.0f,  0.00f,   45.0f),
                // reta garagem
                new Vector3(  245.0f,  0.00f,   62.5f),
                new Vector3(  245.0f,  0.00f,   80.0f),
                new Vector3(  245.0f,  0.00f,   97.5f),
                new Vector3(  245.0f,  0.00f,  115.0f),
                new Vector3(  245.0f,  0.00f,  132.5f),
                new Vector3(  245.0f,  0.00f,  150.0f),
                // helice
                new Vector3(  241.2f,  0.26f,  165.1f),
                new Vector3(  230.8f,  1.03f,  176.6f),
                new Vector3(  216.1f,  2.03f,  181.8f),
                new Vector3(  200.8f,  3.02f,  179.6f),
                new Vector3(  188.3f,  4.02f,  170.3f),
                new Vector3(  181.6f,  5.01f,  156.2f),
                new Vector3(  182.4f,  6.01f,  140.7f),
                new Vector3(  190.4f,  7.00f,  127.4f),
                new Vector3(  203.7f,  7.99f,  119.4f),
                new Vector3(  219.2f,  8.99f,  118.6f),
                new Vector3(  233.3f,  9.98f,  125.3f),
                new Vector3(  242.6f, 10.98f,  137.8f),
                new Vector3(  244.8f, 11.97f,  153.1f),
                new Vector3(  239.6f, 12.97f,  167.8f),
                new Vector3(  228.1f, 13.74f,  178.2f),
                new Vector3(  213.0f, 14.00f,  182.0f),
                // expressa
                new Vector3(  196.3f, 14.00f,  183.3f),
                new Vector3(  179.9f, 14.00f,  187.1f),
                new Vector3(  164.3f, 14.00f,  193.3f),
                new Vector3(  149.9f, 14.00f,  201.9f),
                new Vector3(  135.5f, 14.00f,  210.4f),
                new Vector3(  119.9f, 14.00f,  216.7f),
                new Vector3(  103.5f, 14.00f,  220.5f),
                new Vector3(   86.8f, 14.00f,  221.8f),
                new Vector3(   66.8f, 14.00f,  221.8f),
                new Vector3(   46.8f, 14.00f,  221.8f),
                new Vector3(   26.8f, 14.00f,  221.8f),
                new Vector3(    9.4f, 14.00f,  220.5f),
                new Vector3(   -7.6f, 14.00f,  216.7f),
                new Vector3(  -23.9f, 14.00f,  210.5f),
                new Vector3(  -40.2f, 14.00f,  204.3f),
                new Vector3(  -57.2f, 14.00f,  200.6f),
                new Vector3(  -74.6f, 14.00f,  199.3f),
                // touge1
                new Vector3(  -89.6f, 13.94f,  195.3f),
                new Vector3( -100.6f, 13.76f,  184.3f),
                new Vector3( -104.6f, 13.47f,  169.3f),
                new Vector3( -100.6f, 13.06f,  154.3f),
                new Vector3(  -89.6f, 12.53f,  143.3f),
                new Vector3(  -74.6f, 11.90f,  139.3f),
                // touge
                new Vector3(  -57.9f, 11.22f,  139.3f),
                new Vector3(  -41.3f, 10.54f,  139.3f),
                new Vector3(  -24.6f,  9.86f,  139.3f),
                // touge2
                new Vector3(   -8.2f,  9.14f,  134.0f),
                new Vector3(    2.0f,  8.42f,  120.0f),
                new Vector3(    2.0f,  7.70f,  102.6f),
                new Vector3(   -8.2f,  6.98f,   88.6f),
                new Vector3(  -24.6f,  6.27f,   83.3f),
                // touge
                new Vector3(  -41.7f,  5.57f,   83.3f),
                new Vector3(  -58.8f,  4.87f,   83.3f),
                new Vector3(  -75.8f,  4.17f,   83.3f),
                new Vector3(  -92.9f,  3.48f,   83.3f),
                new Vector3( -110.0f,  2.78f,   83.3f),
                // touge3
                new Vector3( -125.9f,  2.11f,   80.1f),
                new Vector3( -139.5f,  1.46f,   71.1f),
                new Vector3( -148.5f,  0.91f,   57.6f),
                new Vector3( -151.7f,  0.49f,   41.7f),
                new Vector3( -148.5f,  0.20f,   25.7f),
                new Vector3( -139.5f,  0.04f,   12.2f),
                new Vector3( -125.9f,  0.00f,    3.2f),
                new Vector3( -110.0f,  0.00f,    0.0f),
                // chegada
                new Vector3(  -93.3f,  0.00f,    0.0f),
                new Vector3(  -76.7f,  0.00f,    0.0f),
            };
            bp.roadWidth = 21f;
            bp.nodeSpacing = 6f;
            bp.shoulderWidth = 3f;
            bp.shoulderDrop = 0.12f;
            bp.wallHeight = 8f;
            bp.checkpointCount = 14;
            bp.laps = 3;
            bp.gridSize = 6;
            bp.sidewalkWidth = 0f;      // a calçada é do TokyoDresser, só onde há rua
            bp.randomSeed = 8623;

            bp.roadColor = new Color(0.15f, 0.15f, 0.18f);
            bp.shoulderColor = new Color(0.2f, 0.2f, 0.24f);
            bp.groundColor = new Color(0.10f, 0.10f, 0.15f);
            bp.groundSize = 1700f;
            bp.groundCenter = new Vector2(60f, 95f);
            bp.groundY = -0.8f;

            // lua fria + ambiente roxo; o resto da luz é letreiro
            bp.sunEuler = new Vector3(38f, 135f, 0f);
            bp.sunColor = new Color(0.62f, 0.72f, 1f);
            bp.sunIntensity = 0.75f;
            bp.ambientColor = new Color(0.34f, 0.27f, 0.46f);
            bp.fogColor = new Color(0.20f, 0.11f, 0.27f);
            bp.fogDensity = 0.0024f;

            float sp = bp.nodeSpacing;
            DetourSpec alley = new DetourSpec();
            alley.routeId = "beco";
            alley.entryT = TNear(bp.controlPoints, sp, Fork);
            alley.exitT = TNear(bp.controlPoints, sp, Merge);
            alley.controlPoints = new Vector3[]
            {
                new Vector3(100f, 0f, 2.5f), new Vector3(122f, 0f, 10f), new Vector3(146f, 0f, 25f), new Vector3(170f, 0f, 47f),
                new Vector3(200f, 0f, 80f), new Vector3(226f, 0f, 104f), new Vector3(240f, 0f, 118f)
            };
            alley.width = 14f;
            alley.checkpoints = 2;
            bp.detours.Add(alley);

            bp.boostPads.Add(TNear(bp.controlPoints, sp, new Vector3(4f, 0f, 0f)));
            bp.boostPads.Add(TNear(bp.controlPoints, sp, new Vector3(76f, 14f, 222f)));

            bp.dressSet = DressSet;
            bp.buildEvents = BuildEvents;
            return bp;
        }

        private static float TNear(Vector3[] controls, float spacing, Vector3 p)
        {
            List<Vector3> pts, tans;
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

        private static GameObject _tower;
        private static TokyoBatcher _kit;
        private static TokyoDresser _dresser;

        private static void DressSet(MapBuildContext ctx)
        {
            // céu
            string skyPath = TokyoBatcher.ArtDir + "TK_Sky.mat";
            Material sky = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if (sky == null) { sky = new Material(Shader.Find("Gasoline/NightSky")); UnityEditor.AssetDatabase.CreateAsset(sky, skyPath); }
            RenderSettings.skybox = sky;
            ctx.sun.shadowStrength = 0.6f;

            // o pórtico e as placas de largada do gerador são de dia; aqui a largada é o quadriculado
            Transform start = ctx.trackRoot.Find("StartGantry");
            if (start != null) start.gameObject.SetActive(false);

            TokyoDresser d = new TokyoDresser(ctx);
            d.Reserve(TowerBase, 13f);
            d.Dress();
            _dresser = d;

            // torre do evento: criada antes da foto do reflexo
            Vector3 toCorner = new Vector3(200f, 0f, 45f) - TowerBase; toCorner.y = 0f;
            _kit = d.Kit;
            _tower = d.Kit.Loose("TK_SignTower", TowerBase + Vector3.down * 0.6f, Quaternion.LookRotation(toCorner.normalized, Vector3.up), 1.25f, ctx.eventsRoot, "SignTower");

            Transform cars = ctx.PlaceEmpty("ParkedCars", Vector3.zero, Quaternion.identity, ctx.decorRoot).transform;
            string[] models = { "Sports_Preset_01", "Sedan_Preset_02", "Hatch_Preset_03", "Sports_Preset_03", "Exotic_Preset_02" };
            float[] at = { -84f, -28f, 28f, 66f, 160f };
            for (int i = 0; i < at.Length; i++)
            {
                int node = d.Nearest3D(new Vector3(at[i], 0f, 0f));
                GameObject car = ctx.Place(MapBuilder.Racer("Vehicles/Presets/SM_Veh_" + models[i]),
                                           ctx.SidePoint(node, ctx.HalfWidth + 5.9f, 0.22f), ctx.NodeRot(node), cars, 1f, "Parked_" + i);
                if (car == null) continue;
                foreach (Collider c in car.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                foreach (Rigidbody rb in car.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(rb);
            }

            TokyoDresser.BakeCity(ctx, new Vector3(120f, 5f, 0f));
        }

        // ------------------------------------------------------------------

        private static AudioSource EventAudio(MapBuildContext ctx, string name, Vector3 pos, float maxDistance)
        {
            AudioSource a = ctx.PlaceEmpty(name, pos + Vector3.up * 4f, Quaternion.identity, ctx.eventsRoot).AddComponent<AudioSource>();
            a.playOnAwake = false;
            a.spatialBlend = 1f;
            a.rolloffMode = AudioRolloffMode.Linear;
            a.minDistance = 20f;
            a.maxDistance = maxDistance;
            return a;
        }

        private static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform f = FindDeep(root.GetChild(i), name);
                if (f != null) return f;
            }
            return null;
        }

        private static void BuildEvents(MapBuildContext ctx)
        {
            MapBlueprint bp = ctx.blueprint;
            Vector3 cornerCenter = new Vector3(231.8f, 0f, 13.2f);

            // ---------- Aviso: rota ----------
            ToggleRouteAction open = ctx.NewAction<ToggleRouteAction>("Action_OpenAlley");
            open.track = ctx.track;
            open.routeId = "beco";
            open.open = true;
            Transform gate = FindDeep(ctx.trackRoot, "Gate");
            if (gate != null)
            {
                open.unblockers = new GameObject[] { gate.gameObject };
                // as pontas do portão não podem invadir a avenida na volta 1
                for (int i = gate.childCount - 1; i >= 0; i--)
                    if (ctx.InsideMainRoad(gate.GetChild(i).position, 1.5f)) Object.DestroyImmediate(gate.GetChild(i).gameObject);
            }

            // barreira acompanhando a borda direita do beco: além de fechar a avenida, conduz quem vem
            // reto para dentro do beco (com a barreira atravessada, a IA batia na quina e parava)
            Transform block = ctx.PlaceEmpty("CrossingBlockade", Vector3.zero, Quaternion.identity, ctx.eventsRoot).transform;
            List<Vector3> alley = ctx.detourCorridors[0].points;
            List<Vector3> line = new List<Vector3>();
            int past = 0;
            line.Add(new Vector3(Fork.x - 10f, 0f, -13.5f));
            for (int i = 1; i < alley.Count - 1; i++)
            {
                Vector3 t = (alley[i + 1] - alley[i - 1]).normalized;
                Vector3 p = alley[i] + Vector3.Cross(Vector3.up, t).normalized * (ctx.detourCorridors[0].halfWidth - 0.4f);
                line.Add(p);
                // passa da quina e entra 3 nós na parede do beco: sem degrau onde o carro enganche
                if (p.z > 15f && ++past > 3) break;
            }
            for (int i = 0; i < line.Count - 1; i++)
            {
                Vector3 along = line[i + 1] - line[i];
                Quaternion q = Quaternion.LookRotation(along.normalized, Vector3.up);
                Vector3 mid = (line[i] + line[i + 1]) * 0.5f, right = q * Vector3.right;
                // parede lisa invisível: o carro escorrega em vez de enganchar
                GameObject slide = ctx.PlaceEmpty("SlideWall_" + i, mid + right * 0.8f + Vector3.up * 3f, q, block);
                slide.AddComponent<BoxCollider>().size = new Vector3(1.6f, 7f, along.magnitude + 0.6f);
                if (past > 0 && i >= line.Count - 1 - past) continue;   // placas só na avenida
                GameObject sign = _kit.Loose("TK_Chevron", mid + right * 0.6f,
                    Quaternion.LookRotation(-along.normalized - right * 0.9f, Vector3.up), 1.1f, block, "Chevron_" + i);
                sign.transform.localScale = new Vector3(-1.1f, 1.1f, 1.1f);   // seta para a esquerda
            }
            block.gameObject.SetActive(false);
            open.blockers = new GameObject[] { block.gameObject };

            AnnounceAction warn = ctx.NewAction<AnnounceAction>("Action_Announce_Warning");
            warn.eventId = "tower_warning";
            warn.message = "O LETREIRO VAI CAIR! ENTRE NO BECO À ESQUERDA!";
            warn.shakeStrength = 0.3f;

            // ---------- Telégrafo ----------
            Transform focus = ctx.PlaceEmpty("Event_TowerFocus", TowerBase + Vector3.up * 18f, Quaternion.identity, ctx.eventsRoot).transform;
            Transform rings = ctx.PlaceEmpty("DangerRings", Vector3.zero, Quaternion.identity, ctx.eventsRoot).transform;
            GameObject ring = MapFX.DangerRing(cornerCenter, bp.roadWidth + 6f, rings, "DangerRing_Crossing");
            AudioSource audio = EventAudio(ctx, "Audio_Tower", TowerBase, 400f);

            TelegraphAction tele = ctx.NewAction<TelegraphAction>("Action_TowerTelegraph");
            tele.duration = 1.9f;
            tele.cameraFocus = focus;
            tele.markers = ring != null ? new GameObject[] { ring } : new GameObject[0];
            // o NeonCity tem _Color, então a torre inteira pisca
            tele.flashRenderers = _tower != null ? _tower.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            AudioCueAction creak = ctx.NewAction<AudioCueAction>("Action_Audio_MetalCreak");
            creak.source = audio;
            creak.missingSoundNote = "estalo de metal cedendo e curto-circuito de neon, 2 s, 3D";

            // ---------- Impacto ----------
            MoveObjectAction fall = ctx.NewAction<MoveObjectAction>("Action_TowerFalls");
            fall.target = _tower != null ? _tower.transform : null;
            fall.rotationOffset = new Vector3(86f, 0f, 0f);   // tomba para a frente, sobre a esquina
            fall.positionOffset = new Vector3(0f, 1.2f, 0f);
            fall.duration = 1.25f;
            fall.easing = new AnimationCurve(new Keyframe(0f, 0f, 0f, 0f), new Keyframe(1f, 1f, 2.6f, 0f));

            GameObject boomFx = MapFX.Place("FX_Explosion_Tanker", cornerCenter + Vector3.up * 1.5f, Quaternion.identity, ctx.eventsRoot, false);
            PlayFXAction boom = ctx.NewAction<PlayFXAction>("Action_TowerImpactFX");
            boom.fxRoot = boomFx;
            boom.delay = 1.15f;
            boom.disableAfter = 7f;
            LightPulseAction flash = ctx.NewAction<LightPulseAction>("Action_TowerFlash");
            flash.sun = ctx.sun;
            flash.flashColor = new Color(1f, 0.4f, 0.75f);
            flash.addIntensity = 1.3f;
            flash.release = 0.6f;
            flash.delay = 1.15f;
            CameraImpulseAction impulse = ctx.NewAction<CameraImpulseAction>("Action_TowerImpulse");
            impulse.origin = focus;
            impulse.trauma = 0.9f;
            impulse.radius = 300f;
            impulse.duration = 1.1f;
            impulse.delay = 1.15f;
            AudioCueAction crash = ctx.NewAction<AudioCueAction>("Action_Audio_TowerCrash");
            crash.source = audio;
            crash.delay = 1.15f;
            crash.missingSoundNote = "queda de estrutura metálica com vidro quebrando, 3 s, 3D";
            AnnounceAction down = ctx.NewAction<AnnounceAction>("Action_Announce_Down");
            down.eventId = "tower_down";
            down.message = "CRUZAMENTO FECHADO! O BECO É O CAMINHO!";
            down.delay = 1.3f;
            down.shakeStrength = 0f;

            // ---------- Gatilhos (ver EVENTOS_DE_PISTA.md) ----------
            Transform fork = ctx.EventPointOnNode("Event_AlleyFork", ctx.NodeNear(Fork));
            ctx.NewDistanceTrigger("Trigger_TowerWarning", "tower_wake", 2, fork, 420f, 6f);
            TrackEventTrigger tt = ctx.NewDistanceTrigger("Trigger_TowerTelegraph", "tower_telegraph", 2, fork, 250f, 3.6f);
            tt.actions.Add(tele);
            tt.actions.Add(creak);
            ctx.NewDistanceTrigger("Trigger_TowerStrike", "tower_strike", 2, fork, 125f, 1.8f);
            MapFX.AddPrewarm(ctx.systemsRoot, boomFx);

            // ---------- Chuva no touge ----------
            GameObject rain = ctx.Place(MapBuilder.Racer("FX/FX_Rain_01"), Vector3.zero, Quaternion.identity, ctx.eventsRoot, 1f, "FX_Rain");
            if (rain != null)
            {
                CameraAttachedFX attach = rain.AddComponent<CameraAttachedFX>();
                attach.main = rain.GetComponent<ParticleSystem>();
                Transform splash = rain.transform.Find("FX_Rain_SplashLayer_01");
                if (splash != null)
                {
                    splash.localPosition = new Vector3(0f, -13.5f, 0f);
                    attach.secondary = new ParticleSystem[] { splash.GetComponent<ParticleSystem>() };
                }
                rain.SetActive(false);
            }
            WeatherAction storm = ctx.NewAction<WeatherAction>("Action_Rain");
            storm.sun = ctx.sun;
            storm.sunIntensity = 0.5f;
            storm.ambientColor = new Color(0.27f, 0.24f, 0.42f);
            storm.gripMultiplier = 0.8f;
            storm.enableFog = true;
            storm.fogColor = new Color(0.17f, 0.12f, 0.27f);
            storm.fogDensity = 0.005f;
            storm.lerpDuration = 3f;
            storm.enableFX = rain != null ? new GameObject[] { rain } : new GameObject[0];
            AnnounceAction warnRain = ctx.NewAction<AnnounceAction>("Action_Announce_Rain");
            warnRain.eventId = "rain";
            warnRain.message = "CHUVA NO TOUGE! PISTA LISA NA DESCIDA!";
            warnRain.shakeStrength = 0.3f;
            LightPulseAction lightning = ctx.NewAction<LightPulseAction>("Action_Lightning");
            lightning.sun = ctx.sun;
            lightning.flashColor = new Color(0.8f, 0.87f, 1f);
            lightning.addIntensity = 1.6f;
            lightning.ambientBlend = 0.55f;
            lightning.attack = 0.04f;
            lightning.release = 0.35f;
            Transform hairpin = ctx.EventPointOnNode("Event_FirstHairpin", ctx.NodeNear(new Vector3(-74.6f, 14f, 199.3f)));
            ctx.NewDistanceTrigger("Trigger_RainFront", "rain_front", 3, hairpin, 230f, 3.5f);
            ctx.NewDistanceTrigger("Trigger_Lightning", "rain_lightning", 3, hairpin, 90f, 1.3f).actions.Add(lightning);

            // ---------- Fases ----------
            MapPhaseDefinition clean = ctx.mapStates.phases[0];
            clean.designerNotes = "Volta 1: noite seca, o jogador aprende a espiral e os grampos.";
            Go(clean, "tower_wake", "Warning");
            MapPhaseDefinition warning = Phase(ctx, "Warning", "O letreiro balança", "Líder a ~6 s da bifurcação: a esquina fecha e o beco abre.");
            warning.enterActions.Add(warn);
            warning.enterActions.Add(open);
            Go(warning, "tower_strike", "Fall");
            MapPhaseDefinition fallPhase = Phase(ctx, "Fall", "A torre cai", "Líder a ~1,8 s da bifurcação: a torre tomba no fim da avenida, de frente para ele.");
            fallPhase.enterActions.Add(fall);
            fallPhase.enterActions.Add(boom);
            fallPhase.enterActions.Add(flash);
            fallPhase.enterActions.Add(impulse);
            fallPhase.enterActions.Add(crash);
            fallPhase.enterActions.Add(down);
            Go(fallPhase, "rain_front", "Rain");
            MapPhaseDefinition rainPhase = Phase(ctx, "Rain", "Chuva no touge", "Última volta, na via expressa: chuva e aderência 0,8 na descida.");
            rainPhase.gripMultiplier = 0.8f;
            rainPhase.enterActions.Add(warnRain);
            rainPhase.enterActions.Add(storm);

            // ---------- Boost, explosão e letreiro provocado pelo jogador ----------
            BoostCombatSetup.Install(ctx.root);
            Debug.Log(NightGlowSetup.Install(ctx.root));
            _dresser.InstallFloors();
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

        /// <summary>Sem diálogo, para poder rodar por script. Só mexe na cena do Neon Touge.</summary>
        public static string Generate()
        {
            MapAssets.ClearCache();
            return MapBuilder.Build(Create());
        }

        [UnityEditor.MenuItem("Gasoline/Mapas/Gerar só o Mapa 4 - Neon Touge", false, 23)]
        public static void GenerateFromMenu()
        {
            if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Generate();
        }
    }
}
