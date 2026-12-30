using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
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
        private readonly List<string> _lines = new List<string>();
        private ResultsReveal _reveal;
        private int _place, _total;
        private Color _placeColor;

        private static readonly Color Gold = new Color(1f, 0.714f, 0.153f);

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
            if (positionText != null) _placeColor = positionText.color;
            UseGameFont();
        }

        /// <summary>O HUD foi montado com a letra padrão da Unity: usa a mesma do menu, com contorno para ler sobre a pista.</summary>
        private void UseGameFont()
        {
            Material outline = Resources.Load<Material>("HudText");
            if (outline == null || resultsTitle == null) return;
            foreach (TextMeshProUGUI t in GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (t.font == null || !t.font.name.StartsWith("LiberationSans")) continue;
                t.font = resultsTitle.font;
                t.fontSharedMaterial = outline;
                t.fontSize *= 1.15f;   // é uma letra estreita: no mesmo tamanho parecia menor
            }
        }

        private void ShowPlace(int place, int total)
        {
            if (place == _place && total == _total) return;
            bool better = place < _place;
            bool racing = _place > 0 && _director.IsRacing && _director.RaceTime > 2f;   // na largada a ordem ainda se acerta
            _place = place;
            _total = total;
            positionText.text = place + "<size=60%>/" + total + "</size>";
            if (!racing) return;
            UIMotion.Punch(positionText.transform, better ? 0.35f : 0.15f, 0.32f);
            if (better) UIMotion.Value(positionText, 0.9f, 0f, u => positionText.color = Color.Lerp(Gold, _placeColor, u * u));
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
                ShowPlace(place, Mathf.Max(1, total));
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
            countdownText.color = value > 0 ? Color.white : Gold;
            UIMotion.Fade(UIMotion.Group(countdownText.gameObject), 0f, 1f, 0.08f);
            UIMotion.Pop(countdownText.transform, value > 0 ? 1.8f : 0.4f, 0f, 0.3f);
        }

        private void OnRaceStarted()
        {
            if (countdownText != null) StartCoroutine(ClearCountdown());
        }

        private IEnumerator ClearCountdown()
        {
            yield return new WaitForSeconds(0.7f);
            if (countdownText != null)
                UIMotion.Fade(UIMotion.Group(countdownText.gameObject), 1f, 0f, 0.3f, 0f, () => countdownText.text = "");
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
            UIMotion.Enter(bannerText, new Vector2(0f, 120f), 0f, 0.3f);
            yield return new WaitForSeconds(bannerSeconds);
            UIMotion.Fade(UIMotion.Group(bannerText.gameObject), 1f, 0f, 0.25f, 0f, () => bannerText.text = "");
            _bannerRoutine = null;
        }

        private void AppendColumns(RaceResultRow row)
        {
            if (row.isPlayer) _sb.Append("<color=#FFB627>");
            _sb.Append(row.place).Append("<pos=10%>").Append(row.displayName.ToUpper());
            // a corrida acaba quando o jogador chega: quem vinha atrás ainda não tem tempo
            _sb.Append("<pos=50%>").Append(row.finished ? FormatTime(row.totalTime) : "na pista");
            if (Tournament.Racing) _sb.Append("<pos=80%>+").Append(EconomyConfig.PointsFor(row.place)).Append(" PTS");
            else if (row.bestLap > 0f) _sb.Append("<pos=78%>").Append(RankingView.Star).Append("<size=75%> ").Append(FormatTime(row.bestLap)).Append("</size>");
            if (row.isPlayer) _sb.Append("</color>");
        }

        private void ShowResults()
        {
            if (resultsPanel != null) resultsPanel.SetActive(true);
            if (racePanel != null) racePanel.SetActive(false);
            BoostHUD boost = GetComponentInChildren<BoostHUD>();
            if (boost != null) boost.gameObject.SetActive(false);   // apareciam por trás da tabela
            if (resultsText == null) return;
            if (_reveal == null && resultsPanel != null)
            {
                _reveal = resultsPanel.AddComponent<ResultsReveal>();
                _reveal.Setup(resultsText, resultsTitle, transform);
            }
            if (Tournament.Racing) SetTournamentButton("CLASSIFICAÇÃO", ShowStandings);
            if (_reveal != null) _reveal.Open();

            RaceResults results = RaceSession.LastResults;
            bool table = _reveal != null && resultsTitle != null && results != null && results.rows.Length > 0;
            if (coinsPanel != null) coinsPanel.SetActive(false);
            _sb.Length = 0;
            _lines.Clear();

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
                        _lines.Add(_sb.ToString());
                        _sb.Length = 0;
                        continue;
                    }
                    _sb.Append(row.place).Append("  ");
                    _sb.Append(row.isPlayer ? "<b>" : "");
                    _sb.Append(row.displayName);
                    _sb.Append(row.isPlayer ? "</b>" : "");
                    _sb.Append("   ").Append(FormatTime(row.totalTime));
                    if (row.bestLap > 0f) _sb.Append("   ").Append(RankingView.Star).Append(" ").Append(FormatTime(row.bestLap));
                    _sb.Append('\n');
                }
            }

            if (table)
            {
                int me = System.Array.FindIndex(results.rows, r => r.isPlayer);
                _reveal.Rows(_lines, me, true);
                float at = _reveal.TableSeconds;
                _reveal.Slam(at);
                if (results.playerPlace == 1) _reveal.Confetti(at + 0.1f);
                else if (results.playerPlace == results.rows.Length && results.rows.Length > 1) _reveal.Loosen(at + 0.45f);
                ShowCoins(results.coins, at + 0.2f);
            }
            else
            {
                resultsText.text = _lines.Count > 0 ? string.Join("\n", _lines) : _sb.ToString();
                if (results != null) ShowCoins(results.coins, 0.3f);
            }
            if (_director != null && _director.track != null)
                RankingView.For(transform).ShowPlate(_director.track.displayName, PointToPoint);
        }

        /// <summary>A placa das moedas desce e o prêmio corre de zero até o valor, somando no total.</summary>
        private void ShowCoins(int won, float delay)
        {
            if (coinsPanel == null) return;
            coinsPanel.SetActive(won > 0);
            if (won <= 0) return;
            int before = PlayerDatabase.Coins - won;
            UIMotion.Enter(coinsPanel.transform, new Vector2(0f, 260f), delay, 0.32f);
            UIMotion.Count(coinsText, 0, won,
                n => "+" + PlayerDatabase.Format(n) + "\n<size=52%>TOTAL " + PlayerDatabase.Format(before + n) + "</size>",
                0.8f, delay + 0.2f, () => UIMotion.Punch(coinsPanel.transform, 0.14f));
        }

        /// <summary>No torneio sobram o botão de seguir e o do menu: não se repete corrida.</summary>
        private void SetTournamentButton(string label, UnityEngine.Events.UnityAction action)
        {
            RectTransform next = (RectTransform)resultsPanel.transform.Find("Bt_Again"), menu = (RectTransform)resultsPanel.transform.Find("Bt_Menu");
            resultsPanel.transform.Find("Bt_Stages").gameObject.SetActive(false);
            next.sizeDelta = new Vector2(620f, next.sizeDelta.y);
            next.anchoredPosition = new Vector2(-190f, next.anchoredPosition.y);
            menu.anchoredPosition = new Vector2(320f, menu.anchoredPosition.y);
            next.GetComponentInChildren<TextMeshProUGUI>().text = label;
            Button b = next.GetComponent<Button>();
            b.onClick = new Button.ButtonClickedEvent();   // sai o "correr de novo" gravado na cena
            b.onClick.AddListener(action);
        }

        private void ShowStandings()
        {
            bool over = Tournament.Finished;
            int place = Tournament.PlayerPlace;
            resultsTitle.text = !over ? "TORNEIO " + Tournament.Done + "/" + Tournament.Stages.Count : place == 1 ? "CAMPEÃO!" : place + "º NO TORNEIO";
            _lines.Clear();
            int me = -1;
            for (int i = 0; i < Tournament.Table.Count; i++)
            {
                Tournament.Entrant e = Tournament.Table[i];
                if (e.isPlayer) me = i;
                _lines.Add(StandingsLine(i, e, e.total));
            }
            _reveal.Rows(_lines, me, false);
            for (int i = 0; i < Tournament.Table.Count; i++)
            {
                // os pontos desta corrida entram na soma à vista
                int row = i;
                Tournament.Entrant e = Tournament.Table[i];
                int last = e.points.Count > 0 ? e.points[e.points.Count - 1] : 0;
                UIMotion.Count(_reveal.Row(i), e.total - last, e.total, n => StandingsLine(row, e, n), 0.6f, _reveal.TableSeconds + 0.1f);
            }
            _reveal.Slam(0.1f);
            if (over && place == 1) _reveal.Confetti(0.3f);
            ShowCoins(over ? Tournament.Bonus : 0, _reveal.TableSeconds + 0.2f);
            SetTournamentButton(over ? "NOVO TORNEIO" : "PRÓXIMA CORRIDA", GetComponent<RaceMenuActions>().NextTournamentRace);
            UIMotion.Pop(resultsPanel.transform.Find("Bt_Again"), 0.85f);
        }

        private string StandingsLine(int i, Tournament.Entrant e, int total)
        {
            _sb.Length = 0;
            if (e.isPlayer) _sb.Append("<color=#FFB627>");
            _sb.Append(i + 1).Append("<pos=10%>").Append(e.name.ToUpper()).Append("<pos=42%><size=75%>");
            for (int r = 0; r < e.points.Count; r++) _sb.Append(r > 0 ? " + " : "").Append(e.points[r]);
            _sb.Append("</size><pos=80%>").Append(total).Append(" PTS");
            if (e.isPlayer) _sb.Append("</color>");
            return _sb.ToString();
        }
    }
}
