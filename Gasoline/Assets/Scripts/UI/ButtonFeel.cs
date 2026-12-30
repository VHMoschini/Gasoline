using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Gasoline.UI
{
    /// <summary>
    /// Todo botão afunda no toque e volta com um pulinho; o que não pode ser usado balança.
    /// Entra sozinho em cada cena (<see cref="InstallAll"/>), sem precisar montar nada.
    /// </summary>
    public class ButtonFeel : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private const float Pressed = 0.92f;

        private Button _button;
        private bool _down;

        public static void InstallAll()
        {
            foreach (Button b in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Install(b);
        }

        public static void Install(Button b)
        {
            if (b.GetComponent<ButtonFeel>() != null) return;
            RectTransform r = (RectTransform)b.transform;
            // áreas de toque invisíveis que cobrem a tela não são botões de apertar
            if (r.anchorMin != r.anchorMax || r.sizeDelta.x > 1000f) return;
            if (b.GetComponent<Animator>() != null && b.GetComponent<Animator>().runtimeAnimatorController != null) return;
            b.gameObject.AddComponent<ButtonFeel>()._button = b;
        }

        private void Awake() { if (_button == null) _button = GetComponent<Button>(); }

        public void OnPointerDown(PointerEventData e)
        {
            if (!_button.IsInteractable()) { UIMotion.Shake((RectTransform)transform); return; }
            _down = true;
            UIMotion.Hold(transform, Pressed);
        }

        public void OnPointerUp(PointerEventData e) { Release(); }
        public void OnPointerExit(PointerEventData e) { Release(); }

        private void OnDisable()
        {
            _down = false;
            UIMotion.Rest(transform);
        }

        private void Release()
        {
            if (!_down) return;
            _down = false;
            UIMotion.Pop(transform, Pressed, 0f, 0.22f);
        }
    }
}
