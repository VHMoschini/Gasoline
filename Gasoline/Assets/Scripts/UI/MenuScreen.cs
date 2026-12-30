using UnityEngine;

namespace Gasoline.UI
{
    /// <summary>
    /// Menu inicial: a tela dele é filmada pela câmera e tem animação própria (Menu_Intro). Aqui só entra o que fica
    /// por cima dela, que antes já aparecia durante o preto da abertura.
    /// </summary>
    public class MenuScreen : MonoBehaviour
    {
        [Tooltip("Quando o carro termina de atravessar a parede, em segundos.")]
        public float introSeconds = 1.35f;
        public RectTransform options;

        private void Start() { UIMotion.Enter(options, new Vector2(0f, 220f), introSeconds, 0.35f); }
    }
}
