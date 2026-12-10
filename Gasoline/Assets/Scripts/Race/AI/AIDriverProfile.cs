using UnityEngine;

namespace Gasoline.AI
{
    /// <summary>
    /// Personalidade e dificuldade de um piloto de IA. Troque o asset para ter
    /// adversários diferentes sem mexer no código do AIDriver.
    /// Criar com: Assets > Create > Gasoline > AI Driver Profile.
    /// </summary>
    [CreateAssetMenu(menuName = "Gasoline/AI Driver Profile", fileName = "AIProfile")]
    public class AIDriverProfile : ScriptableObject
    {
        [Header("Identidade")]
        public string profileName = "Normal";

        [Header("Traçado")]
        [Tooltip("Distância (m) que a IA olha à frente para mirar. Mais = mais suave, menos = mais preciso.")]
        [Range(4f, 40f)] public float lookAhead = 14f;

        [Tooltip("Quanto o look-ahead cresce com a velocidade.")]
        [Range(0f, 1f)] public float lookAheadSpeedFactor = 0.35f;

        [Tooltip("Preferência de linha: -1 por dentro à esquerda, 0 no meio, 1 à direita.")]
        [Range(-1f, 1f)] public float preferredLine = 0f;

        [Header("Velocidade")]
        [Tooltip("Multiplicador da velocidade máxima do carro.")]
        [Range(0.4f, 1.2f)] public float speedMultiplier = 0.92f;

        [Tooltip("Agressividade ao frear em curva. Mais alto = freia mais tarde.")]
        [Range(0.2f, 1.5f)] public float cornerConfidence = 0.85f;

        [Header("Erros humanos")]
        [Tooltip("Chance por segundo de cometer um errinho (tirar o pé, errar a linha).")]
        [Range(0f, 1f)] public float mistakeChance = 0.08f;

        [Tooltip("Duração de um erro, em segundos.")]
        [Range(0.1f, 2f)] public float mistakeDuration = 0.5f;

        [Tooltip("Ruído aplicado no volante. Dá vida ao carro.")]
        [Range(0f, 0.4f)] public float steerNoise = 0.06f;

        [Header("Rubber banding")]
        [Tooltip("Liga o ajuste dinâmico para a corrida ficar disputada.")]
        public bool rubberBanding = true;

        [Tooltip("Ganho máximo de velocidade quando está muito atrás do jogador.")]
        [Range(0f, 0.5f)] public float catchUpBoost = 0.15f;

        [Tooltip("Perda máxima de velocidade quando está muito à frente do jogador.")]
        [Range(0f, 0.5f)] public float leadHandicap = 0.1f;

        [Header("Desvios")]
        [Tooltip("Distância do sensor frontal para evitar carros e obstáculos.")]
        [Range(2f, 30f)] public float avoidDistance = 12f;

        [Tooltip("Força do desvio lateral.")]
        [Range(0f, 1f)] public float avoidStrength = 0.6f;

        [Header("Drift")]
        [Tooltip("Ângulo (graus) para a IA puxar o freio de mão e deslizar na curva.")]
        [Range(10f, 90f)] public float driftAngle = 45f;
    }
}
