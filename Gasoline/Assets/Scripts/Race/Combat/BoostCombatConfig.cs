using UnityEngine;

namespace Gasoline.Combat
{
    /// <summary>
    /// Todos os números do protótipo de boost e explosão num lugar só.
    /// Dá para mexer com o jogo rodando: o asset guarda o valor depois do Play.
    /// </summary>
    [CreateAssetMenu(menuName = "Gasoline/Boost Combat Config", fileName = "BoostCombat")]
    public class BoostCombatConfig : ScriptableObject
    {
        [Header("Medidor (0 a 1)")]
        [Range(0f, 1f)] public float startMeter = 0.2f;
        [Tooltip("Mínimo no medidor para começar um boost.")]
        [Range(0f, 1f)] public float minToStart = 0.12f;
        [Tooltip("Segundos de boost com o medidor cheio.")]
        [Min(0.5f)] public float fullBurnSeconds = 3.5f;

        [Header("Encher: drift")]
        [Tooltip("Segundos de drift antes de começar a encher (drift curtinho não conta).")]
        public float driftDelay = 0.35f;
        [Tooltip("Ganho por segundo no começo do drift e depois de driftRampSeconds.")]
        public float driftGain = 0.14f, driftGainLong = 0.32f;
        public float driftRampSeconds = 1.6f;

        [Header("Encher: raspão")]
        public float nearMissGain = 0.16f;
        [Tooltip("Distância lateral entre os centros dos carros (m). O carro tem 2 m de largura.")]
        public Vector2 nearMissLateral = new Vector2(1.9f, 4f);
        [Tooltip("Diferença mínima de velocidade (m/s) para a passada valer.")]
        public float nearMissMinSpeed = 4f;
        public float nearMissCooldown = 2.5f;

        [Header("Encher: vácuo")]
        [Tooltip("Ganho por segundo atrás de outro carro.")]
        public float draftGain = 0.13f;
        public Vector2 draftDistance = new Vector2(4.5f, 24f);
        public float draftLateral = 2.4f;
        [Tooltip("Velocidade mínima (m/s).")]
        public float draftMinSpeed = 38f;

        [Header("Boost")]
        [Tooltip("Multiplicador da velocidade máxima com o boost ligado.")]
        [Range(1f, 2f)] public float speedMultiplier = 1.35f;
        public float blendIn = 0.15f, blendOut = 0.5f;

        [Header("Explodir o rival")]
        [Tooltip("Velocidade mínima do atacante (m/s). 50 = 180 km/h.")]
        public float hitMinSpeed = 50f;
        [Tooltip("Quanto o atacante precisa estar mais rápido que o alvo (m/s).")]
        public float hitMinClosing = 7f;
        [Tooltip("Alcance entre os centros, para a frente (m). O carro tem 3,8 m de comprimento.")]
        public float hitReach = 4.6f;
        [Tooltip("Desvio lateral máximo entre os centros (m). Menor = exige mais pontaria.")]
        public float hitLateral = 1.9f;
        [Tooltip("Medidor que o atacante ganha.")]
        public float hitReward = 0.3f;

        [Header("Explodido")]
        public float respawnSeconds = 2f;
        [Tooltip("Proteção depois de voltar (s). O carro pisca.")]
        public float protectSeconds = 2f;
        [Tooltip("Velocidade com que volta à pista (m/s).")]
        public float respawnSpeed = 28f;

        [Header("Pulo")]
        [Tooltip("Medidor gasto em cada pulo.")]
        [Range(0f, 1f)] public float jumpCost = 0.12f;
        [Tooltip("Altura (m) na opção NORMAL. Os carros têm até 1,85 m: com folga para passar por cima de um deles andando.")]
        [Range(0.5f, 8f)] public float jumpHeight = 4.2f;
        [Tooltip("Tempo no ar em chão plano (s) nessa altura. Nas outras opções o tempo acompanha a altura.")]
        [Range(0.3f, 2f)] public float jumpSeconds = 1.05f;
        [Tooltip("Altura das opções BAIXO, NORMAL e ALTO em relação a jumpHeight.")]
        public float[] jumpLevels = { 0.76f, 1f, 1.35f };
        [Tooltip("Velocidade (m/s) ganha para a frente no pulo nas opções SEM, NORMAL e FORTE. Só o jogador.")]
        public float[] jumpPush = { 0f, 9f, 16f };
        [Tooltip("Pulo com um rival até esta distância (m) à frente: ganha a velocidade que faltar para passar por cima dele. Desligado na opção SEM.")]
        public float jumpOverRange = 9f;
        [Tooltip("Velocidade (m/s) para cima ao cair no teto de um rival: quica e sai pela frente.")]
        public float roofBounce = 7f;
        [Tooltip("Espera depois de pousar (s).")]
        public float jumpCooldown = 1.5f;
        [Tooltip("Diferença de altura (m) a partir da qual um ataque de boost passa por baixo do pulo.")]
        public float jumpDodgeHeight = 0.9f;

        [Header("Turbo no ar (só o jogador)")]
        [Tooltip("Empurrão (m/s²) na direção em que o carro aponta. O teto é a mesma velocidade do turbo no chão.")]
        public float airThrust = 26f;
        [Tooltip("Quanto da gravidade sobra na descida com o turbo ligado. Menor = plana mais.")]
        [Range(0.1f, 1f)] public float airFall = 0.45f;

        [Header("Rivais")]
        [Tooltip("Os rivais também usam boost e podem explodir você.")]
        public bool rivalsUseBoost = true;
        [Tooltip("Quanto os rivais ganham de medidor em relação a você.")]
        [Range(0f, 1.5f)] public float aiGainScale = 0.6f;
        [Tooltip("Medidor que o rival junta antes de gastar.")]
        [Range(0.1f, 1f)] public float aiUseMeter = 0.7f;

        [Header("Efeito")]
        public GameObject explosionPrefab;
        public float explosionScale = 0.4f;
    }
}
