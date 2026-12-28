using UnityEngine;
using Gasoline.Events;

namespace Gasoline.Kaiju
{
    /// <summary>Ação de mapa que manda o Kaiju fazer uma cena.</summary>
    public class KaijuCueAction : TrackAction
    {
        public enum Cue { Rise, SmashBridge, Beam }

        public KaijuShow show;
        public Cue cue;

        protected override void Execute()
        {
            if (show == null) return;
            if (cue == Cue.Rise) show.Rise();
            else if (cue == Cue.SmashBridge) show.SmashBridge();
            else show.FireBeam();
        }
    }
}
