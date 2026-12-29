using UnityEditor;
using UnityEngine;
using Gasoline.FX;

namespace Gasoline.EditorTools
{
    /// <summary>Monta a fumaça do pulo nos prefabs de carro. O NightLookSetup chama ao refazer o visual.</summary>
    public static class JumpSmokeSetup
    {
        private const string Name = "JumpFX";

        [MenuItem("Gasoline/FX/Refazer a fumaça do pulo nos carros", false, 102)]
        public static void ApplyAll()
        {
            foreach (string path in GasolineFXSetup.CarPrefabs)
            {
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    Build(root);
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
        }

        public static void Build(GameObject root)
        {
            CarPhysics car = root.GetComponent<CarPhysics>();
            CarLook look = root.GetComponent<CarLook>();
            Transform space = car.carBody.transform, old = space.Find(Name);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            Transform holder = new GameObject(Name).transform;
            holder.SetParent(space, false);
            holder.localPosition = new Vector3(0f, look != null ? look.groundY + 0.15f : 0.15f, 0f);

            CarJumpFX fx = root.GetComponent<CarJumpFX>();
            if (fx == null) fx = root.AddComponent<CarJumpFX>();
            fx.state = root.GetComponent<CarFeelState>();

            // anel: sai para os lados, rente ao chão
            fx.ring = Smoke(holder, "Ring", 0.55f, new Vector2(0.45f, 0.8f), new Vector2(6f, 10f), new Vector2(1.1f, 2f), 16);
            ParticleSystem.EmissionModule e = fx.ring.emission;
            e.SetBursts(new[] { new ParticleSystem.Burst(0f, 16) });
            ParticleSystem.ShapeModule s = fx.ring.shape;
            s.enabled = true; s.shapeType = ParticleSystemShapeType.Circle; s.radius = 0.9f; s.radiusThickness = 0.2f;
            s.rotation = new Vector3(90f, 0f, 0f);

            // jato: sopra para baixo enquanto o carro sobe
            fx.jet = Smoke(holder, "Jet", 0.75f, new Vector2(0.3f, 0.55f), new Vector2(4f, 8f), new Vector2(0.8f, 1.5f), 20);
            e = fx.jet.emission;
            e.rateOverTime = 48f;
            s = fx.jet.shape;
            s.enabled = true; s.shapeType = ParticleSystemShapeType.Cone; s.radius = 0.7f; s.angle = 14f;
            s.rotation = new Vector3(90f, 0f, 0f);
        }

        private static ParticleSystem Smoke(Transform parent, string name, float inherit, Vector2 life, Vector2 speed, Vector2 size, int max)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = GasolineFXSetup.Mat("TireSmoke_Mobile");
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            r.maxParticleSize = 0.35f;

            ParticleSystem.MainModule m = ps.main;
            m.playOnAwake = false; m.loop = false; m.duration = 0.35f;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y);
            m.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
            m.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            m.startColor = new Color(0.96f, 0.95f, 1f);
            m.maxParticles = max;
            ParticleSystem.EmissionModule e = ps.emission;
            e.rateOverTime = 0f;

            // no material de tufo o alfa é o quanto ele ainda não foi corroído
            Gradient g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0f, 1f) });
            ParticleSystem.ColorOverLifetimeModule c = ps.colorOverLifetime;
            c.enabled = true; c.color = new ParticleSystem.MinMaxGradient(g);
            ParticleSystem.SizeOverLifetimeModule z = ps.sizeOverLifetime;
            z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(1f, 1.4f)));
            ParticleSystem.InheritVelocityModule iv = ps.inheritVelocity;
            iv.enabled = true; iv.mode = ParticleSystemInheritVelocityMode.Initial; iv.curve = new ParticleSystem.MinMaxCurve(inherit);
            return ps;
        }
    }
}
