using UnityEngine;
using UnityEngine.SceneManagement;
using Gasoline.Core;

namespace Gasoline.UI
{
    /// <summary>Botões do HUD: reiniciar, voltar ao menu, voltar à garagem.</summary>
    public class RaceMenuActions : MonoBehaviour
    {
        public string menuScene = "Menu";
        public string garageScene = "Garage";
        public string stageSelectScene = "StageSelect";
        public SceneLoader sceneLoader;

        private void Awake()
        {
            if (sceneLoader == null) sceneLoader = FindFirstObjectByType<SceneLoader>();
        }

        public void Restart()
        {
            Load(SceneManager.GetActiveScene().name);
        }

        /// <summary>Próxima corrida do torneio; sem nenhuma por fazer, volta à tela do torneio.</summary>
        public void NextTournamentRace()
        {
            string scene = Tournament.PrepareNext();
            Tournament.OpenOnStageSelect = scene == null;
            Load(scene ?? stageSelectScene);
        }

        public void GoToMenu()
        {
            Load(menuScene);
        }

        public void GoToGarage()
        {
            Load(garageScene);
        }

        public void GoToStageSelect()
        {
            Load(stageSelectScene);
        }

        public void StartRaceNow()
        {
            RaceDirector director = RaceDirector.Instance;
            if (director != null) director.StartRace();
        }

        private void Load(string scene)
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            if (sceneLoader != null) sceneLoader.FadeToLevel(scene);
            else SceneManager.LoadScene(scene);
        }
    }
}
