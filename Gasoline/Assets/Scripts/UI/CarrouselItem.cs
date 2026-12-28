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

    private Vector3 targetPosition;
    private Quaternion targetRotation;
    private Vector3 targetScale;

    private RectTransform localRectTransform;

    #endregion

    #region [ MESSAGES ]

    private void Start()
    {
        // o carrossel pode ter andado antes do primeiro quadro deste item
        if (localRectTransform != null) return;
        localRectTransform = GetComponent<RectTransform>();

        targetPosition = transform.position;
        targetRotation = transform.rotation;
        targetScale = transform.localScale;
    }

    private void Update()
    {

        localRectTransform.position = Vector3.Lerp(transform.position, targetPosition, Time.deltaTime * 10);
        localRectTransform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.deltaTime * 10);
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
        targetPosition = _transform.position;
        localRectTransform.rotation = _transform.rotation;
        targetScale = _transform.localScale;

        if (_interpolation)
            return;

        localRectTransform.position = _transform.position;
        localRectTransform.rotation = _transform.rotation;
        localRectTransform.localScale = _transform.localScale;
    }

    internal void ChooseItem()
    {
        itemPrice.text = "Acquired";
    }

    #endregion
}
