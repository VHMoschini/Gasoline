using UnityEngine;

namespace Gasoline.FX
{
    /// <summary>
    /// Chama de NOS no escapamento enquanto o carro está em boost (P1.5).
    /// Usa o FX_Exhaust_Nos_01 da Synty instanciado no escapamento do prefab.
    /// No perfil Baixo só a chama principal toca (sem as faíscas/embers).
    /// Só lê o CarFeelState.
    /// </summary>
    public class CarBoostFX : MonoBehaviour
    {
        public CarFeelState state;
        [Tooltip("Sistemas raiz das chamas (um por escapamento).")]
        public ParticleSystem[] flames = new ParticleSystem[0];
        [Tooltip("Sistemas extras (embers) desligados no perfil Baixo.")]
        public ParticleSystem[] extras = new ParticleSystem[0];

        private void Awake()
        {
            if (state == null) state = GetComponentInParent<CarFeelState>();
            StopAll();
        }

        private void OnEnable()
        {
            if (state == null) return;
            state.BoostStarted += OnBoostStarted;
            state.BoostEnded += OnBoostEnded;
        }

        private void OnDisable()
        {
            if (state == null) return;
            state.BoostStarted -= OnBoostStarted;
            state.BoostEnded -= OnBoostEnded;
        }

        private void OnBoostStarted()
        {
            bool low = FXQuality.IsLow;
            for (int i = 0; i < flames.Length; i++)
                if (flames[i] != null) flames[i].Play(false);
            if (!low)
                for (int i = 0; i < extras.Length; i++)
                    if (extras[i] != null) extras[i].Play(false);
        }

        private void OnBoostEnded()
        {
            // a chama é uma malha de 1 s de vida: corta na hora para não mentir que
            // ainda há boost; as faíscas (embers) terminam sozinhas
            for (int i = 0; i < flames.Length; i++)
                if (flames[i] != null) flames[i].Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            for (int i = 0; i < extras.Length; i++)
                if (extras[i] != null) extras[i].Stop(false, ParticleSystemStopBehavior.StopEmitting);
        }

        private void StopAll()
        {
            for (int i = 0; i < flames.Length; i++)
                if (flames[i] != null) flames[i].Stop(false, ParticleSystemStopBehavior.StopEmitting);
            for (int i = 0; i < extras.Length; i++)
                if (extras[i] != null) extras[i].Stop(false, ParticleSystemStopBehavior.StopEmitting);
        }
    }
}
