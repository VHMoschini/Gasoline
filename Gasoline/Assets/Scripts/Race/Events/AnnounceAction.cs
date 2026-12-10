using UnityEngine;
using Gasoline.Core;

namespace Gasoline.Events
{
    /// <summary>Manda um aviso para o HUD e toca um som. "A PONTE CAIU!"</summary>
    public class AnnounceAction : TrackAction
    {
        [Header("Mensagem")]
        public string eventId = "announce";
        [TextArea(1, 3)] public string message = "ATENÇÃO!";

        [Header("Som")]
        public AudioSource voice;

        [Header("Câmera")]
        public float shakeStrength = 0f;
        public float shakeDuration = 0.4f;

        protected override void Execute()
        {
            RaceSignals.RaiseTrackEventFired(eventId, message);
            if (voice != null) voice.Play();
            if (shakeStrength > 0f) RaceSignals.RaiseCameraShake(shakeStrength, shakeDuration);
        }
    }
}
