using UnityEngine;

/// <summary>
/// Ajustes de aparelho ao abrir o jogo. Sem isto o celular roda a 30 quadros e apaga a tela
/// quando ninguém toca nela.
/// </summary>
public static class MobileBoot
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        if (!Application.isMobilePlatform) return;
        Application.targetFrameRate = 60;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
    }
}
