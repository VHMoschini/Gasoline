using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Gasoline.Core;

namespace Gasoline.UI
{
    /// <summary>
    /// Ranking na tela: a placa com a posição, no resultado, e o painel com os melhores da pista e o apelido.
    /// É um prefab só (Resources/Ranking), montado por MobileFlowSetup.BuildRanking e criado na hora em que é usado,
    /// então mapa novo não precisa de nada.
    /// </summary>
    public class RankingView : MonoBehaviour
    {
        /// <summary>A estrelinha que marca a melhor volta, no meio de um texto (Resources/Sprite Assets/Estrela).</summary>
        public const string Star = "<sprite=\"Estrela\" index=0>";

        private const int Lines = 8;
        private const float PlateDelay = 0.95f;   // junto com as moedas, depois da tabela

        public GameObject plate, panel;
        public TextMeshProUGUI plateText, title, rows, footer;
        public Image raceFace, lapFace;
        public TextMeshProUGUI raceLabel, lapLabel;
        public TMP_InputField nameField;
        public Button closeButton;
        public Color on = Color.white, off = Color.gray, dark = Color.black;

        private string _track, _trackName;
        private bool _pointToPoint, _lapTab;
        private OnlineRanking.Status _status;
        private OnlineRanking.Reply _reply;
        private Button _backBefore;
        private readonly StringBuilder _sb = new StringBuilder(512);

        private bool _open;
        public bool IsOpen { get { return _open; } }

        /// <summary>O ranking desta tela, criado na primeira vez.</summary>
        public static RankingView For(Transform canvas)
        {
            RankingView view = canvas.GetComponentInChildren<RankingView>(true);
            if (view == null) view = Instantiate(Resources.Load<RankingView>("Ranking"), canvas, false);
            view.transform.SetAsLastSibling();
            foreach (Button b in view.GetComponentsInChildren<Button>(true)) ButtonFeel.Install(b);
            return view;
        }

        private void Awake()
        {
            plate.SetActive(false);
            panel.SetActive(false);
        }

        private void OnEnable() { OnlineRanking.Changed += OnChanged; }
        private void OnDisable() { OnlineRanking.Changed -= OnChanged; }

        // ---------- placa do resultado ----------

        public void ShowPlate(string trackName, bool pointToPoint)
        {
            if (OnlineRanking.LastTrack == null) return;
            _track = OnlineRanking.LastTrack;
            _trackName = trackName;
            _pointToPoint = pointToPoint;
            plate.SetActive(true);
            OnChanged();
            if (plate.activeSelf) UIMotion.Enter(plate.transform, new Vector2(0f, 260f), PlateDelay, 0.32f);
        }

        private void OnChanged()
        {
            if (!plate.activeSelf) return;
            _sb.Length = 0;
            _sb.Append("<size=70%>RANKING</size>\n");
            switch (OnlineRanking.LastStatus)
            {
                case OnlineRanking.Status.Sending: _sb.Append("ENVIANDO..."); break;
                case OnlineRanking.Status.Offline: _sb.Append("SEM INTERNET\n<size=70%>enviado depois</size>"); break;
                case OnlineRanking.Status.Refused: plate.SetActive(false); return;
                default:
                    Place("CORRIDA ", OnlineRanking.LastReply.race, OnlineRanking.NewRaceRecord);
                    if (!_pointToPoint) Place("\nVOLTA ", OnlineRanking.LastReply.lap, OnlineRanking.NewLapRecord);
                    UIMotion.Punch(plate.transform, OnlineRanking.NewRaceRecord || OnlineRanking.NewLapRecord ? 0.2f : 0.08f);
                    break;
            }
            plateText.text = _sb.ToString();
        }

        private void Place(string label, OnlineRanking.Board b, bool record)
        {
            if (record) _sb.Append("<color=#FFB627>");
            _sb.Append(label).Append(b.place).Append("º DE ").Append(b.total);
            if (record) _sb.Append("</color>");
        }

        public void OpenFromPlate()
        {
            Open(_track, _trackName, _pointToPoint);
        }

        // ---------- painel ----------

        public void Open(string track, string trackName, bool pointToPoint)
        {
            _track = track;
            _pointToPoint = pointToPoint;
            _lapTab = false;
            _reply = null;
            _status = OnlineRanking.Status.Sending;
            title.text = trackName.ToUpper();
            lapFace.gameObject.SetActive(!pointToPoint);
            nameField.SetTextWithoutNotify(OnlineRanking.PlayerName);
            if (!_open)
            {
                _open = true;
                UIMotion.OpenPanel(panel);
                // o voltar do Android fecha o ranking, não a tela
                BackKeyButton back = GetComponentInParent<BackKeyButton>();
                if (back != null) { _backBefore = back.button; back.button = closeButton; }
            }
            Show();
            Refresh();
        }

        public void Close()
        {
            if (!_open) return;
            _open = false;
            UIMotion.ClosePanel(panel);
            BackKeyButton back = GetComponentInParent<BackKeyButton>();
            if (back != null) back.button = _backBefore;
        }

        public void ShowRace() { Turn(false); }
        public void ShowLap() { Turn(true); }

        private void Turn(bool lap)
        {
            if (_lapTab == lap) return;
            _lapTab = lap;
            Show();
            UIMotion.Enter(rows, new Vector2(lap ? 140f : -140f, 0f), 0f, 0.24f);
        }

        /// <summary>Chamado pelo campo ao fechar o teclado.</summary>
        public void Rename(string typed)
        {
            if (typed.Trim() == OnlineRanking.PlayerName) return;
            if (OnlineRanking.Rename(typed))
            {
                // a lista já mostra o nome novo, sem esperar o servidor
                if (_reply != null)
                    foreach (OnlineRanking.Board b in new[] { _reply.race, _reply.lap })
                        foreach (OnlineRanking.Row r in b.rows) if (r.me) r.name = OnlineRanking.PlayerName;
                Show();
            }
            else footer.text = "Use de 3 a 14 letras ou números.";
            nameField.SetTextWithoutNotify(OnlineRanking.PlayerName);
        }

        private void Refresh()
        {
            string asked = _track;
            OnlineRanking.Fetch(asked, (status, reply) =>
            {
                if (this == null || _track != asked) return;
                _status = reply == null && status == OnlineRanking.Status.Done ? OnlineRanking.Status.Offline : status;
                _reply = reply;
                Show();
                UIMotion.Enter(rows, new Vector2(0f, -40f), 0f, 0.24f);
            });
        }

        private void Show()
        {
            Paint(raceFace, raceLabel, !_lapTab);
            Paint(lapFace, lapLabel, _lapTab);
            _sb.Length = 0;
            footer.text = "";
            if (_status == OnlineRanking.Status.Sending) _sb.Append("Carregando...");
            else if (_status != OnlineRanking.Status.Done)
            {
                OnlineRanking.Best mine = OnlineRanking.BestOf(_track);
                int ms = mine == null ? 0 : _lapTab ? mine.lapMs : mine.raceMs;
                if (ms > 0) Line("-", OnlineRanking.PlayerName, _lapTab ? mine.lapCar : mine.raceCar, ms, true);
                _sb.Append("Sem internet agora.");
                if (ms > 0) footer.text = "Seu tempo está guardado e vai para o ranking depois.";
            }
            else
            {
                OnlineRanking.Board b = _lapTab ? _reply.lap : _reply.race;
                int n = Mathf.Min(b.rows.Length, Lines);
                for (int i = 0; i < n; i++) Line(b.rows[i].place + "º", b.rows[i].name, b.rows[i].car, b.rows[i].ms, b.rows[i].me);
                if (b.place > n) Line(b.place + "º", OnlineRanking.PlayerName, b.car, b.ms, true);
                if (b.total == 0) _sb.Append("Ninguém marcou tempo aqui ainda.");
                else footer.text = b.place > 0 ? "Você está em " + b.place + "º de " + b.total + "." : "Corra nesta pista para entrar no ranking.";
            }
            rows.text = _sb.ToString();
        }

        private void Line(string place, string name, string car, int ms, bool me)
        {
            ItemData item = EconomyConfig.Find(car);
            if (me) _sb.Append("<color=#FFB627>");
            _sb.Append(place).Append("<pos=9%>").Append(name.ToUpper()).Append("<pos=48%><size=80%>").Append(item != null ? item.Label : "")
               .Append("</size><pos=80%>").Append(FormatTime(ms));
            if (me) _sb.Append("</color>");
            _sb.Append('\n');
        }

        private static string FormatTime(int ms) { return (ms / 60000).ToString("00") + ":" + (ms % 60000 / 1000).ToString("00") + "." + (ms % 1000).ToString("000"); }

        private void Paint(Image face, TextMeshProUGUI label, bool selected)
        {
            face.color = selected ? on : off;
            label.color = selected ? dark : on;
        }
    }
}
