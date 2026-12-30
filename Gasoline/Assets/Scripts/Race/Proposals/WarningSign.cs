using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Gasoline.UI;

namespace Gasoline.Proposals
{
    /// <summary>
    /// Placa de trânsito que salta na tela (capivara atropelada): losango amarelo com o desenho do bicho e uma tarja
    /// embaixo. Monta a própria tela na primeira vez e não segura o toque.
    /// </summary>
    public class WarningSign : MonoBehaviour
    {
        public Texture2D picture;
        public string message = "CUIDADO: ANIMAIS NA VIA";
        public float seconds = 2.1f;

        private GameObject _canvas;
        private RectTransform _sign, _bar;
        private CanvasGroup _group;
        private Image _flash;
        /// <summary>Quantas vezes apareceu (para os testes).</summary>
        public int Shown { get; private set; }

        public void Show()
        {
            if (_canvas == null) Build();
            Shown++;
            _canvas.SetActive(true);
            _group.alpha = 1f;
            _flash.color = new Color(1f, 0.93f, 0.72f, 0.85f);
            UIMotion.Value(_flash, 0.45f, 0f, u => _flash.color = new Color(1f, 0.93f, 0.72f, 0.85f * (1f - u)));
            // cai de cima, bate e balança como placa em poste
            UIMotion.Pop(_sign, 1.9f, 0f, 0.3f);
            UIMotion.Linear(_sign, 1.1f, 0f, u => _sign.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(u * Mathf.PI * 5f) * 13f * (1f - u) * (1f - u)));
            UIMotion.Slide(_bar, new Vector2(0f, -90f), 0.12f, 0.3f, true);
            UIMotion.Fade(_group, 1f, 0f, 0.3f, seconds, () => _canvas.SetActive(false));
        }

        private void Build()
        {
            _canvas = new GameObject("WarningSign", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            _canvas.transform.SetParent(transform, false);
            Canvas c = _canvas.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 40;
            CanvasScaler s = _canvas.GetComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920f, 1080f); s.matchWidthOrHeight = 1f;
            _group = _canvas.GetComponent<CanvasGroup>(); _group.blocksRaycasts = false; _group.interactable = false;

            _flash = Make<Image>("Flash", _canvas.transform, Vector2.zero, Vector2.zero);
            _flash.rectTransform.anchorMin = Vector2.zero; _flash.rectTransform.anchorMax = Vector2.one;

            RawImage sign = Make<RawImage>("Sign", _canvas.transform, new Vector2(0f, 270f), new Vector2(400f, 400f));
            sign.texture = picture; _sign = sign.rectTransform;

            Image bar = Make<Image>("Bar", _canvas.transform, new Vector2(0f, 22f), new Vector2(660f, 80f));
            bar.color = new Color(0.10f, 0.09f, 0.11f, 0.94f); _bar = bar.rectTransform;
            Image line = Make<Image>("Line", _bar, new Vector2(0f, -36f), new Vector2(660f, 8f)); line.color = new Color(1f, 0.77f, 0.13f);
            TextMeshProUGUI t = Make<TextMeshProUGUI>("Text", _bar, new Vector2(0f, 3f), new Vector2(620f, 70f));
            RaceHUD hud = FindFirstObjectByType<RaceHUD>();
            if (hud != null && hud.resultsTitle != null) t.font = hud.resultsTitle.font;
            t.text = message; t.alignment = TextAlignmentOptions.Center; t.color = Color.white;
            t.enableAutoSizing = true; t.fontSizeMin = 20f; t.fontSizeMax = 60f; t.textWrappingMode = TextWrappingModes.NoWrap;
        }

        private static T Make<T>(string name, Transform parent, Vector2 at, Vector2 size) where T : Graphic
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            T g = go.AddComponent<T>(); g.raycastTarget = false;
            g.rectTransform.anchoredPosition = at; g.rectTransform.sizeDelta = size;
            return g;
        }
    }
}
