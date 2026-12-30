using UnityEngine;

/// <summary>
/// Opções do jogador, salvas no aparelho (PlayerPrefs). Valem na hora, em qualquer fase.
/// </summary>
public static class GameSettings
{
    private const string AutoKey = "gasoline.autoThrottle", SteerKey = "gasoline.steering", JumpKey = "gasoline.jump", PushKey = "gasoline.jumpPush", BlurKey = "gasoline.motionBlur",
        ResetKey = "gasoline.autoReset", EdgeKey = "gasoline.edgeSlow",
        QualityKey = "gasoline.quality", StepKey = "gasoline.qualityStep", FpsKey = "gasoline.showFps";
    public const int MinSteering = 1, MaxSteering = 5, DefaultSteering = 3;
    public const int JumpLevels = 3, DefaultJump = 2, DefaultPush = 2;
    public const int DefaultReset = 1, DefaultEdge = 2;
    public const int AutoQuality = 1;
    private static readonly float[] ResetTimes = { 0.6f, 1f, 2f };

    private static bool _loaded, _auto, _blur, _fps;
    private static int _steering, _jump, _push, _reset, _edge, _quality, _qualityStep;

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

    /// <summary>Tempo parado ou virado para o lado errado até o carro voltar sozinho: 1 rápido, 2 médio, 3 demorado.</summary>
    public static int AutoReset
    {
        get { Load(); return _reset; }
        set
        {
            Load();
            _reset = Mathf.Clamp(value, 1, ResetTimes.Length);
            PlayerPrefs.SetInt(ResetKey, _reset);
            PlayerPrefs.Save();
        }
    }

    public static float ResetSeconds { get { return ResetTimes[AutoReset - 1]; } }

    /// <summary>Quanto a beirada da pista segura o carro: 1 nada, 2 normal, 3 forte. A força fica no RoadAssist.</summary>
    public static int EdgeSlow
    {
        get { Load(); return _edge; }
        set
        {
            Load();
            _edge = Mathf.Clamp(value, 1, 3);
            PlayerPrefs.SetInt(EdgeKey, _edge);
            PlayerPrefs.Save();
        }
    }

    /// <summary>1 automática, 2 baixa, 3 média, 4 alta. Quem aplica é o GraphicsTuner.</summary>
    public static int Quality
    {
        get { Load(); return _quality; }
        set
        {
            Load();
            _quality = Mathf.Clamp(value, AutoQuality, 4);
            _qualityStep = -1;   // escolher de novo recomeça a medida da automática
            PlayerPrefs.SetInt(QualityKey, _quality);
            PlayerPrefs.DeleteKey(StepKey);
            PlayerPrefs.Save();
        }
    }

    /// <summary>Degrau a que a qualidade automática já desceu neste aparelho; -1 = ainda não mediu.</summary>
    public static int AutoQualityStep
    {
        get { Load(); return _qualityStep; }
        set
        {
            Load();
            _qualityStep = value;
            PlayerPrefs.SetInt(StepKey, value);
            PlayerPrefs.Save();
        }
    }

    /// <summary>Contador de quadros por segundo na tela.</summary>
    public static bool ShowFps
    {
        get { Load(); return _fps; }
        set
        {
            Load();
            _fps = value;
            PlayerPrefs.SetInt(FpsKey, value ? 1 : 0);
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
        _reset = Mathf.Clamp(PlayerPrefs.GetInt(ResetKey, DefaultReset), 1, ResetTimes.Length);
        _edge = Mathf.Clamp(PlayerPrefs.GetInt(EdgeKey, DefaultEdge), 1, 3);
        _quality = Mathf.Clamp(PlayerPrefs.GetInt(QualityKey, AutoQuality), AutoQuality, 4);
        _qualityStep = PlayerPrefs.GetInt(StepKey, -1);
        _fps = PlayerPrefs.GetInt(FpsKey, 0) == 1;
    }
}
