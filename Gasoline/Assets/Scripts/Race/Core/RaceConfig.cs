using UnityEngine;
using Gasoline.AI;
using Gasoline.Spawn;

namespace Gasoline.Core
{
    /// <summary>
    /// Regras de uma corrida. É um asset, então cada mapa/modo pode ter o seu
    /// (Treino, Corrida rápida, Campeonato) sem tocar em código.
    /// Criar com: Assets > Create > Gasoline > Race Config.
    /// </summary>
    [CreateAssetMenu(menuName = "Gasoline/Race Config", fileName = "RaceConfig")]
    public class RaceConfig : ScriptableObject
    {
        [Header("Formato")]
        [Min(1)] public int laps = 3;
        [Min(0f)] public float countdownSeconds = 3f;
        [Tooltip("Segundos de câmera livre antes da contagem. 0 desliga a intro.")]
        public float introSeconds = 0f;

        [Header("Grid")]
        [Tooltip("Total de carros na pista, incluindo o jogador.")]
        [Range(1, 16)] public int gridSize = 6;

        [Tooltip("Quantos desses são jogadores humanos (local + rede). O resto é IA.")]
        [Range(1, 16)] public int humanSlots = 1;

        [Header("IA")]
        public AIDifficulty difficulty = AIDifficulty.Normal;
        public AIDriverProfile easyProfile;
        public AIDriverProfile normalProfile;
        public AIDriverProfile hardProfile;
        public AIDriverProfile insaneProfile;

        [Header("Veículos")]
        public VehicleCatalog vehicleCatalog;

        [Header("Regras")]
        [Tooltip("Carro cai do mapa ou trava: volta ao último checkpoint.")]
        public bool autoRespawn = true;

        [Tooltip("Segundos parado (abaixo de 3 km/h) antes do respawn automático.")]
        public float stuckSeconds = 4f;

        [Tooltip("Encerrar assim que o jogador cruzar a linha, sem esperar a IA.")]
        public bool endRaceWhenPlayerFinishes = true;

        [Tooltip("Segundos de tela de resultado antes de liberar o botão de sair.")]
        public float resultsDelay = 1.5f;

        public AIDriverProfile GetProfile(AIDifficulty value)
        {
            switch (value)
            {
                case AIDifficulty.Easy: return easyProfile != null ? easyProfile : normalProfile;
                case AIDifficulty.Hard: return hardProfile != null ? hardProfile : normalProfile;
                case AIDifficulty.Insane: return insaneProfile != null ? insaneProfile : normalProfile;
                default: return normalProfile;
            }
        }

        public int AICount
        {
            get { return Mathf.Max(0, gridSize - Mathf.Max(1, humanSlots)); }
        }
    }
}
