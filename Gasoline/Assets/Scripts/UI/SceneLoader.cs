using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Gasoline.UI;

/// <summary>
/// Troca de cena com a tela escurecendo e clareando. O mesmo preto serve para trocar algo grande dentro da cena
/// (<see cref="Blink"/>).
/// </summary>
public class SceneLoader : MonoBehaviour
{
    private const float OutSeconds = 0.28f, InSeconds = 0.4f;

    [Tooltip("Aviso mostrado sobre a tela preta enquanto a próxima cena carrega.")]
    [SerializeField] private GameObject loadingLabel;

    private Image _black;
    private CanvasGroup _loading;
    private string sceneName;
    private bool loading;
    private int _settle = 2;

    private void Awake()
    {
        // o fade era uma animação de 1 s que o quadro longo depois da carga comia pela metade
        Animator old = GetComponent<Animator>();
        if (old != null) old.enabled = false;

        _black = transform.Find("Canvas/FadePanel").GetComponent<Image>();
        RectTransform r = _black.rectTransform;
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.one * -20f;   // sobra: nenhuma beirada à mostra
        r.offsetMax = Vector2.one * 20f;
        Shade(1f);
        if (loadingLabel == null) return;
        _loading = UIMotion.Group(loadingLabel);
        loadingLabel.SetActive(false);
    }

    private void Update()
    {
        if (loading && _loading != null) _loading.alpha = 0.65f + 0.35f * Mathf.Cos(Time.unscaledTime * 5f);
        if (_settle < 0) return;
        // espera a cena assentar no escuro antes de clarear
        if (_settle-- == 0 && string.IsNullOrEmpty(sceneName)) UIMotion.Value(this, InSeconds, 0f, u => Shade(1f - u));
    }

    private void Shade(float a)
    {
        _black.color = new Color(0f, 0f, 0f, a);
        _black.enabled = a > 0f;   // apagado não custa preenchimento de tela no celular
    }

    public void FadeToLevel(string _sceneName)
    {
        // no toque é fácil bater duas vezes: vale o primeiro destino
        if (!string.IsNullOrEmpty(sceneName)) return;

        sceneName = _sceneName;
        _black.raycastTarget = true;
        float from = _black.color.a;
        UIMotion.Value(this, OutSeconds, 0f, u => Shade(Mathf.Lerp(from, 1f, u)), OnFadeComplete);
    }

    /// <summary>Escurece, troca, clareia. Se a tela já está saindo da cena, não faz nada.</summary>
    public void Blink(Action change)
    {
        if (!string.IsNullOrEmpty(sceneName)) return;
        float from = _black.color.a;
        UIMotion.Value(this, 0.14f, 0f, u => Shade(Mathf.Lerp(from, 1f, u)), () =>
        {
            change();
            UIMotion.Value(this, 0.26f, 0.05f, u => Shade(1f - u));
        });
    }

    public void OnFadeComplete()
    {
        if (loading || string.IsNullOrEmpty(sceneName)) return;
        loading = true;
        if (loadingLabel != null) loadingLabel.SetActive(true);
        // assíncrono para o aviso aparecer antes de o aparelho ocupar a tela com a carga
        SceneManager.LoadSceneAsync(sceneName);
    }
}
