using UnityEngine;
using Gasoline.FX;

/// <summary>
/// Marca de pneu (TrailRenderer) e fumaça de drift de UMA roda.
///
/// Mudanças de tech art (P0.5 e P1.3 do TECHART_GAMEFEEL_EVENTOS.md):
///  - Lê o CarFeelState (Drift01, IsGrounded) quando existe, então funciona em IA e
///    carro remoto. Sem ele, cai no limiar antigo (|carVelocity.x| > 10).
///  - Nenhuma alocação por quadro: a cor da marca é um gradiente fixo do próprio
///    trail (some pela idade do segmento) em vez de skidMark.materials[0] a cada
///    FixedUpdate (que instanciava material e alocava array).
///  - smoke.Play()/Stop() só na transição, e a emissão é proporcional ao drift.
///  - Fumaça só nas rodas com emitSmoke (as traseiras); limite de partículas por
///    perfil de qualidade; no perfil Baixo só o carro do jogador solta fumaça.
/// </summary>
public class SkidMarks : MonoBehaviour
{
    private TrailRenderer skidMark;
    private ParticleSystem smoke;
    public CarPhysics carController;
    public CarFeelState state;

    [Header("Marca")]
    [Tooltip("Drift mínimo (0..1) para riscar o asfalto.")]
    [Range(0f, 1f)] public float markThreshold = 0.18f;
    [Range(0f, 1f)] public float markAlpha = 0.75f;

    [Header("Fumaça")]
    public bool emitSmoke = true;
    [Tooltip("Partículas/s com drift 1, por faixa de qualidade (Baixo, Médio, Alto).")]
    public Vector3 smokeRate = new Vector3(14f, 30f, 50f);
    [Tooltip("Limite de partículas vivas por roda, por faixa (Baixo, Médio, Alto).")]
    public Vector3Int smokeMax = new Vector3Int(10, 24, 45);

    private bool _smokePlaying;
    private bool _smokeAllowed = true;
    private FXQuality.Tier _tier = (FXQuality.Tier)(-1);
    private ParticleSystem.EmissionModule _emission;
    private CarLook _look;
    private Color _smokeColor = Color.white;

    private void Awake()
    {
        smoke = GetComponent<ParticleSystem>();
        skidMark = GetComponent<TrailRenderer>();
        if (state == null) state = GetComponentInParent<CarFeelState>();

        skidMark.emitting = false;
        if (carController != null && carController.skidWidth > 0.01f)
            skidMark.startWidth = carController.skidWidth;

        // gradiente fixo: escuro na cabeça, transparente na cauda. A marca some
        // pela idade do segmento (trail.time), sem mexer em material.
        skidMark.startColor = new Color(0f, 0f, 0f, markAlpha);
        skidMark.endColor = new Color(0f, 0f, 0f, 0f);

        if (smoke != null)
        {
            _emission = smoke.emission;
            _smokeColor = smoke.main.startColor.color;
            _look = GetComponentInParent<CarLook>();
            smoke.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    private void OnEnable()
    {
        skidMark.enabled = true;
    }

    private void OnDisable()
    {
        skidMark.enabled = false;
    }

    private void ApplyTier()
    {
        FXQuality.Tier tier = FXQuality.Current;
        if (tier == _tier) return;
        _tier = tier;

        if (smoke == null) return;
        ParticleSystem.MainModule main = smoke.main;
        main.maxParticles = FXQuality.Pick(smokeMax.x, smokeMax.y, smokeMax.z);
    }

    void FixedUpdate()
    {
        float drift;
        bool grounded;
        if (state != null)
        {
            drift = state.Drift01;
            grounded = state.IsGrounded;
        }
        else
        {
            grounded = carController.grounded();
            drift = Mathf.Abs(carController.carVelocity.x) > 10f ? 1f : 0f;
        }

        bool marking = grounded && drift > markThreshold;
        if (skidMark.emitting != marking) skidMark.emitting = marking;

        if (smoke == null || !emitSmoke) return;
        ApplyTier();

        // perfil Baixo: só o carro do jogador solta fumaça
        _smokeAllowed = _tier != FXQuality.Tier.Low || state == null || state.IsLocalPlayer;

        bool wantSmoke = marking && _smokeAllowed;
        if (wantSmoke)
        {
            float rate = FXQuality.Pick(smokeRate.x, smokeRate.y, smokeRate.z) * drift;
            _emission.rateOverTimeMultiplier = rate;
            if (_look != null)
            {
                // a fumaça pega a cor dos letreiros em volta
                Color c = _smokeColor + _look.Ambient * 0.55f;
                float m = Mathf.Max(1f, Mathf.Max(c.r, Mathf.Max(c.g, c.b)));
                ParticleSystem.MainModule main = smoke.main;
                main.startColor = new Color(c.r / m, c.g / m, c.b / m, _smokeColor.a);
            }
        }

        if (wantSmoke != _smokePlaying)
        {
            _smokePlaying = wantSmoke;
            if (wantSmoke) smoke.Play(false);
            else smoke.Stop(false, ParticleSystemStopBehavior.StopEmitting);
        }
    }
}
