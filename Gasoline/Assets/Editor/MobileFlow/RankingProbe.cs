using System;
using System.Collections;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Gasoline.Core;
using Gasoline.UI;
using Object = UnityEngine.Object;
using T = Gasoline.EditorTools.TournamentProbe;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Ranking contra o servidor de verdade: corrida sem internet, envio depois, apelido, recorde, tempo recusado.
    /// Cria um jogador de teste: apague no fim o id que sai no relatório. Rode numa cópia com outro productName. Sem -quit:
    /// Unity -batchmode -projectPath . -executeMethod Gasoline.EditorTools.RankingProbe.Batch -shots pasta
    /// </summary>
    [InitializeOnLoad]
    public static class RankingProbe
    {
        private const string Key = "gasoline.rankingProbe";
        private static readonly StringBuilder Log = new StringBuilder();
        private static int _errors;

        static RankingProbe()
        {
            if (!Application.isBatchMode || !SessionState.GetBool(Key, false)) return;
            EditorApplication.playModeStateChanged += s =>
            {
                if (s != PlayModeStateChange.EnteredPlayMode) return;
                GameObject go = new GameObject("RankingProbe");
                Object.DontDestroyOnLoad(go);
                go.AddComponent<T.Host>().StartCoroutine(Steps());
            };
        }

        public static void Batch()
        {
            if (PlayerSettings.productName == "Gasoline") { Debug.LogError("[RankingProbe] Rode numa cópia com outro productName."); EditorApplication.Exit(2); return; }
            SessionState.SetBool(Key, true);
            PlayerPrefs.DeleteAll();
            EditorSceneManager.OpenScene(MobileFlowSetup.StageSelectPath);
            EditorApplication.EnterPlaymode();
        }

        private static void Check(bool ok, string what) { if (!ok) _errors++; Log.AppendLine((ok ? "ok    " : "ERRO  ") + what); }
        private static void Tap(string path) { Log.AppendLine("      toque " + TouchProbe.Tap(path)); }

        private static IEnumerator Until(Func<bool> done, float seconds)
        {
            float t = Time.realtimeSinceStartup;
            while (!done() && Time.realtimeSinceStartup - t < seconds) yield return null;
            yield return null;
        }

        private static IEnumerator Race(string track, float total, float lap)
        {
            StageSelectScreen screen = Object.FindFirstObjectByType<StageSelectScreen>();
            screen.starter.catalog = screen.catalog;
            screen.starter.trackId = track;
            screen.starter.SelectAndLoad();
            yield return T.WaitScene(s => s != "StageSelect");
            RaceDirector d = RaceDirector.Instance;
            d.HoldIntro(false);
            for (int i = 0; i < 1500 && !d.IsRacing; i++) { if (i == 30) d.StartRace(); yield return null; }
            for (int i = 0; i < 60; i++) yield return null;
            d.LocalPlayer.totalTime = total;
            d.LocalPlayer.bestLapTime = lap;
            typeof(RaceDirector).GetMethod("HandleFinish", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(d, new object[] { d.LocalPlayer });
            for (int i = 0; i < 600 && d.Phase != RacePhase.Results; i++) yield return null;
            yield return Until(() => OnlineRanking.LastTrack == null || OnlineRanking.LastStatus != OnlineRanking.Status.Sending, 15f);
        }

        private static IEnumerator Back()
        {
            SceneManager.LoadScene("StageSelect");
            yield return T.WaitScene(s => s == "StageSelect");
            for (int i = 0; i < 90; i++) yield return null;
        }

        private static string Places() { OnlineRanking.Reply r = OnlineRanking.LastReply; return r == null ? "sem resposta" : "corrida " + r.race.place + "/" + r.race.total + ", volta " + r.lap.place + "/" + r.lap.total; }

        private static IEnumerator Steps()
        {
            string[] a = Environment.GetCommandLineArgs();
            T._dir = a[Array.IndexOf(a, "-shots") + 1];
            Time.captureFramerate = 60;
            Application.logMessageReceived += (m, st, type) => { if ((type == LogType.Exception || type == LogType.Error) && !st.Contains("UnityEditor.Search")) { _errors++; Log.AppendLine("ERRO  console: " + m); } };
            OnlineRanking.AllowInBatch = OnlineRanking.SimulateOffline = true;
            yield return T.WaitScene(s => s == "StageSelect");

            yield return Race("lua", 104.321f, 33.5f);
            Check(OnlineRanking.LastStatus == OnlineRanking.Status.Offline && OnlineRanking.BestOf("lua").pending, "sem internet: guardado para depois");
            yield return T.Shot("r1_sem_internet");
            Tap("Ranking(Clone)/Plate");
            yield return Until(() => false, 0.3f);
            yield return T.Shot("r2_painel_sem_internet");
            Tap("Panel/Bt_Close");

            OnlineRanking.SimulateOffline = false;
            yield return Back();
            yield return Until(() => !OnlineRanking.BestOf("lua").pending, 15f);
            Check(!OnlineRanking.BestOf("lua").pending, "voltou a internet: enviado ao abrir a escolha de fase");

            StageSelectScreen screen = Object.FindFirstObjectByType<StageSelectScreen>();
            while (GameObject.Find("StageName").GetComponent<TMPro.TextMeshProUGUI>().text != "BASE NA LUA") screen.Next();
            Tap("Bt_Ranking");
            RankingView view = Object.FindFirstObjectByType<RankingView>();
            yield return Until(() => !view.rows.text.StartsWith("Carregando"), 15f);
            Check(view.rows.text.Contains("01:44.321"), "painel mostra o tempo do jogador");
            yield return T.Shot("r3_painel_corrida");
            view.nameField.onEndEdit.Invoke("<b>x</b>");
            Check(OnlineRanking.PlayerName.StartsWith("Piloto"), "apelido inválido recusado: " + view.footer.text);
            view.nameField.onEndEdit.Invoke("Ian Teste");
            Check(view.rows.text.Contains("IAN TESTE"), "apelido novo na lista");
            Tap("Panel/Bt_Lap");
            Check(view.rows.text.Contains("00:33.500"), "aba da melhor volta");
            yield return T.Shot("r4_painel_volta");
            Tap("Panel/Bt_Close");
            Check(!view.IsOpen, "fecha");

            yield return Race("lua", 91.5f, 29.25f);
            Check(OnlineRanking.LastStatus == OnlineRanking.Status.Done && OnlineRanking.NewRaceRecord, "recorde enviado: " + Places());
            Check(OnlineRanking.LastReply != null && Array.Exists(OnlineRanking.LastReply.race.rows, r => r.me && r.name == "Ian Teste" && r.ms == 91500), "servidor tem o apelido e o tempo novos");
            yield return T.Shot("r5_resultado");
            yield return Back();
            yield return Race("lua", 130f, 40f);
            Check(OnlineRanking.LastStatus == OnlineRanking.Status.Done && !OnlineRanking.NewRaceRecord && OnlineRanking.LastReply.race.ms == 91500, "corrida pior não troca o recorde: " + Places());
            yield return Back();
            yield return Race("avalanche", 70f, 70f);
            Check(OnlineRanking.LastStatus == OnlineRanking.Status.Done && OnlineRanking.LastReply.lap.total == 0, "avalanche só com corrida: " + Places());
            yield return T.Shot("r6_avalanche");
            yield return Back();
            yield return Race("cozinha", 2f, 0.6f);
            Check(OnlineRanking.LastStatus == OnlineRanking.Status.Refused && OnlineRanking.BestOf("cozinha") == null && GameObject.Find("Ranking(Clone)/Plate") == null, "tempo impossível recusado e placa escondida");
            Debug.Log("[RankingProbe]\n" + Log + "erros: " + _errors + "\njogador de teste: " + JsonUtility.FromJson<Id>(PlayerPrefs.GetString("gasoline.ranking")).id + "\n[RankingProbe FIM]");
            EditorApplication.Exit(_errors == 0 ? 0 : 1);
        }

        [Serializable] private class Id { public string id; }
    }
}
