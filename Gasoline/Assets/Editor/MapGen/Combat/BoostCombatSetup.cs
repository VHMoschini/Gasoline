using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Gasoline.Combat;
using Gasoline.Events;
using Gasoline.MapFlow;
using Gasoline.Track;
using Gasoline.UI;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Instala o protótipo de boost, explosão e letreiro no Neon Touge. O gerador do mapa chama no
    /// fim; o menu aplica na cena aberta sem gerar o mapa de novo. Pode rodar várias vezes.
    /// </summary>
    public static class BoostCombatSetup
    {
        public const string ConfigPath = "Assets/Generated/Config/BoostCombat.asset";
        private const string SpriteDir = "Assets/Textures/UI";
        private const string RootName = "BOOST COMBAT";
        private const string HudName = "BoostHUD";

        [MenuItem("Gasoline/Protótipos/Instalar boost e explosão (Neon Touge aberto)", false, 60)]
        public static void InstallInOpenScene()
        {
            TrackDefinition track = Object.FindFirstObjectByType<TrackDefinition>();
            if (track == null || track.trackId != "neontouge")
            {
                Debug.LogError("[BoostCombat] Abra a cena GS_Map_04_NeonTouge antes.");
                return;
            }
            Install(track.transform.root);
            EditorSceneManager.MarkSceneDirty(track.gameObject.scene);
        }

        public static void Install(Transform root)
        {
            Remove(root, RootName);
            Remove(root, HudName);

            GameObject go = Child(root, RootName);
            BoostCombat combat = go.AddComponent<BoostCombat>();
            combat.config = EnsureConfig();

            BuildSign(root, go.transform);
            BuildHud(root);
        }

        /// <summary>Só o medidor, a explosão e os botões, para mapas sem o letreiro do Neon Touge.</summary>
        public static void InstallCombat(Transform root)
        {
            Remove(root, RootName);
            Remove(root, HudName);
            Child(root, RootName).AddComponent<BoostCombat>().config = EnsureConfig();
            BuildHud(root);
        }

        private static BoostCombatConfig EnsureConfig()
        {
            BoostCombatConfig c = AssetDatabase.LoadAssetAtPath<BoostCombatConfig>(ConfigPath);
            if (c == null)
            {
                c = ScriptableObject.CreateInstance<BoostCombatConfig>();
                c.explosionPrefab = GasolineFXSetup.FXPrefab("FX_CarExplosion_Toon");
                c.explosionScale = 1f;
                AssetDatabase.CreateAsset(c, ConfigPath);
                AssetDatabase.SaveAssets();
            }
            return c;
        }

        // ------------------------------------------------------------------
        // Letreiro
        // ------------------------------------------------------------------

        private static void BuildSign(Transform root, Transform parent)
        {
            Transform events = root.Find("EVENTS");
            Transform tower = events.Find("SignTower");
            TrackEventTrigger warning = events.Find("Trigger_TowerWarning").GetComponent<TrackEventTrigger>();
            TrackEventTrigger telegraph = events.Find("Trigger_TowerTelegraph").GetComponent<TrackEventTrigger>();
            TrackEventTrigger strike = events.Find("Trigger_TowerStrike").GetComponent<TrackEventTrigger>();
            // o evento deixa de ser automático: só o jogador provoca
            foreach (TrackEventTrigger t in new[] { warning, telegraph, strike }) t.mode = TrackTriggerMode.Manual;

            const float impact = 4f, lead = 1.15f;   // lead = delay do impacto nas ações da torre
            TelegraphAction tele = events.Find("Action_TowerTelegraph").GetComponent<TelegraphAction>();
            tele.duration = impact - 0.1f;           // anel e pisca até o chão
            tele.cameraAssistExtra = 0.6f;
            events.Find("Action_Announce_Warning").GetComponent<AnnounceAction>().message = "O LETREIRO VAI CAIR! BECO À ESQUERDA!";

            // a barreira só fecha depois que passa quem não tem como desviar
            ToggleRouteAction open = events.Find("Action_OpenAlley").GetComponent<ToggleRouteAction>();
            open.blockers = new GameObject[0];

            // sem a queda, a chuva da volta 3 ainda precisa acontecer
            MapStateMachine states = root.GetComponentInChildren<MapStateMachine>(true);
            MapPhaseDefinition clean = states.phases[0];
            if (!clean.transitions.Exists(t => t.toPhase == "Rain"))
            {
                MapTransition rain = new MapTransition();
                rain.condition = MapTransitionCondition.TrackEvent;
                rain.eventId = "rain_front";
                rain.toPhase = "Rain";
                clean.transitions.Add(rain);
            }

            // transformador na saída da última curva, do lado de dentro: exige escolher a linha
            Vector3 at = new Vector3(-98f, 0f, 7.6f);
            GameObject zone = Child(parent, "SignDrop_Transformer");
            zone.transform.SetPositionAndRotation(at, Quaternion.LookRotation(Vector3.right));
            BoxCollider trigger = zone.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 1.5f, 0f);
            // folga de propósito: a 180 km/h ninguém mira numa caixa de 1,5 m
            trigger.size = new Vector3(6f, 3f, 4f);

            GameObject prop = (GameObject)PrefabUtility.InstantiatePrefab(MapAssets.Prefab(MapBuilder.City("Props/SM_Prop_PowerBox_01")));
            prop.name = "Transformer";
            prop.transform.SetParent(zone.transform, false);
            foreach (Collider c in prop.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            prop.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Fit(prop, zone.transform, 2.3f);

            GameObject ring = MapFX.DangerRing(at, 7f, zone.transform, "TransformerRing");
            Renderer marker = null;
            if (ring != null)
            {
                ring.SetActive(true);
                marker = ring.GetComponentInChildren<Renderer>(true);
                marker.enabled = false;
            }

            ParticleSystem sparks = null;
            GameObject sparkPrefab = GasolineFXSetup.SyntyPrefab("FX_Impact_Sparks_Sphere_01");
            if (sparkPrefab != null)
            {
                GameObject s = (GameObject)PrefabUtility.InstantiatePrefab(sparkPrefab, zone.transform);
                s.transform.localPosition = Vector3.up * 1.2f;
                s.transform.localScale = Vector3.one * 2f;
                sparks = s.GetComponent<ParticleSystem>();
                foreach (ParticleSystem ps in s.GetComponentsInChildren<ParticleSystem>(true))
                {
                    ParticleSystem.MainModule main = ps.main;
                    main.playOnAwake = false;
                    main.loop = false;
                }
            }

            SignDropInteraction sign = zone.AddComponent<SignDropInteraction>();
            sign.track = root.GetComponentInChildren<TrackDefinition>(true);
            sign.warning = warning;
            sign.telegraph = telegraph;
            sign.strike = strike;
            sign.blockade = events.Find("CrossingBlockade").gameObject;
            sign.fork = events.Find("Event_AlleyFork");
            sign.corner = Point(parent, "Sign_Corner", new Vector3(231.8f, 0f, 13.2f));
            sign.merge = Point(parent, "Sign_Merge", new Vector3(245f, 0f, 132f));
            sign.towerBase = tower;
            Vector3 dir = tower.forward;
            dir.y = 0f;
            sign.fallDirection = dir.normalized;
            sign.fallLength = tower.GetComponent<Renderer>().bounds.size.y - 2f;
            sign.impactSeconds = impact;
            sign.fallLead = lead;
            sign.box = prop.transform;
            sign.marker = marker;
            sign.sparks = sparks;
        }

        private static void Fit(GameObject prop, Transform zone, float height)
        {
            Bounds b = BoundsOf(prop);
            prop.transform.localScale *= height / Mathf.Max(0.1f, b.size.y);
            b = BoundsOf(prop);
            Vector3 p = zone.position;
            prop.transform.position += new Vector3(p.x - b.center.x, p.y - b.min.y, p.z - b.center.z);
        }

        private static Bounds BoundsOf(GameObject go)
        {
            Renderer[] rs = go.GetComponentsInChildren<Renderer>();
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        // ------------------------------------------------------------------
        // HUD
        // ------------------------------------------------------------------

        private static void BuildHud(Transform root)
        {
            Transform canvas = root.Find("HUD Canvas");
            RaceHUD race = canvas.GetComponent<RaceHUD>();

            GameObject hudGo = Child(canvas, HudName);
            RectTransform full = hudGo.AddComponent<RectTransform>();
            full.anchorMin = Vector2.zero;
            full.anchorMax = Vector2.one;
            full.offsetMin = full.offsetMax = Vector2.zero;
            // acima do joystick (que cobre a tela), abaixo do painel de resultado
            hudGo.transform.SetAsLastSibling();
            if (race.resultsPanel != null) race.resultsPanel.transform.SetAsLastSibling();
            Transform menus = canvas.Find(MobileFlowSetup.RaceMenusName);
            if (menus != null) menus.SetAsLastSibling();

            BoostHUD hud = hudGo.AddComponent<BoostHUD>();
            Sprite disc = EnsureSprite("UI_Disc", 0f);
            Sprite ringSprite = EnsureSprite("UI_Ring", 0.84f);

            Vector2 corner = new Vector2(1f, 0f);
            RectTransform boost = Rect(full, "BoostButton", corner, new Vector2(-50f, 250f), new Vector2(250f, 250f));
            hud.buttonFace = Img(boost, disc, new Color(0.1f, 0.9f, 1f, 0.28f), true);
            Image track = Img(Fill(boost, "MeterTrack"), ringSprite, new Color(0f, 0f, 0f, 0.45f), false);
            track.type = Image.Type.Simple;
            hud.meterFill = Img(Fill(boost, "MeterFill"), ringSprite, Color.white, false);
            hud.meterFill.type = Image.Type.Filled;
            hud.meterFill.fillMethod = Image.FillMethod.Radial360;
            hud.meterFill.fillOrigin = (int)Image.Origin360.Bottom;
            hud.meterFill.fillClockwise = true;
            hud.buttonLabel = Text(race, Fill(boost, "Label"), "BOOST", 42f, TextAlignmentOptions.Center);
            Hold(boost, TouchHoldButton.Kind.Boost);

            RectTransform drift = Rect(full, "DriftButton", corner, new Vector2(-330f, 70f), new Vector2(200f, 200f));
            Img(drift, disc, new Color(1f, 1f, 1f, 0.22f), true);
            Text(race, Fill(drift, "Label"), "DRIFT", 36f, TextAlignmentOptions.Center);
            Hold(drift, TouchHoldButton.Kind.Drift);
            hud.driftButton = drift.gameObject;
            AddJumpButton(hud, race);

            hud.gainText = Text(race, Rect(full, "GainText", corner, new Vector2(-50f, 510f), new Vector2(420f, 60f)),
                                "", 40f, TextAlignmentOptions.BottomRight);
            hud.gainText.color = new Color(0.4f, 1f, 0.95f);
            hud.feedText = Text(race, Rect(full, "FeedText", new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(1500f, 110f)),
                                "", 64f, TextAlignmentOptions.Center);
            hud.feedText.color = new Color(1f, 0.45f, 0.2f);
            // a abertura precisa esconder este HUD também
            if (canvas.Find("MapIntro") != null) MobileFlowSetup.InstallIntro(race);
        }

        /// <summary>Botão de pulo no HUD de boost, em cima do drift. Pode rodar num HUD já montado.</summary>
        public static void AddJumpButton(BoostHUD hud, RaceHUD race)
        {
            Transform old = hud.transform.Find("JumpButton");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            RectTransform jump = Rect(hud.transform, "JumpButton", new Vector2(1f, 0f), new Vector2(-330f, 300f), new Vector2(200f, 200f));
            hud.jumpGroup = jump.gameObject.AddComponent<CanvasGroup>();
            Img(jump, EnsureSprite("UI_Disc", 0f), new Color(1f, 0.72f, 0.15f, 0.35f), true);
            Sprite ring = EnsureSprite("UI_Ring", 0.84f);
            Img(Fill(jump, "Track"), ring, new Color(0f, 0f, 0f, 0.4f), false);
            hud.jumpFill = Img(Fill(jump, "Fill"), ring, new Color(1f, 0.8f, 0.25f), false);
            hud.jumpFill.type = Image.Type.Filled;
            hud.jumpFill.fillMethod = Image.FillMethod.Radial360;
            hud.jumpFill.fillOrigin = (int)Image.Origin360.Bottom;
            Text(race, Fill(jump, "Label"), "PULO", 36f, TextAlignmentOptions.Center);
            Hold(jump, TouchHoldButton.Kind.Jump);
            EditorUtility.SetDirty(hud);
        }

        private static void Hold(RectTransform r, TouchHoldButton.Kind kind)
        {
            TouchHoldButton b = r.gameObject.AddComponent<TouchHoldButton>();
            b.kind = kind;
            b.visual = r;
        }

        private static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 offset, Vector2 size)
        {
            RectTransform r = Child(parent, name).AddComponent<RectTransform>();
            r.anchorMin = r.anchorMax = r.pivot = anchor;
            r.anchoredPosition = offset;
            r.sizeDelta = size;
            return r;
        }

        private static RectTransform Fill(Transform parent, string name)
        {
            RectTransform r = Child(parent, name).AddComponent<RectTransform>();
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
            return r;
        }

        private static Image Img(RectTransform r, Sprite sprite, Color color, bool touch)
        {
            Image i = r.gameObject.AddComponent<Image>();
            i.sprite = sprite;
            i.color = color;
            i.raycastTarget = touch;
            return i;
        }

        private static TextMeshProUGUI Text(RaceHUD race, RectTransform r, string text, float size, TextAlignmentOptions align)
        {
            TextMeshProUGUI t = r.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = race.lapText.font;
            t.fontSharedMaterial = race.lapText.fontSharedMaterial;
            t.text = text;
            t.fontSize = size;
            t.alignment = align;
            t.raycastTarget = false;
            return t;
        }

        /// <summary>Disco (inner 0) ou anel branco com borda suave, 256 px.</summary>
        private static Sprite EnsureSprite(string name, float inner)
        {
            string path = SpriteDir + "/" + name + ".png";
            if (!File.Exists(path))
            {
                Directory.CreateDirectory(SpriteDir);
                const int n = 256;
                Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
                float outer = n * 0.5f - 2f;
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float d = new Vector2(x - n * 0.5f + 0.5f, y - n * 0.5f + 0.5f).magnitude;
                        float a = Mathf.Clamp01(outer - d);
                        if (inner > 0f) a *= Mathf.Clamp01(d - outer * inner);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);
                TextureImporter imp = (TextureImporter)AssetImporter.GetAtPath(path);
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // ------------------------------------------------------------------

        private static GameObject Child(Transform parent, string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        private static Transform Point(Transform parent, string name, Vector3 position)
        {
            Transform t = Child(parent, name).transform;
            t.position = position;
            return t;
        }

        private static void Remove(Transform root, string name)
        {
            List<GameObject> old = new List<GameObject>();
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) old.Add(t.gameObject);
            foreach (GameObject g in old)
                if (g != null) Object.DestroyImmediate(g);
        }
    }
}
