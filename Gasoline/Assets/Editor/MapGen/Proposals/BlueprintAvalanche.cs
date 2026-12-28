using System.Collections.Generic;
using UnityEngine;
using Gasoline.Proposals;
using K = Gasoline.EditorTools.ProposalKit;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// AVALANCHE NA SERRA. Descida de ponto a ponto: curvas de drift encadeadas e uma bola de
    /// neve gigante (<see cref="Snowball"/>) vindo atrás. Traçado: ArtSource/NovosMapas/tracks.py.
    /// Aqui fica o que é jogo; o visual é do <see cref="AvalancheDresser"/> e as peças vêm de ArtSource/Avalanche.
    /// </summary>
    public static class BlueprintAvalanche
    {
        private const float Start = 110f, RunOut = 130f;

        public static MapBlueprint Create()
        {
            MapBlueprint bp = new MapBlueprint();
            bp.trackId = "avalanche";
            bp.displayName = "Avalanche na Serra";
            bp.sceneName = "GS_Map_07_Avalanche";
            bp.signatureEvent = "Uma bola de neve gigante desce atrás de você";
            bp.description = "Descida sem voltas: emende um drift no outro e não deixe a avalanche alcançar você.";
            bp.controlPoints = ProposalTrackData.Avalanche;
            bp.pointToPoint = true;
            bp.startMeters = Start;
            bp.finishMeters = RunOut;
            bp.laps = 1;
            bp.gridSize = 6;
            bp.roadWidth = 20f;
            bp.nodeSpacing = 6f;
            bp.shoulderWidth = 2.5f;
            bp.shoulderDrop = 0.1f;
            bp.wallHeight = 3f;
            bp.visibleWalls = true;
            bp.checkpointCount = 24;
            bp.randomSeed = 7007;

            bp.shoulderColor = new Color(0.80f, 0.88f, 0.97f);
            bp.wallColor = new Color(0.66f, 0.80f, 0.96f);
            bp.groundColor = new Color(0.86f, 0.92f, 1f);
            bp.groundSize = 4200f;
            Vector3 mid = (bp.controlPoints[0] + bp.controlPoints[bp.controlPoints.Length - 1]) * 0.5f;
            bp.groundCenter = new Vector2(mid.x, mid.z);
            bp.groundY = -14f;

            bp.sunEuler = new Vector3(33f, 112f, 0f);
            bp.sunColor = new Color(1f, 0.90f, 0.74f);
            bp.sunIntensity = 0.62f;
            bp.ambientColor = new Color(0.50f, 0.60f, 0.80f);
            bp.fogColor = new Color(0.80f, 0.89f, 0.98f);
            bp.fogDensity = 0.0028f;

            foreach (float t in new[] { 0.225f, 0.55f, 0.90f }) bp.boostPads.Add(t);
            bp.dressSet = DressSet;
            bp.buildEvents = BuildEvents;
            return bp;
        }

        private static AvalancheDresser _dresser;

        private static void DressSet(MapBuildContext ctx)
        {
            K.HideGantry(ctx);
            // pontas fechadas
            float w = ctx.HalfWidth + ctx.blueprint.shoulderWidth + 1f;
            K.Wall(ctx, "EndTop", ctx.SidePoint(0, -w), ctx.SidePoint(0, w), 4f, ctx.wallMaterial, ctx.trackRoot);
            K.Wall(ctx, "EndBottom", ctx.SidePoint(ctx.NodeCount - 1, -w), ctx.SidePoint(ctx.NodeCount - 1, w), 4f, ctx.wallMaterial, ctx.trackRoot);

            _dresser = new AvalancheDresser(ctx, Start, RunOut);
            _dresser.Dress();

            // gelo na saída de três curvas
            Material ice = ToyBatcher.Mat(AvalancheDresser.Dir, "AV_Ice", "Gasoline/ToyKit");
            ToyBatcher patch = new ToyBatcher(AvalancheDresser.Dir, "AvalancheKit.fbx", "AV_", "AV_Kit", 9999f);
            foreach (float t in new[] { 0.33f, 0.62f, 0.80f })
            {
                int n = ctx.NodeAt(t);
                K.Slippery(ctx, "Ice_" + n, ctx.NodePos(n), ctx.NodeFwd(n), new Vector2(11f, 20f), 0.5f, ctx.wallMaterial);
                Object.DestroyImmediate(ctx.trackRoot.Find("Ice_" + n).gameObject);
                patch.Puddle(ctx.NodePos(n) + Vector3.up * 0.06f, ctx.NodeFwd(n), 5.5f, 10f, new Color(0.45f, 0.85f, 1f), new Color(0.93f, 0.99f, 1f), 1f, n);
            }
            patch.Flush(ctx.blueprint.trackId, ctx.decorRoot, "Ice", ice);
        }

        private static void BuildEvents(MapBuildContext ctx)
        {
            GameObject root = ctx.PlaceEmpty("SNOWBALL", Vector3.zero, Quaternion.identity, ctx.eventsRoot);
            Snowball s = root.AddComponent<Snowball>();
            s.track = ctx.track;
            s.stopAt = ctx.MetersAt(ctx.NodeCount - 1) - RunOut - 30f;
            s.finishAt = ctx.MetersAt(ctx.NodeCount - 1) - RunOut;

            GameObject ball = _dresser.Ball(root.transform);
            s.ball = ball.transform;
            ball.transform.position = ctx.NodePos(1) + Vector3.up * 5f;
            ball.transform.localScale = Vector3.one * 10f;

            Material smoke = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/FX/TireSmoke_Mobile.mat");
            if (smoke != null)
            {
                GameObject fx = ctx.PlaceEmpty("Spray", ctx.NodePos(1), Quaternion.identity, root.transform);
                ParticleSystem ps = fx.AddComponent<ParticleSystem>();
                ParticleSystem.MainModule main = ps.main;
                main.startLifetime = 1.1f; main.startSpeed = 13f; main.startSize = new ParticleSystem.MinMaxCurve(3f, 7f);
                main.startColor = new Color(1f, 1f, 1f, 0.75f); main.maxParticles = 60; main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.gravityModifier = 0.4f;
                ParticleSystem.EmissionModule e = ps.emission; e.rateOverTime = 32f;
                ParticleSystem.ShapeModule sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 38f; sh.radius = 6f;
                fx.GetComponent<ParticleSystemRenderer>().sharedMaterial = smoke;
                s.spray = ps;
            }

            _dresser.Movers(s);

            // letras brancas somem na neve: contorno azul-escuro
            Gasoline.UI.RaceHUD hud = ctx.root.GetComponentInChildren<Gasoline.UI.RaceHUD>(true);
            Material ink = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(AvalancheDresser.Dir + "AV_HUD.mat");
            if (ink == null) { ink = new Material(hud.lapText.fontSharedMaterial); UnityEditor.AssetDatabase.CreateAsset(ink, AvalancheDresser.Dir + "AV_HUD.mat"); }
            ink.EnableKeyword("OUTLINE_ON"); ink.SetFloat("_OutlineWidth", 0.24f); ink.SetFloat("_FaceDilate", 0.18f); ink.SetColor("_OutlineColor", new Color(0.05f, 0.12f, 0.30f, 1f));
            foreach (TMPro.TextMeshProUGUI t in new[] { hud.positionText, hud.lapText, hud.timeText, hud.speedText }) { t.color = Color.white; t.fontSharedMaterial = ink; }

            K.Say(ctx, "avalanche_start", 1, "CORRE! A MONTANHA ESTÁ DESCENDO!");
            BoostCombatSetup.InstallCombat(ctx.root);
        }

        public static string Generate() { MapAssets.ClearCache(); return MapBuilder.Build(Create()); }
    }
}
