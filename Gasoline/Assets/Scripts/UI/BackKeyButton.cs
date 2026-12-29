using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// O botão voltar do Android (Esc no teclado) aciona o botão da tela. Sem botão, fecha o jogo:
/// é o que se espera na primeira tela.
/// </summary>
public class BackKeyButton : MonoBehaviour
{
    public Button button;

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape) || Gasoline.UI.SettingsPanel.TakesBackKey) return;
        if (button == null) Application.Quit();
        else if (button.isActiveAndEnabled && button.interactable) button.onClick.Invoke();
    }
}
