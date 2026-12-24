using UnityEngine;

namespace Gasoline.FX
{
    /// <summary>
    /// Faixa de qualidade dos efeitos, derivada do perfil de qualidade da Unity.
    ///
    ///   Baixo = Very Low, Low       (celular fraco, alvo 30 fps)
    ///   Médio = Medium, High        (padrão do Android e do iOS)
    ///   Alto  = Very High, Ultra    (aparelho topo e Editor)
    ///
    /// Todo efeito caro consulta isto e escolhe a versão barata. Lido sob demanda
    /// (é barato), então trocar a qualidade em jogo já vale para os próximos efeitos.
    /// </summary>
    public static class FXQuality
    {
        public enum Tier { Low = 0, Mid = 1, High = 2 }

        /// <summary>Força uma faixa (testes no Editor). -1 = automático.</summary>
        public static int overrideTier = -1;

        /// <summary>Escala global do tremor de câmera (opção de acessibilidade, 0..1).</summary>
        public static float shakeScale = 1f;

        /// <summary>
        /// Escala dos movimentos de câmera "autorais" (dolly do boost, dutch do drift,
        /// look-at de evento, órbitas). 1 = normal; com "reduzir movimento" fica 0.35.
        /// </summary>
        public static float motionScale = 1f;

        private const string ReduceMotionKey = "gasoline.reduceMotion";
        private static bool _motionLoaded;

        /// <summary>
        /// Opção de acessibilidade "reduzir movimento" (salva em PlayerPrefs).
        /// Reduz tremor e movimentos de câmera; a UI de opções só precisa ligar isto.
        /// </summary>
        public static bool ReduceMotion
        {
            get { LoadMotion(); return motionScale < 0.99f; }
            set
            {
                _motionLoaded = true;
                motionScale = value ? 0.35f : 1f;
                shakeScale = value ? 0.3f : 1f;
                PlayerPrefs.SetInt(ReduceMotionKey, value ? 1 : 0);
            }
        }

        /// <summary>Escala atual dos movimentos de câmera, já considerando a opção salva.</summary>
        public static float Motion { get { LoadMotion(); return motionScale; } }

        /// <summary>Escala atual do tremor, já considerando a opção salva.</summary>
        public static float Shake { get { LoadMotion(); return shakeScale; } }

        private static void LoadMotion()
        {
            if (_motionLoaded) return;
            _motionLoaded = true;
            if (PlayerPrefs.GetInt(ReduceMotionKey, 0) == 1) { motionScale = 0.35f; shakeScale = 0.3f; }
        }

        public static Tier Current
        {
            get
            {
                if (overrideTier >= 0) return (Tier)Mathf.Clamp(overrideTier, 0, 2);
                int level = QualitySettings.GetQualityLevel();
                if (level <= 1) return Tier.Low;
                if (level <= 3) return Tier.Mid;
                return Tier.High;
            }
        }

        public static bool IsLow { get { return Current == Tier.Low; } }
        public static bool IsHigh { get { return Current == Tier.High; } }

        /// <summary>Escolhe um valor por faixa.</summary>
        public static int Pick(int low, int mid, int high)
        {
            switch (Current)
            {
                case Tier.Low: return low;
                case Tier.Mid: return mid;
                default: return high;
            }
        }

        public static float Pick(float low, float mid, float high)
        {
            switch (Current)
            {
                case Tier.Low: return low;
                case Tier.Mid: return mid;
                default: return high;
            }
        }
    }
}
