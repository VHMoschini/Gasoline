using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Gasoline.Core;
using Gasoline.UI;
using Object = UnityEngine.Object;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Filma as telas em folhas de quadros, sem janela: menu, garagem, escolha de fase, pausa, resultado e torneio, em
    /// três proporções de tela. Mexe no progresso salvo: rode numa cópia com outro productName. Sem -quit:
    /// Unity -batchmode -projectPath . -executeMethod Gasoline.EditorTools.UIMotionProbe.Batch -shots pasta [-only menu,garagem,fase,corrida]
    /// </summary>
    [InitializeOnLoad]
    public static class UIMotionProbe
    {
        private const string Key = "gasoline.uiMotionProbe";
        private static readonly StringBuilder Log = new StringBuilder();
        private static int _errors;
        private static string _dir;
        private static RenderTexture _world, _screen;
        private static Camera _ui;
        private class Host : MonoBehaviour { }

        static UIMotionProbe()
        {
            if (!Application.isBatchMode || !SessionState.GetBool(Key, false)) return;
            EditorApplication.playModeStateChanged += s =>
            {
                if (s != PlayModeStateChange.EnteredPlayMode) return;
                GameObject go = new GameObject("UIMotionProbe");
                Object.DontDestroyOnLoad(go);
                go.AddComponent<Host>().StartCoroutine(Guard(Steps()));
            };
        }

        public static void Batch()
        {
            if (PlayerSettings.productName == "Gasoline") { Debug.LogError("[UIMotionProbe] Rode numa cópia com outro productName."); EditorApplication.Exit(2); return; }
            SessionState.SetBool(Key, true);
            PlayerPrefs.DeleteAll();
            PlayerPrefs.SetString("gasoline.player", "{\"coins\":2600,\"owned\":[\"Carro_marmita\"],\"equipped\":[]}");
            EditorSceneManager.OpenScene("Assets/Scenes/StageSelect.unity");
            EditorApplication.EnterPlaymode();
        }

        private static IEnumerator Guard(IEnumerator root)
        {
            Stack<IEnumerator> stack = new Stack<IEnumerator>();
            stack.Push(root);
            while (stack.Count > 0)
            {
                bool more;
                try { more = stack.Peek().MoveNext(); }
                catch (Exception e) { _errors++; Log.AppendLine("ERRO  " + e); break; }
                if (!more) { stack.Pop(); continue; }
                IEnumerator inner = stack.Peek().Current as IEnumerator;
                if (inner != null) stack.Push(inner);
                else yield return stack.Peek().Current;
            }
            Debug.Log("[UIMotionProbe]\n" + Log + "erros: " + _errors + "\n[UIMotionProbe FIM]");
            EditorApplication.Exit(_errors == 0 ? 0 : 1);
        }

        private static void Check(bool ok, string what) { if (!ok) _errors++; Log.AppendLine((ok ? "ok    " : "ERRO  ") + what); }
        private static void Tap(string path) { Log.AppendLine("      toque " + TouchProbe.Tap(path)); }

        private static void Size(int w, int h)
        {
            _world = new RenderTexture(w, h, 24);
            _screen = new RenderTexture(w, h, 24) { antiAliasing = 4 };
            Hook();
        }

        /// <summary>Leva a câmera do jogo e as telas da cena aberta para as texturas da filmagem.</summary>
        private static void Hook()
        {
            if (_ui == null)
            {
                GameObject go = new GameObject("ProbeUI");
                go.transform.position = Vector3.down * 5000f;
                _ui = go.AddComponent<Camera>();
                _ui.clearFlags = CameraClearFlags.SolidColor;
                _ui.backgroundColor = Color.black;
                _ui.cullingMask = 1 << 5 | 1;
                _ui.enabled = false;
                Canvas back = new GameObject("ProbeBack").AddComponent<Canvas>();
                back.renderMode = RenderMode.ScreenSpaceCamera;
                back.worldCamera = _ui;
                back.sortingOrder = -30000;
                back.planeDistance = 20f;
                RawImage img = new GameObject("World").AddComponent<RawImage>();
                img.raycastTarget = false;
                img.transform.SetParent(back.transform, false);
                img.rectTransform.anchorMin = Vector2.zero;
                img.rectTransform.anchorMax = Vector2.one;
                img.rectTransform.offsetMin = img.rectTransform.offsetMax = Vector2.zero;
            }
            _ui.targetTexture = _screen;
            GameObject.Find("ProbeBack").GetComponentInChildren<RawImage>().texture = _world;
            Camera main = Camera.main;
            if (main != null) { main.targetTexture = _world; }
            foreach (Canvas c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = _ui; c.planeDistance = 10f; }
        }

        private static Texture2D Grab()
        {
            Canvas.ForceUpdateCanvases();
            Camera main = Camera.main;
            if (main != null) main.Render();
            _ui.Render();
            RenderTexture.active = _screen;
            Texture2D t = new Texture2D(_screen.width, _screen.height, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0);
            t.Apply();
            RenderTexture.active = null;
            return t;
        }

        private static IEnumerator Shot(string name)
        {
            yield return null;
            Texture2D t = Grab();
            File.WriteAllBytes(Path.Combine(_dir, name + ".png"), t.EncodeToPNG());
            Object.Destroy(t);
        }

        /// <summary>Folha de quadros: um a cada <paramref name="every"/> quadros de 1/60 s, da esquerda para a direita.</summary>
        private static IEnumerator Film(string name, int count, int every, int columns = 4)
        {
            int w = 600, h = Mathf.RoundToInt(600f * _screen.height / _screen.width), rows = (count + columns - 1) / columns;
            Texture2D sheet = new Texture2D(columns * (w + 6), rows * (h + 6), TextureFormat.RGB24, false);
            for (int i = 0; i < count; i++)
            {
                Texture2D t = Grab();
                RenderTexture small = RenderTexture.GetTemporary(w, h, 0);
                Graphics.Blit(t, small);
                RenderTexture.active = small;
                sheet.ReadPixels(new Rect(0, 0, w, h), i % columns * (w + 6), (rows - 1 - i / columns) * (h + 6));
                RenderTexture.active = null;
                RenderTexture.ReleaseTemporary(small);
                Object.Destroy(t);
                for (int k = 0; k < every; k++) yield return null;
            }
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(_dir, name + ".jpg"), sheet.EncodeToJPG(88));
            Object.Destroy(sheet);
        }

        private static IEnumerator Go(string scene, int wait)
        {
            SceneManager.LoadScene(scene);
            yield return null;
            yield return null;
            Hook();
            yield return Wait(wait);
        }

        private static IEnumerator Wait(int frames) { for (int i = 0; i < frames; i++) yield return null; }

        /// <summary>Quanto da borda da tela o preto do menu deixou de cobrir, no primeiro quadro.</summary>
        private static float Uncovered(Texture2D t)
        {
            int open = 0, all = 0;
            for (int x = 0; x < t.width; x += 8)
                for (int y = 0; y < t.height; y += 8) { all++; if (t.GetPixel(x, y).maxColorComponent > 0.02f) open++; }
            return open / (float)all;
        }

        private static IEnumerator Steps()
        {
            string[] a = Environment.GetCommandLineArgs();
            _dir = a[Array.IndexOf(a, "-shots") + 1];
            Directory.CreateDirectory(_dir);
            int at = Array.IndexOf(a, "-only");
            string only = at >= 0 ? a[at + 1] : "menu,garagem,fase,corrida,podio,proporcoes";
            Time.captureFramerate = 60;
            OnlineRanking.AllowInBatch = OnlineRanking.SimulateOffline = true;
            Application.logMessageReceived += (m, st, type) => { if ((type == LogType.Exception || type == LogType.Error) && !st.Contains("UnityEditor.Search")) { _errors++; Log.AppendLine("ERRO  console: " + m + "\n" + st); } };

            if (only.Contains("menu"))
                foreach (int[] s in new[] { new[] { 2400, 1080 }, new[] { 1920, 1080 }, new[] { 2048, 1536 } })
                {
                    Size(s[0], s[1]);
                    yield return Go("Menu", 0);
                    // sem o fade da troca de cena, para ver só o preto da animação
                    Transform fade = GameObject.Find("SceneManager").transform.Find("Canvas");
                    fade.GetComponent<Canvas>().enabled = false;
                    yield return Wait(30);
                    Texture2D t = Grab();
                    Check(Uncovered(t) < 0.0005f, "menu " + s[0] + "x" + s[1] + ": parte da tela sem cobrir " + (Uncovered(t) * 100f).ToString("0.0") + "%");
                    Object.Destroy(t);
                    yield return Film("menu_" + s[0] + "x" + s[1], 12, 7);
                    yield return Shot("menu_" + s[0] + "x" + s[1] + "_fim");
                }
            Size(2400, 1080);
            if (only.Contains("garagem")) yield return Garage();
            if (only.Contains("fase")) yield return Stages();
            if (only.Contains("corrida")) yield return Race();
            if (only.Contains("podio"))
                foreach (int ahead in new[] { 0, 5 })
                {
                    yield return Podium(ahead);
                    yield return Film(ahead == 0 ? "podio_1_vitoria" : "podio_2_ultimo", 16, 9);
                }
            if (only.Contains("proporcoes"))
                foreach (int[] s in new[] { new[] { 1920, 1080 }, new[] { 2048, 1536 } })
                {
                    string size = "_" + s[0] + "x" + s[1];
                    Size(s[0], s[1]);
                    yield return Go("Garage", 80);
                    yield return Shot("prop_garagem" + size);
                    GameObject.Find("GarageStageManager").GetComponent<ObjectProfileController>().IncrementObjProfile();
                    yield return Wait(80);
                    yield return Shot("prop_vendedor" + size);
                    yield return Go("StageSelect", 80);
                    yield return Shot("prop_fase" + size);
                    yield return Podium(1);
                    // um toque mostra o resto na hora
                    yield return Wait(30);
                    UIMotion.Finish(RaceHUDRoot());
                    yield return Shot("prop_resultado" + size);
                }
        }

        private static IEnumerator Garage()
        {
            yield return Go("Garage", 0);
            yield return Film("garagem_1_entrada", 12, 5);
            yield return Wait(60);
            yield return Shot("garagem_2_parada");
            CarrouselComponent c = Object.FindObjectsByType<CarrouselComponent>(FindObjectsSortMode.None).First();
            c.RollItemsPublic(true);
            yield return Film("garagem_3_troca_cor", 12, 3);
            ObjectProfileController menu = GameObject.Find("Horizontal_Menu").GetComponent<ObjectProfileController>();
            menu.SetObjProfile(0);
            yield return Film("garagem_4_categoria", 12, 4);
            yield return Wait(60);
            Object.FindObjectsByType<CarrouselComponent>(FindObjectsSortMode.None).First().RollItemsPublic(true);
            yield return Film("garagem_5_troca_carro", 12, 3);
            yield return Wait(40);
            yield return Shot("garagem_6_carro_a_venda");
            menu.SetObjProfile(3);
            yield return Wait(60);
            c = Object.FindObjectsByType<CarrouselComponent>(FindObjectsSortMode.None).First();
            for (int i = 0; i < 3; i++) { c.RollItemsPublic(true); yield return Wait(20); }
            c.BuySelected();
            yield return Film("garagem_7_compra", 12, 4);
            yield return Shot("garagem_7_comprada");
            GameObject.Find("GarageStageManager").GetComponent<ObjectProfileController>().IncrementObjProfile();
            yield return Film("garagem_8_vendedor", 12, 4);
            yield return Wait(30);
            yield return Shot("garagem_9_vendedor");
        }

        private static IEnumerator Stages()
        {
            yield return Go("StageSelect", 0);
            yield return Film("fase_1_entrada", 12, 5);
            yield return Wait(30);
            yield return Shot("fase_2_parada");
            Object.FindFirstObjectByType<StageSelectScreen>().Next();
            yield return Film("fase_3_proxima", 12, 3);
            Tap("Bt_Tournament");
            yield return Film("fase_4_torneio", 8, 3);
            yield return Shot("fase_5_torneio");
            Object.FindFirstObjectByType<TournamentPanel>().Close();
            yield return Wait(30);
            Object.FindFirstObjectByType<StageSelectScreen>().OpenRanking();
            yield return Wait(40);
            yield return Shot("fase_6_ranking");
            Object.FindFirstObjectByType<RankingView>().Close();
            yield return Wait(30);
            Tap("Bt_Race");
            yield return Film("fase_7_saida", 8, 5);
        }

        private static Transform RaceHUDRoot() { return Object.FindFirstObjectByType<RaceHUD>().transform; }

        /// <summary>Corre um instante e termina com tantos adversários na frente.</summary>
        private static IEnumerator Podium(int ahead)
        {
            yield return Go("GS_Map_04_NeonTouge", 5);
            RaceDirector d = RaceDirector.Instance;
            d.HoldIntro(false);
            Object.FindFirstObjectByType<MapIntro>().gameObject.SetActive(false);
            for (int i = 0; i < 1500 && !d.IsRacing; i++) { if (i == 30) d.StartRace(); yield return null; }
            yield return Wait(60);
            yield return Finish(ahead);
        }

        private static IEnumerator Finish(int ahead)
        {
            RaceDirector d = RaceDirector.Instance;
            foreach (RaceParticipant p in d.Participants) if (p.bestLapTime <= 0f || p.bestLapTime > 9000f) p.bestLapTime = 33.5f;
            foreach (RaceParticipant p in d.Participants.Where(p => !p.IsLocalPlayer).OrderByDescending(p => p.Progress).Take(ahead).Append(d.LocalPlayer).ToArray())
                typeof(RaceDirector).GetMethod("HandleFinish", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(d, new object[] { p });
            for (int i = 0; i < 600 && d.Phase != RacePhase.Results; i++) yield return null;
        }

        private static IEnumerator Race()
        {
            yield return Go("GS_Map_04_NeonTouge", 0);
            yield return Film("corrida_1_abertura", 12, 8);
            RaceDirector d = RaceDirector.Instance;
            d.HoldIntro(false);
            yield return Wait(40);
            Object.FindFirstObjectByType<MapIntro>().gameObject.SetActive(false);
            for (int i = 0; i < 1500 && !d.IsRacing; i++) { if (i == 30) d.StartRace(); if (i == 40) yield return Film("corrida_2_contagem", 16, 8); yield return null; }
            yield return Wait(240);
            yield return Film("corrida_3_hud", 12, 8);
            Object.FindFirstObjectByType<RacePauseMenu>().Pause();
            yield return Film("corrida_4_pausa", 8, 3);
            yield return Shot("corrida_5_pausa");
            Check(Time.timeScale == 0f, "a pausa para o tempo");
            Tap("Bt_Options");
            yield return Film("corrida_6_opcoes", 8, 3);
            yield return Shot("corrida_6_opcoes");
            Object.FindFirstObjectByType<SettingsPanel>().Close();
            yield return Wait(20);
            Object.FindFirstObjectByType<RacePauseMenu>().Resume();
            Check(Time.timeScale == 1f, "continuar solta o tempo na hora");
            yield return Wait(30);
            yield return Finish(1);
            yield return Film("corrida_7_resultado", 24, 6);
            yield return Wait(60);
            yield return Shot("corrida_8_resultado");
        }
    }
}
