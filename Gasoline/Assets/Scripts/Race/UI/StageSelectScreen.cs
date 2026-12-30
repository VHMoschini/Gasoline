using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Gasoline.Core;

namespace Gasoline.UI
{
    /// <summary>
    /// Tela de escolha de fase. Para liberar mais uma pista, acrescente o id dela em
    /// <see cref="trackIds"/> e ligue a cena nas Build Settings; as setas aparecem sozinhas.
    /// </summary>
    public class StageSelectScreen : MonoBehaviour
    {
        public TrackCatalog catalog;
        [Tooltip("Pistas que aparecem nesta tela, na ordem. São os ids do TrackCatalog.")]
        public List<string> trackIds = new List<string>();

        [Header("Tela")]
        public Image preview;
        public AspectRatioFitter previewFitter;
        public TextMeshProUGUI nameText;
        public TextMeshProUGUI descriptionText;
        public TextMeshProUGUI infoText;
        public TextMeshProUGUI pageText;
        public GameObject previousArrow;
        public GameObject nextArrow;

        [Tooltip("Quem guarda a escolha e carrega a cena.")]
        public TrackSelectButton starter;

        private readonly List<TrackCatalogEntry> _tracks = new List<TrackCatalogEntry>();
        private int _index;
        private RankingView _ranking;
        private Image _leaving;

        [Tooltip("Torneio, aberto por cima desta tela.")]
        public TournamentPanel tournament;

        /// <summary>Pistas liberadas, na ordem da tela.</summary>
        public IReadOnlyList<TrackCatalogEntry> Tracks { get { return _tracks; } }

        // antes do Start do TournamentPanel, que usa a lista
        private void Awake()
        {
            for (int i = 0; i < trackIds.Count; i++)
            {
                TrackCatalogEntry e = catalog.Find(trackIds[i]);
                if (e != null && e.unlocked) _tracks.Add(e);
                else Debug.LogWarning("[StageSelect] Pista fora do catálogo ou bloqueada: " + trackIds[i]);
            }

            // volta na última pista escolhida
            for (int i = 0; i < _tracks.Count; i++)
                if (_tracks[i].trackId == RaceSession.SelectedTrackId) _index = i;

            Show();
        }

        private void Update()
        {
            if (tournament != null && tournament.IsOpen || _ranking != null && _ranking.IsOpen) return;
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) Previous();
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) Next();
            if (Input.GetKeyDown(KeyCode.Return)) Race();
        }

        private void Start()
        {
            OnlineRanking.Flush();
            Transform safe = nameText.transform.parent;
            // o CORRER primeiro: já está no lugar quando a tela termina de clarear
            string[] names = { "Bt_Race", "Bt_Tournament", "Bt_Back", "Bt_Ranking", "PagePlate", "Title", "StageName", "StageInfo", "StageDescription" };
            Vector2[] from = { Vector2.down * 260f, Vector2.down * 260f, Vector2.up * 200f, Vector2.up * 200f, Vector2.up * 200f,
                               Vector2.left * 300f, Vector2.left * 300f, Vector2.left * 300f, Vector2.left * 300f };
            for (int i = 0; i < names.Length; i++)
            {
                Transform t = safe.Find(names[i]);
                if (t != null) UIMotion.Enter(t, from[i], 0.04f + i * 0.03f, 0.32f);
            }
        }

        /// <summary>Ranking da pista que está na tela.</summary>
        public void OpenRanking()
        {
            if (_tracks.Count == 0) return;
            _ranking = RankingView.For(transform);
            _ranking.Open(_tracks[_index].trackId, _tracks[_index].displayName, _tracks[_index].pointToPoint);
        }

        public void Previous() { Step(-1); }
        public void Next() { Step(1); }

        public void Race()
        {
            if (_tracks.Count == 0) return;
            starter.catalog = catalog;
            starter.trackId = _tracks[_index].trackId;
            starter.SelectAndLoad();
        }

        private void Step(int dir)
        {
            if (_tracks.Count < 2) return;
            _index = (_index + dir + _tracks.Count) % _tracks.Count;
            Leave();
            Show();

            // a foto nova chega um pouco maior e assenta; os textos vêm do lado da seta
            UIMotion.Settle(preview.transform, 1.08f);
            Vector2 side = new Vector2(120f * dir, 0f);
            UIMotion.Enter(nameText, side, 0f, 0.26f);
            UIMotion.Enter(infoText, side, 0.04f, 0.26f);
            UIMotion.Enter(descriptionText, side, 0.08f, 0.26f);
            UIMotion.Punch(pageText.transform, 0.3f);
            UIMotion.Punch((dir > 0 ? nextArrow : previousArrow).transform, 0.18f);
        }

        /// <summary>A foto que estava na tela fica por cima e some, em vez de trocar seca.</summary>
        private void Leave()
        {
            if (_leaving == null)
            {
                _leaving = Instantiate(preview, preview.transform.parent);
                _leaving.name = "PreviewSaindo";
                _leaving.transform.SetSiblingIndex(preview.transform.GetSiblingIndex() + 1);
            }
            Image gone = _leaving;
            gone.sprite = preview.sprite;
            gone.enabled = preview.enabled;
            gone.GetComponent<AspectRatioFitter>().aspectRatio = previewFitter.aspectRatio;
            gone.gameObject.SetActive(true);
            UIMotion.Fade(UIMotion.Group(gone.gameObject), 1f, 0f, 0.24f, 0f, () => gone.gameObject.SetActive(false));
        }

        private void Show()
        {
            bool many = _tracks.Count > 1;
            previousArrow.SetActive(many);
            nextArrow.SetActive(many);
            pageText.transform.parent.gameObject.SetActive(many);
            pageText.text = many ? (_index + 1) + "/" + _tracks.Count : "";
            if (_tracks.Count == 0) return;

            TrackCatalogEntry e = _tracks[_index];
            nameText.text = e.displayName.ToUpper();
            descriptionText.text = e.description;
            infoText.text = e.pointToPoint ? "PONTO A PONTO" : e.recommendedLaps + (e.recommendedLaps == 1 ? " VOLTA" : " VOLTAS");
            preview.enabled = e.preview != null;
            preview.sprite = e.preview;
            if (e.preview != null)
                previewFitter.aspectRatio = e.preview.rect.width / e.preview.rect.height;
        }
    }
}
