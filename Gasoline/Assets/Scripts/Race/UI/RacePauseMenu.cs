using UnityEngine;
using Gasoline.Core;

namespace Gasoline.UI
{
    /// <summary>
    /// Pausa da corrida: botão na tela, voltar do Android (Esc) e saída do aplicativo.
    /// Só vale para corrida local; com rede o tempo não pode parar.
    /// </summary>
    public class RacePauseMenu : MonoBehaviour
    {
        public GameObject pauseButton;
        public GameObject panel;

        private bool _over, _paused;

        public bool Paused { get { return _paused; } }

        private void OnEnable()
        {
            RaceSignals.PhaseChanged += OnPhaseChanged;
        }

        private void OnDisable()
        {
            RaceSignals.PhaseChanged -= OnPhaseChanged;
            // a cena está fechando: só devolve o tempo e o som
            _paused = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        private void Start()
        {
            SetPaused(false);
            if (!Tournament.Racing) return;
            // no torneio não se repete corrida; sair guarda o que já foi pontuado
            RectTransform restart = (RectTransform)panel.transform.Find("Bt_Restart"), stages = (RectTransform)panel.transform.Find("Bt_Stages"),
                          menu = (RectTransform)panel.transform.Find("Bt_Menu");
            restart.gameObject.SetActive(false);
            menu.anchoredPosition = stages.anchoredPosition;
            stages.anchoredPosition = restart.anchoredPosition;
            stages.GetComponentInChildren<TMPro.TextMeshProUGUI>().text = "SAIR DO TORNEIO";
        }

        private void Update()
        {
            if (!Input.GetKeyDown(KeyCode.Escape) || SettingsPanel.TakesBackKey) return;
            if (Paused) Resume();
            else Pause();
        }

        // atender uma ligação ou trocar de aplicativo não pode custar a corrida
        private void OnApplicationPause(bool leaving)
        {
            if (leaving) Pause();
        }

        public void Pause()
        {
            if (!_over) SetPaused(true);
        }

        public void Resume()
        {
            SetPaused(false);
        }

        private void SetPaused(bool paused)
        {
            if (panel != null && paused && !_paused) UIMotion.OpenPanel(panel);
            else if (panel != null && !paused) UIMotion.ClosePanel(panel);   // o jogo volta já; só a imagem demora um instante
            _paused = paused;
            if (pauseButton != null) pauseButton.SetActive(!paused && !_over);
            Time.timeScale = paused ? 0f : 1f;
            AudioListener.pause = paused;
        }

        private void OnPhaseChanged(string from, string to)
        {
            if (to != RacePhase.Finished && to != RacePhase.Results) return;
            _over = true;
            SetPaused(false);
        }
    }
}
