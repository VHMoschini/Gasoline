using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CarrouselItem : MonoBehaviour
{

    #region [ VARIABLES ]

    [SerializeField] private TextMeshProUGUI itemName;
    [SerializeField] private TextMeshProUGUI itemPrice;
    [SerializeField] private Image itemBaseImage;
    [SerializeField] private Image itemAuxiliarImage;

    internal Item itemConfig;

    private RectTransform _point;   // lugar da faixa em que este item está
    private Vector3 targetPosition;
    private Quaternion targetRotation;
    private Vector3 targetScale;

    private RectTransform localRectTransform;
    private CanvasGroup _group;
    private GameObject _frame;
    private float _alpha = 1f;

    private const float Edge = 2.2f;   // o item é desenhado pequeno e ampliado 3,3 vezes
    private static readonly Color Gold = new Color(1f, 0.714f, 0.153f);

    #endregion

    #region [ MESSAGES ]

    private void Start()
    {
        // o carrossel pode ter andado antes do primeiro quadro deste item
        if (localRectTransform != null) return;
        localRectTransform = GetComponent<RectTransform>();

        targetPosition = transform.localPosition;
        targetRotation = transform.rotation;
        targetScale = transform.localScale;
    }

    private void Update()
    {

        // posição local: em pontos da tela, continua certa se a tela girar ou mudar de tamanho
        if (_point != null) targetPosition = _point.localPosition;
        float k = 1f - Mathf.Exp(-14f * Gasoline.UI.UIMotion.Delta);
        localRectTransform.localPosition = Vector3.Lerp(localRectTransform.localPosition, targetPosition, k);
        localRectTransform.localScale = Vector3.Lerp(localRectTransform.localScale, targetScale, k);
        if (_group != null) _group.alpha = Mathf.Lerp(_group.alpha, _alpha, k);
    }

    #endregion

    #region [ METHODS ]

    internal void initializeItem(Item config)
    {
        itemConfig = config;

        if (config.data.isColor)
            itemBaseImage.color = config.data.color;
        else if (config.data.icon != null)
        {
            // miniatura da peça no lugar do desenho genérico da categoria
            Transform face = transform.Find("Selected");
            Image image = face != null ? face.GetComponent<Image>() : null;
            if (image != null)
            {
                image.sprite = config.data.icon;
                image.color = Color.white;
                image.preserveAspect = true;
                image.rectTransform.sizeDelta = ((RectTransform)transform).sizeDelta * 0.94f;
                image.rectTransform.localScale = Vector3.one;
            }
        }

    }

    internal void manipulateItem(RectTransform _transform, bool _interpolation = true)
    {
        if (localRectTransform == null) localRectTransform = GetComponent<RectTransform>();
        _point = _transform;
        targetPosition = _transform.localPosition;
        localRectTransform.rotation = _transform.rotation;
        targetScale = _transform.localScale;

        if (_interpolation)
            return;

        localRectTransform.localPosition = _transform.localPosition;
        localRectTransform.rotation = _transform.rotation;
        localRectTransform.localScale = _transform.localScale;
    }

    /// <summary>O do meio ganha moldura e fica aceso; os vizinhos ficam apagados.</summary>
    internal void Highlight(bool on, bool now)
    {
        if (_group == null) _group = Gasoline.UI.UIMotion.Group(gameObject);
        _alpha = on ? 1f : 0.45f;
        if (now) _group.alpha = _alpha;
        if (_frame == null && on) MakeFrame();
        if (_frame != null) _frame.SetActive(on);
        // cresce de novo a cada escolha: é o que diz "é este"
        if (on && !now) Pulse();
    }

    /// <summary>Encolhe um pouco; o próprio movimento do item leva de volta ao tamanho dele.</summary>
    internal void Pulse(float from = 0.72f)
    {
        if (localRectTransform == null) localRectTransform = GetComponent<RectTransform>();
        localRectTransform.localScale = targetScale * from;
    }

    private void MakeFrame()
    {
        _frame = new GameObject("Moldura", typeof(RectTransform));
        RectTransform root = (RectTransform)_frame.transform;
        root.SetParent(transform, false);
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = root.offsetMax = Vector2.zero;
        for (int i = 0; i < 4; i++)
        {
            RectTransform r = (RectTransform)new GameObject("Lado", typeof(RectTransform)).transform;
            r.SetParent(root, false);
            bool upright = i < 2;
            float side = i % 2;
            r.anchorMin = upright ? new Vector2(side, 0f) : new Vector2(0f, side);
            r.anchorMax = upright ? new Vector2(side, 1f) : new Vector2(1f, side);
            r.sizeDelta = new Vector2(Edge, Edge);
            Image line = r.gameObject.AddComponent<Image>();
            line.color = Gold;
            line.raycastTarget = false;
        }
    }

    internal void ChooseItem()
    {
        itemPrice.text = "Acquired";
    }

    #endregion
}
