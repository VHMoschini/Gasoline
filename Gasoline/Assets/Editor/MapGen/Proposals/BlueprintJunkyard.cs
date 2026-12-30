using System.Collections.Generic;
using UnityEngine;
using Gasoline.Proposals;
using K = Gasoline.EditorTools.ProposalKit;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// FERRO-VELHO EM 8. Volta curta com cruzamento no mesmo nível, na origem da cena, e um ímã de
    /// guindaste (<see cref="JunkMagnet"/>). O visual é do <see cref="JunkyardDresser"/>. Traçado: ArtSource/NovosMapas/tracks.py.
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
            bp.sunEuler = new Vector3(17f, 214f, 0f);
            bp.sunColor = new Color(1f, 0.56f, 0.30f);
            bp.sunIntensity = 1.05f;
            bp.ambientColor = new Color(0.43f, 0.35f, 0.55f);
            bp.fogColor = new Color(0.62f, 0.30f, 0.30f);
            bp.fogDensity = 0.0042f;

            bp.boostPads.Add(K.TNear(bp, new Vector3(0f, 0f, 52f)));
            bp.dressSet = DressSet;
            bp.buildEvents = BuildEvents;
            return bp;
        }

        private static JunkyardDresser _dresser;

        private static void DressSet(MapBuildContext ctx)
        {
            K.HideGantry(ctx);
            _dresser = new JunkyardDresser(ctx, CraneFoot);
            _dresser.Dress();

            // poças de nitro, do lado de dentro: exigem escolher a linha antes do cruzamento
            List<Vector3> at = new List<Vector3>(), fwd = new List<Vector3>();
            foreach (Vector3 p in new[] { new Vector3(74f, 0f, 95f), new Vector3(-58f, 0f, -90f) })
            {
                Quaternion q = Quaternion.LookRotation(Vector3.left);
                at.Add(p + q * Vector3.right * 5.5f); fwd.Add(Vector3.left);
                ctx.PlaceEmpty("NitroZone", at[at.Count - 1], q, ctx.trackRoot).AddComponent<NitroPuddle>();
            }
            _dresser.Puddles(at, fwd);
        }

        private static readonly Vector3 CraneFoot = new Vector3(34f, 0f, -34f);

        private static void BuildEvents(MapBuildContext ctx)
        {
            string id = ctx.blueprint.trackId;
            Transform root = ctx.PlaceEmpty("MAGNET", Vector3.zero, Quaternion.identity, ctx.eventsRoot).transform;
            JunkMagnet m = root.gameObject.AddComponent<JunkMagnet>();
            m.track = ctx.track;
            m.mastTop = ctx.PlaceEmpty("MastTop", CraneFoot + Vector3.up * 26f, Quaternion.identity, root).transform;
            Transform head = ctx.PlaceEmpty("Head", new Vector3(0f, 15f, 0f), Quaternion.identity, root).transform;
            m.head = head;
            _dresser.Crane(m, root, head);
            _dresser.Dog(ctx.eventsRoot);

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
            _dresser.Glow();
        }

        public static string Generate() { MapAssets.ClearCache(); return MapBuilder.Build(Create()); }
    }
}
