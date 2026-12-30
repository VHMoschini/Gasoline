using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Gasoline.Core;

namespace Gasoline.FX
{
    /// <summary>
    /// Qualidade e resolução conforme a opção do jogador (GameSettings.Quality) e o contador de quadros.
    ///
    ///   Baixa: perfil Low, até 720 linhas.   Média: perfil Medium, até 1080.   Alta: perfil Very High, tela cheia.
    ///   Automática: começa pelo aparelho e desce um degrau se a corrida ficou lenta.
    ///
    /// A Automática mede durante a corrida e só troca quando outra cena abre, para a imagem não mudar com o carro andando.
    /// Ela nunca sobe sozinha: tocar em AUTOMÁTICA de novo recomeça a medida.
    /// No Editor e no PC a Automática não mexe em nada, e a resolução só muda em celular.
    /// </summary>
    public class GraphicsTuner : MonoBehaviour
    {
        // perfis de ProjectSettings/QualitySettings
        private const int LowLevel = 1, MediumLevel = 2, HighLevel = 4;
        private static readonly int[] StepLevel = { MediumLevel, MediumLevel, LowLevel, LowLevel };
        private static readonly int[] StepLines = { 1080, 900, 720, 600 };
        private const int WeakStart = 2;
        /// <summary>Segundos de corrida para a medida valer, e quadros por segundo abaixo dos quais desce um ou dois degraus.</summary>
        public const float MinSeconds = 20f, SlowFps = 50f, VerySlowFps = 35f;

        private static GraphicsTuner _me;
        private static int _original = -1;

        private float _raceTime, _shownTime, _worst, _worstAge;
        private int _raceFrames, _shownFrames;
        private Canvas _canvas;
        private TextMeshProUGUI _text;

        /// <summary>Linhas pedidas agora (0 = tela cheia).</summary>
        public static int Lines { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            _original = QualitySettings.GetQualityLevel();
            GameObject go = new GameObject("GraphicsTuner");
            DontDestroyOnLoad(go);
            _me = go.AddComponent<GraphicsTuner>();
            Apply();
        }

        private void OnEnable() { SceneManager.sceneLoaded += OnScene; }
        private void OnDisable() { SceneManager.sceneLoaded -= OnScene; }

        private void OnDestroy()
        {
            // no Editor o perfil trocado ficaria salvo no projeto
            if (Application.isEditor && _original >= 0) QualitySettings.SetQualityLevel(_original, true);
        }

        private void OnScene(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            if (Application.isMobilePlatform && GameSettings.Quality == GameSettings.AutoQuality
                && Screen.currentResolution.refreshRateRatio.value > 55.0)
            {
                int step = NextStep(AutoStep, _raceFrames, _raceTime);
                if (step != AutoStep) { GameSettings.AutoQualityStep = step; Apply(); }
            }
            _raceFrames = 0;
            _raceTime = _worst = 0f;
        }

        /// <summary>Degrau da Automática depois de uma corrida com esta medida.</summary>
        public static int NextStep(int step, int frames, float seconds)
        {
            if (seconds < MinSeconds) return step;
            float fps = frames / seconds;
            int down = fps < VerySlowFps ? 2 : fps < SlowFps ? 1 : 0;
            return Mathf.Min(step + down, StepLevel.Length - 1);
        }

        private static int AutoStep
        {
            get
            {
                int saved = GameSettings.AutoQualityStep;
                if (saved >= 0) return Mathf.Min(saved, StepLevel.Length - 1);
                bool weak = SystemInfo.systemMemorySize < 3500 || SystemInfo.processorCount <= 4;
                return weak ? WeakStart : 0;
            }
        }

        /// <summary>Aplica a opção atual. O painel chama a cada toque.</summary>
        public static void Apply()
        {
            int level, lines;
            switch (GameSettings.Quality)
            {
                case 2: level = LowLevel; lines = 720; break;
                case 3: level = MediumLevel; lines = 1080; break;
                case 4: level = HighLevel; lines = 0; break;
                default:
                    if (Application.isMobilePlatform) { level = StepLevel[AutoStep]; lines = StepLines[AutoStep]; }
                    else { level = _original; lines = 0; }
                    break;
            }
            if (level >= 0 && QualitySettings.GetQualityLevel() != level) QualitySettings.SetQualityLevel(level, true);
            Lines = lines;
            if (!Application.isMobilePlatform) return;

            Vector2Int size = Size(Screen.width, Screen.height, Display.main.systemWidth, Display.main.systemHeight, lines);
            if (size.x != Screen.width || size.y != Screen.height) Screen.SetResolution(size.x, size.y, true);
        }

        /// <summary>Tamanho deitado com no máximo tantas linhas, na proporção da tela atual e sem passar do aparelho.</summary>
        public static Vector2Int Size(int width, int height, int systemWidth, int systemHeight, int lines)
        {
            int full = Mathf.Min(systemWidth, systemHeight);
            int h = lines > 0 ? Mathf.Min(lines, full) : full;
            float aspect = (float)Mathf.Max(width, height) / Mathf.Max(1, Mathf.Min(width, height));
            return new Vector2Int(Mathf.RoundToInt(h * aspect * 0.5f) * 2, h);
        }

        /// <summary>Como está agora, para a dica das opções e o contador.</summary>
        public static string Describe()
        {
            FXQuality.Tier tier = FXQuality.Current;
            string name = tier == FXQuality.Tier.Low ? "Baixa" : tier == FXQuality.Tier.Mid ? "Média" : "Alta";
            int full = Application.isMobilePlatform ? Mathf.Min(Display.main.systemWidth, Display.main.systemHeight) : Screen.height;
            return name + ", " + (Application.isMobilePlatform && Lines > 0 ? Mathf.Min(Lines, full) : full) + "p";
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            RaceDirector d = RaceDirector.Instance;
            // travada longa é carregamento ou o jogo voltando do fundo, não lentidão
            if (d != null && d.IsRacing && Time.timeScale > 0f && dt < 0.25f) { _raceTime += dt; _raceFrames++; }

            bool show = GameSettings.ShowFps;
            if (_canvas == null) { if (!show) return; BuildCounter(); }
            if (_canvas.gameObject.activeSelf != show) { _canvas.gameObject.SetActive(show); _shownFrames = 0; _shownTime = 0f; }
            if (!show) return;

            _worstAge += dt;
            if (dt > _worst || _worstAge > 5f) { _worst = dt; _worstAge = 0f; }
            _shownFrames++;
            _shownTime += dt;
            if (_shownTime < 0.5f) return;
            string race = _raceTime > 1f ? "   corrida " + (_raceFrames / _raceTime).ToString("0") : "";
            _text.text = (_shownFrames / _shownTime).ToString("0") + " fps" + race + "   pior " + (1f / _worst).ToString("0") + "   " + Describe();
            _shownFrames = 0;
            _shownTime = 0f;
        }

        private void BuildCounter()
        {
            GameObject go = new GameObject("FpsCounter");
            go.transform.SetParent(transform, false);
            _canvas = go.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 500;
            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            Image plate = new GameObject("Plate").AddComponent<Image>();
            plate.color = new Color(0f, 0f, 0f, 0.6f);
            plate.raycastTarget = false;
            RectTransform r = plate.rectTransform;
            r.SetParent(go.transform, false);
            // canto de cima, acima da colocação: ali não cobre nem a corrida nem as opções
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = new Vector2(110f, 0f);
            r.sizeDelta = new Vector2(600f, 36f);

            _text = new GameObject("Text").AddComponent<TextMeshProUGUI>();
            _text.raycastTarget = false;
            _text.fontSize = 25f;
            _text.alignment = TextAlignmentOptions.Center;
            RectTransform t = _text.rectTransform;
            t.SetParent(r, false);
            t.anchorMin = Vector2.zero;
            t.anchorMax = Vector2.one;
            t.offsetMin = t.offsetMax = Vector2.zero;
        }
    }
}
