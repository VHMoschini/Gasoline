using UnityEngine;
using UnityEngine.SceneManagement;
using Gasoline.Core;

namespace Gasoline.UI
{
    /// <summary>
    /// Botão de seleção de mapa. Coloque num botão da Garagem/Menu, escolha o
    /// catálogo e o índice (ou o id) da pista, e ligue o OnClick em
    /// <see cref="SelectAndLoad"/>.
    ///
    /// Se existir um SceneLoader na cena (o fade que o projeto já usa), ele é
    /// aproveitado automaticamente.
    /// </summary>
    public class TrackSelectButton : MonoBehaviour
    {
        [Header("Pista")]
        public TrackCatalog catalog;

        [Tooltip("Preencha o id OU deixe vazio e use o índice abaixo.")]
        public string trackId = "";
        public int trackIndex = 0;

        [Header("Opções da corrida")]
        [Tooltip("0 = usa o valor recomendado da pista.")]
        public int laps = 0;

        [Tooltip("0 = usa o valor do RaceConfig do mapa.")]
        public int gridSize = 0;

        public AIDifficulty difficulty = AIDifficulty.Normal;

        [Header("Transição")]
        public SceneLoader sceneLoader;

        /// <summary>Seleciona a pista e carrega a cena dela.</summary>
        public void SelectAndLoad()
        {
            TrackCatalogEntry entry = Resolve();
            if (entry == null)
            {
                Debug.LogError("[TrackSelectButton] Pista não encontrada no catálogo.");
                return;
            }

            RaceSession.Select(entry);
            RaceSession.Difficulty = difficulty;
            RaceSession.LapsOverride = laps > 0 ? laps : entry.recommendedLaps;
            RaceSession.GridSizeOverride = gridSize;

            Load(entry.sceneName);
        }

        public void Load(string scene)
        {
            if (sceneLoader == null) sceneLoader = FindFirstObjectByType<SceneLoader>();

            if (sceneLoader != null) sceneLoader.FadeToLevel(scene);
            else SceneManager.LoadScene(scene);
        }

        /// <summary>Só seleciona, sem carregar (para telas com botão "Correr" separado).</summary>
        public void SelectOnly()
        {
            TrackCatalogEntry entry = Resolve();
            if (entry == null) return;

            RaceSession.Select(entry);
            RaceSession.Difficulty = difficulty;
            RaceSession.LapsOverride = laps > 0 ? laps : entry.recommendedLaps;
            RaceSession.GridSizeOverride = gridSize;
        }

        private TrackCatalogEntry Resolve()
        {
            if (catalog == null) return null;
            if (!string.IsNullOrEmpty(trackId)) return catalog.Find(trackId);
            return catalog.GetAt(trackIndex);
        }
    }
}
