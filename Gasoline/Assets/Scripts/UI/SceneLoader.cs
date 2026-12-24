using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneLoader : MonoBehaviour
{
    [Tooltip("Aviso mostrado sobre a tela preta enquanto a próxima cena carrega.")]
    [SerializeField] private GameObject loadingLabel;

    private Animator m_Animator;
    private string sceneName;
    private bool loading;

    private void Start()
    {
        m_Animator = GetComponent<Animator>();
        if (loadingLabel != null) loadingLabel.SetActive(false);
    }

    public void FadeToLevel(string _sceneName)
    {
        // no toque é fácil bater duas vezes: vale o primeiro destino
        if (!string.IsNullOrEmpty(sceneName)) return;

        sceneName = _sceneName;
        m_Animator.SetTrigger("FadeOut");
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
