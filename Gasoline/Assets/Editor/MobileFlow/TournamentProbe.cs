using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Gasoline.Core;
using Gasoline.UI;
using Object = UnityEngine.Object;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Torneio completo por toque, sem janela: sorteio, 4 corridas (encurtadas), corrida avulsa no meio, jogo fechado e
    /// reaberto, bônus. Zera o progresso salvo: rode numa cópia com outro productName. Sem -quit:
    /// Unity -batchmode -projectPath . -executeMethod Gasoline.EditorTools.TournamentProbe.Batch -shots pasta
    /// </summary>
    [InitializeOnLoad]
    public static class TournamentProbe
    {
        private const string Key = "gasoline.tournamentProbe";
        private static readonly StringBuilder Log = new StringBuilder();
        private static int _errors;
        internal static string _dir;
        internal class Host : MonoBehaviour { }

        static TournamentProbe()
        {
            if (!Application.isBatchMode || !SessionState.GetBool(Key, false)) return;
            EditorApplication.playModeStateChanged += s =>
            {
                if (s != PlayModeStateChange.EnteredPlayMode) return;
                GameObject go = new GameObject("TournamentProbe");
                Object.DontDestroyOnLoad(go);
                go.AddComponent<Host>().StartCoroutine(Steps());
            };
        }

        public static void Batch()
        {
            if (PlayerSettings.productName == "Gasoline") { Debug.LogError("[TournamentProbe] Rode numa cópia com outro productName."); EditorApplication.Exit(2); return; }
            SessionState.SetBool(Key, true);
            PlayerPrefs.DeleteAll();
            EditorSceneManager.OpenScene(MobileFlowSetup.StageSelectPath);
            EditorApplication.EnterPlaymode();
        }

        private static void Line(string s) { Log.AppendLine(s); Debug.Log("[TournamentProbe] " + s); }
        private static void Check(bool ok, string what) { if (!ok) _errors++; Log.AppendLine((ok ? "ok    " : "ERRO  ") + what); }
        private static void Tap(string path) { Line("      toque " + TouchProbe.Tap(path)); }

        internal static IEnumerator Shot(string name)
        {
            GameObject go = new GameObject("shot");
            Camera cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.25f, 0.3f, 0.35f);
            cam.cullingMask = 1 << 5 | 1;
            cam.transform.position = Vector3.down * 5000f;
            RenderTexture rt = new RenderTexture(2400, 1080, 24);
            cam.targetTexture = rt;
            Canvas[] all = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay).ToArray();
            foreach (Canvas c in all) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 10f; }
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            Texture2D t = new Texture2D(2400, 1080, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, 2400, 1080), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(_dir, name + ".png"), t.EncodeToPNG());
            foreach (Canvas c in all) c.renderMode = RenderMode.ScreenSpaceOverlay;
            Object.Destroy(go);
            yield return null;
        }

        internal static IEnumerator WaitScene(Func<string, bool> want)
        {
            for (int i = 0; i < 4000 && !want(SceneManager.GetActiveScene().name); i++) yield return null;
            for (int i = 0; i < 28; i++) yield return null;   // 0,45 s: a tela acabou de clarear
        }

        private static string Cars() { return string.Join(",", RaceDirector.Instance.Participants.Where(p => !p.IsLocalPlayer).OrderBy(p => p.gridSlot).Select(p => p.displayName + ":" + p.CurrentName())); }

        private static string CurrentName(this RaceParticipant m)
        {
            return string.Join("+", m.GetComponentsInChildren<MeshFilter>().Where(f => f.sharedMesh != null).Select(f => f.sharedMesh.name).Distinct().OrderBy(n => n));
        }

        /// <summary>Larga, deixa correr um pouco e faz o jogador chegar na posição em que está.</summary>
        private static IEnumerator Race(float seconds, bool pause, int ahead = 0)
        {
            RaceDirector d = RaceDirector.Instance;
            d.HoldIntro(false);
            for (int i = 0; i < 1500 && !d.IsRacing; i++) { if (i == 30) d.StartRace(); yield return null; }
            float at = Time.time;
            while (Time.time - at < seconds) yield return null;
            if (pause)
            {
                Object.FindFirstObjectByType<RacePauseMenu>().Pause();
                yield return Shot("3_pausa");
                Object.FindFirstObjectByType<RacePauseMenu>().Resume();
            }
            foreach (RaceParticipant p in d.Participants.Where(p => !p.IsLocalPlayer).OrderByDescending(p => p.Progress).Take(ahead).Append(d.LocalPlayer).ToArray())
                typeof(RaceDirector).GetMethod("HandleFinish", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(d, new object[] { p });
            for (int i = 0; i < 600 && d.Phase != RacePhase.Results; i++) yield return null;
            yield return null;
        }

        private static IEnumerator Steps()
        {
            string[] a = Environment.GetCommandLineArgs();
            _dir = a[Array.IndexOf(a, "-shots") + 1];
            Time.captureFramerate = 60;
            OnlineRanking.AllowInBatch = OnlineRanking.SimulateOffline = true;
            Application.logMessageReceived += (m, st, type) => { if ((type == LogType.Exception || type == LogType.Error) && !st.Contains("UnityEditor.Search")) { _errors++; Line("ERRO  console: " + m); } };
            yield return WaitScene(s => s == "StageSelect");
            for (int i = 0; i < 120; i++) yield return null;   // o clarear da tela
            yield return Shot("1_escolha");
            StageSelectScreen screen = Object.FindFirstObjectByType<StageSelectScreen>();
            Check(screen.Tracks.Count == screen.trackIds.Count, screen.Tracks.Count + " pistas na tela");
            for (int i = 0; i < 200; i++)
            {
                var draw = Tournament.Draw(screen.Tracks);
                if (draw.Count != 4 || draw.Distinct().Count() != 4) { Check(false, "sorteio repetiu pista"); break; }
            }
            Tap("Bt_Tournament");
            yield return Shot("2_torneio");
            Tap("Bt_Draw");
            Check(!Tournament.InProgress, "sortear não começa nada");
            Tap("Bt_Start");
            string cars = null;
            int coins = 0, sum = 0;
            for (int race = 0; race < 4; race++)
            {
                string scene = Tournament.Stages[race].sceneName;
                yield return WaitScene(s => s == scene);
                Check(SceneManager.GetActiveScene().name == scene && Tournament.Racing, "corrida " + (race + 1) + ": " + scene);
                Check(RaceDirector.Instance.track.pointToPoint || RaceDirector.Instance.TotalLaps == Tournament.Stages[race].laps, "voltas " + RaceDirector.Instance.TotalLaps);
                string now = Cars();
                Check(cars == null || cars == now, "rivais com o mesmo carro");
                if (cars != null && cars != now) Line("      " + cars + "\n      " + now);
                cars = now;
                yield return Race(new[] { 3f, 9f, 5f, 14f }[race], race == 0, new[] { 2, 0, 5, 1 }[race]);
                int place = RaceSession.LastResults.playerPlace;
                Check(place == new[] { 3, 1, 6, 2 }[race], "colocação " + place);
                sum += EconomyConfig.PointsFor(place);
                coins += EconomyConfig.RewardFor(place);
                Tournament.Entrant me = Tournament.Table.First(e => e.isPlayer);
                Check(Tournament.Done == race + 1 && me.total == sum, "chegou em " + place + "º, soma " + me.total);
                Check(Tournament.Table.Count == 6 && Tournament.Table.Sum(e => e.total) == 28 * (race + 1), "tabela com 6 e 28 pontos por corrida");
                typeof(RaceDirector).GetMethod("BuildResults", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(RaceDirector.Instance, null);
                Check(Tournament.Done == race + 1 && me.total == sum, "resultado refeito não pontua de novo");
                if (race == 3) coins += EconomyConfig.TournamentBonusFor(Tournament.PlayerPlace);
                Check(PlayerDatabase.Coins == coins, "moedas " + PlayerDatabase.Coins);
                if (race % 2 == 1) for (int i = 0; i < 150; i++) yield return null;   // nas outras o toque vem antes de a tabela acabar de entrar
                yield return Shot("4_resultado_" + (race + 1));
                Tap("Bt_Again");
                if (race % 2 == 1) for (int i = 0; i < 150; i++) yield return null;
                yield return Shot("5_classificacao_" + (race + 1));
                if (race == 1)
                {
                    // fecha o jogo, reabre, corre uma avulsa e continua
                    SceneManager.LoadScene("StageSelect");
                    typeof(Tournament).GetMethod("Forget", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
                    yield return WaitScene(s => s == "StageSelect");
                    Check(Tournament.InProgress && Tournament.Done == 2 && !Tournament.Racing, "reabriu na corrida 3");
                    Tap("Bt_Race");
                    yield return WaitScene(s => s != "StageSelect");
                    yield return Race(2f, false);
                    coins += EconomyConfig.RewardFor(RaceSession.LastResults.playerPlace);
                    Check(Tournament.Done == 2, "corrida avulsa não conta");
                    Check(GameObject.Find("Bt_Stages") != null, "resultado avulso com os botões de sempre");
                    yield return Shot("6_avulsa");
                    Tap("Bt_Stages");
                    yield return WaitScene(s => s == "StageSelect");
                    Tap("Bt_Tournament");
                    yield return Shot("7_continuar");
                    Tap("Bt_Start");
                }
                else Tap("Bt_Again");
            }
            Check(Tournament.Finished && !PlayerPrefs.HasKey("gasoline.tournament"), "terminou, " + Tournament.PlayerPlace + "º, bônus " + Tournament.Bonus);
            yield return WaitScene(s => s == "StageSelect");
            Check(Object.FindFirstObjectByType<TournamentPanel>().IsOpen && !Tournament.InProgress, "NOVO TORNEIO abre um sorteio novo");
            Debug.Log("[TournamentProbe]\n" + Log + "erros: " + _errors + "\n[TournamentProbe FIM]");
            EditorApplication.Exit(_errors == 0 ? 0 : 1);
        }
    }
}
