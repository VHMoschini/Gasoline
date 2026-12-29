using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;
using UnityEngine.UI;
using Gasoline.Core;
using Gasoline.FX;
using Gasoline.UI;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Confere o motion blur sem abrir a janela da Unity: anda em linha reta e em curva, fotografa a mesma cena com e sem
    /// borrão, mede o custo e troca a opção pelo painel. Sem -quit:
    /// Unity.exe -batchmode -projectPath . -executeMethod Gasoline.EditorTools.BlurProbe.Batch -shots pasta [-scene Assets/...unity] [-tier 1]
    /// </summary>
    [InitializeOnLoad]
    public static class BlurProbe
    {
        private const string Key = "gasoline.blurProbe";
        private static readonly StringBuilder Report = new StringBuilder();

        static BlurProbe()
        {
            if (!Application.isBatchMode || !SessionState.GetBool(Key, false)) return;
            EditorApplication.playModeStateChanged += s =>
            {
                if (s != PlayModeStateChange.EnteredPlayMode) return;
                SessionState.SetBool(Key, false);
                RaceDirector.Instance.StartCoroutine(Guard(Steps()));
            };
        }

        private static string Arg(string name, string other)
        {
            string[] a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, name);
            return i >= 0 ? a[i + 1] : other;
        }

        public static void Batch()
        {
            EditorSceneManager.OpenScene(Arg("-scene", "Assets/Scenes/GS_Map_04_NeonTouge.unity"));
            SessionState.SetBool(Key, true);
            EditorApplication.EnterPlaymode();
        }

        private static IEnumerator Guard(IEnumerator steps)
        {
            while (true)
            {
                bool more;
                try { more = steps.MoveNext(); }
                catch (Exception e) { Debug.LogError("[BlurProbe] " + e); EditorApplication.Exit(1); yield break; }
                if (!more) break;
                yield return steps.Current;
            }
            Debug.Log("[BlurProbe]\n" + Report);
            EditorApplication.Exit(0);
        }

        private static void Save(RenderTexture rt, string file)
        {
            RenderTexture.active = rt;
            Texture2D t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            File.WriteAllBytes(Path.Combine(Arg("-shots", "Temp"), file), t.EncodeToPNG());
            Object.Destroy(t);
        }

        private static IEnumerator Steps()
        {
            bool saved = GameSettings.MotionBlur;
            GameSettings.MotionBlur = true;
            FXQuality.overrideTier = int.Parse(Arg("-tier", "1"));
            Time.captureFramerate = 60;
            RaceDirector d = RaceDirector.Instance;
            for (int i = 0; i < 60; i++) yield return null;
            d.HoldIntro(false);
            for (int i = 0; i < 900 && !d.IsRacing; i++) { if (i == 60) d.StartRace(); yield return null; }
            RaceParticipant p = d.LocalPlayer;
            Report.AppendLine("fase " + d.Phase + ", jogador " + (p != null ? p.name : "nenhum"));

            Camera cam = Camera.main;
            RenderTexture rt = new RenderTexture(1600, 720, 24);
            cam.targetTexture = rt;
            cam.enabled = false;
            PostProcessVolume volume = cam.GetComponent<PostFXQuality>().volume;
            CameraBlur blur;
            Report.AppendLine("efeito no perfil: " + volume.profile.TryGetSettings(out blur) + ", carro: " + (CameraBlur.Car != null));

            ScriptedInputProvider input = p.gameObject.AddComponent<ScriptedInputProvider>();
            p.car.inputProvider = input;
            Texture2D px = new Texture2D(1, 1);
            double[] cost = new double[2];
            int shots = 0, runs = 0;
            for (int i = 0; i < 420; i++)
            {
                input.vertical = 1f;
                input.horizontal = i > 300 && i < 345 ? 0.8f : 0f;
                if (i == 200) p.sphereRigidbody.linearVelocity = p.bodyRigidbody.linearVelocity = p.transform.forward * 45f;
                bool shot = i == 215 || i == 330 || i == 100;
                for (int on = 0; on < 2; on++)
                {
                    blur.enabled.value = on == 1;
                    Stopwatch w = Stopwatch.StartNew();
                    cam.Render();
                    RenderTexture.active = rt;
                    px.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
                    if (i > 20) cost[on] += w.Elapsed.TotalMilliseconds;
                    if (shot) Save(rt, "foto" + shots + (on == 1 ? "_com.png" : "_sem.png"));
                }
                if (i > 20) runs++;
                if (shot) { shots++; Report.AppendLine("foto " + i + ": " + p.SpeedKmh.ToString("0") + " km/h"); }
                yield return null;
            }
            Report.AppendLine("neste PC, por quadro: sem " + (cost[0] / runs).ToString("0.00") + " ms, com " + (cost[1] / runs).ToString("0.00") + " ms");

            // opção na pausa
            Object.FindFirstObjectByType<RacePauseMenu>().Pause();
            yield return null;
            SettingsPanel panel = Object.FindFirstObjectByType<SettingsPanel>(FindObjectsInactive.Include);
            panel.Open();
            Canvas canvas = panel.GetComponentInParent<Canvas>().rootCanvas;
            Camera ui = new GameObject("ui").AddComponent<Camera>();
            ui.clearFlags = CameraClearFlags.SolidColor; ui.backgroundColor = Color.black; ui.targetTexture = rt; ui.enabled = false;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = ui;
            canvas.planeDistance = 0.5f;
            foreach (int choice in new[] { 1, 2 })
            {
                panel.transform.Find("Bt_Blur" + choice).GetComponent<Button>().onClick.Invoke();
                yield return null; yield return null;
                Report.AppendLine("botão " + choice + ": opção " + GameSettings.MotionBlur + ", efeito " + blur.enabled.value + ", salvo " + PlayerPrefs.GetInt("gasoline.motionBlur", -1));
                Canvas.ForceUpdateCanvases();
                ui.Render();
                Save(rt, "opcoes" + choice + ".png");
            }
            GameSettings.MotionBlur = saved;
        }
    }
}
