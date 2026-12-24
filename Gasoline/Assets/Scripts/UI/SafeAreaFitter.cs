using UnityEngine;

/// <summary>
/// Encolhe o RectTransform (esticado na tela) para dentro da área segura do aparelho,
/// para nada ficar embaixo do recorte da câmera nem dos cantos arredondados.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class SafeAreaFitter : MonoBehaviour
{
    private Rect _applied;
    private int _width, _height;

    private void OnEnable()
    {
        Apply();
    }

    private void Update()
    {
        // muda quando o jogador vira o aparelho para o outro lado
        if (Screen.safeArea != _applied || Screen.width != _width || Screen.height != _height) Apply();
    }

    private void Apply()
    {
        _applied = Screen.safeArea;
        _width = Screen.width;
        _height = Screen.height;
        if (_width <= 0 || _height <= 0) return;

        RectTransform r = (RectTransform)transform;
        r.anchorMin = new Vector2(_applied.xMin / _width, _applied.yMin / _height);
        r.anchorMax = new Vector2(_applied.xMax / _width, _applied.yMax / _height);
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
    }
}
