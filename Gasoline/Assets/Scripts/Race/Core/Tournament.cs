using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gasoline.Core
{
    /// <summary>
    /// Torneio: algumas corridas em pistas sorteadas, somando pontos por colocação. Pontos, bônus e número
    /// de corridas ficam no <see cref="EconomyConfig"/>. Salvo no aparelho depois de cada corrida, então dá
    /// para fechar o jogo e continuar. Não precisa de internet.
    /// </summary>
    public static class Tournament
    {
        [Serializable]
        public class Stage
        {
            public string trackId, displayName, sceneName;
            public int laps;
        }

        [Serializable]
        public class Entrant
        {
            public string name;
            public bool isPlayer;
            public int total;
            /// <summary>Colocação e pontos de cada corrida já feita.</summary>
            public List<int> places = new List<int>(), points = new List<int>();

            public int LastPlace { get { return places.Count > 0 ? places[places.Count - 1] : 99; } }
        }

        [Serializable]
        private class Save
        {
            public List<Stage> stages = new List<Stage>();
            /// <summary>Na ordem da classificação.</summary>
            public List<Entrant> table = new List<Entrant>();
            public int done, carSeed;
        }

        private const string Key = "gasoline.tournament";
        private static Save _save;
        private static bool _loaded;

        /// <summary>A corrida desta cena vale para o torneio (uma corrida avulsa no meio dele não vale).</summary>
        public static bool Racing { get; private set; }

        /// <summary>A escolha de fase já abre no torneio.</summary>
        public static bool OpenOnStageSelect;

        /// <summary>Moedas do bônus final. Só depois da última corrida.</summary>
        public static int Bonus { get; private set; }

        /// <summary>Há um torneio começado, com corrida por fazer.</summary>
        public static bool InProgress { get { Load(); return _save != null && _save.done < _save.stages.Count; } }
        public static bool Finished { get { return _save != null && _save.done >= _save.stages.Count; } }
        public static int Done { get { Load(); return _save != null ? _save.done : 0; } }
        public static IReadOnlyList<Stage> Stages { get { Load(); return _save != null ? _save.stages : new List<Stage>(); } }
        public static IReadOnlyList<Entrant> Table { get { Load(); return _save != null ? _save.table : new List<Entrant>(); } }

        /// <summary>Os rivais usam o mesmo carro em todas as corridas do torneio.</summary>
        public static int CarSeed { get { return _save != null ? _save.carSeed : 0; } }

        public static int PlayerPlace
        {
            get
            {
                for (int i = 0; i < Table.Count; i++) if (Table[i].isPlayer) return i + 1;
                return -1;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget()
        {
            _save = null;
            _loaded = Racing = OpenOnStageSelect = false;
            Bonus = 0;
        }

        private static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            string json = PlayerPrefs.GetString(Key, "");
            if (json == "") return;
            try { _save = JsonUtility.FromJson<Save>(json); }
            catch (ArgumentException) { Debug.LogError("[Tournament] Torneio salvo ilegível: descartado."); }
            if (_save != null && _save.stages.Count == 0) _save = null;
        }

        private static void Store()
        {
            if (InProgress) PlayerPrefs.SetString(Key, JsonUtility.ToJson(_save));
            else PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }

        /// <summary>Sorteia as pistas, sem repetir. Com poucas pistas, o torneio fica mais curto.</summary>
        public static List<TrackCatalogEntry> Draw(IReadOnlyList<TrackCatalogEntry> playable)
        {
            List<TrackCatalogEntry> pool = new List<TrackCatalogEntry>(playable), drawn = new List<TrackCatalogEntry>();
            int races = EconomyConfig.Instance != null ? EconomyConfig.Instance.tournamentRaces : 4;
            while (drawn.Count < races && pool.Count > 0)
            {
                int i = UnityEngine.Random.Range(0, pool.Count);
                drawn.Add(pool[i]);
                pool.RemoveAt(i);
            }
            return drawn;
        }

        /// <summary>Começa do zero. O torneio anterior, se houver, é descartado.</summary>
        public static void Begin(IReadOnlyList<TrackCatalogEntry> tracks)
        {
            _loaded = true;
            Racing = false;
            Bonus = 0;
            _save = new Save { carSeed = UnityEngine.Random.Range(0, 1000) };
            foreach (TrackCatalogEntry t in tracks)
                _save.stages.Add(new Stage { trackId = t.trackId, displayName = t.displayName, sceneName = t.sceneName, laps = t.recommendedLaps });
            Store();
        }

        /// <summary>
        /// Confere o torneio salvo com as pistas de hoje: numa versão nova do jogo uma pista pode ter saído ou mudado de cena.
        /// </summary>
        public static void Validate(IReadOnlyList<TrackCatalogEntry> playable)
        {
            if (!InProgress) return;
            for (int i = _save.done; i < _save.stages.Count; i++)
            {
                Stage s = _save.stages[i];
                TrackCatalogEntry now = null;
                foreach (TrackCatalogEntry t in playable) if (t.trackId == s.trackId) now = t;
                if (now == null)
                {
                    Debug.LogWarning("[Tournament] A pista " + s.trackId + " saiu do jogo: torneio descartado.");
                    _save = null;
                    Store();
                    return;
                }
                s.displayName = now.displayName;
                s.sceneName = now.sceneName;
                s.laps = now.recommendedLaps;
            }
        }

        /// <summary>Prepara a próxima corrida e devolve a cena dela (null se não há torneio em andamento).</summary>
        public static string PrepareNext()
        {
            if (!InProgress) return null;
            Stage s = _save.stages[_save.done];
            RaceSession.Select(s.trackId, s.sceneName);
            RaceSession.Difficulty = AIDifficulty.Normal;
            RaceSession.LapsOverride = s.laps;
            RaceSession.GridSizeOverride = 0;
            Racing = true;
            return s.sceneName;
        }

        /// <summary>Saiu da corrida do torneio para outra tela. O que já foi pontuado continua salvo.</summary>
        public static void Leave() { Racing = false; }

        /// <summary>Soma os pontos da corrida que acabou. Na última, paga o bônus.</summary>
        public static void Record(RaceResults results)
        {
            if (!Racing || !InProgress) return;
            foreach (RaceResultRow row in results.rows)
            {
                Entrant e = _save.table.Find(x => x.isPlayer == row.isPlayer && (row.isPlayer || x.name == row.displayName));
                if (e == null)
                {
                    e = new Entrant { name = row.displayName, isPlayer = row.isPlayer };
                    _save.table.Add(e);
                }
                int points = EconomyConfig.PointsFor(row.place);
                e.places.Add(row.place);
                e.points.Add(points);
                e.total += points;
            }
            // empate: vale quem chegou na frente na última corrida
            _save.table.Sort((a, b) => a.total != b.total ? b.total.CompareTo(a.total) : a.LastPlace.CompareTo(b.LastPlace));
            _save.done++;
            Store();
            if (!Finished) return;
            Bonus = EconomyConfig.TournamentBonusFor(PlayerPlace);
            PlayerDatabase.AddCoins(Bonus);
        }
    }
}
