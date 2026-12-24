using UnityEngine;

namespace Gasoline.Events
{
    /// <summary>
    /// Som de evento 3D (aviso, telégrafo, impacto). O campo fica pronto no gerador;
    /// sem clip, a ação não faz nada (o projeto ainda não tem os arquivos: ver a
    /// lista de sons que faltam no TECHART_GAMEFEEL_EVENTOS.md, seção 6).
    /// </summary>
    public class AudioCueAction : TrackAction
    {
        public AudioSource source;
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 1f;
        [Tooltip("Descrição do som que falta, para quem for produzir.")]
        public string missingSoundNote = "";

        protected override void Execute()
        {
            if (source == null || clip == null) return;
            source.PlayOneShot(clip, volume);
        }
    }
}
