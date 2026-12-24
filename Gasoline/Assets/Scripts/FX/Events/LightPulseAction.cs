using System.Collections;
using UnityEngine;

namespace Gasoline.Events
{
    /// <summary>
    /// Flash de luz de explosão ou relâmpago SEM luz em tempo real: sobe a
    /// intensidade e puxa a cor do sol e do ambiente por alguns décimos de segundo.
    /// No máximo 3 flashes por segundo (WCAG 2.3.1), global para todas as instâncias.
    /// </summary>
    public class LightPulseAction : TrackAction
    {
        public Light sun;
        public Color flashColor = new Color(1f, 0.55f, 0.2f);
        [Tooltip("Intensidade somada ao sol no pico.")]
        public float addIntensity = 1.2f;
        [Range(0f, 1f)] public float ambientBlend = 0.6f;
        public float attack = 0.05f;
        public float release = 0.45f;

        private static float _lastFlash = -10f;

        protected override void Execute()
        {
            if (Time.time - _lastFlash < 0.34f) return;
            _lastFlash = Time.time;
            StartCoroutine(Pulse());
        }

        private IEnumerator Pulse()
        {
            float baseI = sun != null ? sun.intensity : 1f;
            Color baseC = sun != null ? sun.color : Color.white;
            Color baseAmb = RenderSettings.ambientLight;

            float t = 0f;
            float total = attack + release;
            while (t < total)
            {
                t += Time.deltaTime;
                float k = t < attack ? t / attack : 1f - Mathf.Clamp01((t - attack) / release);
                k = k * k;
                if (sun != null)
                {
                    sun.intensity = baseI + addIntensity * k;
                    sun.color = Color.Lerp(baseC, flashColor, k * 0.8f);
                }
                RenderSettings.ambientLight = Color.Lerp(baseAmb, flashColor, k * ambientBlend);
                yield return null;
            }
            if (sun != null) { sun.intensity = baseI; sun.color = baseC; }
            RenderSettings.ambientLight = baseAmb;
        }
    }
}
