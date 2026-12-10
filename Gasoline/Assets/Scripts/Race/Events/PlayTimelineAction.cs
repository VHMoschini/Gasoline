using UnityEngine;
using UnityEngine.Playables;

namespace Gasoline.Events
{
    /// <summary>
    /// Toca uma Timeline. Útil quando o evento é uma cutscene coreografada
    /// (câmera dramática, animação do gigante feita na mão).
    /// </summary>
    public class PlayTimelineAction : TrackAction
    {
        public PlayableDirector director;
        public bool stopOthers = false;

        protected override void Execute()
        {
            if (director == null) director = GetComponent<PlayableDirector>();
            if (director == null)
            {
                Debug.LogWarning("[PlayTimelineAction] Sem PlayableDirector configurado.");
                return;
            }

            if (stopOthers)
            {
                PlayableDirector[] all = FindObjectsByType<PlayableDirector>(FindObjectsSortMode.None);
                for (int i = 0; i < all.Length; i++)
                    if (all[i] != director) all[i].Stop();
            }

            director.Play();
        }

        public override void Revert()
        {
            if (director != null) director.Stop();
        }
    }
}
