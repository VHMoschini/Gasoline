using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Gasoline.Core;
using Gasoline.UI;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Fluxo do jogo no celular: menu, garagem, escolha de fase, pausa e resultado, no visual do
    /// menu e da garagem. O gerador de mapas chama <see cref="InstallRaceMenus"/> em todo mapa.
    /// </summary>
    public static class MobileFlowSetup
    {
        public const string RaceMenusName = "RaceMenus";
        public const string StageSelectPath = "Assets/Scenes/StageSelect.unity";

        private const string FontPath = "Assets/UI/coolvetica condensed rg SDF.asset";
        private const string AccentsPath = "Assets/UI/coolvetica condensed rg Acentos SDF.asset";
        private const string TrapezoidPath = "Assets/Textures/UI/UI_Trapezoid.png";
        private const string PreviewDir = "Assets/Textures/StagePreviews";
        private const string Accents = "ÁÀÂÃÉÊÍÓÔÕÚÜÇáàâãéêíóôõúüçºª·";

        public static readonly Color Dark = new Color(0.008f, 0.043f, 0.063f, 1f);
        public static readonly Color Cream = new Color(0.996f, 0.965f, 0.788f, 1f);

        // botão secundário: um tom acima do painel, senão some no fundo escuro
        private static readonly Color Raised = new Color(0.07f, 0.13f, 0.17f, 1f);

        // referência das telas de menu existentes
        private static readonly Vector2 MenuReference = new Vector2(2556f, 1179f);

        // ------------------------------------------------------------------
        // Menus do Editor
        // ------------------------------------------------------------------

        [MenuItem("Gasoline/Fluxo mobile/Recriar a tela de escolha de fase", false, 80)]
        public static void BuildStageSelectMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) BuildStageSelect();
        }

        [MenuItem("Gasoline/Fluxo mobile/Instalar pausa e resultado no mapa aberto", false, 81)]
        public static void InstallInOpenScene()
        {
            RaceHUD hud = Object.FindFirstObjectByType<RaceHUD>();
            if (hud == null) { Debug.LogError("[MobileFlow] A cena aberta não tem RaceHUD."); return; }
            InstallRaceMenus(hud);
            EditorSceneManager.MarkSceneDirty(hud.gameObject.scene);
        }

        // ------------------------------------------------------------------
        // Corrida: pausa e resultado
        // ------------------------------------------------------------------

        public static void InstallRaceMenus(RaceHUD hud)
        {
            Transform canvas = hud.transform;
            Transform old = canvas.Find(RaceMenusName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            RaceMenuActions actions = canvas.GetComponent<RaceMenuActions>();

            FitSafeArea(hud.racePanel);
            Transform boost = canvas.Find("BoostHUD");
            if (boost != null) FitSafeArea(boost.gameObject);

            // ---------- pausa ----------
            RectTransform menus = Stretch(canvas, RaceMenusName);
            RacePauseMenu pause = menus.gameObject.AddComponent<RacePauseMenu>();

            RectTransform safe = Stretch(menus, "SafeArea");
            safe.gameObject.AddComponent<SafeAreaFitter>();
            // embaixo do cronômetro, longe dos polegares
            RectTransform bt = Rect(safe, "Bt_Pause", new Vector2(1f, 1f), new Vector2(-40f, -120f), new Vector2(110f, 96f));
            Image face = Img(bt, Trapezoid(), WithAlpha(Dark, 0.8f), true);
            face.pixelsPerUnitMultiplier = 2.4f;   // lados menos inclinados num botão estreito
            face.raycastPadding = new Vector4(-30f, -30f, -40f, -10f);
            for (int i = -1; i <= 1; i += 2)
                Img(Rect(bt, "Bar", new Vector2(0.5f, 0.5f), new Vector2(i * 11f, 0f), new Vector2(11f, 44f)), null, Cream, false);
            UnityEventTools.AddPersistentListener(MakeButton(bt, face).onClick, pause.Pause);
            pause.pauseButton = bt.gameObject;

            // ---------- voltar à pista, embaixo da pausa ----------
            RectTransform rs = Rect(safe, "Bt_Reset", new Vector2(1f, 1f), new Vector2(-40f, -228f), new Vector2(110f, 96f));
            Image rsFace = Img(rs, Trapezoid(), WithAlpha(Dark, 0.8f), true);
            rsFace.pixelsPerUnitMultiplier = 2.4f;
            rsFace.raycastPadding = new Vector4(-30f, -20f, -40f, 0f);
            Img(Rect(rs, "Icon", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(62f, 62f)), ResetIcon(), Cream, false);
            TextMeshProUGUI tip = Label(Rect(rs, "Label", new Vector2(0f, 0.5f), new Vector2(-250f, 0f), new Vector2(240f, 70f)), "PRESO?", 48f, TextAlignmentOptions.Right);
            ResetCarButton reset = menus.gameObject.AddComponent<ResetCarButton>();
            reset.group = rs.gameObject.AddComponent<CanvasGroup>();
            reset.label = tip.gameObject;
            tip.gameObject.SetActive(false);
            UnityEventTools.AddPersistentListener(MakeButton(rs, rsFace).onClick, reset.Press);

            RectTransform panel = Stretch(menus, "PausePanel");
            Img(panel, null, new Color(0f, 0f, 0f, 0.72f), true);   // também segura o toque do joystick
            pause.panel = panel.gameObject;
            Vector2 mid = new Vector2(0.5f, 0.5f);
            Header(Rect(panel, "Header", mid, new Vector2(0f, 330f), new Vector2(640f, 130f)), "PAUSA", 76f);
            UnityEventTools.AddPersistentListener(
                TextButton(Rect(panel, "Bt_Resume", mid, new Vector2(0f, 130f), new Vector2(620f, 140f)), "CONTINUAR", 64f, true).onClick, pause.Resume);
            UnityEventTools.AddPersistentListener(
                TextButton(Rect(panel, "Bt_Restart", mid, new Vector2(0f, -40f), new Vector2(620f, 130f)), "REINICIAR", 56f, false).onClick, actions.Restart);
            UnityEventTools.AddPersistentListener(
                TextButton(Rect(panel, "Bt_Stages", mid, new Vector2(0f, -200f), new Vector2(620f, 130f)), "TROCAR DE FASE", 56f, false).onClick, actions.GoToStageSelect);
            UnityEventTools.AddPersistentListener(
                TextButton(Rect(panel, "Bt_Menu", mid, new Vector2(0f, -360f), new Vector2(620f, 130f)), "MENU", 56f, false).onClick, actions.GoToMenu);
            panel.gameObject.SetActive(false);
            InstallPauseOptions(menus);

            // ---------- resultado ----------
            Transform results = hud.resultsPanel.transform;
            for (int i = results.childCount - 1; i >= 0; i--)
                if (results.GetChild(i) != hud.resultsText.transform) Object.DestroyImmediate(results.GetChild(i).gameObject);

            RectTransform card = Rect(results, "Card", mid, new Vector2(0f, 60f), new Vector2(1240f, 590f));
            Img(card, null, WithAlpha(Dark, 0.9f), false);
            card.SetAsFirstSibling();
            hud.resultsTitle = Header(Rect(results, "Header", mid, new Vector2(0f, 400f), new Vector2(760f, 150f)), "RESULTADO", 92f);

            RectTransform rows = hud.resultsText.rectTransform;
            rows.anchorMin = rows.anchorMax = rows.pivot = mid;
            rows.anchoredPosition = new Vector2(0f, 45f);
            rows.sizeDelta = new Vector2(1120f, 520f);
            Style(hud.resultsText, 56f, TextAlignmentOptions.TopLeft);
            hud.resultsText.lineSpacing = 22f;
            hud.resultsText.textWrappingMode = TextWrappingModes.NoWrap;

            UnityEventTools.AddPersistentListener(
                TextButton(Rect(results, "Bt_Again", mid, new Vector2(-450f, -360f), new Vector2(480f, 140f)), "CORRER DE NOVO", 54f, true).onClick, actions.Restart);
            UnityEventTools.AddPersistentListener(
                TextButton(Rect(results, "Bt_Stages", mid, new Vector2(50f, -360f), new Vector2(480f, 140f)), "TROCAR DE FASE", 54f, false).onClick, actions.GoToStageSelect);
            UnityEventTools.AddPersistentListener(
                TextButton(Rect(results, "Bt_Menu", mid, new Vector2(470f, -360f), new Vector2(320f, 140f)), "MENU", 54f, false).onClick, actions.GoToMenu);

            InstallCoins(hud);

            // o joystick cobre a tela inteira: resultado e pausa precisam vir depois dele
            results.SetAsLastSibling();
            menus.SetAsLastSibling();
            InstallIntro(hud);
            EditorUtility.SetDirty(hud);
        }

        /// <summary>Moedas ganhas, ao lado do título do resultado.</summary>
        public static void InstallCoins(RaceHUD hud)
        {
            Transform results = hud.resultsPanel.transform;
            Transform old = results.Find("Coins");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            RectTransform plate = Rect(results, "Coins", new Vector2(0.5f, 0.5f), new Vector2(620f, 400f), new Vector2(400f, 150f));
            Img(plate, Trapezoid(), Dark, false);
            hud.coinsPanel = plate.gameObject;
            hud.coinsText = CoinRow(plate, 76f);
            EditorUtility.SetDirty(hud);
        }

        /// <summary>Moeda à esquerda e número à direita, dentro de uma placa.</summary>
        private static TextMeshProUGUI CoinRow(RectTransform plate, float size)
        {
            float h = plate.sizeDelta.y;
            Img(Rect(plate, "Icon", new Vector2(0f, 0.5f), new Vector2(h * 0.42f, 0f), Vector2.one * h * 0.52f), CoinIcon(), Color.white, false);
            RectTransform r = Stretch(plate, "Text");
            r.offsetMin = new Vector2(h * 1.02f, 0f);
            r.offsetMax = new Vector2(-h * 0.35f, 0f);
            TextMeshProUGUI t = Label(r, "0", size, TextAlignmentOptions.Left);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.lineSpacing = -20f;
            return t;
        }

        /// <summary>Saldo no alto da garagem e botão de compra no carrossel de carros.</summary>
        public static void AddCoinsToGarage(Transform ui)
        {
            Transform nav = ui.Find("MobileNav");
            Transform old = nav.Find("Coins");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            RectTransform plate = Rect(nav, "Coins", new Vector2(1f, 1f), new Vector2(-60f, -60f), new Vector2(400f, 120f));
            Img(plate, Trapezoid(), Dark, false);
            plate.gameObject.AddComponent<CoinsLabel>().label = CoinRow(plate, 64f);

            foreach (CarrouselComponent c in ui.GetComponentsInChildren<CarrouselComponent>(true))
                if (new SerializedObject(c).FindProperty("isStore").boolValue || c.name == "SubCanvas_Carrousel_Carro") AddBuyButton(c);
        }

        private static void AddBuyButton(CarrouselComponent c)
        {
            Transform old = c.transform.Find("Bt_Buy");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            // ao lado do carrossel, sem cobrir a peça exposta
            Button buy = TextButton(Rect(c.transform, "Bt_Buy", new Vector2(0.5f, 0.5f), new Vector2(-735f, -440f), new Vector2(370f, 140f)), "COMPRAR", 54f, true);
            buy.GetComponentInChildren<TextMeshProUGUI>().lineSpacing = -20f;
            UnityEventTools.AddPersistentListener(buy.onClick, c.BuySelected);
            SerializedObject so = new SerializedObject(c);
            so.FindProperty("buyButton").objectReferenceValue = buy.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Moeda desenhada aqui, no estilo chapado do menu.</summary>
        private static Sprite CoinIcon()
        {
            const string path = "Assets/Textures/UI/UI_Moeda.png";
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(path) == null)
            {
                const int N = 128;
                Texture2D t = new Texture2D(N, N, TextureFormat.RGBA32, false);
                Color edge = new Color(0.85f, 0.5f, 0.05f), face = new Color(1f, 0.76f, 0.15f), shine = new Color(1f, 0.93f, 0.55f);
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        Vector2 p = new Vector2(x + 0.5f - N * 0.5f, y + 0.5f - N * 0.5f);
                        float d = p.magnitude;
                        Color c = Color.Lerp(face, edge, Mathf.Clamp01(d - 47f));
                        // miolo: um losango claro
                        c = Color.Lerp(shine, c, Mathf.Clamp01(Mathf.Abs(p.x) * 1.5f + Mathf.Abs(p.y) - 29f));
                        c.a = Mathf.Clamp01(62f - d);
                        t.SetPixel(x, y, c);
                    }
                File.WriteAllBytes(path, t.EncodeToPNG());
                Object.DestroyImmediate(t);
                AssetDatabase.ImportAsset(path);
                AsSprite(path, Vector4.zero);
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // ------------------------------------------------------------------
        // Opções: um prefab só, usado na pausa de cada mapa e no menu
        // ------------------------------------------------------------------

        private const string SettingsPath = "Assets/Prefabs/UI Structure/SettingsPanel.prefab";
        private const string SettingsName = "SettingsPanel";

        [MenuItem("Gasoline/Fluxo mobile/Recriar as opções e instalar no menu e nas fases", false, 83)]
        public static void InstallOptionsEverywhere()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildSettingsPanel();
            PatchMenuOptions();
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            {
                if (!s.enabled || !s.path.Contains("GS_Map_")) continue;
                Scene scene = EditorSceneManager.OpenScene(s.path);
                RaceHUD hud = Object.FindFirstObjectByType<RaceHUD>();
                Transform menus = hud != null ? hud.transform.Find(RaceMenusName) : null;
                if (menus == null) { Debug.LogError("[MobileFlow] Sem menu de pausa: " + s.path); continue; }
                InstallPauseOptions(menus);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }

        [MenuItem("Gasoline/Fluxo mobile/Instalar moedas na garagem e no resultado das fases", false, 84)]
        public static void InstallCoinsEverywhere()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EconomySetup.Build();
            Scene garage = EditorSceneManager.OpenScene("Assets/Scenes/Garage.unity");
            Transform ui = Find(garage, "UI");
            AddCoinsToGarage(ui);
            foreach (CarrouselComponent c in ui.GetComponentsInChildren<CarrouselComponent>(true))
                if (PrefabUtility.IsPartOfPrefabInstance(c)) PrefabUtility.RecordPrefabInstancePropertyModifications(c);
            EditorSceneManager.MarkSceneDirty(garage);
            EditorSceneManager.SaveScene(garage);
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            {
                if (!s.enabled || !s.path.Contains("GS_Map_")) continue;
                Scene scene = EditorSceneManager.OpenScene(s.path);
                InstallCoins(Object.FindFirstObjectByType<RaceHUD>());
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }

        public static GameObject BuildSettingsPanel()
        {
            GameObject go = new GameObject(SettingsName);
            RectTransform root = go.AddComponent<RectTransform>();
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            Img(root, null, new Color(0f, 0f, 0f, 0.86f), true);
            SettingsPanel s = go.AddComponent<SettingsPanel>();
            s.on = Cream;
            s.off = Raised;
            s.dark = Dark;

            Vector2 mid = new Vector2(0.5f, 0.5f);
            Img(Rect(root, "Card", mid, new Vector2(0f, 8f), new Vector2(1620f, 676f)), null, WithAlpha(Dark, 0.95f), false);
            Header(Rect(root, "Header", mid, new Vector2(0f, 420f), new Vector2(640f, 110f)), "OPÇÕES", 70f);

            Label(Rect(root, "ThrottleTitle", mid, new Vector2(-395f, 308f), new Vector2(740f, 56f)), "ACELERAÇÃO", 46f, TextAlignmentOptions.Center);
            RectTransform auto = Rect(root, "Bt_Auto", mid, new Vector2(-579.5f, 228f), new Vector2(359f, 94f));
            UnityEventTools.AddPersistentListener(TextButton(auto, "AUTOMÁTICA", 46f, true).onClick, s.SetAuto);
            RectTransform manual = Rect(root, "Bt_Manual", mid, new Vector2(-210.5f, 228f), new Vector2(359f, 94f));
            UnityEventTools.AddPersistentListener(TextButton(manual, "MANUAL", 46f, false).onClick, s.SetManual);
            s.autoFace = auto.GetComponent<Image>();
            s.manualFace = manual.GetComponent<Image>();
            s.autoLabel = auto.GetComponentInChildren<TextMeshProUGUI>();
            s.manualLabel = manual.GetComponentInChildren<TextMeshProUGUI>();
            s.throttleHint = Label(Rect(root, "ThrottleHint", mid, new Vector2(-395f, 154f), new Vector2(760f, 48f)), "", 34f, TextAlignmentOptions.Center);
            s.blurHint = Choice(root, "Blur", 395f, 308f, "MOTION BLUR", new[] { "LIGADO", "DESLIGADO" }, s.SetBlur, out s.blurFaces, out s.blurLabels);

            Label(Rect(root, "SteeringTitle", mid, new Vector2(0f, 86f), new Vector2(1240f, 56f)), "SENSIBILIDADE DA DIREÇÃO", 46f, TextAlignmentOptions.Center);
            StepButton(root, "Bt_Softer", new Vector2(-440f, 6f), false, s.Softer);
            StepButton(root, "Bt_Sharper", new Vector2(440f, 6f), true, s.Sharper);
            s.steps = new Image[GameSettings.MaxSteering];
            for (int i = 0; i < s.steps.Length; i++)
                s.steps[i] = Img(Rect(root, "Step" + (i + 1), mid, new Vector2((i - (s.steps.Length - 1) * 0.5f) * 130f, 6f), new Vector2(110f, 52f)), null, Cream, false);
            s.steeringHint = Label(Rect(root, "SteeringHint", mid, new Vector2(0f, -68f), new Vector2(1300f, 48f)), "", 36f, TextAlignmentOptions.Center);

            s.jumpHint = Choice(root, "Jump", -395f, -136f, "ALTURA DO PULO", new[] { "BAIXO", "NORMAL", "ALTO" }, s.SetJump, out s.jumpFaces, out s.jumpLabels);
            s.pushHint = Choice(root, "Push", 395f, -136f, "IMPULSO DO PULO", new[] { "SEM", "NORMAL", "FORTE" }, s.SetPush, out s.pushFaces, out s.pushLabels);

            UnityEventTools.AddPersistentListener(
                TextButton(Rect(root, "Bt_Close", mid, new Vector2(0f, -412f), new Vector2(520f, 120f)), "VOLTAR", 58f, true).onClick, s.Close);

            go.SetActive(false);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, SettingsPath);
            Object.DestroyImmediate(go);
            return prefab;
        }

        /// <summary>Meia linha das opções: título, dois ou três botões e a dica embaixo, que é o que devolve.</summary>
        private static TextMeshProUGUI Choice(Transform root, string id, float x, float y, string title, string[] names, UnityAction<int> action,
            out Image[] faces, out TextMeshProUGUI[] labels)
        {
            Vector2 mid = new Vector2(0.5f, 0.5f);
            Label(Rect(root, id + "Title", mid, new Vector2(x, y), new Vector2(740f, 56f)), title, 46f, TextAlignmentOptions.Center);
            faces = new Image[names.Length];
            labels = new TextMeshProUGUI[names.Length];
            float step = 738f / names.Length;
            for (int i = 0; i < names.Length; i++)
            {
                RectTransform r = Rect(root, "Bt_" + id + (i + 1), mid, new Vector2(x + (i - (names.Length - 1) * 0.5f) * step, y - 80f), new Vector2(step - 10f, 94f));
                UnityEventTools.AddIntPersistentListener(TextButton(r, names[i], 46f, false).onClick, action, i + 1);
                faces[i] = r.GetComponent<Image>();
                labels[i] = r.GetComponentInChildren<TextMeshProUGUI>();
            }
            return Label(Rect(root, id + "Hint", mid, new Vector2(x, y - 154f), new Vector2(760f, 48f)), "", 34f, TextAlignmentOptions.Center);
        }

        private static void StepButton(Transform parent, string name, Vector2 at, bool plus, UnityAction action)
        {
            RectTransform r = Rect(parent, name, new Vector2(0.5f, 0.5f), at, new Vector2(150f, 100f));
            Image face = Img(r, Trapezoid(), Raised, true);
            face.pixelsPerUnitMultiplier = 2.4f;
            face.raycastPadding = Vector4.one * -15f;
            Vector2 mid = new Vector2(0.5f, 0.5f);
            Img(Rect(r, "H", mid, Vector2.zero, new Vector2(50f, 11f)), null, Cream, false);
            if (plus) Img(Rect(r, "V", mid, Vector2.zero, new Vector2(11f, 50f)), null, Cream, false);
            UnityEventTools.AddPersistentListener(MakeButton(r, face).onClick, action);
        }

        private static SettingsPanel AddSettings(Transform parent)
        {
            Transform old = parent.Find(SettingsName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SettingsPath);
            if (prefab == null) prefab = BuildSettingsPanel();
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetAsLastSibling();
            return go.GetComponent<SettingsPanel>();
        }

        /// <summary>Botão OPÇÕES no painel de pausa. Fica dentro dele: fechar a pausa fecha as opções.</summary>
        public static void InstallPauseOptions(Transform menus)
        {
            Transform panel = menus.Find("PausePanel");
            Transform old = panel.Find("Bt_Options");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            SettingsPanel settings = AddSettings(panel);

            RectTransform options = Rect(panel, "Bt_Options", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620f, 120f));
            UnityEventTools.AddPersistentListener(TextButton(options, "OPÇÕES", 56f, false).onClick, settings.Open);
            settings.transform.SetAsLastSibling();

            Place(panel, "Header", 400f, 130f);
            Place(panel, "Bt_Resume", 235f, 130f);
            Place(panel, "Bt_Options", 85f, 120f);
            Place(panel, "Bt_Restart", -60f, 120f);
            Place(panel, "Bt_Stages", -205f, 120f);
            Place(panel, "Bt_Menu", -350f, 120f);
        }

        private static void Place(Transform panel, string name, float y, float height)
        {
            RectTransform r = (RectTransform)panel.Find(name);
            r.anchoredPosition = new Vector2(0f, y);
            r.sizeDelta = new Vector2(r.sizeDelta.x, height);
        }

        /// <summary>Botão no canto do menu inicial. O resto da tela continua sendo "toque para jogar".</summary>
        public static void PatchMenuOptions()
        {
            Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/Menu.unity");
            Transform old = Find(scene, "Options");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            Transform inside = Find(scene, "Dinamic_Elements/Canvas").Find("Options");
            if (inside != null) Object.DestroyImmediate(inside.gameObject);

            // Canvas próprio: o do menu fica na câmera, e o desfoque dela borrava as letras
            GameObject go = new GameObject("Options");
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -1;   // atrás do fade de troca de cena
            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            Transform root = go.transform;
            RectTransform safe = Stretch(root, "SafeArea");
            safe.gameObject.AddComponent<SafeAreaFitter>();
            Button open = TextButton(Rect(safe, "Bt_Options", Vector2.one, new Vector2(-60f, -60f), new Vector2(330f, 120f)), "OPÇÕES", 50f, false);
            UnityEventTools.AddPersistentListener(open.onClick, AddSettings(root).Open);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        // ------------------------------------------------------------------
        // Abertura: cortes do mapa antes da contagem
        // ------------------------------------------------------------------

        public const string IntroPath = "Assets/Generated/Config/MapIntros.asset";

        [MenuItem("Gasoline/Fluxo mobile/Instalar abertura e botão de pulo no mapa aberto", false, 82)]
        public static void InstallIntroAndJump()
        {
            RaceHUD hud = Object.FindFirstObjectByType<RaceHUD>();
            if (hud == null) { Debug.LogError("[MobileFlow] A cena aberta não tem RaceHUD."); return; }
            InstallIntro(hud);
            BoostHUD boost = hud.GetComponentInChildren<BoostHUD>(true);
            if (boost != null) BoostCombatSetup.AddJumpButton(boost, hud);
            EditorSceneManager.MarkSceneDirty(hud.gameObject.scene);
        }

        /// <summary>Fica logo abaixo da pausa: cobre joystick e botões, mas o painel de pausa abre por cima.</summary>
        public static void InstallIntro(RaceHUD hud)
        {
            Transform canvas = hud.transform;
            Transform old = canvas.Find("MapIntro");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            MapIntroShots shots = AssetDatabase.LoadAssetAtPath<MapIntroShots>(IntroPath);
            if (shots == null)
            {
                shots = ScriptableObject.CreateInstance<MapIntroShots>();
                AssetDatabase.CreateAsset(shots, IntroPath);
            }

            RectTransform root = Stretch(canvas, "MapIntro");
            MapIntro intro = root.gameObject.AddComponent<MapIntro>();
            intro.shots = shots;
            RectTransform view = Stretch(root, "View");
            Img(view, null, Color.clear, true);   // recebe o toque que pula
            intro.view = view.gameObject;
            intro.barTop = Bar(view, "BarTop", 1f);
            intro.barBottom = Bar(view, "BarBottom", 0f);

            RectTransform safe = Stretch(view, "SafeArea");
            FitSafeArea(safe.gameObject);
            intro.title = Label(Rect(safe, "Title", Vector2.zero, new Vector2(60f, 72f), new Vector2(1500f, 110f)), "", 96f, TextAlignmentOptions.BottomLeft);
            intro.caption = Label(Rect(safe, "Caption", Vector2.zero, new Vector2(63f, 26f), new Vector2(1500f, 54f)), "", 44f, TextAlignmentOptions.BottomLeft);
            Label(Rect(safe, "Skip", new Vector2(1f, 0f), new Vector2(-60f, 26f), new Vector2(700f, 56f)), "TOQUE PARA PULAR", 40f, TextAlignmentOptions.BottomRight);

            Transform menus = canvas.Find(RaceMenusName), boost = canvas.Find("BoostHUD");
            List<GameObject> hide = new List<GameObject> { hud.racePanel };
            if (boost != null) hide.Add(boost.gameObject);
            if (menus != null)
            {
                hide.Add(menus.Find("SafeArea").gameObject);
                root.SetSiblingIndex(menus.GetSiblingIndex());
            }
            intro.hideDuring = hide.ToArray();
            EditorUtility.SetDirty(hud);
        }

        private static RectTransform Bar(Transform parent, string name, float y)
        {
            RectTransform r = Stretch(parent, name);
            r.anchorMin = new Vector2(0f, y > 0.5f ? 0.92f : 0f);
            r.anchorMax = new Vector2(1f, y > 0.5f ? 1f : 0.18f);
            r.pivot = new Vector2(0.5f, y);
            r.offsetMin = r.offsetMax = Vector2.zero;
            Img(r, null, Color.black, false);
            return r;
        }

        // ------------------------------------------------------------------
        // Escolha de fase
        // ------------------------------------------------------------------

        public static void BuildStageSelect()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.cullingMask = 0;
            camGo.AddComponent<AudioListener>();

            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();

            GameObject manager = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI Structure/SceneManager.prefab"));
            SceneLoader loader = manager.GetComponent<SceneLoader>();

            GameObject canvasGo = new GameObject("UI");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = MenuReference;
            scaler.matchWidthOrHeight = 0f;
            canvasGo.AddComponent<GraphicRaycaster>();

            StageSelectScreen screen = canvasGo.AddComponent<StageSelectScreen>();
            TrackSelectButton starter = canvasGo.AddComponent<TrackSelectButton>();
            starter.sceneLoader = loader;
            screen.starter = starter;
            screen.catalog = AssetDatabase.LoadAssetAtPath<TrackCatalog>("Assets/Generated/Config/TrackCatalog.asset");
            screen.trackIds = new List<string> { "neontouge", "neonkaiju", "avalanche", "ferrovelho", "cozinha" };
            starter.catalog = screen.catalog;

            // mesma composição do menu: cena à direita, recorte escuro à esquerda
            RectTransform previewRect = Rect(canvasGo.transform, "Preview", new Vector2(0.5f, 0.5f), Vector2.zero, MenuReference);
            screen.preview = Img(previewRect, null, Color.white, false);
            screen.previewFitter = previewRect.gameObject.AddComponent<AspectRatioFitter>();
            screen.previewFitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            screen.previewFitter.aspectRatio = 16f / 9f;
            Img(Stretch(canvasGo.transform, "BG"), AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/UI 1.png"), Color.white, false);

            RectTransform safe = Stretch(canvasGo.transform, "SafeArea");
            safe.gameObject.AddComponent<SafeAreaFitter>();

            Vector2 topLeft = new Vector2(0f, 1f), bottomLeft = Vector2.zero, bottomRight = new Vector2(1f, 0f);
            Button back = TextButton(Rect(safe, "Bt_Back", topLeft, new Vector2(60f, -60f), new Vector2(330f, 120f)), "GARAGEM", 50f, false);
            UnityEventTools.AddStringPersistentListener(back.onClick, loader.FadeToLevel, "Garage");
            canvasGo.AddComponent<BackKeyButton>().button = back;

            Label(Rect(safe, "Title", topLeft, new Vector2(110f, -225f), new Vector2(700f, 80f)), "ESCOLHA A FASE", 56f, TextAlignmentOptions.Left);

            screen.nameText = Label(Rect(safe, "StageName", bottomLeft, new Vector2(110f, 330f), new Vector2(900f, 170f)), "", 150f, TextAlignmentOptions.BottomLeft);
            screen.infoText = Label(Rect(safe, "StageInfo", bottomLeft, new Vector2(110f, 262f), new Vector2(900f, 60f)), "", 48f, TextAlignmentOptions.Left);
            screen.infoText.color = new Color(1f, 0.714f, 0.153f);
            screen.descriptionText = Label(Rect(safe, "StageDescription", bottomLeft, new Vector2(110f, 80f), new Vector2(860f, 170f)), "", 44f, TextAlignmentOptions.TopLeft);

            Button race = TextButton(Rect(safe, "Bt_Race", bottomRight, new Vector2(-70f, 70f), new Vector2(560f, 170f)), "CORRER", 92f, true);
            UnityEventTools.AddPersistentListener(race.onClick, screen.Race);

            screen.previousArrow = Arrow(safe, "Left_Arrow", new Vector2(1f, 0.5f), new Vector2(-1130f, 0f), -1f, screen.Previous);
            screen.nextArrow = Arrow(safe, "Right_Arrow", new Vector2(1f, 0.5f), new Vector2(-70f, 0f), 1f, screen.Next);
            screen.pageText = Label(Rect(safe, "Page", new Vector2(1f, 1f), new Vector2(-70f, -70f), new Vector2(200f, 60f)), "", 50f, TextAlignmentOptions.Right);

            EditorSceneManager.SaveScene(scene, StageSelectPath);
        }

        public static Sprite ImportPreview(string trackId)
        {
            string path = PreviewDir + "/" + trackId + ".png";
            AssetDatabase.ImportAsset(path);
            AsSprite(path, Vector4.zero);
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            TrackCatalog catalog = AssetDatabase.LoadAssetAtPath<TrackCatalog>("Assets/Generated/Config/TrackCatalog.asset");
            catalog.Find(trackId).preview = sprite;
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            return sprite;
        }

        // ------------------------------------------------------------------
        // Menu e garagem (cenas feitas à mão: só acrescenta e corrige, não recria)
        // ------------------------------------------------------------------

        public static void PatchMenu()
        {
            Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/Menu.unity");
            Transform canvas = Find(scene, "Dinamic_Elements/Canvas");
            TextMeshProUGUI hint = canvas.Find("Text (TMP)").GetComponent<TextMeshProUGUI>();
            hint.text = "Toque para jogar";
            hint.fontSize = 60f;   // 36 dava 2 mm de altura no celular
            hint.rectTransform.sizeDelta = new Vector2(hint.rectTransform.sizeDelta.x, 80f);
            if (canvas.GetComponent<BackKeyButton>() == null) canvas.gameObject.AddComponent<BackKeyButton>();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        public static void PatchGarage()
        {
            Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/Garage.unity");
            Transform ui = Find(scene, "UI");
            SceneLoader loader = Find(scene, "SceneManager").GetComponent<SceneLoader>();
            Sprite arrow = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/jogar.png");

            foreach (string stage in new[] { "OficinaUI", "VendedorUI", "SaidaUI" })
            {
                Transform root = ui.Find(stage);
                foreach (Image i in root.Find("Stage_Header/Arrows").GetComponentsInChildren<Image>(true))
                    i.raycastPadding = Vector4.one * -230f;   // a seta é pequena: aumenta só a área do toque
                Transform menu = root.Find("Horizontal_Menu");
                if (menu != null) PatchCategories(menu);
            }

            CarrouselComponent[] carousels = ui.GetComponentsInChildren<CarrouselComponent>(true);
            foreach (CarrouselComponent c in carousels) PatchCarousel(c, arrow);

            // a saída levava para a cena antiga "Map"
            Transform exitUi = ui.Find("SaidaUI");
            Button exit = exitUi.Find("Bt_Exit").GetComponent<Button>();
            Clear(exit.onClick);
            UnityEventTools.AddStringPersistentListener(exit.onClick, loader.FadeToLevel, "StageSelect");
            exit.transform.SetAsFirstSibling();   // ocupa quase a tela toda: não pode cobrir as setas
            SerializedObject key = new SerializedObject(exitUi.Find("Instructions/Exit").GetComponent<KeyBinder>());
            key.FindProperty("bindings.Array.data[0].callback.m_PersistentCalls.m_Calls.Array.data[0].m_Arguments.m_StringArgument").stringValue = "StageSelect";
            key.ApplyModifiedPropertiesWithoutUndo();

            Transform oldNav = ui.Find("MobileNav");
            if (oldNav != null) Object.DestroyImmediate(oldNav.gameObject);
            RectTransform nav = Stretch(ui, "MobileNav");
            nav.gameObject.AddComponent<SafeAreaFitter>();
            Button back = TextButton(Rect(nav, "Bt_Menu", new Vector2(0f, 1f), new Vector2(60f, -60f), new Vector2(270f, 120f)), "MENU", 50f, false);
            UnityEventTools.AddStringPersistentListener(back.onClick, loader.FadeToLevel, "Menu");
            nav.gameObject.AddComponent<BackKeyButton>().button = back;
            Button race = TextButton(Rect(nav, "Bt_Race", new Vector2(1f, 0f), new Vector2(-70f, 70f), new Vector2(480f, 150f)), "CORRER", 80f, true);
            UnityEventTools.AddStringPersistentListener(race.onClick, loader.FadeToLevel, "StageSelect");

            AddCoinsToGarage(ui);

            // os carrosséis são instâncias de prefab: sem registrar, a mudança some ao salvar
            foreach (Component c in ui.GetComponentsInChildren<Component>(true))
            {
                if (c == null || !PrefabUtility.IsPartOfPrefabInstance(c)) continue;
                PrefabUtility.RecordPrefabInstancePropertyModifications(c);
                PrefabUtility.RecordPrefabInstancePropertyModifications(c.gameObject);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>Os quatro ícones da esquerda: antes só as setinhas trocavam de categoria.</summary>
        private static void PatchCategories(Transform menu)
        {
            ObjectProfileController controller = menu.GetComponent<ObjectProfileController>();
            menu.localScale = Vector3.one * 1.2f;

            List<Transform> boxes = new List<Transform>();
            foreach (Transform t in menu.Find("Base_Menu")) boxes.Add(t);
            boxes.Sort((a, b) => b.localPosition.y.CompareTo(a.localPosition.y));   // de cima para baixo, como os perfis

            foreach (Transform icon in menu)
            {
                if (!icon.name.StartsWith("Icon_")) continue;
                foreach (string layer in new[] { "OnHold", "Selected" })
                    icon.Find(layer).GetComponent<Image>().raycastTarget = false;
                Step(icon.Find("Arrows/Upper_Arrow"), controller.DecrementObjProfile);
                Step(icon.Find("Arrows/Botton_Arrow"), controller.IncrementObjProfile);
            }

            for (int i = 0; i < boxes.Count; i++)
            {
                Image face = boxes[i].GetComponent<Image>();
                face.raycastPadding = new Vector4(-60f, -9f, -40f, -9f);
                Button b = boxes[i].GetComponent<Button>();
                if (b == null) b = MakeButton((RectTransform)boxes[i], face);
                Clear(b.onClick);
                UnityEventTools.AddIntPersistentListener(b.onClick, controller.SetObjProfile, i);
            }
        }

        private static void Step(Transform arrow, UnityAction action)
        {
            if (arrow == null) return;
            Image face = arrow.GetComponent<Image>();
            face.raycastPadding = new Vector4(-200f, -40f, -200f, -160f);
            Button b = arrow.GetComponent<Button>();
            if (b == null) b = MakeButton((RectTransform)arrow, face);
            Clear(b.onClick);
            UnityEventTools.AddPersistentListener(b.onClick, action);
        }

        private static void PatchCarousel(CarrouselComponent c, Sprite arrow)
        {
            Transform arrows = c.transform.Find("Carrousel/Carrousel_Component/Arrows");
            foreach (string side in new[] { "Right_Arrow", "Left_Arrow" })
            {
                bool right = side == "Right_Arrow";
                RectTransform r = (RectTransform)arrows.Find(side);
                Image face = r.GetComponent<Image>();
                if (r.GetComponent<Button>() == null || face.sprite == null)
                {
                    // nas peças as setas existiam apagadas e sem ação: iguais às da cor
                    r.anchoredPosition = new Vector2(right ? 435f : -448f, -114f);
                    r.localScale = new Vector3(right ? 0.5f : -0.5f, 0.5f, 0.5f);
                    face.sprite = arrow;
                    face.color = Color.white;
                    r.gameObject.SetActive(true);
                    Button b = r.GetComponent<Button>();
                    if (b == null) b = MakeButton(r, face);
                    Clear(b.onClick);
                    UnityEventTools.AddBoolPersistentListener(b.onClick, c.RollItemsPublic, !right);
                }
                face.raycastPadding = Vector4.one * -50f;
            }

        }

        /// <summary>Aviso de carga no prefab do fade, e registro de toque desligado (custa quadros no aparelho).</summary>
        public static void PatchPrefabs()
        {
            const string managerPath = "Assets/Prefabs/UI Structure/SceneManager.prefab";
            GameObject manager = PrefabUtility.LoadPrefabContents(managerPath);
            Transform canvas = manager.transform.Find("Canvas");
            Transform old = canvas.Find("Loading");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            TextMeshProUGUI label = Label(Rect(canvas, "Loading", new Vector2(1f, 0f), new Vector2(-110f, 80f), new Vector2(700f, 90f)),
                                          "CARREGANDO...", 60f, TextAlignmentOptions.Right);
            label.gameObject.SetActive(false);
            SerializedObject so = new SerializedObject(manager.GetComponent<SceneLoader>());
            so.FindProperty("loadingLabel").objectReferenceValue = label.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(manager, managerPath);
            PrefabUtility.UnloadPrefabContents(manager);

            const string joyPath = "Assets/Prefabs/UI Gameplay/Joystick.prefab";
            GameObject joy = PrefabUtility.LoadPrefabContents(joyPath);
            joy.GetComponentInChildren<VirtualJoystick>(true).showDebugLogs = false;
            PrefabUtility.SaveAsPrefabAsset(joy, joyPath);
            PrefabUtility.UnloadPrefabContents(joy);

            const string inputPath = "Assets/Prefabs/UI Gameplay/InputManager.prefab";
            GameObject input = PrefabUtility.LoadPrefabContents(inputPath);
            input.GetComponent<InputManager>().showDebugLogs = false;
            PrefabUtility.SaveAsPrefabAsset(input, inputPath);
            PrefabUtility.UnloadPrefabContents(input);
        }

        // ------------------------------------------------------------------
        // Peças de interface
        // ------------------------------------------------------------------

        /// <summary>
        /// A fonte do menu só tinha letras sem acento, e o "Í" de SAÍDA saía em outra fonte.
        /// Os acentos vêm do mesmo arquivo de fonte, como reserva.
        /// </summary>
        public static void EnsureAccents()
        {
            TMP_FontAsset main = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            TMP_FontAsset extra = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AccentsPath);
            if (extra == null)
            {
                Font source = AssetDatabase.LoadAssetAtPath<Font>("Assets/UI/coolvetica condensed rg.otf");
                extra = TMP_FontAsset.CreateFontAsset(source, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 512);
                string missing;
                extra.TryAddCharacters(Accents, out missing);
                if (!string.IsNullOrEmpty(missing)) Debug.LogWarning("[MobileFlow] Sem desenho na fonte: " + missing);
                extra.atlasPopulationMode = AtlasPopulationMode.Static;
                AssetDatabase.CreateAsset(extra, AccentsPath);
                extra.material.name = "Acentos Material";
                extra.atlasTexture.name = "Acentos Atlas";
                AssetDatabase.AddObjectToAsset(extra.material, extra);
                AssetDatabase.AddObjectToAsset(extra.atlasTexture, extra);
            }
            if (main.fallbackFontAssetTable == null) main.fallbackFontAssetTable = new List<TMP_FontAsset>();
            if (!main.fallbackFontAssetTable.Contains(extra)) main.fallbackFontAssetTable.Insert(0, extra);
            EditorUtility.SetDirty(main);
            EditorUtility.SetDirty(extra);
            AssetDatabase.SaveAssets();
        }

        private static GameObject Arrow(Transform parent, string name, Vector2 anchor, Vector2 offset, float flip, UnityAction action)
        {
            RectTransform r = Rect(parent, name, anchor, offset, new Vector2(130f, 130f));
            r.localScale = new Vector3(flip, 1f, 1f);
            Image face = Img(r, AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/jogar.png"), Cream, true);
            face.raycastPadding = Vector4.one * -40f;
            UnityEventTools.AddPersistentListener(MakeButton(r, face).onClick, action);
            return r.gameObject;
        }

        private static TextMeshProUGUI Header(RectTransform r, string text, float size)
        {
            Img(r, Trapezoid(), Dark, false);
            return Label(Stretch(r, "Text"), text, size, TextAlignmentOptions.Center);
        }

        private static Button TextButton(RectTransform r, string text, float size, bool primary)
        {
            Image face = Img(r, Trapezoid(), primary ? Cream : Raised, true);
            face.raycastPadding = Vector4.one * -8f;
            TextMeshProUGUI label = Label(Stretch(r, "Text"), text, size, TextAlignmentOptions.Center);
            if (primary) label.color = Dark;
            return MakeButton(r, face);
        }

        private static Button MakeButton(RectTransform r, Image face)
        {
            Button b = r.gameObject.AddComponent<Button>();
            b.targetGraphic = face;
            ColorBlock c = b.colors;
            c.pressedColor = new Color(0.65f, 0.65f, 0.65f, 1f);
            c.selectedColor = Color.white;   // no toque o último botão ficaria marcado
            b.colors = c;
            Navigation n = b.navigation;
            n.mode = Navigation.Mode.None;
            b.navigation = n;
            return b;
        }

        private static TextMeshProUGUI Label(RectTransform r, string text, float size, TextAlignmentOptions align)
        {
            TextMeshProUGUI t = r.gameObject.AddComponent<TextMeshProUGUI>();
            t.text = text;
            Style(t, size, align);
            return t;
        }

        private static void Style(TMP_Text t, float size, TextAlignmentOptions align)
        {
            t.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            t.fontSharedMaterial = t.font.material;
            t.fontSize = size;
            t.alignment = align;
            t.color = Cream;
            t.raycastTarget = false;
        }

        private static Image Img(RectTransform r, Sprite sprite, Color color, bool touch)
        {
            Image i = r.gameObject.AddComponent<Image>();
            i.sprite = sprite;
            i.color = color;
            i.raycastTarget = touch;
            i.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            return i;
        }

        private static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 offset, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform r = go.AddComponent<RectTransform>();
            r.anchorMin = r.anchorMax = r.pivot = anchor;
            r.anchoredPosition = offset;
            r.sizeDelta = size;
            return r;
        }

        private static RectTransform Stretch(Transform parent, string name)
        {
            RectTransform r = Rect(parent, name, Vector2.zero, Vector2.zero, Vector2.zero);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
            return r;
        }

        private static void FitSafeArea(GameObject go)
        {
            if (go.GetComponent<SafeAreaFitter>() == null) go.AddComponent<SafeAreaFitter>();
        }

        private static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }

        private static void Clear(UnityEventBase e)
        {
            for (int i = e.GetPersistentEventCount() - 1; i >= 0; i--) UnityEventTools.RemovePersistentListener(e, i);
        }

        private static Transform Find(Scene scene, string path)
        {
            int cut = path.IndexOf('/');
            string rootName = cut < 0 ? path : path.Substring(0, cut);
            foreach (GameObject g in scene.GetRootGameObjects())
                if (g.name == rootName) return cut < 0 ? g.transform : g.transform.Find(path.Substring(cut + 1));
            return null;
        }

        /// <summary>O trapézio da garagem em branco, para poder pintar: o original é quase preto.</summary>
        /// <summary>Seta em círculo, desenhada aqui para não depender de fonte.</summary>
        private static Sprite ResetIcon()
        {
            const string path = "Assets/Textures/UI/UI_Reset.png";
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(path) == null)
            {
                const int N = 128;
                Texture2D t = new Texture2D(N, N, TextureFormat.RGBA32, false);
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float hit = 0f;
                        for (int s = 0; s < 16; s++)
                        {
                            Vector2 p = new Vector2((x + (s % 4 + 0.5f) / 4f) / N - 0.5f, (y + (s / 4 + 0.5f) / 4f) / N - 0.5f);
                            float a = Mathf.Repeat(Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg, 360f);
                            bool ring = Mathf.Abs(p.magnitude - 0.31f) < 0.065f && (a > 80f || a < 20f);
                            // ponta: triângulo no fim do arco, virado no sentido do relógio
                            Vector2 q = p - new Vector2(0.31f * Mathf.Cos(80f * Mathf.Deg2Rad), 0.31f * Mathf.Sin(80f * Mathf.Deg2Rad));
                            bool tip = q.x > -0.02f && q.x < 0.22f && Mathf.Abs(q.y) < 0.17f * (1f - (q.x + 0.02f) / 0.24f);
                            if (ring || tip) hit += 1f / 16f;
                        }
                        t.SetPixel(x, y, new Color(1f, 1f, 1f, hit));
                    }
                File.WriteAllBytes(path, t.EncodeToPNG());
                Object.DestroyImmediate(t);
                AssetDatabase.ImportAsset(path);
                AsSprite(path, Vector4.zero);
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Sprite Trapezoid()
        {
            if (!File.Exists(TrapezoidPath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(TrapezoidPath));
                const int w = 256, h = 128;
                const float slant = 48f, corner = 7f;
                Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                // semiplanos do trapézio, encolhidos pelo raio: o que sobra arredonda os cantos
                Vector2 n = new Vector2(-h, slant).normalized;
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float px = Mathf.Min(x + 0.5f, w - x - 0.5f), py = y + 0.5f;
                        float side = Vector2.Dot(new Vector2(px, py), n) + corner + 1f;
                        float flat = Mathf.Max(corner + 1f - py, py - (h - corner - 1f));
                        float d = new Vector2(Mathf.Max(side, 0f), Mathf.Max(flat, 0f)).magnitude - corner;
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d)));
                    }
                File.WriteAllBytes(TrapezoidPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(TrapezoidPath);
                AsSprite(TrapezoidPath, new Vector4(64f, 0f, 64f, 0f));
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(TrapezoidPath);
        }

        private static void AsSprite(string path, Vector4 border)
        {
            TextureImporter imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spriteBorder = border;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.SaveAndReimport();
        }
    }
}
