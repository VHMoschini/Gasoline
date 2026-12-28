using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Botão de segurar na tela (boost, drift ou pulo). Escreve no InputManager, que junta com o teclado.
/// Precisa ficar DEPOIS do joystick no Canvas: a área do joystick cobre a tela inteira.
/// </summary>
public class TouchHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    public enum Kind { Boost, Drift, Jump }

    public Kind kind;
    public RectTransform visual;

    private int _pointer = int.MinValue;

    public bool Held { get { return _pointer != int.MinValue; } }

    public void OnPointerDown(PointerEventData e)
    {
        if (Held) return;
        _pointer = e.pointerId;
        Write(true);
    }

    public void OnPointerUp(PointerEventData e)
    {
        if (e.pointerId != _pointer) return;
        Release();
    }

    private void OnDisable()
    {
        Release();
    }

    private void OnApplicationFocus(bool focus)
    {
        if (!focus) Release();
    }

    private void Release()
    {
        if (!Held) return;
        _pointer = int.MinValue;
        Write(false);
    }

    private void Write(bool down)
    {
        InputManager input = InputManager.Instance;
        if (input != null)
        {
            if (kind == Kind.Boost) input.TouchBoost = down;
            else if (kind == Kind.Jump) input.TouchJump = down;
            else input.TouchDrift = down;
        }
        if (visual != null) visual.localScale = Vector3.one * (down ? 0.92f : 1f);
    }
}
