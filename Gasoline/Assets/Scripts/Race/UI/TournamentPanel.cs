using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Gasoline.Core;

namespace Gasoline.UI
{
    /// <summary>
    /// Torneio na escolha de fase: mostra as pistas sorteadas e os prêmios, começa ou continua.
    /// Montado por MobileFlowSetup.InstallTournament.
    /// </summary>
    public class TournamentPanel : MonoBehaviour
    {
        public StageSelectScreen screen;
        public GameObject panel;
        public TextMeshProUGUI title, stagesText, rulesText, startLabel, drawLabel;
        [Tooltip("O voltar do Android fecha o torneio; com ele fechado, sai da tela.")]
        public Button closeButton, screenBack;

        private List<TrackCatalogEntry> _drawn;
        private readonly StringBuilder _sb = new StringBuilder(256);

        private bool _open;
        public bool IsOpen { get { return _open; } }

        private void Start()
        {
            // quem chega nesta tela saiu da corrida
            Tournament.Leave();
            Tournament.Validate(screen.Tracks);
            panel.SetActive(false);
            if (Tournament.OpenOnStageSelect) Open();
            Tournament.OpenOnStageSelect = false;
        }

        public void Open()
        {
            if (screen.Tracks.Count == 0) return;
            _drawn = Tournament.InProgress ? null : Tournament.Draw(screen.Tracks);
            _open = true;
            UIMotion.OpenPanel(panel);
            SetBackKey(closeButton);
            Show();
        }

        public void Close()
        {
            _open = false;
            UIMotion.ClosePanel(panel);
            SetBackKey(screenBack);
        }

        private void SetBackKey(Button b) { GetComponent<BackKeyButton>().button = b; }

        /// <summary>Sorteia outras pistas. O torneio em andamento só é trocado ao tocar em COMEÇAR.</summary>
        public void DrawAgain()
        {
            _drawn = Tournament.Draw(screen.Tracks);
            Show();
            UIMotion.Enter(stagesText, new Vector2(140f, 0f), 0f, 0.28f);
        }

        public void StartOrContinue()
        {
            if (_drawn != null) Tournament.Begin(_drawn);
            string scene = Tournament.PrepareNext();
            if (scene != null) screen.starter.Load(scene);
        }

        private void Show()
        {
            bool going = _drawn == null;
            int count = going ? Tournament.Stages.Count : _drawn.Count;
            title.text = going ? "TORNEIO " + Tournament.Done + "/" + count : "TORNEIO";
            startLabel.text = going ? "CONTINUAR" : "COMEÇAR";
            drawLabel.text = going ? "NOVO TORNEIO" : "SORTEAR OUTRAS";

            _sb.Length = 0;
            for (int i = 0; i < count; i++)
            {
                string name = going ? Tournament.Stages[i].displayName : _drawn[i].displayName;
                bool past = going && i < Tournament.Done, next = i == (going ? Tournament.Done : 0);
                _sb.Append(next ? "<color=#FFB627>" : past ? "<alpha=#80>" : "<alpha=#FF>");
                _sb.Append(i + 1).Append("<pos=9%>").Append(name.ToUpper());
                if (past) _sb.Append("<pos=80%>").Append(PlayerPlaceIn(i)).Append("º LUGAR");
                _sb.Append(next ? "</color>\n" : "\n");
            }
            stagesText.text = _sb.ToString();

            _sb.Length = 0;
            if (going && Tournament.PlayerPlace > 0)
                _sb.Append("Você está em ").Append(Tournament.PlayerPlace).Append("º, com ")
                   .Append(Tournament.Table[Tournament.PlayerPlace - 1].total).Append(" pontos.\n");
            else _sb.Append("Cada corrida dá pontos. Quem somar mais é o campeão.\n");
            _sb.Append("Prêmio do campeão: ").Append(PlayerDatabase.Format(EconomyConfig.TournamentBonusFor(1))).Append(" moedas.");
            rulesText.text = _sb.ToString();
        }

        private static int PlayerPlaceIn(int race)
        {
            foreach (Tournament.Entrant e in Tournament.Table)
                if (e.isPlayer && race < e.places.Count) return e.places[race];
            return 0;
        }
    }
}
