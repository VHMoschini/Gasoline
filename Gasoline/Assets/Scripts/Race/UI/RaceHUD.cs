using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using Gasoline.Core;

namespace Gasoline.UI
{
    /// <summary>
    /// HUD da corrida. Só escuta <see cref="RaceSignals"/> — não conhece o
    /// RaceDirector, a IA nem os eventos do mapa. Qualquer campo pode ficar vazio.
    /// </summary>
    public class RaceHUD : MonoBehaviour
    {
        [Header("Textos")]
        public TextMeshProUGUI positionText;
        public TextMeshProUGUI lapText;
        public TextMeshProUGUI timeText;
        public TextMeshProUGUI speedText;
        public TextMeshProUGUI countdownText;
        public TextMeshProUGUI bannerText;

        [Header("Painéis")]
        public GameObject racePanel;
        public GameObject resultsPanel;
        public TextMeshProUGUI resultsText;
        [Tooltip("Opcional: título separado, com a colocação do jogador.")]
        public TextMeshProUGUI resultsTitle;
        [Tooltip("Moedas ganhas. O painel some quando não houve prêmio.")]
        public GameObject coinsPanel;
        public TextMeshProUGUI coinsText;

        [Header("Aviso de volta")]
        public float bannerSeconds = 3.5f;

        private RaceDirector _director;
        private Coroutine _bannerRoutine;
        private readonly StringBuilder _sb = new StringBuilder(256);

        private void OnEnable()
        {
            RaceSignals.CountdownTick += OnCountdown;
            RaceSignals.RaceStarted += OnRaceStarted;
            RaceSignals.PhaseChanged += OnPhaseChanged;
            RaceSignals.LapCompleted += OnLapCompleted;
        }

        private void OnDisable()
        {
            RaceSignals.CountdownTick -= OnCountdown;
            RaceSignals.RaceStarted -= OnRaceStarted;
            RaceSignals.PhaseChanged -= OnPhaseChanged;
            RaceSignals.LapCompleted -= OnLapCompleted;
        }

        private void Start()
        {
            _director = RaceDirector.Instance;
            if (resultsPanel != null) resultsPanel.SetActive(false);
            if (countdownText != null) countdownText.text = "";
            if (bannerText != null) bannerText.text = "";
        }

        private void Update()
        {
            if (_director == null) _director = RaceDirector.Instance;
            if (_director == null) return;

            RaceParticipant player = _director.LocalPlayer;

            if (positionText != null)
            {
                int total = _director.Participants.Count;
                int place = player != null ? player.racePosition : 1;
                positionText.text = place + "/" + Mathf.Max(1, total);
            }

            if (lapText != null && PointToPoint)
            {
                Gasoline.Track.TrackDefinition track = _director.track;
                float at = player != null ? player.Progress - player.lap : 0f;
                lapText.text = "DESCIDA " + Mathf.RoundToInt(Mathf.InverseLerp(track.startFraction, track.finishFraction, at) * 100f) + "%";
            }
            else if (lapText != null)
            {
                int lap = player != null ? Mathf.Clamp(player.lap, 0, _director.TotalLaps) : 0;
                lapText.text = "VOLTA " + Mathf.Max(1, lap) + "/" + _director.TotalLaps;
            }

            if (timeText != null)
                timeText.text = FormatTime(player != null ? player.currentLapTime : 0f);

            if (speedText != null)
                speedText.text = Mathf.RoundToInt(player != null ? player.SpeedKmh : 0f) + " km/h";
        }

        private bool PointToPoint { get { return _director != null && _director.track != null && _director.track.pointToPoint; } }

        private static string FormatTime(float seconds)
        {
            if (seconds < 0f) seconds = 0f;
            int m = (int)(seconds / 60f);
            float s = seconds - m * 60f;
            return m.ToString("00") + ":" + s.ToString("00.00");
        }

        private void OnCountdown(int value)
        {
            if (countdownText == null) return;
            countdownText.text = value > 0 ? value.ToString() : "VAI!";
        }

        private void OnRaceStarted()
        {
            if (countdownText != null) StartCoroutine(ClearCountdown());
        }

        private IEnumerator ClearCountdown()
        {
            yield return new WaitForSeconds(1f);
            if (countdownText != null) countdownText.text = "";
        }

        private void OnPhaseChanged(string from, string to)
        {
            if (to == RacePhase.Results)
                ShowResults();
        }

        private void OnLapCompleted(RaceParticipant participant, int lap)
        {
            if (!participant.IsLocalPlayer || PointToPoint) return;
            if (_director != null && lap <= _director.TotalLaps)
                ShowBanner("VOLTA " + lap);
        }

        public void ShowBanner(string message)
        {
            if (bannerText == null) return;
            if (_bannerRoutine != null) StopCoroutine(_bannerRoutine);
            _bannerRoutine = StartCoroutine(BannerRoutine(message));
        }

        private IEnumerator BannerRoutine(string message)
        {
            bannerText.text = message;
            yield return new WaitForSeconds(bannerSeconds);
            bannerText.text = "";
            _bannerRoutine = null;
        }

        private void AppendColumns(RaceResultRow row)
        {
            if (row.isPlayer) _sb.Append("<color=#FFB627>");
            _sb.Append(row.place).Append("<pos=10%>").Append(row.displayName.ToUpper());
            // a corrida acaba quando o jogador chega: quem vinha atrás ainda não tem tempo
            _sb.Append("<pos=50%>").Append(row.finished ? FormatTime(row.totalTime) : "na pista");
            if (row.bestLap > 0f) _sb.Append("<pos=75%><size=75%>melhor ").Append(FormatTime(row.bestLap)).Append("</size>");
            if (row.isPlayer) _sb.Append("</color>");
            _sb.Append('\n');
        }

        private void ShowResults()
        {
            if (resultsPanel != null) resultsPanel.SetActive(true);
            if (racePanel != null) racePanel.SetActive(false);
            if (resultsText == null) return;

            RaceResults results = RaceSession.LastResults;
            if (coinsPanel != null)
            {
                bool won = results != null && results.coins > 0;
                coinsPanel.SetActive(won);
                if (won) coinsText.text = "+" + PlayerDatabase.Format(results.coins) + "\n<size=52%>TOTAL " + PlayerDatabase.Format(PlayerDatabase.Coins) + "</size>";
            }
            _sb.Length = 0;

            if (results == null || results.rows.Length == 0)
            {
                _sb.Append("CORRIDA ENCERRADA");
            }
            else
            {
                if (resultsTitle != null)
                    resultsTitle.text = results.playerPlace > 0 ? results.playerPlace + "º LUGAR" : "RESULTADO";
                else
                    _sb.Append("RESULTADO\n\n");
                for (int i = 0; i < results.rows.Length; i++)
                {
                    RaceResultRow row = results.rows[i];
                    if (resultsTitle != null)
                    {
                        AppendColumns(row);
                        continue;
                    }
                    _sb.Append(row.place).Append("  ");
                    _sb.Append(row.isPlayer ? "<b>" : "");
                    _sb.Append(row.displayName);
                    _sb.Append(row.isPlayer ? "</b>" : "");
                    _sb.Append("   ").Append(FormatTime(row.totalTime));
                    if (row.bestLap > 0f) _sb.Append("   (melhor ").Append(FormatTime(row.bestLap)).Append(")");
                    _sb.Append('\n');
                }
            }

            resultsText.text = _sb.ToString();
        }
    }
}
