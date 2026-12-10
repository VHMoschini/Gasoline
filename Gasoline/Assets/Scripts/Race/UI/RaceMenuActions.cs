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
        public SceneLoader sceneLoader;

        private void Awake()
        {
            if (sceneLoader == null) sceneLoader = FindFirstObjectByType<SceneLoader>();
        }

        public void Restart()
        {
            Load(SceneManager.GetActiveScene().name);
        }

        public void GoToMenu()
        {
            Load(menuScene);
        }

        public void GoToGarage()
        {
            Load(garageScene);
        }

        public void StartRaceNow()
        {
            RaceDirector director = RaceDirector.Instance;
            if (director != null) director.StartRace();
        }

        private void Load(string scene)
        {
            Time.timeScale = 1f;
            if (sceneLoader != null) sceneLoader.FadeToLevel(scene);
            else SceneManager.LoadScene(scene);
        }
    }
}
