using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;
using Gasoline.FX;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Tech art do Gasoline: cria texturas, materiais mobile, perfis de pós e
    /// prefabs de FX, e aplica os componentes de sensação nos prefabs de carro.
    ///
    /// Menu: Gasoline › FX › Aplicar tech art. Idempotente: pode rodar de novo.
    /// O gerador de mapas (MapBuilder) chama Ensure() antes de montar a cena.
    ///
    /// Nada aqui mexe em física, lógica de corrida ou rede. Os prefabs de carro do
    /// projeto (Assets/Prefabs/Car) são do Gasoline, não dos packs Synty; os FX da
    /// Synty são só instanciados como filhos, nunca editados.
    /// </summary>
    public static class GasolineFXSetup
    {
        public const string TexDir = "Assets/Textures/FX";
        public const string MatDir = "Assets/Materials/FX";
        public const string PrefabDir = "Assets/Prefabs/FX";
        public const string ProfileDir = "Assets/Profiles";

        public const string MobileProfilePath = ProfileDir + "/Race_Mobile.asset";
        public const string HighProfilePath = ProfileDir + "/Race_High.asset";
        public const string NightMobileProfilePath = ProfileDir + "/Race_Night_Mobile.asset";
        public const string NightHighProfilePath = ProfileDir + "/Race_Night_High.asset";

        private const string SyntyFX = "Assets/External Assets/PolygonStreetRacer/Prefabs/FX/";
        private const string SyntyMisc = "Assets/External Assets/PolygonStreetRacer/Scenes/Textures/Misc/";

        public static readonly string[] CarPrefabs =
        {
            "Assets/Prefabs/Car/Hatchback car.prefab",
            "Assets/Prefabs/Car/Sedan car.prefab",
        };

        [MenuItem("Gasoline/FX/Aplicar tech art (materiais, pós, prefabs, carros, qualidade)", false, 100)]
        public static void ApplyAllMenu()
        {
            ApplyAll();
            EditorUtility.DisplayDialog("Gasoline", "Tech art aplicado. Regere os mapas para atualizar câmera, pós e boost pads.", "Ok");
        }

        public static void ApplyAll()
        {
            Ensure(true);
            ApplyQualityShadows();
            for (int i = 0; i < CarPrefabs.Length; i++) ApplyToCar(CarPrefabs[i]);
            NightLookSetup.ApplyAll();
            AssetDatabase.SaveAssets();
            Debug.Log("[FX] Tech art aplicado: materiais, perfis, prefabs de FX, carros e sombras por qualidade.");
        }

        /// <summary>Cria (se faltar) texturas, materiais, perfis e prefabs de FX.</summary>
        public static void Ensure(bool force = false)
        {
            if (!force && _ensured && FXPrefab("FX_SpeedLines") != null) return;
            _ensured = true;
            EnsureFolder(TexDir);
            EnsureFolder(MatDir);
            EnsureFolder(PrefabDir);
            EnsureFolder(ProfileDir);

            _rewriteTextures = force;
            EnsureTextures();
            _rewriteTextures = false;
            EnsureMaterials();
            EnsureProfiles();
            EnsureFXPrefabs(force);
            AssetDatabase.SaveAssets();
        }

        private static bool _ensured;

        // ------------------------------------------------------------------
        // Texturas procedurais (sem arquivo externo)
        // ------------------------------------------------------------------

        private static void EnsureTextures()
        {
            WriteTexture(TexDir + "/FX_Ring.png", 128, (x, y) =>
            {
                float r = new Vector2(x - 0.5f, y - 0.5f).magnitude * 2f;
                float ring = Mathf.Clamp01(1f - Mathf.Abs(r - 0.86f) / 0.1f);
                float fill = r < 0.86f ? 0.18f * (1f - r) : 0f;
                return Mathf.Clamp01(ring * ring + fill);
            });

            WriteTexture(TexDir + "/FX_SmokePuff.png", 128, (x, y) =>
            {
                // zera bem antes da borda do quad: com várias partículas sobrepostas,
                // um alfa residual de 1-3% na borda vira um "quadrado" visível
                float r = new Vector2(x - 0.5f, y - 0.5f).magnitude * 2f;
                float fall = Mathf.Clamp01(1f - r / 0.82f);
                fall = fall * fall * (3f - 2f * fall);
                float n = Mathf.PerlinNoise(x * 6f + 3.1f, y * 6f + 7.7f) * 0.6f +
                          Mathf.PerlinNoise(x * 13f + 1.3f, y * 13f + 2.9f) * 0.4f;
                return Mathf.Clamp01(fall * (0.55f + 0.6f * n));
            });
        }

        private delegate float AlphaFn(float x, float y);
        private static bool _rewriteTextures;

        private static void WriteTexture(string path, int size, AlphaFn fn)
        {
            if (File.Exists(path) && !_rewriteTextures) return;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, fn((x + 0.5f) / size, (y + 0.5f) / size)));
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);

            TextureImporter imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.alphaIsTransparency = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.mipmapEnabled = true;
            // sem compressão em bloco (DXT/ETC deixam alfa residual nas bordas); 64 KB cada
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.maxTextureSize = 128;
            imp.SaveAndReimport();
        }

        // ------------------------------------------------------------------
        // Materiais (shaders de partícula mobile do Built-in)
        // ------------------------------------------------------------------

        public static Material Mat(string name) { return AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/" + name + ".mat"); }

        private static void EnsureMaterials()
        {
            Texture2D ring = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/FX_Ring.png");
            Texture2D rain = AssetDatabase.LoadAssetAtPath<Texture2D>(SyntyMisc + "Rain_Soft.png");

            // marca de pneu: unlit, usa a cor de vértice do trail (o gradiente faz o fade)
            MakeMat("SkidMark_Mobile", "Mobile/Particles/Alpha Blended", null);
            // fumaça e fogo cartoon (TireSmoke, Smoke_Dark, Fire_Add): ver NightLookSetup
            NightLookSetup.Materials();
            MakeMat("ShockRing_Add_Mobile", "Mobile/Particles/Additive", ring);
            MakeMat("SpeedLine_Add_Mobile", "Mobile/Particles/Additive", rain);
            // anel de perigo: precisa de _TintColor para o pulso por MaterialPropertyBlock
            Material danger = MakeMat("DangerRing_Add", "Legacy Shaders/Particles/Additive", ring);
            if (danger != null && danger.HasProperty("_TintColor"))
            {
                danger.SetColor("_TintColor", new Color(1f, 0.15f, 0.05f, 0.9f));
                danger.enableInstancing = true;
            }
        }

        private static Material MakeMat(string name, string shaderName, Texture tex)
        {
            string path = MatDir + "/" + name + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find(shaderName);
            if (sh == null) { Debug.LogError("[FX] Shader não encontrado: " + shaderName); return null; }
            if (m == null)
            {
                m = new Material(sh);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = sh;
            if (tex != null) m.mainTexture = tex;
            EditorUtility.SetDirty(m);
            return m;
        }

        // ------------------------------------------------------------------
        // Perfis de pós (PPv2)
        // ------------------------------------------------------------------

        private static void EnsureProfiles()
        {
            BuildProfile(MobileProfilePath, false);
            BuildProfile(HighProfilePath, true);
            BuildProfile(NightMobileProfilePath, false);
            BuildProfile(NightHighProfilePath, true);
            NightProfile(NightMobileProfilePath, false);
            NightProfile(NightHighProfilePath, true);
        }

        /// <summary>Noite: ACES (pede câmera HDR) e bloom que pega só o que emite luz.</summary>
        private static void NightProfile(string path, bool high)
        {
            PostProcessProfile p = AssetDatabase.LoadAssetAtPath<PostProcessProfile>(path);
            Bloom bloom = Get<Bloom>(p);
            bloom.intensity.Override(high ? 2.5f : 2.2f);
            bloom.threshold.Override(0.95f);
            bloom.softKnee.Override(0.45f);
            bloom.diffusion.Override(high ? 7f : 6f);

            ColorGrading cg = Get<ColorGrading>(p);
            cg.gradingMode.Override(GradingMode.HighDefinitionRange);
            cg.tonemapper.Override(Tonemapper.ACES);
            cg.postExposure.Override(0.5f);
            cg.temperature.Override(0f);
            cg.saturation.Override(26f);
            cg.contrast.Override(0f);
            EditorUtility.SetDirty(p);
        }

        /// <summary>
        /// Liga o visual noturno na câmera do mapa. O HDR do Android vem desligado no projeto; aqui
        /// ele fica disponível em R11G11B10 (mesmos 32 bits por pixel) e cada câmera decide se usa.
        /// </summary>
        public static void UseNightLook(PostFXQuality q)
        {
            EnsureProfiles();
            q.mobileProfile = AssetDatabase.LoadAssetAtPath<PostProcessProfile>(NightMobileProfilePath);
            q.highProfile = AssetDatabase.LoadAssetAtPath<PostProcessProfile>(NightHighProfilePath);
            q.hdr = true;
            if (q.volume != null) { q.volume.sharedProfile = q.mobileProfile; EditorUtility.SetDirty(q.volume); }
            EditorUtility.SetDirty(q);

            UnityEditor.Build.NamedBuildTarget android = UnityEditor.Build.NamedBuildTarget.Android;
            foreach (UnityEngine.Rendering.GraphicsTier t in System.Enum.GetValues(typeof(UnityEngine.Rendering.GraphicsTier)))
            {
                UnityEditor.Rendering.TierSettings s = UnityEditor.Rendering.EditorGraphicsSettings.GetTierSettings(android, t);
                if (s.hdr) continue;
                s.hdr = true;
                s.hdrMode = UnityEngine.Rendering.CameraHDRMode.R11G11B10;
                UnityEditor.Rendering.EditorGraphicsSettings.SetTierSettings(android, t, s);
            }
        }

        private static void BuildProfile(string path, bool high)
        {
            PostProcessProfile p = AssetDatabase.LoadAssetAtPath<PostProcessProfile>(path);
            if (p == null)
            {
                p = ScriptableObject.CreateInstance<PostProcessProfile>();
                AssetDatabase.CreateAsset(p, path);
            }

            Bloom bloom = Get<Bloom>(p);
            bloom.enabled.Override(true);
            bloom.intensity.Override(high ? 1.1f : 0.85f);
            bloom.threshold.Override(1.05f);
            bloom.softKnee.Override(0.5f);
            bloom.diffusion.Override(high ? 7f : 5.5f);
            bloom.fastMode.Override(!high);

            ColorGrading cg = Get<ColorGrading>(p);
            cg.enabled.Override(true);
            cg.gradingMode.Override(GradingMode.LowDefinitionRange);
            cg.temperature.Override(4f);
            cg.saturation.Override(12f);
            cg.contrast.Override(14f);
            cg.brightness.Override(2f);

            Vignette v = Get<Vignette>(p);
            v.enabled.Override(true);
            v.intensity.Override(0.22f);
            v.smoothness.Override(0.4f);

            if (high)
            {
                ChromaticAberration ca = Get<ChromaticAberration>(p);
                ca.enabled.Override(true);
                ca.fastMode.Override(true);
                ca.intensity.Override(0f);   // o PostFXQuality pulsa no boost
            }
            EditorUtility.SetDirty(p);
        }

        private static T Get<T>(PostProcessProfile p) where T : PostProcessEffectSettings
        {
            T s;
            if (p.TryGetSettings(out s)) return s;
            s = p.AddSettings<T>();
            s.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(s, p);
            return s;
        }

        // ------------------------------------------------------------------
        // Prefabs de FX
        // ------------------------------------------------------------------

        public static GameObject FXPrefab(string name) { return AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/" + name + ".prefab"); }
        public static GameObject SyntyPrefab(string name) { return AssetDatabase.LoadAssetAtPath<GameObject>(SyntyFX + name + ".prefab"); }

        private static void EnsureFXPrefabs(bool force)
        {
            if (!force && FXPrefab("FX_SpeedLines") != null && FXPrefab("FX_Explosion_Tanker") != null) return;
            SavePrefab("FX_Explosion_Tanker", BuildExplosion());
            SavePrefab("FX_TankerFire", BuildTankerFire());
            SavePrefab("FX_DangerRing", BuildDangerRing());
            SavePrefab("FX_DustPuff", BuildDustPuff());
            SavePrefab("FX_CollapseDust", BuildCollapseDust());
            SavePrefab("FX_SpeedLines", BuildSpeedLines());
            SavePrefab("FX_BoostPadFlash", BuildBoostFlash());
        }

        private static void SavePrefab(string name, GameObject go)
        {
            PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + "/" + name + ".prefab");
            Object.DestroyImmediate(go);
        }

        private static ParticleSystem NewPS(Transform parent, string name, Material mat)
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

            ParticleSystem.MainModule m = ps.main;
            m.playOnAwake = false;
            m.loop = false;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.scalingMode = ParticleSystemScalingMode.Hierarchy;

            ParticleSystem.EmissionModule e = ps.emission;
            e.rateOverTime = 0f;
            ParticleSystem.ShapeModule s = ps.shape;
            s.enabled = false;
            return ps;
        }

        private static Gradient Fade(Color a, Color b, float alphaPeak = 1f, float fadeIn = 0.05f)
        {
            Gradient g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(a, 0f), new GradientColorKey(b, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(alphaPeak, fadeIn), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        private static void ColorOverLife(ParticleSystem ps, Gradient g)
        {
            ParticleSystem.ColorOverLifetimeModule c = ps.colorOverLifetime;
            c.enabled = true;
            c.color = new ParticleSystem.MinMaxGradient(g);
        }

        private static void SizeOverLife(ParticleSystem ps, float from, float to)
        {
            ParticleSystem.SizeOverLifetimeModule s = ps.sizeOverLifetime;
            s.enabled = true;
            s.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, from, 1f, to));
        }

        private static void Burst(ParticleSystem ps, float time, int count)
        {
            ParticleSystem.EmissionModule e = ps.emission;
            e.enabled = true;
            e.SetBursts(new[] { new ParticleSystem.Burst(time, (short)count) });
        }

        private static void Sphere(ParticleSystem ps, float radius, bool hemisphere = false)
        {
            ParticleSystem.ShapeModule s = ps.shape;
            s.enabled = true;
            s.shapeType = hemisphere ? ParticleSystemShapeType.Hemisphere : ParticleSystemShapeType.Sphere;
            s.radius = radius;
            if (hemisphere) s.rotation = new Vector3(-90f, 0f, 0f);
        }

        private static GameObject BuildExplosion()
        {
            GameObject root = new GameObject("FX_Explosion_Tanker");
            Material fire = Mat("Fire_Add_Mobile");
            Material smoke = Mat("Smoke_Dark_Mobile");
            Material ringMat = Mat("ShockRing_Add_Mobile");
            GameObject sparkSrc = SyntyPrefab("FX_Impact_Sparks_Flat_01");
            Material spark = sparkSrc != null ? sparkSrc.GetComponent<ParticleSystemRenderer>().sharedMaterial : fire;

            // flash: 1 quad grande e curto
            ParticleSystem flash = NewPS(root.transform, "Flash", fire);
            ParticleSystem.MainModule m = flash.main;
            m.duration = 0.3f; m.startLifetime = 0.28f; m.startSpeed = 0f; m.startSize = 22f; m.maxParticles = 1;
            m.startColor = new Color(1f, 0.92f, 0.7f, 1f);
            Burst(flash, 0f, 1);
            ColorOverLife(flash, Fade(Color.white, new Color(1f, 0.5f, 0.1f), 1f, 0.02f));
            SizeOverLife(flash, 0.6f, 1.2f);

            // bola de fogo: poucas partículas grandes (volume sem muitas camadas)
            ParticleSystem ball = NewPS(root.transform, "Fireball", fire);
            m = ball.main;
            m.duration = 1f; m.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.3f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(3f, 9f);
            m.startSize = new ParticleSystem.MinMaxCurve(5f, 9f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.maxParticles = 12; m.gravityModifier = -0.15f;
            m.startColor = new Color(1f, 0.6f, 0.2f, 1f);
            Burst(ball, 0f, 10);
            Sphere(ball, 2f, true);
            ColorOverLife(ball, Fade(new Color(1f, 0.85f, 0.4f), new Color(0.6f, 0.1f, 0.02f), 1f, 0.04f));
            SizeOverLife(ball, 0.6f, 1.5f);

            // fumaça escura: sobe e fica
            ParticleSystem sm = NewPS(root.transform, "Smoke", smoke);
            m = sm.main;
            m.duration = 1f; m.startLifetime = new ParticleSystem.MinMaxCurve(3f, 5f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(2f, 5f);
            m.startSize = new ParticleSystem.MinMaxCurve(8f, 13f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.maxParticles = 8; m.gravityModifier = -0.12f;
            m.startColor = new Color(0.12f, 0.11f, 0.1f, 0.75f);
            Burst(sm, 0.12f, 8);
            Sphere(sm, 3f, true);
            ColorOverLife(sm, Fade(Color.white, Color.white, 1f, 0.1f));
            SizeOverLife(sm, 0.5f, 1.6f);
            sm.GetComponent<ParticleSystemRenderer>().sortingFudge = 10f;   // atrás do fogo

            // detritos/faíscas: finas, aditivas
            ParticleSystem deb = NewPS(root.transform, "Debris", spark);
            m = deb.main;
            m.duration = 1f; m.startLifetime = new ParticleSystem.MinMaxCurve(1f, 1.8f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(14f, 30f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.25f);
            m.maxParticles = 20; m.gravityModifier = 1.6f;
            m.startColor = new Color(1f, 0.7f, 0.3f, 1f);
            Burst(deb, 0f, 20);
            Sphere(deb, 1.5f, true);
            ParticleSystemRenderer dr = deb.GetComponent<ParticleSystemRenderer>();
            dr.renderMode = ParticleSystemRenderMode.Stretch;
            dr.velocityScale = 0.06f;
            dr.lengthScale = 1f;

            // anel de choque no chão
            ParticleSystem ring = NewPS(root.transform, "ShockRing", ringMat);
            ring.transform.localPosition = new Vector3(0f, -1.2f, 0f);
            m = ring.main;
            m.duration = 0.6f; m.startLifetime = 0.55f; m.startSpeed = 0f; m.startSize = 6f; m.maxParticles = 1;
            m.startColor = new Color(1f, 0.55f, 0.2f, 1f);
            Burst(ring, 0f, 1);
            ColorOverLife(ring, Fade(Color.white, new Color(1f, 0.3f, 0.1f), 1f, 0.02f));
            SizeOverLife(ring, 0.3f, 8f);
            ring.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;

            return root;
        }

        private static GameObject BuildTankerFire()
        {
            GameObject root = new GameObject("FX_TankerFire");
            Material fire = Mat("Fire_Add_Mobile");
            Material smoke = Mat("Smoke_Dark_Mobile");

            ParticleSystem flames = NewPS(root.transform, "Flames", fire);
            ParticleSystem.MainModule m = flames.main;
            m.loop = true; m.playOnAwake = true; m.duration = 2f;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.5f);
            m.startSize = new ParticleSystem.MinMaxCurve(1.2f, 2.4f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.maxParticles = 10; m.gravityModifier = -0.3f;
            m.startColor = new Color(1f, 0.55f, 0.15f, 1f);
            ParticleSystem.EmissionModule e = flames.emission; e.rateOverTime = 9f;
            Sphere(flames, 0.8f, true);
            ColorOverLife(flames, Fade(new Color(1f, 0.85f, 0.4f), new Color(0.7f, 0.1f, 0.02f), 1f, 0.1f));
            SizeOverLife(flames, 0.7f, 1.2f);

            // coluna de fumaça: visível de longe (poucas partículas grandes e lentas)
            ParticleSystem col = NewPS(root.transform, "SmokeColumn", smoke);
            m = col.main;
            m.loop = true; m.playOnAwake = true; m.duration = 4f;
            m.startLifetime = new ParticleSystem.MinMaxCurve(5f, 7f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(3f, 5f);
            m.startSize = new ParticleSystem.MinMaxCurve(3f, 5f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.maxParticles = 14;
            m.startColor = new Color(0.1f, 0.1f, 0.1f, 0.6f);
            e = col.emission; e.rateOverTime = 2.2f;
            Sphere(col, 0.8f, true);
            ParticleSystem.ShapeModule sh = col.shape; sh.angle = 10f;
            ColorOverLife(col, Fade(Color.white, Color.white, 1f, 0.12f));
            SizeOverLife(col, 0.6f, 3.2f);
            col.GetComponent<ParticleSystemRenderer>().sortingFudge = 10f;

            // labareda do telégrafo (o TelegraphAction liga): o fogo cresce antes de explodir
            ParticleSystem flare = NewPS(root.transform, "Flare_Telegraph", fire);
            m = flare.main;
            m.loop = true; m.playOnAwake = false; m.duration = 1f;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.7f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(3f, 6f);
            m.startSize = new ParticleSystem.MinMaxCurve(2.5f, 4f);
            m.maxParticles = 14; m.gravityModifier = -0.4f;
            m.startColor = new Color(1f, 0.5f, 0.12f, 1f);
            e = flare.emission; e.rateOverTime = 20f;
            Sphere(flare, 1f, true);
            ColorOverLife(flare, Fade(new Color(1f, 0.9f, 0.5f), new Color(0.8f, 0.15f, 0.02f), 1f, 0.08f));
            SizeOverLife(flare, 0.6f, 1.3f);
            return root;
        }

        private static GameObject BuildDangerRing()
        {
            GameObject go = new GameObject("FX_DangerRing");
            GameObject quad = new GameObject("Ring");
            quad.transform.SetParent(go.transform, false);
            quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            MeshFilter mf = quad.AddComponent<MeshFilter>();
            mf.sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            MeshRenderer mr = quad.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Mat("DangerRing_Add");
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return go;
        }

        private static GameObject BuildDustPuff()
        {
            ParticleSystem ps = NewPS(null, "FX_DustPuff", Mat("Smoke_Dark_Mobile"));
            ParticleSystem.MainModule m = ps.main;
            // vida < intervalo dos passos do Colosso (0.9 s): Play() reinicia a cada passo
            m.duration = 0.2f; m.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 0.85f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(6f, 12f);
            m.startSize = new ParticleSystem.MinMaxCurve(6f, 11f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.maxParticles = 10;
            m.startColor = new Color(0.62f, 0.55f, 0.45f, 0.65f);
            Burst(ps, 0f, 10);
            ParticleSystem.ShapeModule s = ps.shape;
            s.enabled = true; s.shapeType = ParticleSystemShapeType.Circle; s.radius = 4f;
            s.rotation = new Vector3(-90f, 0f, 0f);
            ColorOverLife(ps, Fade(Color.white, Color.white, 1f, 0.1f));
            SizeOverLife(ps, 0.5f, 1.5f);
            return ps.gameObject;
        }

        private static GameObject BuildCollapseDust()
        {
            GameObject root = new GameObject("FX_CollapseDust");
            ParticleSystem cloud = NewPS(root.transform, "Cloud", Mat("Smoke_Dark_Mobile"));
            ParticleSystem.MainModule m = cloud.main;
            m.duration = 1.5f; m.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 6f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(4f, 10f);
            m.startSize = new ParticleSystem.MinMaxCurve(12f, 20f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.maxParticles = 16; m.gravityModifier = -0.03f;
            m.startColor = new Color(0.66f, 0.6f, 0.52f, 0.7f);
            ParticleSystem.EmissionModule e = cloud.emission;
            e.SetBursts(new[] { new ParticleSystem.Burst(0f, 10), new ParticleSystem.Burst(0.5f, 5) });
            ParticleSystem.ShapeModule s = cloud.shape;
            s.enabled = true; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(40f, 6f, 16f);
            ColorOverLife(cloud, Fade(Color.white, Color.white, 1f, 0.08f));
            SizeOverLife(cloud, 0.5f, 1.8f);

            ParticleSystem chips = NewPS(root.transform, "Chips", Mat("Smoke_Dark_Mobile"));
            m = chips.main;
            m.duration = 1f; m.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(8f, 18f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.5f, 1.2f);
            m.maxParticles = 16; m.gravityModifier = 2f;
            m.startColor = new Color(0.4f, 0.38f, 0.35f, 1f);
            Burst(chips, 0f, 16);
            s = chips.shape;
            s.enabled = true; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(30f, 2f, 10f);
            return root;
        }

        private static GameObject BuildSpeedLines()
        {
            ParticleSystem ps = NewPS(null, "FX_SpeedLines", Mat("SpeedLine_Add_Mobile"));
            ParticleSystem.MainModule m = ps.main;
            m.loop = true; m.playOnAwake = false; m.duration = 1f;
            m.simulationSpace = ParticleSystemSimulationSpace.Local;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.4f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(-80f, -65f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.09f);
            m.maxParticles = 40;
            m.startColor = new Color(1f, 1f, 1f, 0.55f);
            ParticleSystem.EmissionModule e = ps.emission; e.rateOverTime = 1f;
            ParticleSystem.ShapeModule s = ps.shape;
            s.enabled = true;
            s.shapeType = ParticleSystemShapeType.Cone;
            s.angle = 0f;
            s.radius = 12f;
            s.radiusThickness = 0.3f;
            s.position = new Vector3(0f, 0f, 30f);
            ColorOverLife(ps, Fade(Color.white, Color.white, 1f, 0.25f));
            ParticleSystemRenderer r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.05f;
            r.lengthScale = 1f;
            r.cameraVelocityScale = 0f;
            ps.gameObject.AddComponent<SpeedLinesFX>();
            return ps.gameObject;
        }

        private static GameObject BuildBoostFlash()
        {
            GameObject sparkSrc = SyntyPrefab("FX_Impact_Sparks_Flat_01");
            Material spark = sparkSrc != null ? sparkSrc.GetComponent<ParticleSystemRenderer>().sharedMaterial : Mat("Fire_Add_Mobile");
            ParticleSystem ps = NewPS(null, "FX_BoostPadFlash", spark);
            ParticleSystem.MainModule m = ps.main;
            m.duration = 0.3f; m.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(8f, 16f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.18f);
            m.maxParticles = 16; m.gravityModifier = 0.4f;
            m.startColor = new Color(0.3f, 0.9f, 1f, 1f);
            Burst(ps, 0f, 14);
            ParticleSystem.ShapeModule s = ps.shape;
            s.enabled = true; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(8f, 0.2f, 6f);
            ParticleSystem.VelocityOverLifetimeModule v = ps.velocityOverLifetime;
            v.enabled = true; v.space = ParticleSystemSimulationSpace.Local;
            v.x = new ParticleSystem.MinMaxCurve(0f); v.y = new ParticleSystem.MinMaxCurve(6f); v.z = new ParticleSystem.MinMaxCurve(10f);
            ParticleSystemRenderer r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.08f;
            return ps.gameObject;
        }

        // ------------------------------------------------------------------
        // Sombras por perfil de qualidade
        // ------------------------------------------------------------------

        /// <summary>Sombras em tempo real só em Very High e Ultra.</summary>
        public static void ApplyQualityShadows()
        {
            int current = QualitySettings.GetQualityLevel();
            string[] names = QualitySettings.names;
            for (int i = 0; i < names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                bool high = i >= 4;
                QualitySettings.shadows = high ? ShadowQuality.All : ShadowQuality.Disable;
                if (high && QualitySettings.shadowDistance > 80f) QualitySettings.shadowDistance = 80f;
            }
            QualitySettings.SetQualityLevel(current, false);
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------
        // Carros
        // ------------------------------------------------------------------

        public static void ApplyToCar(string prefabPath)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                CarPhysics car = root.GetComponent<CarPhysics>();
                if (car == null) { Debug.LogWarning("[FX] Sem CarPhysics em " + prefabPath); return; }

                CarFeelState state = GetOrAdd<CarFeelState>(root);
                state.car = car;
                if (car.rb != null)
                {
                    CarCollisionRelay relay = GetOrAdd<CarCollisionRelay>(car.rb.gameObject);
                    relay.state = state;
                }

                // ---- marcas e fumaça ----
                SkidMarks[] wheels = root.GetComponentsInChildren<SkidMarks>(true);
                Material skidMat = Mat("SkidMark_Mobile");
                Material smokeMat = Mat("TireSmoke_Mobile");
                var rearSmoke = new System.Collections.Generic.List<ParticleSystem>();
                for (int i = 0; i < wheels.Length; i++)
                {
                    SkidMarks w = wheels[i];
                    w.state = state;
                    bool rear = w.name.Contains("RL") || w.name.Contains("RR");
                    w.emitSmoke = rear;

                    TrailRenderer tr = w.GetComponent<TrailRenderer>();
                    if (tr != null)
                    {
                        tr.sharedMaterial = skidMat;
                        tr.time = 4f;
                        tr.minVertexDistance = 0.25f;
                        tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        tr.receiveShadows = false;
                        tr.alignment = LineAlignment.TransformZ;
                        tr.textureMode = LineTextureMode.Stretch;
                    }
                    ConfigureTireSmoke(w.GetComponent<ParticleSystem>(), smokeMat, rear);
                    if (rear) rearSmoke.Add(w.GetComponent<ParticleSystem>());
                }

                // ---- áudio: desliga as fontes antigas, cria as novas ----
                AudioClip engineClip = car.engineSound != null ? car.engineSound.clip : null;
                AudioClip skidClip = car.SkidSound != null ? car.SkidSound.clip : null;
                if (car.engineSound != null) { car.engineSound.enabled = false; }
                if (car.SkidSound != null) { car.SkidSound.enabled = false; }

                Transform audioT = root.transform.Find("Audio");
                if (audioT == null)
                {
                    audioT = new GameObject("Audio").transform;
                    audioT.SetParent(root.transform, false);
                }
                AudioSource eng = FindOrAddSource(audioT, "Engine", engineClip, true);
                AudioSource skd = FindOrAddSource(audioT, "Skid", skidClip, false);
                CarAudio ca = GetOrAdd<CarAudio>(root);
                ca.state = state; ca.engine = eng; ca.skid = skd;

                // ---- boost: FX_Exhaust_Nos_01 nos escapamentos ----
                CarBoostFX boost = GetOrAdd<CarBoostFX>(root);
                boost.state = state;
                Transform meshRoot = car.BodyMesh != null ? car.BodyMesh.parent : root.transform;
                GameObject nosSrc = SyntyPrefab("FX_Exhaust_Nos_01");
                var flames = new System.Collections.Generic.List<ParticleSystem>();
                var extras = new System.Collections.Generic.List<ParticleSystem>();
                float rearZ = ComputeRearZ(car);
                for (int s = -1; s <= 1; s += 2)
                {
                    string n = s < 0 ? "Exhaust_L" : "Exhaust_R";
                    Transform ex = meshRoot.Find(n);
                    if (ex != null) Object.DestroyImmediate(ex.gameObject);
                    if (nosSrc == null) continue;
                    GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(nosSrc, meshRoot);
                    inst.name = n;
                    inst.transform.localPosition = new Vector3(0.38f * s, 0.42f, rearZ);
                    // a chama da Synty é uma malha ao longo de +Y e minúscula (12 cm):
                    // deita para trás (-Z) e escala para ~0.6 m
                    inst.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                    inst.transform.localScale = Vector3.one * 4f;
                    ParticleSystem[] all = inst.GetComponentsInChildren<ParticleSystem>(true);
                    for (int k = 0; k < all.Length; k++)
                    {
                        ParticleSystem.MainModule mm = all[k].main;
                        mm.playOnAwake = false;
                        if (all[k].gameObject == inst) flames.Add(all[k]); else extras.Add(all[k]);
                    }
                }
                boost.flames = flames.ToArray();
                boost.extras = extras.ToArray();

                // ---- faíscas ----
                CarImpactFX impact = GetOrAdd<CarImpactFX>(root);
                impact.state = state;
                impact.sparksPrefab = SyntyPrefab("FX_Impact_Sparks_Flat_01");

                // ---- carroceria ----
                CarBodyFeel body = GetOrAdd<CarBodyFeel>(root);
                body.state = state;
                body.visual = (car.BodyMesh != null && car.BodyMesh.childCount > 0) ? car.BodyMesh.GetChild(0) : null;
                body.landingDust = rearSmoke.ToArray();

                // ---- câmera ----
                Transform vcamT = root.transform.Find("CM vcam1");
                if (vcamT != null)
                {
                    SpeedCameraFX cam = GetOrAdd<SpeedCameraFX>(vcamT.gameObject);
                    cam.state = state;
                    CameraMoments moments = GetOrAdd<CameraMoments>(vcamT.gameObject);
                    moments.state = state;
                    // o perfil antigo da vcam (AO MSVO, lens distortion, CA) não roda
                    // mais: o pós dos mapas vem do PostFXQuality na Main Camera
                    Component pp = vcamT.GetComponent("CinemachinePostProcessing");
                    if (pp is Behaviour) ((Behaviour)pp).enabled = false;
                }

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                Debug.Log("[FX] Carro configurado: " + prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static float ComputeRearZ(CarPhysics car)
        {
            float z = -2f;
            if (car.BodyMesh == null) return z;
            Renderer[] rs = car.BodyMesh.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return z;
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            Vector3 local = car.BodyMesh.parent.InverseTransformPoint(b.center - car.transform.forward * b.extents.z);
            return local.z + 0.05f;
        }

        private static AudioSource FindOrAddSource(Transform parent, string name, AudioClip clip, bool playOnAwake)
        {
            Transform t = parent.Find(name);
            if (t == null) { t = new GameObject(name).transform; t.SetParent(parent, false); }
            AudioSource a = GetOrAdd<AudioSource>(t.gameObject);
            a.clip = clip;
            a.loop = true;
            a.playOnAwake = playOnAwake;
            a.spatialBlend = 1f;
            a.dopplerLevel = 0.6f;
            a.rolloffMode = AudioRolloffMode.Logarithmic;
            a.minDistance = 6f;
            a.maxDistance = 220f;
            a.volume = playOnAwake ? 0.5f : 0f;
            return a;
        }

        private static void ConfigureTireSmoke(ParticleSystem ps, Material mat, bool rear)
        {
            if (ps == null) return;
            ParticleSystem.MainModule m = ps.main;
            m.playOnAwake = false;
            m.loop = true;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.7f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 2f);
            m.startSize = new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.startColor = new Color(0.78f, 0.78f, 0.8f, 0.9f);
            m.maxParticles = 40;
            m.gravityModifier = -0.05f;

            // herda parte da velocidade do carro: a fumaça acompanha por um instante
            // e fica no quadro da câmera, em vez de sumir atrás a 70 m/s
            ParticleSystem.InheritVelocityModule iv = ps.inheritVelocity;
            iv.enabled = true;
            iv.mode = ParticleSystemInheritVelocityMode.Initial;
            iv.curve = new ParticleSystem.MinMaxCurve(0.55f);

            ParticleSystem.EmissionModule e = ps.emission;
            e.enabled = rear;
            e.rateOverTime = 0f;
            e.rateOverDistance = 0f;
            e.SetBursts(new ParticleSystem.Burst[0]);

            ParticleSystem.ShapeModule s = ps.shape;
            s.enabled = true;
            s.shapeType = ParticleSystemShapeType.Sphere;
            s.radius = 0.25f;

            ParticleSystem.ColorOverLifetimeModule c = ps.colorOverLifetime;
            c.enabled = true;
            c.color = new ParticleSystem.MinMaxGradient(Fade(Color.white, Color.white, 1f, 0.12f));
            ParticleSystem.SizeOverLifetimeModule z = ps.sizeOverLifetime;
            z.enabled = true;
            z.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.5f, 1f, 1.6f));

            ParticleSystemRenderer r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.maxParticleSize = 0.5f;    // limita o overdraw de perto (fração da tela)
            r.enabled = rear;
        }

        private static T GetOrAdd<T>(GameObject go) where T : Component
        {
            T c = go.GetComponent<T>();
            if (c == null) c = go.AddComponent<T>();
            return c;
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            string leaf = Path.GetFileName(path);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
