using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;

namespace Gasoline.Core
{
    /// <summary>
    /// Ranking online de cada pista: melhor corrida e melhor volta. O recorde fica primeiro no aparelho e vai para o
    /// servidor quando houver internet, então nada aqui segura o jogo. O servidor está em Backend/ranking.sql.
    /// O jogador é um id anônimo com um segredo criado no aparelho; o apelido é só o nome que aparece.
    /// </summary>
    public static class OnlineRanking
    {
        // chave pública: só alcança as funções gasoline_* do servidor, nunca as tabelas
        private const string Url = "https://ycwhmpedvcuruweqrbiy.supabase.co/rest/v1/rpc/";
        private const string ApiKey = "sb_publishable__KQ5hvP2AOQRYKVusiFF7A_20Ew5Erk";
        private const string Key = "gasoline.ranking";
        private const int Timeout = 10;

        public enum Status { Sending, Done, Offline, Refused }

        [Serializable] public class Row { public int place, ms; public string name, car; public bool me; }
        [Serializable] public class Board { public int total, place, ms; public string car; public Row[] rows = new Row[0]; }
        [Serializable] public class Reply { public Board race = new Board(), lap = new Board(); }

        [Serializable]
        public class Best
        {
            public string track, raceCar = "", lapCar = "";
            public int laps, raceMs, lapMs;
            public bool pending;
        }

        [Serializable]
        private class Save
        {
            public string id, secret, name;
            public List<Best> bests = new List<Best>();
        }

        [Serializable] private struct SubmitArgs { public string p_player, p_secret, p_name, p_track, p_race_car, p_lap_car; public int p_laps, p_race_ms, p_lap_ms; }
        [Serializable] private struct BoardArgs { public string p_track, p_player; }
        [Serializable] private struct RenameArgs { public string p_player, p_secret, p_name; }

        private class Runner : MonoBehaviour { }

        private static Save _save;
        private static Runner _runner;
        private static bool _flushing;

        /// <summary>Testes automáticos dirigem sozinhos: sem isto os tempos deles iriam para o ranking.</summary>
        public static bool AllowInBatch;
        /// <summary>Só para testes: finge que não há internet.</summary>
        public static bool SimulateOffline;

        /// <summary>Resultado da última corrida (null se ela não vale para o ranking).</summary>
        public static string LastTrack { get; private set; }
        public static Status LastStatus { get; private set; }
        public static Reply LastReply { get; private set; }
        public static bool NewRaceRecord { get; private set; }
        public static bool NewLapRecord { get; private set; }
        /// <summary>O estado da última corrida mudou.</summary>
        public static event Action Changed;

        public static string PlayerName { get { Load(); return _save.name; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget()
        {
            _save = null;
            _runner = null;
            _flushing = SimulateOffline = AllowInBatch = false;
            LastTrack = null;
            LastReply = null;
            Changed = null;
        }

        private static void Load()
        {
            if (_save != null) return;
            try { _save = JsonUtility.FromJson<Save>(PlayerPrefs.GetString(Key, "")); }
            catch (ArgumentException) { Debug.LogError("[OnlineRanking] Dados salvos ilegíveis: começando do zero."); }
            if (_save != null && !string.IsNullOrEmpty(_save.id)) return;
            _save = new Save
            {
                id = Guid.NewGuid().ToString(),
                secret = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N"),
                name = "Piloto " + UnityEngine.Random.Range(1000, 10000)
            };
            Store();
        }

        private static void Store()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(_save));
            PlayerPrefs.Save();
        }

        public static Best BestOf(string track)
        {
            Load();
            return _save.bests.Find(b => b.track == track);
        }

        /// <summary>De 3 a 14 letras, números, espaço, _ ou -. A mesma regra do servidor.</summary>
        public static bool IsNameValid(string name) { return name != null && Regex.IsMatch(name.Trim(), @"^[\p{L}\p{N}_ -]{3,14}$"); }

        // ------------------------------------------------------------------

        /// <summary>Guarda os recordes da corrida que acabou e manda para o servidor.</summary>
        public static void Report(RaceResults results, int laps, bool pointToPoint)
        {
            LastTrack = null;
            LastReply = null;
            if (Application.isBatchMode && !AllowInBatch) return;
            int at = Array.FindIndex(results.rows, r => r.isPlayer && r.finished);
            if (at < 0) return;

            Load();
            int race = Mathf.RoundToInt(results.rows[at].totalTime * 1000f), lap = pointToPoint ? 0 : Mathf.RoundToInt(results.rows[at].bestLap * 1000f);
            ItemData equipped = PlayerDatabase.GetEquipedItemsByType(SaveItem.ItemType.Carro);
            string car = equipped != null ? equipped.name : "Carro_antigo";

            Best best = BestOf(results.trackId);
            // a pista mudou de número de voltas: o tempo antigo não se compara com o novo
            if (best != null && best.laps != laps) { _save.bests.Remove(best); best = null; }
            if (best == null)
            {
                best = new Best { track = results.trackId, laps = laps };
                _save.bests.Add(best);
            }
            NewRaceRecord = best.raceMs == 0 || race < best.raceMs;
            NewLapRecord = lap > 0 && (best.lapMs == 0 || lap < best.lapMs);
            if (NewRaceRecord) { best.raceMs = race; best.raceCar = car; }
            if (NewLapRecord) { best.lapMs = lap; best.lapCar = car; }
            best.pending = true;   // mesmo sem recorde: a resposta traz a posição de agora
            Store();

            LastTrack = results.trackId;
            LastStatus = Status.Sending;
            Run(Submit(best, true));
        }

        /// <summary>Manda o que ficou guardado sem internet.</summary>
        public static void Flush()
        {
            Load();
            if (!_flushing && _save.bests.Exists(b => b.pending) && (!Application.isBatchMode || AllowInBatch)) Run(FlushAll());
        }

        public static void Fetch(string track, Action<Status, Reply> done)
        {
            Load();
            Run(Post("gasoline_board", JsonUtility.ToJson(new BoardArgs { p_track = track, p_player = _save.id }), (status, body) => done(status, Parse(body))));
        }

        /// <summary>Troca o apelido, no aparelho e no servidor. Devolve false se não vale.</summary>
        public static bool Rename(string name)
        {
            if (!IsNameValid(name)) return false;
            Load();
            _save.name = Regex.Replace(name.Trim(), " +", " ");
            Store();
            // quem ainda não tem tempo enviado vai com o nome novo no primeiro envio
            if (_save.bests.Exists(b => !b.pending))
                Run(Post("gasoline_rename", JsonUtility.ToJson(new RenameArgs { p_player = _save.id, p_secret = _save.secret, p_name = _save.name }), (s, b) =>
                {
                    if (s != Status.Offline) return;
                    // sem internet: o nome vai junto com o próximo envio
                    _save.bests[0].pending = true;
                    Store();
                }));
            return true;
        }

        // ------------------------------------------------------------------

        private static IEnumerator FlushAll()
        {
            _flushing = true;
            foreach (Best b in _save.bests.FindAll(x => x.pending))
            {
                yield return Submit(b, false);
                if (b.pending) break;   // continua sem internet
            }
            _flushing = false;
        }

        private static IEnumerator Submit(Best best, bool last)
        {
            string args = JsonUtility.ToJson(new SubmitArgs
            {
                p_player = _save.id, p_secret = _save.secret, p_name = _save.name, p_track = best.track, p_laps = best.laps,
                p_race_ms = best.raceMs, p_race_car = best.raceCar, p_lap_ms = best.lapMs, p_lap_car = best.lapCar
            });
            int race = best.raceMs, lap = best.lapMs;
            Status status = Status.Offline;
            string body = null;
            yield return Post("gasoline_submit", args, (s, b) => { status = s; body = b; });

            if (status == Status.Refused)
            {
                Debug.LogWarning("[OnlineRanking] " + best.track + " recusado: " + body);
                _save.bests.Remove(best);
                best.pending = false;
            }
            // um recorde novo durante o envio continua na fila
            if (status == Status.Done && best.raceMs == race && best.lapMs == lap) best.pending = false;
            Store();
            if (!last || LastTrack != best.track) yield break;
            LastStatus = status;
            LastReply = status == Status.Done ? Parse(body) : null;
            if (Changed != null) Changed();
            if (status == Status.Done) Flush();
        }

        private static Reply Parse(string body)
        {
            if (string.IsNullOrEmpty(body)) return null;
            try { return JsonUtility.FromJson<Reply>(body); }
            catch (ArgumentException) { return null; }
        }

        private static IEnumerator Post(string function, string json, Action<Status, string> done)
        {
            if (SimulateOffline) { yield return null; done(Status.Offline, null); yield break; }
            using (UnityWebRequest r = new UnityWebRequest(Url + function, UnityWebRequest.kHttpVerbPOST))
            {
                r.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                r.downloadHandler = new DownloadHandlerBuffer();
                r.SetRequestHeader("Content-Type", "application/json");
                r.SetRequestHeader("apikey", ApiKey);
                r.timeout = Timeout;
                yield return r.SendWebRequest();
                bool ok = r.result == UnityWebRequest.Result.Success;
                // 400 e 403 são do próprio ranking (tempo ou jogador inválido). O resto é falha de caminho: tenta depois
                bool refused = r.responseCode == 400 || r.responseCode == 403;
                done(ok ? Status.Done : refused ? Status.Refused : Status.Offline, r.downloadHandler.text);
            }
        }

        private static void Run(IEnumerator routine)
        {
            if (_runner == null)
            {
                GameObject go = new GameObject("OnlineRanking") { hideFlags = HideFlags.HideInHierarchy };
                UnityEngine.Object.DontDestroyOnLoad(go);
                _runner = go.AddComponent<Runner>();
            }
            _runner.StartCoroutine(routine);
        }
    }
}
