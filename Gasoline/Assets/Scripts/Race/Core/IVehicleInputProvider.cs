using UnityEngine;

namespace Gasoline.Core
{
    /// <summary>
    /// Fonte de input de um veículo. É a costura que torna o carro agnóstico de quem
    /// o controla: jogador local (teclado/joystick), IA, ou um player remoto (rede).
    /// Implemente isso e plugue no campo "inputProvider" do CarPhysics.
    /// </summary>
    public interface IVehicleInputProvider
    {
        /// <summary>-1 (esquerda) a 1 (direita).</summary>
        float Horizontal { get; }

        /// <summary>-1 (ré) a 1 (acelerar).</summary>
        float Vertical { get; }

        /// <summary>0 a 1. Freio de mão / drift.</summary>
        float Handbrake { get; }
    }

    /// <summary>
    /// Entrada opcional do botão de boost. Separada de IVehicleInputProvider para não obrigar
    /// quem não usa o medidor (rede, cenas antigas) a implementar.
    /// </summary>
    public interface IBoostInputProvider
    {
        bool Boost { get; }
    }

    /// <summary>Entrada opcional do botão de pulo. O pulo sai no aperto; segurar não repete.</summary>
    public interface IJumpInputProvider
    {
        bool Jump { get; }
    }

    /// <summary>
    /// Ponte para o InputManager legado (teclado + joystick virtual mobile).
    /// É o provider usado por padrão quando nenhum outro é atribuído.
    /// O DriveInput aplica as opções do jogador (aceleração automática, sensibilidade).
    /// </summary>
    public class LocalPlayerInputProvider : MonoBehaviour, IVehicleInputProvider, IBoostInputProvider, IJumpInputProvider
    {
        [Tooltip("Quando falso, o provider devolve zero (usado durante contagem regressiva / fim de corrida).")]
        public bool inputEnabled = true;

        private readonly DriveInput _drive = new DriveInput();
        private CarPhysics _car;

        private void Awake()
        {
            _car = GetComponentInChildren<CarPhysics>();
            _drive.Reset();
        }

        private void Update()
        {
            if (inputEnabled && InputManager.Instance != null) _drive.Tick(InputManager.Instance, _car, Time.deltaTime);
            else _drive.Reset();
        }

        public float Horizontal
        {
            get { return inputEnabled ? _drive.Steer : 0f; }
        }

        public float Vertical
        {
            get { return inputEnabled ? _drive.Throttle : 0f; }
        }

        public float Handbrake
        {
            get { return inputEnabled ? _drive.Handbrake : 0f; }
        }

        public bool Boost
        {
            get { return inputEnabled && InputManager.Instance != null && InputManager.Instance.GetBoost(); }
        }

        public bool Jump
        {
            get { return inputEnabled && InputManager.Instance != null && InputManager.Instance.GetCarJump(); }
        }
    }

    /// <summary>
    /// Provider escrito por código. A IA e o sync de rede escrevem nos campos públicos.
    /// </summary>
    public class ScriptedInputProvider : MonoBehaviour, IVehicleInputProvider, IBoostInputProvider, IJumpInputProvider
    {
        [Range(-1f, 1f)] public float horizontal;
        [Range(-1f, 1f)] public float vertical;
        [Range(0f, 1f)] public float handbrake;
        public bool boost;
        public bool jump;

        public float Horizontal { get { return horizontal; } }
        public float Vertical { get { return vertical; } }
        public float Handbrake { get { return handbrake; } }
        public bool Boost { get { return boost; } }
        public bool Jump { get { return jump; } }

        public void Set(float h, float v, float hb)
        {
            horizontal = Mathf.Clamp(h, -1f, 1f);
            vertical = Mathf.Clamp(v, -1f, 1f);
            handbrake = Mathf.Clamp01(hb);
        }

        public void Reset()
        {
            horizontal = 0f;
            vertical = 0f;
            handbrake = 0f;
            boost = false;
            jump = false;
        }
    }
}
