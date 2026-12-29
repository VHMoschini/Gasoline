using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gasoline.Core
{
    /// <summary>
    /// Estado que atravessa cenas: qual pista foi escolhida no menu/garagem, qual
    /// dificuldade, quantos oponentes. O RaceDirector lê isso ao iniciar a cena.
    /// Mantido estático de propósito: nenhuma cena precisa carregar um prefab
    /// persistente só para escolher um mapa.
    /// </summary>
    public static class RaceSession
    {
        public static string SelectedTrackId { get; private set; }
        public static string SelectedSceneName { get; private set; }
        public static AIDifficulty Difficulty = AIDifficulty.Normal;

        /// <summary>0 = usa o valor do RaceConfig do mapa.</summary>
        public static int GridSizeOverride = 0;

        /// <summary>0 = usa o valor do RaceConfig do mapa.</summary>
        public static int LapsOverride = 0;

        public static RaceResults LastResults;

        public static void Select(TrackCatalogEntry entry)
        {
            if (entry == null) return;
            SelectedTrackId = entry.trackId;
            SelectedSceneName = entry.sceneName;
        }

        public static void Select(string trackId, string sceneName)
        {
            SelectedTrackId = trackId;
            SelectedSceneName = sceneName;
        }

        /// <summary>Carrega a cena da pista selecionada (ou uma informada direto).</summary>
        public static void LoadSelectedTrack(string fallbackScene = "Map")
        {
            string scene = !string.IsNullOrEmpty(SelectedSceneName) ? SelectedSceneName : fallbackScene;
            SceneManager.LoadScene(scene);
        }

        public static void Clear()
        {
            SelectedTrackId = null;
            SelectedSceneName = null;
            GridSizeOverride = 0;
            LapsOverride = 0;
            LastResults = null;
        }
    }

    /// <summary>Resultado consolidado de uma corrida, para a tela de resultados.</summary>
    public class RaceResults
    {
        public string trackId;
        public RaceResultRow[] rows = new RaceResultRow[0];
        public int playerPlace = -1;
        /// <summary>Moedas que o jogador ganhou nesta corrida (já somadas ao saldo).</summary>
        public int coins;
    }

    public struct RaceResultRow
    {
        public string displayName;
        public int place;
        public int laps;
        public float totalTime;
        public float bestLap;
        public bool isPlayer;
        public bool finished;
    }
}
