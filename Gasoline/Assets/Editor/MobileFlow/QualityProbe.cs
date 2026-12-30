using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Gasoline.Core;
using Gasoline.FX;
using Gasoline.UI;
using Object = UnityEngine.Object;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Confere a qualidade nas opções: toca em cada botão na pausa, lê o perfil aplicado, fotografa o painel e testa as contas. Sem -quit:
    /// Unity -batchmode -projectPath . -executeMethod Gasoline.EditorTools.QualityProbe.Batch -shots pasta
    /// </summary>
    [InitializeOnLoad]
    public static class QualityProbe
    {
        private const string Key = "gasoline.qualityProbe";
        private static readonly StringBuilder Report = new StringBuilder();
        private static int _bad;

        static QualityProbe()
        {
            if (!Application.isBatchMode || !SessionState.GetBool(Key, false)) return;
            EditorApplication.playModeStateChanged += s =>
            {
                if (s != PlayModeStateChange.EnteredPlayMode) return;
                SessionState.SetBool(Key, false);
                RaceDirector.Instance.StartCoroutine(Guard(Steps()));
            };
        }

        public static void Batch()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/GS_Map_10_SaoPaulo.unity");
            SessionState.SetBool(Key, true);
            EditorApplication.EnterPlaymode();
        }

        private static IEnumerator Guard(IEnumerator steps)
        {
            while (true)
            {
                bool more;
                try { more = steps.MoveNext(); }
                catch (Exception e) { Debug.LogError("[QualityProbe] " + e + "\n" + Report); EditorApplication.Exit(1); yield break; }
                if (!more) break;
                yield return steps.Current;
            }
            Debug.Log("[QualityProbe] falhas " + _bad + "\n" + Report);
            EditorApplication.Exit(_bad == 0 ? 0 : 1);
        }

        private static void Check(string what, object got, object want)
        {
            bool ok = Equals(got, want);
            if (!ok) _bad++;
            Report.AppendLine((ok ? "ok    " : "FALHA ") + what + ": " + got + (ok ? "" : " (esperado " + want + ")"));
        }

        private static IEnumerator Steps()
        {
            string[] args = Environment.GetCommandLineArgs();
            string shots = args[Array.IndexOf(args, "-shots") + 1];
            int quality = GameSettings.Quality; int step = GameSettings.AutoQualityStep; bool fps = GameSettings.ShowFps;
            int original = QualitySettings.GetQualityLevel();

            Check("1440p na média", GraphicsTuner.Size(3200, 1440, 1440, 3200, 1080), new Vector2Int(2400, 1080));
            Check("1080p na baixa", GraphicsTuner.Size(2400, 1080, 2400, 1080, 720), new Vector2Int(1600, 720));
            Check("volta da baixa para a alta", GraphicsTuner.Size(1600, 720, 1080, 2400, 0), new Vector2Int(2400, 1080));
            Check("720p na média não aumenta", GraphicsTuner.Size(1600, 720, 720, 1600, 1080), new Vector2Int(1600, 720));
            Check("corrida a 60", GraphicsTuner.NextStep(0, 3600, 60f), 0);
            Check("corrida a 42", GraphicsTuner.NextStep(0, 2520, 60f), 1);
            Check("corrida a 25", GraphicsTuner.NextStep(0, 1500, 60f), 2);
            Check("último degrau", GraphicsTuner.NextStep(3, 1500, 60f), 3);
            Check("corrida curta não conta", GraphicsTuner.NextStep(0, 100, 10f), 0);

            RaceDirector d = RaceDirector.Instance;
            for (int i = 0; i < 60; i++) yield return null;
            d.HoldIntro(false);
            for (int i = 0; i < 900 && !d.IsRacing; i++) { if (i == 60) d.StartRace(); yield return null; }
            GameSettings.ShowFps = false;
            Object.FindFirstObjectByType<RacePauseMenu>().Pause();
            yield return null;
            SettingsPanel panel = Object.FindFirstObjectByType<SettingsPanel>(FindObjectsInactive.Include);
            panel.Open();
            for (int i = 0; i < 40; i++) yield return null;
            RenderTexture rt = new RenderTexture(1600, 720, 24);
            Camera ui = new GameObject("ui").AddComponent<Camera>();
            ui.clearFlags = CameraClearFlags.SolidColor; ui.backgroundColor = Color.black; ui.targetTexture = rt; ui.enabled = false;
            Canvas canvas = panel.GetComponentInParent<Canvas>().rootCanvas;
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = ui; canvas.planeDistance = 0.5f;

            panel.transform.Find("Bt_Fps").GetComponent<Button>().onClick.Invoke();
            Check("contador ligado", GameSettings.ShowFps, true);
            int[] levels = { original, 1, 2, 4 };
            foreach (int choice in new[] { 2, 3, 4, 1 })
            {
                panel.transform.Find("Bt_Quality" + choice).GetComponent<Button>().onClick.Invoke();
                for (int i = 0; i < 5; i++) yield return null;
                Check("botão " + choice + " salva", GameSettings.Quality, choice);
                Check("botão " + choice + " perfil", QualitySettings.GetQualityLevel(), levels[choice - 1]);
                yield return new WaitForSecondsRealtime(0.7f);
                GameObject counter = GameObject.Find("FpsCounter");
                Canvas c = counter.GetComponent<Canvas>();
                c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = ui; c.planeDistance = 0.4f;
                Canvas.ForceUpdateCanvases();
                ui.Render();
                RenderTexture.active = rt;
                Texture2D t = new Texture2D(1600, 720, TextureFormat.RGB24, false);
                t.ReadPixels(new Rect(0, 0, 1600, 720), 0, 0);
                File.WriteAllBytes(Path.Combine(shots, "opcoes" + choice + ".png"), t.EncodeToPNG());
                Report.AppendLine("contador: " + counter.GetComponentInChildren<TMPro.TextMeshProUGUI>().text + " | dica: " + panel.qualityHint.text);
            }
            GameSettings.Quality = quality; GameSettings.ShowFps = fps;
            if (step >= 0) GameSettings.AutoQualityStep = step;
        }
    }
}
