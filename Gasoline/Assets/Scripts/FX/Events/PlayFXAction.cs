using UnityEngine;
using Gasoline.FX;

namespace Gasoline.Events
{
    /// <summary>
    /// Liga e toca um efeito já posicionado na cena (sem Instantiate em jogo).
    /// Partes marcadas em lowTierDisable ficam desligadas no perfil Baixo.
    /// O objeto começa desativado no gerador e foi "aquecido" pelo PrewarmFX.
    /// </summary>
    public class PlayFXAction : TrackAction
    {
        public GameObject fxRoot;
        [Tooltip("Filhos que não tocam no perfil Baixo (anel de choque, detritos extras).")]
        public GameObject[] lowTierDisable = new GameObject[0];
        [Tooltip("Desliga o objeto depois de N segundos (0 = nunca).")]
        public float disableAfter = 0f;

        [Header("Som (opcional, sem arquivo no projeto ainda)")]
        public AudioSource sound;

        protected override void Execute()
        {
            if (fxRoot == null) return;

            bool low = FXQuality.IsLow;
            for (int i = 0; i < lowTierDisable.Length; i++)
                if (lowTierDisable[i] != null) lowTierDisable[i].SetActive(!low);

            fxRoot.SetActive(true);
            ParticleSystem[] systems = fxRoot.GetComponentsInChildren<ParticleSystem>(false);
            for (int i = 0; i < systems.Length; i++)
            {
                systems[i].Clear(false);
                systems[i].Play(false);
            }

            if (sound != null) sound.Play();
            if (disableAfter > 0f) Invoke(nameof(Hide), disableAfter);
        }

        private void Hide()
        {
            if (fxRoot != null) fxRoot.SetActive(false);
        }
    }
}
