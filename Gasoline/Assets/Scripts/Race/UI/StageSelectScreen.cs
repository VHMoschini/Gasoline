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

        private void Start()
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
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) Previous();
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) Next();
            if (Input.GetKeyDown(KeyCode.Return)) Race();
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
            Show();
        }

        private void Show()
        {
            bool many = _tracks.Count > 1;
            previousArrow.SetActive(many);
            nextArrow.SetActive(many);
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
