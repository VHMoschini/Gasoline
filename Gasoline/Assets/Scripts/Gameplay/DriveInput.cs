using UnityEngine;

/// <summary>
/// Transforma o toque (ou o teclado) do jogador local em volante, acelerador e freio de mão,
/// conforme as opções do <see cref="GameSettings"/>. A IA e as cenas antigas não passam por aqui.
/// </summary>
public class DriveInput
{
    /// <summary>No automático: até este tempo o toque é drift; segurando mais, vira freio.</summary>
    public const float HoldToBrake = 0.35f;

    // resposta em alta velocidade para as sensibilidades 1 a 4 (a 5 é a original, sem filtro)
    private static readonly float[] Curve = { 2.4f, 2f, 1.6f, 1.3f };   // maior = menos volante no meio do curso
    private static readonly float[] Rate = { 1.6f, 2.2f, 3.2f, 5f };    // volante por segundo ao virar
    private const float QuickRate = 8f, ReturnRate = 10f;

    public float Steer { get; private set; }
    public float Throttle { get; private set; }
    public float Handbrake { get; private set; }

    private float _pressedAt = -10f;
    private bool _wasDown, _ignorePress;

    /// <summary>Sem controle (contagem, fim da corrida). Botão já apertado só vale depois de soltar.</summary>
    public void Reset()
    {
        Steer = Throttle = Handbrake = 0f;
        _pressedAt = -10f;
        _wasDown = false;
        _ignorePress = true;
    }

    public void Tick(InputManager input, CarPhysics car, float dt)
    {
        bool auto = GameSettings.AutoThrottle;
        bool original = GameSettings.Steering >= GameSettings.MaxSteering;
        bool drifting = car != null && car.IsDrifting;
        float speed = car != null ? car.carVelocity.magnitude : 0f;
        bool fast = car != null && car.carVelocity.z > car.driftMinSpeed;

        float handbrake = input.GetJump();
        bool down = handbrake > 0.1f;
        if (!down) _ignorePress = false;
        bool press = down && !_wasDown && !_ignorePress;
        _wasDown = down;
        if (press) _pressedAt = Time.time;
        float since = Time.time - _pressedAt;
        bool asksDrift = auto && fast && !drifting && since < HoldToBrake;

        // volante
        float raw = original ? input.GetHorizontal() : input.GetSteer();
        if (original) Steer = raw;
        else
        {
            int level = GameSettings.Steering - 1;
            // devagar (manobra) e em drift a resposta é direta; suaviza conforme a velocidade sobe
            float k = drifting || asksDrift ? 0f : Mathf.InverseLerp(10f, 45f, speed);
            float target = Mathf.Sign(raw) * Mathf.Pow(Mathf.Abs(raw), Mathf.Lerp(1f, Curve[level], k));
            bool returning = Steer * target < 0f || Mathf.Abs(target) < Mathf.Abs(Steer);
            Steer = Mathf.MoveTowards(Steer, target, (returning ? ReturnRate : Mathf.Lerp(QuickRate, Rate[level], k)) * dt);
        }

        // acelerador e freio
        float stick = original ? input.GetVertical() : input.GetThrottle();
        if (!auto)
        {
            Throttle = stick;
            Handbrake = handbrake;
            return;
        }

        // o freio de mão só sai já virando: reto ele frearia o carro em vez de abrir a traseira
        Handbrake = asksDrift && Mathf.Abs(Steer) > 0.2f ? 1f : 0f;
        bool brake = down && !_ignorePress && (since > HoldToBrake || (!fast && !drifting));
        float keys = Input.GetAxis("Vertical");
        Throttle = brake ? -1f : keys < -0.1f ? keys : 1f;
    }
}
