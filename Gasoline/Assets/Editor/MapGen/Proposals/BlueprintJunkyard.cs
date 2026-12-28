using UnityEngine;
using Gasoline.Proposals;
using K = Gasoline.EditorTools.ProposalKit;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// PROPOSTA B — FERRO-VELHO EM 8. Volta curta com cruzamento no mesmo nível, na origem da cena, e um ímã de
    /// guindaste (<see cref="JunkMagnet"/>). Testa batida, boost e explosão. Traçado: ArtSource/NovosMapas/tracks.py.
    /// </summary>
    public static class BlueprintJunkyard
    {
        public static MapBlueprint Create()
        {
            MapBlueprint bp = new MapBlueprint();
            bp.trackId = "ferrovelho";
            bp.displayName = "Ferro-Velho em 8";
            bp.sceneName = "GS_Map_08_FerroVelho";
            bp.signatureEvent = "Cruzamento sem semáforo e um ímã que levanta carro devagar";
            bp.description = "Pista curta em forma de 8: todo mundo se cruza no meio, e o ímã leva quem perder o embalo.";
            bp.controlPoints = ProposalTrackData.Junkyard;
            bp.laps = 5;
            bp.gridSize = 6;
            bp.roadWidth = 20f;
            bp.nodeSpacing = 6f;
            bp.shoulderWidth = 2.5f;
            bp.shoulderDrop = 0.05f;
            bp.wallHeight = 3f;
            bp.visibleWalls = true;
            // 8 pontos: nenhum cai perto do cruzamento, onde o carro da outra pista também encostaria nele
            bp.checkpointCount = 8;
            bp.randomSeed = 8008;
            float gap = bp.roadWidth + bp.shoulderWidth * 2f + 0.4f;
            bp.wallGaps.Add(new Bounds(Vector3.zero, new Vector3(gap, 8f, gap)));

            bp.shoulderColor = new Color(0.52f, 0.38f, 0.26f);
            bp.wallColor = new Color(0.72f, 0.36f, 0.18f);
            bp.groundColor = new Color(0.55f, 0.42f, 0.30f);
            bp.groundSize = 900f;
            bp.groundY = -0.15f;
            bp.sunEuler = new Vector3(34f, 205f, 0f);
            bp.sunColor = new Color(1f, 0.82f, 0.58f);
            bp.sunIntensity = 1f;
            bp.ambientColor = new Color(0.52f, 0.45f, 0.46f);
            bp.fogColor = new Color(0.94f, 0.76f, 0.56f);
            bp.fogDensity = 0.0028f;

            bp.boostPads.Add(K.TNear(bp, new Vector3(0f, 0f, 52f)));
            bp.dressSet = DressSet;
            bp.buildEvents = BuildEvents;
            return bp;
        }

        private static void DressSet(MapBuildContext ctx)
        {
            string id = ctx.blueprint.trackId;
            K.HideGantry(ctx);
            K.PlainRoad(ctx, new Color(0.34f, 0.29f, 0.27f));
            ctx.mainCamera.clearFlags = CameraClearFlags.SolidColor;
            ctx.mainCamera.backgroundColor = ctx.blueprint.fogColor;

            // cruzamento zebrado: a única coisa amarela no asfalto
            K.Shapes zebra = new K.Shapes();
            for (int i = -3; i <= 3; i++)
                zebra.Box(new Vector3(i * 2.8f, 0.03f, 0f), new Vector3(1.2f, 0.04f, 20f), Quaternion.identity);
            zebra.Build("CrossingMark", id, K.Mat(ctx, "Yellow", new Color(1f, 0.78f, 0.12f)), ctx.trackRoot, false);

            // pilhas de carros velhos: por fora da pista, por dentro dos laços e nos cantos do cruzamento
            Color[] colors = { new Color(0.70f, 0.24f, 0.18f), new Color(0.24f, 0.44f, 0.56f), new Color(0.82f, 0.66f, 0.30f), new Color(0.44f, 0.48f, 0.44f) };
            K.Shapes[] body = new K.Shapes[colors.Length];
            for (int i = 0; i < body.Length; i++) body[i] = new K.Shapes();
            K.Shapes glass = new K.Shapes();
            for (float x = -190f; x <= 180f; x += 13f)
                for (float z = -170f; z <= 170f; z += 13f)
                {
                    Vector3 p = new Vector3(x + ctx.Range(-2f, 2f), -0.15f, z + ctx.Range(-2f, 2f));
                    float d = ctx.MinDistanceToRoads(p);
                    if (d < 19f || d > 62f || ctx.Chance(0.24f)) continue;
                    if ((p - CraneFoot).magnitude < 11f) continue;
                    int levels = d < 26f ? ctx.RangeInt(1, 4) : ctx.RangeInt(2, 7);
                    float yaw = ctx.RangeInt(0, 4) * 45f;
                    for (int l = 0; l < levels; l++)
                    {
                        Quaternion q = Quaternion.Euler(ctx.Range(-3f, 3f), yaw + ctx.Range(-14f, 14f), ctx.Range(-3f, 3f));
                        Vector3 at = p + Vector3.up * (0.8f + l * 2f);
                        body[ctx.RangeInt(0, body.Length)].Box(at, new Vector3(4.2f, 1.3f, 8.6f), q);
                        glass.Box(at + q * new Vector3(0f, 0.95f, -0.5f), new Vector3(3.5f, 0.9f, 4.2f), q);
                    }
                }
            for (int i = 0; i < body.Length; i++) body[i].Build("Wrecks_" + i, id, K.Mat(ctx, "Wreck" + i, colors[i]), ctx.decorRoot, false);
            glass.Build("WreckGlass", id, K.Mat(ctx, "Glass", new Color(0.18f, 0.22f, 0.26f), 0.6f), ctx.decorRoot, false);

            K.Arch(ctx, 0, "FERRO-VELHO", new Color(0.72f, 0.30f, 0.14f));

            // poças de nitro, do lado de dentro: exigem escolher a linha antes do cruzamento
            Puddle(ctx, new Vector3(74f, 0f, 95f), Vector3.left, 5.5f);
            Puddle(ctx, new Vector3(-58f, 0f, -90f), Vector3.left, 5.5f);
        }

        private static void Puddle(MapBuildContext ctx, Vector3 pos, Vector3 fwd, float side)
        {
            Quaternion q = Quaternion.LookRotation(fwd);
            Vector3 at = pos + q * Vector3.right * side;
            GameObject go = MeshKit.BuildBox("NitroPuddle", at + Vector3.up * 0.04f, new Vector3(5f, 0.05f, 24f), q,
                                             K.Mat(ctx, "Nitro", new Color(0.15f, 0.95f, 0.85f), 0.8f), ctx.trackRoot, false);
            GameObject zone = ctx.PlaceEmpty("NitroZone", at, q, ctx.trackRoot);
            zone.AddComponent<NitroPuddle>();
        }

        private static readonly Vector3 CraneFoot = new Vector3(34f, 0f, -34f);

        private static void BuildEvents(MapBuildContext ctx)
        {
            string id = ctx.blueprint.trackId;
            Transform root = ctx.PlaceEmpty("MAGNET", Vector3.zero, Quaternion.identity, ctx.eventsRoot).transform;
            Material yellow = K.Mat(ctx, "Yellow", new Color(1f, 0.78f, 0.12f)), dark = K.Mat(ctx, "Dark", new Color(0.20f, 0.20f, 0.24f));

            K.Shapes tower = new K.Shapes();
            tower.Box(CraneFoot + Vector3.up * 2f, new Vector3(9f, 4f, 9f), Quaternion.identity);
            tower.Box(CraneFoot + Vector3.up * 14f, new Vector3(3f, 24f, 3f), Quaternion.Euler(0f, 45f, 0f));
            tower.Build("CraneTower", id, yellow, root, false);

            JunkMagnet m = root.gameObject.AddComponent<JunkMagnet>();
            m.track = ctx.track;
            m.mastTop = ctx.PlaceEmpty("MastTop", CraneFoot + Vector3.up * 26f, Quaternion.identity, root).transform;
            m.boom = MeshKit.BuildBox("Boom", CraneFoot + Vector3.up * 26f, new Vector3(1.8f, 1.8f, 40f), Quaternion.identity, yellow, root, false).transform;

            Transform head = ctx.PlaceEmpty("Head", new Vector3(0f, 15f, 0f), Quaternion.identity, root).transform;
            K.Shapes disc = new K.Shapes(), stripe = new K.Shapes();
            disc.Cone(Vector3.down * 1.2f, 4.2f, 4.2f, 1.6f, 14);
            disc.Box(Vector3.up * 5.5f, new Vector3(0.35f, 11f, 0.35f), Quaternion.identity);
            stripe.Cone(Vector3.down * 1.7f, 4.5f, 4.5f, 0.55f, 14);
            disc.Build("MagnetDisc", id, dark, head, false);
            stripe.Build("MagnetStripe", id, K.Mat(ctx, "MagnetRed", new Color(0.92f, 0.16f, 0.14f)), head, false);
            m.head = head;

            // marca no chão: anel fino de 1 m de diâmetro, esticado pelo script
            K.Shapes ring = new K.Shapes();
            for (int i = 0; i < 32; i += 2)
            {
                Vector3 a = Quaternion.Euler(0f, i * 11.25f, 0f) * Vector3.forward, b = Quaternion.Euler(0f, (i + 1.3f) * 11.25f, 0f) * Vector3.forward;
                ring.Quad(a * 0.43f, a * 0.5f, b * 0.5f, b * 0.43f);
            }
            m.shadow = ring.Build("MagnetRing", id, K.Mat(ctx, "MagnetRed", new Color(0.92f, 0.16f, 0.14f)), root, false).transform;

            // paradas à mesma distância do guindaste; o cruzamento aparece duas vezes porque é onde engarrafa
            Vector3[] at = { Vector3.zero, new Vector3(62f, 0f, 0f), Vector3.zero, new Vector3(0f, 0f, -62f) };
            m.stops = new Transform[at.Length];
            for (int i = 0; i < at.Length; i++) m.stops[i] = ctx.PlaceEmpty("Stop_" + i, at[i], Quaternion.identity, root).transform;

            BoostCombatSetup.InstallCombat(ctx.root);
        }

        public static string Generate() { MapAssets.ClearCache(); return MapBuilder.Build(Create()); }
    }
}
