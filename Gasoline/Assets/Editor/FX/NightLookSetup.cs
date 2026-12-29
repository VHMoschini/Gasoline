using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Gasoline.Combat;
using Gasoline.FX;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Visual cartoon: materiais de fumaça e fogo, balões de batida, explosão do carro e os componentes
    /// CarLook, CarLightTrails e CarToonFeel nos prefabs de carro. Vale para todos os mapas.
    /// Só acrescenta: não mexe em física, câmera nem no que o GasolineFXSetup configurou.
    /// Textos e estrelas vêm de ArtSource/comic.ps1.
    /// </summary>
    public static class NightLookSetup
    {
        private const string Tex = GasolineFXSetup.TexDir, Mats = GasolineFXSetup.MatDir, Prefabs = GasolineFXSetup.PrefabDir;
        private const string MeshDir = "Assets/Art/FX/Meshes";

        [MenuItem("Gasoline/FX/Aplicar visual cartoon (carros, fumaça, fogo, batida)", false, 101)]
        public static void ApplyAll()
        {
            Textures();
            Materials();
            Meshes();
            HitPrefab();
            DizzyPrefab();
            ExplosionPrefab();
            BoostCombatConfig c = AssetDatabase.LoadAssetAtPath<BoostCombatConfig>(BoostCombatSetup.ConfigPath);
            if (c != null)
            {
                c.explosionPrefab = GasolineFXSetup.FXPrefab("FX_CarExplosion_Toon");
                c.explosionScale = 1f;
                EditorUtility.SetDirty(c);
            }
            foreach (string p in GasolineFXSetup.CarPrefabs) Car(p);
            AssetDatabase.SaveAssets();
            Debug.Log("[Look] Visual cartoon aplicado.");
        }

        // ------------------------------------------------------------------
        // Texturas
        // ------------------------------------------------------------------

        private delegate Color Paint(float x, float y);

        private static Texture2D Write(string name, int w, int h, Paint fn, TextureWrapMode wrap = TextureWrapMode.Clamp)
        {
            string path = Tex + "/" + name + ".png";
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) t.SetPixel(x, y, fn((x + 0.5f) / w, (y + 0.5f) / h));
            File.WriteAllBytes(path, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path);
            return Import(name, wrap, false, w);
        }

        private static Texture2D Import(string name, TextureWrapMode wrap, bool bleed, int max)
        {
            string path = Tex + "/" + name + ".png";
            TextureImporter imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.alphaIsTransparency = bleed;       // nas máscaras o RGB é dado, não pode ser "sangrado"
            imp.sRGBTexture = true;
            imp.wrapMode = wrap;
            imp.mipmapEnabled = true;
            imp.maxTextureSize = max;
            imp.textureCompression = bleed && max > 256 ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void Textures()
        {
            // tufo: união de bolas. A = altura (a borda some primeiro), R = tom de cada bola
            Vector3[] balls =
            {
                new Vector3(0.50f, 0.50f, 0.27f), new Vector3(0.31f, 0.44f, 0.19f), new Vector3(0.68f, 0.42f, 0.20f),
                new Vector3(0.40f, 0.68f, 0.20f), new Vector3(0.62f, 0.66f, 0.21f), new Vector3(0.49f, 0.29f, 0.18f)
            };
            Write("FX_ToonPuff", 128, 128, (x, y) =>
            {
                float h = 0f, tone = 0f;
                foreach (Vector3 b in balls)
                {
                    float d = new Vector2(x - b.x, y - b.y).magnitude / b.z;
                    float k = Mathf.Clamp01(1f - d * d);
                    float s = k > 0f ? Mathf.Sqrt(k) : 0f;
                    if (s * (0.6f + b.z) > h) { h = s * (0.6f + b.z); tone = s; }
                }
                float shade = Mathf.Clamp01(tone * 0.95f - 0.12f);
                return new Color(shade, shade, shade, Mathf.Clamp01(h * 1.15f));
            });

            // chão do carro: u,v cobrem 5 x 12 m, carro centrado em v = 0.30
            Write("FX_CarGround", 64, 128, (u, v) =>
            {
                float x = (u - 0.5f) * 5f, z = (v - 0.30f) * 12f;
                float dx = Mathf.Max(Mathf.Abs(x) - 0.62f, 0f), dz = Mathf.Max(Mathf.Abs(z) - 1.55f, 0f);
                float dist = Mathf.Sqrt(dx * dx + dz * dz);
                float shadow = Mathf.Pow(Mathf.Clamp01(1f - dist / 0.75f), 1.5f);
                float glow = Mathf.Pow(Mathf.Clamp01(1f - dist / 1.75f), 2f) * Mathf.Clamp01(dist * 1.6f + 0.25f);
                float head = 0f;
                for (int s = -1; s <= 1; s += 2)
                {
                    float f = (z - 1.9f) / 6.2f;
                    if (f <= 0f || f >= 1f) continue;
                    float w = Mathf.Lerp(0.35f, 1.25f, f);
                    float e = Mathf.Clamp01(1f - Mathf.Abs(x - s * (0.62f + f * 0.15f)) / w);
                    head += e * e * (3f - 2f * e) * Mathf.Clamp01(f * 7f) * (1f - f) * (1f - f);
                }
                float edge = Mathf.Clamp01(Mathf.Min(Mathf.Min(u, 1f - u) * 9f, Mathf.Min(v, 1f - v) * 14f));
                return new Color(glow * edge, Mathf.Clamp01(head) * edge, 0f, shadow * edge);
            });

            // perfil do rastro: miolo claro e borda macia
            Write("FX_LightTrail", 8, 32, (x, y) =>
            {
                float d = Mathf.Abs(y - 0.5f) * 2f;
                float a = Mathf.Clamp01(1f - d);
                a = a * a * 0.6f + Mathf.Clamp01(1f - d / 0.35f) * 0.6f;
                return new Color(1f, 1f, 1f, Mathf.Clamp01(a));
            });

            Import("FX_ComicWords", TextureWrapMode.Clamp, true, 512);
            Import("FX_Star", TextureWrapMode.Clamp, true, 128);
            Import("FX_Burst", TextureWrapMode.Clamp, true, 256);
        }

        // ------------------------------------------------------------------
        // Materiais
        // ------------------------------------------------------------------

        private static Texture2D T(string name) { return AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + "/" + name + ".png"); }
        private static Material M(string name) { return GasolineFXSetup.Mat(name); }

        private static Material Make(string name, string shader, string tex)
        {
            Material m = M(name);
            Shader sh = Shader.Find(shader);
            if (sh == null) throw new System.Exception("Shader não encontrado: " + shader);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, Mats + "/" + name + ".mat"); }
            m.shader = sh;
            if (tex != null) m.mainTexture = T(tex);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void Puff(string name, Color lit, Color shade, Color hot, float env, float opacity)
        {
            Material m = Make(name, "Gasoline/ToonPuff", "FX_ToonPuff");
            m.SetColor("_Lit", lit); m.SetColor("_Shade", shade); m.SetColor("_Hot", hot);
            m.SetFloat("_Env", env); m.SetFloat("_Opacity", opacity);
        }

        /// <summary>
        /// Os nomes antigos (Fire_Add_Mobile etc.) ficam: todos os prefabs e mapas já apontam para eles,
        /// então trocar o shader aqui muda o fogo e a fumaça do jogo inteiro. O GasolineFXSetup chama isto.
        /// </summary>
        public static void Materials()
        {
            if (T("FX_ToonPuff") == null) Textures();
            Puff("TireSmoke_Mobile", Color.white, new Color(0.62f, 0.60f, 0.78f), Color.clear, 0.55f, 0.88f);
            Puff("Smoke_Dark_Mobile", new Color(1f, 1f, 1f), new Color(0.55f, 0.50f, 0.66f), Color.clear, 0.5f, 0.95f);
            Puff("Fire_Add_Mobile", new Color(1f, 0.92f, 0.75f), new Color(1f, 0.42f, 0.30f), new Color(1f, 0.93f, 0.45f, 1f), 0f, 1f);
            Puff("FireBlue_Toon", new Color(0.10f, 0.62f, 1f), new Color(0.32f, 0.18f, 1f), new Color(0.93f, 1f, 1f, 1f), 0f, 1f);
            M("FireBlue_Toon").SetFloat("_HotAt", 0.74f);
            Make("ComicWords", "Gasoline/ComicSprite", "FX_ComicWords");
            Make("ComicStar", "Gasoline/ComicSprite", "FX_Star");
            Make("ComicBurst", "Gasoline/ComicSprite", "FX_Burst");
            Make("LightTrail", "Mobile/Particles/Additive", "FX_LightTrail");
            Make("ToonProp", "Gasoline/ToonProp", null);
            Make("ToonCar", "Gasoline/ToonCar", null).enableInstancing = true;
            Make("CarGround", "Gasoline/CarGround", "FX_CarGround").enableInstancing = true;
        }

        // ------------------------------------------------------------------
        // Malhas das pecinhas
        // ------------------------------------------------------------------

        private class MB
        {
            public List<Vector3> v = new List<Vector3>(); public List<Color> c = new List<Color>(); public List<int> t = new List<int>();

            /// <summary>Tubo ao longo de uma curva; serve para anel, mola e raio.</summary>
            public void Tube(System.Func<float, Vector3> f, int seg, int sides, float r, Color col)
            {
                int s = v.Count;
                for (int i = 0; i <= seg; i++)
                {
                    float u = i / (float)seg;
                    Vector3 p = f(u), d = (f(u + 0.01f) - f(u - 0.01f)).normalized;
                    Vector3 a = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up).normalized, b = Vector3.Cross(d, a);
                    for (int k = 0; k < sides; k++)
                    {
                        float an = k * Mathf.PI * 2f / sides;
                        v.Add(p + (a * Mathf.Cos(an) + b * Mathf.Sin(an)) * r); c.Add(col);
                    }
                }
                for (int i = 0; i < seg; i++)
                    for (int k = 0; k < sides; k++)
                    {
                        int q = s + i * sides + k, w = s + i * sides + (k + 1) % sides;
                        t.AddRange(new[] { q, w, q + sides, w, w + sides, q + sides });
                    }
            }

            public void Ball(Vector3 o, Vector3 r, int lon, int lat, Color col)
            {
                int s = v.Count;
                for (int j = 0; j <= lat; j++)
                    for (int i = 0; i < lon; i++)
                    {
                        float a = i * Mathf.PI * 2f / lon, b = Mathf.PI * j / lat;
                        v.Add(o + Vector3.Scale(r, new Vector3(Mathf.Cos(a) * Mathf.Sin(b), Mathf.Cos(b), Mathf.Sin(a) * Mathf.Sin(b)))); c.Add(col);
                    }
                for (int j = 0; j < lat; j++)
                    for (int i = 0; i < lon; i++)
                    {
                        int q = s + j * lon + i, w = s + j * lon + (i + 1) % lon;
                        t.AddRange(new[] { q, w, q + lon, w, w + lon, q + lon });
                    }
            }

            public Mesh Save(string name)
            {
                Mesh m = new Mesh();
                // Color32: a malha de partícula lê 4 bytes por cor, com Color as cores saem trocadas
                Color32[] c32 = new Color32[c.Count];
                for (int i = 0; i < c32.Length; i++) c32[i] = c[i];
                m.SetVertices(v); m.SetColors(c32); m.SetTriangles(t, 0);
                m.RecalculateNormals(); m.RecalculateBounds();
                return SaveMesh(m, name);
            }
        }

        private static Mesh SaveMesh(Mesh m, string name)
        {
            GasolineFXSetup.EnsureFolder(MeshDir);
            string path = MeshDir + "/" + name + ".asset";
            Mesh old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            m.name = name;
            if (old == null) { AssetDatabase.CreateAsset(m, path); return m; }
            EditorUtility.CopySerialized(m, old);   // mantém o GUID: os prefabs continuam apontando
            Object.DestroyImmediate(m);
            return old;
        }

        private static Mesh MeshOf(string name) { return AssetDatabase.LoadAssetAtPath<Mesh>(MeshDir + "/" + name + ".asset"); }

        private static void Meshes()
        {
            float P = Mathf.PI * 2f;
            Color rubber = new Color(0.16f, 0.14f, 0.2f), steel = new Color(0.85f, 0.87f, 0.95f);

            MB wheel = new MB();
            wheel.Tube(u => new Vector3(Mathf.Cos(u * P), Mathf.Sin(u * P), 0f) * 0.27f, 14, 6, 0.12f, rubber);
            wheel.Ball(Vector3.zero, new Vector3(0.19f, 0.19f, 0.09f), 8, 4, steel);
            wheel.Save("Toon_Wheel");

            MB helm = new MB();
            helm.Tube(u => new Vector3(Mathf.Cos(u * P), Mathf.Sin(u * P), 0f) * 0.3f, 14, 5, 0.045f, new Color(0.85f, 0.2f, 0.25f));
            for (int k = 0; k < 3; k++)
            {
                float a = P * (k / 3f + 0.25f);
                helm.Tube(u => new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.3f * u, 1, 4, 0.035f, steel);
            }
            helm.Save("Toon_SteeringWheel");

            MB spring = new MB();
            spring.Tube(u => new Vector3(Mathf.Cos(u * P * 4f) * 0.14f, (u - 0.5f) * 0.6f, Mathf.Sin(u * P * 4f) * 0.14f), 32, 4, 0.035f, new Color(0.35f, 0.9f, 1f));
            spring.Save("Toon_Spring");

            // pato de borracha: alguém sempre leva um no painel
            MB duck = new MB();
            Color yellow = new Color(1f, 0.84f, 0.12f);
            duck.Ball(Vector3.zero, new Vector3(0.22f, 0.17f, 0.29f), 10, 6, yellow);
            duck.Ball(new Vector3(0f, 0.24f, 0.13f), Vector3.one * 0.16f, 10, 6, yellow);
            duck.Ball(new Vector3(0f, 0.22f, 0.30f), new Vector3(0.08f, 0.03f, 0.08f), 6, 4, new Color(1f, 0.45f, 0.1f));
            duck.Ball(new Vector3(0f, 0.10f, -0.27f), new Vector3(0.09f, 0.08f, 0.1f), 6, 4, yellow);
            for (int s = -1; s <= 1; s += 2) duck.Ball(new Vector3(0.09f * s, 0.29f, 0.24f), Vector3.one * 0.032f, 5, 3, new Color(0.08f, 0.05f, 0.1f));
            duck.Save("Toon_Duck");

            // chão do carro: 5 x 12 m, com o carro a 30% do comprimento
            Mesh g = new Mesh();
            g.vertices = new[] { new Vector3(-2.5f, 0f, -3.6f), new Vector3(-2.5f, 0f, 8.4f), new Vector3(2.5f, 0f, 8.4f), new Vector3(2.5f, 0f, -3.6f) };
            g.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
            g.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            g.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            g.RecalculateBounds();
            SaveMesh(g, "CarGroundQuad");
        }

        // ------------------------------------------------------------------
        // Prefabs de FX
        // ------------------------------------------------------------------

        private static ParticleSystem PS(Transform parent, string name, Material mat, bool world = true)
        {
            GameObject go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            r.maxParticleSize = 0.6f;
            ParticleSystem.MainModule m = ps.main;
            m.playOnAwake = false; m.loop = false; m.duration = 1f;
            m.simulationSpace = world ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
            m.scalingMode = ParticleSystemScalingMode.Hierarchy;
            m.startSpeed = 0f;
            ParticleSystem.EmissionModule e = ps.emission; e.rateOverTime = 0f;
            ParticleSystem.ShapeModule s = ps.shape; s.enabled = false;
            return ps;
        }

        private static ParticleSystem.MinMaxCurve R(float a, float b) { return new ParticleSystem.MinMaxCurve(a, b); }

        private static void Burst(ParticleSystem ps, int n, float t = 0f)
        {
            ParticleSystem.EmissionModule e = ps.emission;
            e.SetBursts(new[] { new ParticleSystem.Burst(t, (short)n) });
        }

        private static void Shape(ParticleSystem ps, ParticleSystemShapeType type, float radius, Vector3 rot)
        {
            ParticleSystem.ShapeModule s = ps.shape;
            s.enabled = true; s.shapeType = type; s.radius = radius; s.rotation = rot;
        }

        private static void Size(ParticleSystem ps, params Keyframe[] k)
        {
            ParticleSystem.SizeOverLifetimeModule z = ps.sizeOverLifetime;
            z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(k));
        }

        /// <summary>Alfa ao longo da vida. No ToonPuff o alfa é o quanto do tufo ainda não foi corroído.</summary>
        private static void Life(ParticleSystem ps, Color a, Color b, float hold)
        {
            Gradient g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(a, 0f), new GradientColorKey(b, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, hold), new GradientAlphaKey(0f, 1f) });
            ParticleSystem.ColorOverLifetimeModule c = ps.colorOverLifetime;
            c.enabled = true; c.color = new ParticleSystem.MinMaxGradient(g);
        }

        private static void Word(ParticleSystem ps, float size, float life, int from, int to)
        {
            ParticleSystem.MainModule m = ps.main;
            m.startLifetime = life; m.startSize = size; m.maxParticles = 1; m.startSpeed = 0f;
            m.startRotation = R(-0.16f, 0.16f);
            Burst(ps, 1);
            ParticleSystem.TextureSheetAnimationModule t = ps.textureSheetAnimation;
            t.enabled = true; t.numTilesX = 2; t.numTilesY = 2;
            t.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
            t.startFrame = R(from / 4f, (to + 0.99f) / 4f);
            // pula para fora, assenta e some encolhendo
            Size(ps, new Keyframe(0f, 0.1f, 0f, 14f), new Keyframe(0.14f, 1.25f), new Keyframe(0.26f, 0.95f), new Keyframe(0.36f, 1.03f), new Keyframe(0.8f, 1f), new Keyframe(1f, 0f));
            ParticleSystem.VelocityOverLifetimeModule v = ps.velocityOverLifetime;
            v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
            v.x = new ParticleSystem.MinMaxCurve(0f); v.y = new ParticleSystem.MinMaxCurve(1.6f); v.z = new ParticleSystem.MinMaxCurve(0f);
            ParticleSystemRenderer r = ps.GetComponent<ParticleSystemRenderer>();
            r.sortingFudge = -60f;     // na frente da fumaça
            r.maxParticleSize = 0.34f;
        }

        private static void Save(string name, GameObject go)
        {
            PrefabUtility.SaveAsPrefabAsset(go, Prefabs + "/" + name + ".prefab");
            Object.DestroyImmediate(go);
        }

        /// <summary>Batida forte: balão, estrelas e um tufo de poeira.</summary>
        private static void HitPrefab()
        {
            ParticleSystem w = PS(null, "FX_HitToon", M("ComicWords"), false);
            Word(w, 3.1f, 0.75f, 1, 3);

            ParticleSystem s = PS(w.transform, "Stars", M("ComicStar"), false);
            ParticleSystem.MainModule m = s.main;
            m.startLifetime = R(0.45f, 0.8f); m.startSpeed = R(5f, 11f); m.startSize = R(0.35f, 0.75f);
            m.startRotation = R(0f, 6.28f); m.gravityModifier = 1.4f; m.maxParticles = 7;
            Burst(s, 7);
            Shape(s, ParticleSystemShapeType.Hemisphere, 0.4f, new Vector3(-90f, 0f, 0f));
            Size(s, new Keyframe(0f, 1f), new Keyframe(0.6f, 1f), new Keyframe(1f, 0f));
            ParticleSystem.RotationOverLifetimeModule ro = s.rotationOverLifetime; ro.enabled = true; ro.z = R(-7f, 7f);
            s.GetComponent<ParticleSystemRenderer>().sortingFudge = -40f;

            ParticleSystem d = PS(w.transform, "Dust", M("TireSmoke_Mobile"));
            m = d.main;
            m.startLifetime = R(0.4f, 0.7f); m.startSpeed = R(2f, 6f); m.startSize = R(0.9f, 1.7f);
            m.startRotation = R(0f, 6.28f); m.maxParticles = 6;
            m.startColor = new Color(0.95f, 0.92f, 1f, 1f);
            Burst(d, 6);
            Shape(d, ParticleSystemShapeType.Sphere, 0.4f, Vector3.zero);
            Life(d, Color.white, Color.white, 0.25f);
            Size(d, new Keyframe(0f, 0.5f), new Keyframe(1f, 1.3f));
            Save("FX_HitToon", w.gameObject);
        }

        /// <summary>Estrelinhas girando em cima do carro tonto.</summary>
        private static void DizzyPrefab()
        {
            ParticleSystem s = PS(null, "FX_Dizzy", M("ComicStar"), false);
            ParticleSystem.MainModule m = s.main;
            m.duration = 1.8f; m.startLifetime = 1.8f; m.startSize = 0.42f; m.maxParticles = 5;
            Burst(s, 5);
            ParticleSystem.ShapeModule sh = s.shape;
            sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.85f; sh.radiusThickness = 0f;
            sh.rotation = new Vector3(90f, 0f, 0f);
            sh.arcMode = ParticleSystemShapeMultiModeValue.BurstSpread;
            ParticleSystem.VelocityOverLifetimeModule v = s.velocityOverLifetime;
            v.enabled = true; v.orbitalY = new ParticleSystem.MinMaxCurve(5.5f);
            Size(s, new Keyframe(0f, 0f), new Keyframe(0.1f, 1f), new Keyframe(0.85f, 1f), new Keyframe(1f, 0f));
            ParticleSystem.RotationOverLifetimeModule ro = s.rotationOverLifetime; ro.enabled = true; ro.z = new ParticleSystem.MinMaxCurve(3f);
            Save("FX_Dizzy", s.gameObject);
        }

        /// <summary>Explosão do carro em metros reais: clarão, fogo, fumaça, CABUM e as peças quicando.</summary>
        private static void ExplosionPrefab()
        {
            GameObject root = new GameObject("FX_CarExplosion_Toon");
            Transform t = root.transform;
            Color ink = new Color(0.42f, 0.36f, 0.52f);

            ParticleSystem f = PS(t, "Flash", M("ComicBurst"));
            ParticleSystem.MainModule m = f.main;
            m.startLifetime = 0.26f; m.startSize = 9.5f; m.startRotation = R(0f, 6.28f); m.maxParticles = 1;
            Burst(f, 1);
            Size(f, new Keyframe(0f, 0.35f, 0f, 9f), new Keyframe(0.35f, 1.1f), new Keyframe(1f, 0f));
            f.GetComponent<ParticleSystemRenderer>().sortingFudge = -20f;

            ParticleSystem b = PS(t, "Fire", M("Fire_Add_Mobile"));
            m = b.main;
            m.startLifetime = R(0.5f, 0.95f); m.startSpeed = R(3f, 10f); m.startSize = R(2.2f, 3.9f);
            m.startRotation = R(0f, 6.28f); m.maxParticles = 14; m.gravityModifier = -0.35f;
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.62f, 0.12f), new Color(1f, 0.42f, 0.1f));
            Burst(b, 14);
            Shape(b, ParticleSystemShapeType.Hemisphere, 0.9f, new Vector3(-90f, 0f, 0f));
            Life(b, Color.white, new Color(0.85f, 0.35f, 0.4f), 0.2f);
            Size(b, new Keyframe(0f, 0.4f, 0f, 5f), new Keyframe(0.3f, 1f), new Keyframe(1f, 1.15f));
            ParticleSystem.LimitVelocityOverLifetimeModule lv = b.limitVelocityOverLifetime;
            lv.enabled = true; lv.limit = 1.2f; lv.dampen = 0.12f;

            ParticleSystem s = PS(t, "Smoke", M("Smoke_Dark_Mobile"));
            m = s.main;
            m.startLifetime = R(1.1f, 2.1f); m.startSpeed = R(2f, 6f); m.startSize = R(2.4f, 4.2f);
            m.startRotation = R(0f, 6.28f); m.maxParticles = 12; m.gravityModifier = -0.22f; m.startColor = ink;
            Burst(s, 12, 0.1f);
            Shape(s, ParticleSystemShapeType.Hemisphere, 1.3f, new Vector3(-90f, 0f, 0f));
            Life(s, Color.white, Color.white, 0.3f);
            Size(s, new Keyframe(0f, 0.3f, 0f, 4f), new Keyframe(0.3f, 1f), new Keyframe(1f, 1.4f));
            lv = s.limitVelocityOverLifetime; lv.enabled = true; lv.limit = 1.5f; lv.dampen = 0.08f;
            s.GetComponent<ParticleSystemRenderer>().sortingFudge = 20f;

            ParticleSystem ring = PS(t, "Ring", M("ShockRing_Add_Mobile"));
            ring.transform.localPosition = new Vector3(0f, -0.35f, 0f);
            m = ring.main;
            m.startLifetime = 0.45f; m.startSize = 17f; m.maxParticles = 1; m.startColor = new Color(1f, 0.72f, 0.3f);
            Burst(ring, 1);
            Size(ring, new Keyframe(0f, 0.08f, 0f, 4f), new Keyframe(1f, 1f, 0.2f, 0f));
            Life(ring, Color.white, new Color(1f, 0.3f, 0.5f), 0.1f);
            ParticleSystemRenderer rr = ring.GetComponent<ParticleSystemRenderer>();
            rr.renderMode = ParticleSystemRenderMode.HorizontalBillboard; rr.maxParticleSize = 3f;

            // peças: rodas, volante, mola e o pato, quicando no asfalto
            ParticleSystem p = PS(t, "Parts", M("ToonProp"));
            m = p.main;
            m.startLifetime = R(1.7f, 2.6f); m.startSpeed = R(8f, 15f); m.startSize = R(1f, 1.5f);
            m.startRotation3D = true;
            m.startRotationX = R(0f, 6.28f); m.startRotationY = R(0f, 6.28f); m.startRotationZ = R(0f, 6.28f);
            m.maxParticles = 9; m.gravityModifier = 2.3f;
            Burst(p, 9);
            Shape(p, ParticleSystemShapeType.Cone, 0.6f, new Vector3(-90f, 0f, 0f));
            ParticleSystem.ShapeModule cone = p.shape; cone.angle = 42f;
            ParticleSystem.RotationOverLifetimeModule ro = p.rotationOverLifetime;
            ro.enabled = true; ro.separateAxes = true; ro.x = R(-9f, 9f); ro.y = R(-9f, 9f); ro.z = R(-9f, 9f);
            Size(p, new Keyframe(0f, 1f), new Keyframe(0.85f, 1f), new Keyframe(1f, 0f));
            ParticleSystem.CollisionModule col = p.collision;
            col.enabled = true; col.type = ParticleSystemCollisionType.World; col.mode = ParticleSystemCollisionMode.Collision3D;
            col.quality = ParticleSystemCollisionQuality.High; col.maxCollisionShapes = 16;
            col.bounce = R(0.5f, 0.75f); col.dampen = 0.15f; col.radiusScale = 0.3f; col.collidesWith = 1 << 0 | LayerMask.GetMask("Drivable");
            col.enableDynamicColliders = false;
            ParticleSystemRenderer pr = p.GetComponent<ParticleSystemRenderer>();
            pr.renderMode = ParticleSystemRenderMode.Mesh;
            pr.alignment = ParticleSystemRenderSpace.World;
            pr.SetMeshes(new[] { MeshOf("Toon_Wheel"), MeshOf("Toon_SteeringWheel"), MeshOf("Toon_Spring"), MeshOf("Toon_Duck") });
            pr.enableGPUInstancing = false;

            ParticleSystem w = PS(t, "Word", M("ComicWords"));
            w.transform.localPosition = new Vector3(0f, 2.6f, 0f);
            Word(w, 6.4f, 1.15f, 0, 0);
            Save("FX_CarExplosion_Toon", root);
        }

        // ------------------------------------------------------------------
        // Carros
        // ------------------------------------------------------------------

        private static T Get<T>(GameObject go) where T : Component
        {
            T c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }

        private static void Car(string path)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                CarPhysics car = root.GetComponent<CarPhysics>();
                CarFeelState state = root.GetComponent<CarFeelState>();
                CarBodyFeel feel = root.GetComponent<CarBodyFeel>();
                MeshRenderer paint = car.BodyMesh.GetComponentInChildren<MeshRenderer>(true);
                Transform space = car.carBody.transform;

                Bounds b = paint.GetComponent<MeshFilter>().sharedMesh.bounds;
                float wheelBottom = float.MaxValue;
                foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true))
                    if (r != paint) wheelBottom = Mathf.Min(wheelBottom, space.InverseTransformPoint(r.bounds.min).y);

                CarLook look = Get<CarLook>(root);
                look.state = state; look.paint = paint;
                look.toonTemplate = M("ToonCar"); look.groundMaterial = M("CarGround"); look.groundMesh = MeshOf("CarGroundQuad");
                look.groundY = wheelBottom;
                string dir = Path.GetDirectoryName(AssetDatabase.GetAssetPath(paint.sharedMaterial)).Replace('\\', '/');
                string[] names = { "Cars_Violet", "Cars_Turquoise", "Cars_Yellow", "Cars_Pink", "Cars_Blue", "Cars_White" };
                look.rivalPaints = new Material[names.Length];
                for (int i = 0; i < names.Length; i++) look.rivalPaints[i] = AssetDatabase.LoadAssetAtPath<Material>(dir + "/" + names[i] + ".mat");
                look.rivalGlow = new[]
                {
                    new Color(0.55f, 0.25f, 1f), new Color(0.1f, 0.95f, 0.8f), new Color(1f, 0.75f, 0.1f),
                    new Color(1f, 0.35f, 0.75f), new Color(0.2f, 0.45f, 1f), new Color(0.75f, 0.9f, 1f)
                };

                CarLightTrails trails = Get<CarLightTrails>(root);
                trails.state = state; trails.look = look; trails.material = M("LightTrail");
                Vector3 tail = TailLight(paint, space, b);
                trails.leftLight = new Vector3(-tail.x, tail.y, tail.z);
                trails.rightLight = tail;

                CarToonFeel toon = Get<CarToonFeel>(root);
                toon.state = state; toon.look = look; toon.visual = feel != null ? feel.visual : null;
                toon.hitPrefab = GasolineFXSetup.FXPrefab("FX_HitToon");

                Transform fx = root.transform.Find("ToonFX");
                if (fx != null) Object.DestroyImmediate(fx.gameObject);
                fx = new GameObject("ToonFX").transform;
                fx.SetParent(space, false);
                fx.name = "ToonFX";
                Vector3 top = space.InverseTransformPoint(paint.transform.TransformPoint(new Vector3(0f, b.max.y, b.center.z)));

                GameObject dz = (GameObject)PrefabUtility.InstantiatePrefab(GasolineFXSetup.FXPrefab("FX_Dizzy"), fx);
                dz.transform.localPosition = top + Vector3.up * 0.45f;
                toon.dizzy = dz.GetComponent<ParticleSystem>();

                ParticleSystem soot = PS(fx, "SootSmoke", M("Smoke_Dark_Mobile"));
                soot.transform.localPosition = top + new Vector3(0f, -0.3f, 0.9f);
                ParticleSystem.MainModule m = soot.main;
                m.duration = 3.5f; m.startLifetime = R(0.5f, 0.9f); m.startSpeed = R(1f, 2.5f); m.startSize = R(0.5f, 1f);
                m.startRotation = R(0f, 6.28f); m.maxParticles = 14; m.startColor = new Color(0.36f, 0.32f, 0.42f); m.gravityModifier = -0.25f;
                ParticleSystem.EmissionModule e = soot.emission; e.rateOverTime = 14f;
                Shape(soot, ParticleSystemShapeType.Sphere, 0.3f, Vector3.zero);
                Life(soot, Color.white, Color.white, 0.3f);
                Size(soot, new Keyframe(0f, 0.5f), new Keyframe(1f, 1.6f));
                ParticleSystem.InheritVelocityModule iv = soot.inheritVelocity;
                iv.enabled = true; iv.mode = ParticleSystemInheritVelocityMode.Initial; iv.curve = new ParticleSystem.MinMaxCurve(0.75f);
                toon.sootSmoke = soot;

                Exhaust(root, fx, space, toon);
                JumpSmokeSetup.Build(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                Debug.Log("[Look] " + path + " lanterna=" + tail.ToString("F2") + " chão=" + wheelBottom.ToString("F2"));
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        /// <summary>Chama de boost em tufos azuis no lugar do cone rígido, e o estouro no fim do drift.</summary>
        private static void Exhaust(GameObject root, Transform fx, Transform space, CarToonFeel toon)
        {
            CarBoostFX boost = root.GetComponent<CarBoostFX>();
            List<ParticleSystem> pops = new List<ParticleSystem>(), flames = new List<ParticleSystem>();
            foreach (string side in new[] { "Exhaust_L", "Exhaust_R" })
            {
                Transform ex = null;
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) if (t.name == side) ex = t;
                if (ex == null) continue;
                Vector3 at = space.InverseTransformPoint(ex.position);

                ParticleSystem f = PS(fx, side + "_Flame", M("FireBlue_Toon"), false);
                f.transform.localPosition = at;
                f.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                ParticleSystem.MainModule m = f.main;
                m.loop = true; m.startLifetime = R(0.16f, 0.3f); m.startSpeed = R(9f, 15f); m.startSize = R(0.85f, 1.3f);
                m.startRotation = R(0f, 6.28f); m.maxParticles = 18;
                ParticleSystem.EmissionModule e = f.emission; e.rateOverTime = 62f;
                Shape(f, ParticleSystemShapeType.Cone, 0.04f, Vector3.zero);
                ParticleSystem.ShapeModule sh = f.shape; sh.angle = 4f;
                Life(f, Color.white, Color.white, 0.35f);
                Size(f, new Keyframe(0f, 0.5f), new Keyframe(0.2f, 1f), new Keyframe(1f, 0.3f));
                flames.Add(f);

                ParticleSystem p = PS(fx, side + "_Pop", M("Fire_Add_Mobile"));
                p.transform.localPosition = at;
                p.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                m = p.main;
                m.startLifetime = R(0.18f, 0.34f); m.startSpeed = R(1f, 5f); m.startSize = R(0.6f, 1.15f);
                m.startRotation = R(0f, 6.28f); m.maxParticles = 8; m.startColor = new Color(1f, 0.55f, 0.12f);
                ParticleSystem.EmissionModule pe = p.emission;
                pe.SetBursts(new[] { new ParticleSystem.Burst(0f, 4), new ParticleSystem.Burst(side == "Exhaust_L" ? 0.12f : 0.2f, 4) });
                Shape(p, ParticleSystemShapeType.Cone, 0.05f, Vector3.zero);
                Life(p, Color.white, Color.white, 0.25f);
                Size(p, new Keyframe(0f, 0.4f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.8f));
                ParticleSystem.InheritVelocityModule iv = p.inheritVelocity;
                iv.enabled = true; iv.mode = ParticleSystemInheritVelocityMode.Initial; iv.curve = new ParticleSystem.MinMaxCurve(0.9f);
                pops.Add(p);
            }
            toon.pops = pops.ToArray();
            if (boost != null && flames.Count > 0) boost.flames = flames.ToArray();
        }

        /// <summary>Acha a lanterna direita pela textura de emissão (vermelho aceso na traseira).</summary>
        private static Vector3 TailLight(MeshRenderer paint, Transform space, Bounds b)
        {
            Vector3 fallback = space.InverseTransformPoint(paint.transform.TransformPoint(new Vector3(b.max.x * 0.62f, b.min.y + b.size.y * 0.42f, b.min.z)));
            Texture src = paint.sharedMaterial.GetTexture("_EmissionMap");
            if (src == null) return fallback;
            const int S = 256;
            RenderTexture rt = RenderTexture.GetTemporary(S, S, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(src, rt);
            RenderTexture old = RenderTexture.active; RenderTexture.active = rt;
            Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, S, S), 0, 0);
            RenderTexture.active = old; RenderTexture.ReleaseTemporary(rt);

            Mesh mesh = paint.GetComponent<MeshFilter>().sharedMesh;
            Vector3[] v = mesh.vertices; Vector2[] uv = mesh.uv; int[] t = mesh.triangles;
            Vector3 sum = Vector3.zero; float w = 0f;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 c = (v[t[i]] + v[t[i + 1]] + v[t[i + 2]]) / 3f;
                if (c.z > b.center.z - b.extents.z * 0.7f || c.x < 0f) continue;
                Vector2 u = (uv[t[i]] + uv[t[i + 1]] + uv[t[i + 2]]) / 3f;
                Color e = tex.GetPixel((int)(u.x * S), (int)(u.y * S));
                if (e.r < 0.4f || e.g > e.r * 0.8f) continue;
                float a = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]).magnitude;
                sum += c * a; w += a;
            }
            Object.DestroyImmediate(tex);
            return w > 0f ? space.InverseTransformPoint(paint.transform.TransformPoint(sum / w)) + new Vector3(0f, 0f, -0.06f) : fallback;
        }
    }
}
