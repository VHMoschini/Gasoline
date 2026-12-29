using UnityEngine;

/// <summary>
/// Opções do jogador, salvas no aparelho (PlayerPrefs). Valem na hora, em qualquer fase.
/// </summary>
public static class GameSettings
{
    private const string AutoKey = "gasoline.autoThrottle", SteerKey = "gasoline.steering", JumpKey = "gasoline.jump", PushKey = "gasoline.jumpPush", BlurKey = "gasoline.motionBlur";
    public const int MinSteering = 1, MaxSteering = 5, DefaultSteering = 3;
    public const int JumpLevels = 3, DefaultJump = 2, DefaultPush = 2;

    private static bool _loaded, _auto, _blur;
    private static int _steering, _jump, _push;

    /// <summary>O carro acelera sozinho e o botão de drift também freia.</summary>
    public static bool AutoThrottle
    {
        get { Load(); return _auto; }
        set
        {
            Load();
            _auto = value;
            PlayerPrefs.SetInt(AutoKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    /// <summary>Motion blur da câmera na corrida (o PostFXQuality aplica).</summary>
    public static bool MotionBlur
    {
        get { Load(); return _blur; }
        set
        {
            Load();
            _blur = value;
            PlayerPrefs.SetInt(BlurKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    /// <summary>1 (mais suave) a 5 (a resposta original: volante cheio em qualquer toque).</summary>
    public static int Steering
    {
        get { Load(); return _steering; }
        set
        {
            Load();
            _steering = Mathf.Clamp(value, MinSteering, MaxSteering);
            PlayerPrefs.SetInt(SteerKey, _steering);
            PlayerPrefs.Save();
        }
    }

    /// <summary>Altura do pulo: 1 baixo, 2 normal, 3 alto. As alturas ficam no BoostCombatConfig.</summary>
    public static int JumpPower
    {
        get { Load(); return _jump; }
        set
        {
            Load();
            _jump = Mathf.Clamp(value, 1, JumpLevels);
            PlayerPrefs.SetInt(JumpKey, _jump);
            PlayerPrefs.Save();
        }
    }

    /// <summary>Impulso do pulo para a frente: 1 sem, 2 normal, 3 forte. As velocidades ficam no BoostCombatConfig.</summary>
    public static int JumpPush
    {
        get { Load(); return _push; }
        set
        {
            Load();
            _push = Mathf.Clamp(value, 1, JumpLevels);
            PlayerPrefs.SetInt(PushKey, _push);
            PlayerPrefs.Save();
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Forget() { _loaded = false; }

    private static void Load()
    {
        if (_loaded) return;
        _loaded = true;
        _auto = PlayerPrefs.GetInt(AutoKey, 1) == 1;
        _blur = PlayerPrefs.GetInt(BlurKey, 1) == 1;
        _steering = Mathf.Clamp(PlayerPrefs.GetInt(SteerKey, DefaultSteering), MinSteering, MaxSteering);
        _jump = Mathf.Clamp(PlayerPrefs.GetInt(JumpKey, DefaultJump), 1, JumpLevels);
        _push = Mathf.Clamp(PlayerPrefs.GetInt(PushKey, DefaultPush), 1, JumpLevels);
    }
}
