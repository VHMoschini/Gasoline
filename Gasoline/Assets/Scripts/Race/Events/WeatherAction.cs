using System.Collections;
using UnityEngine;
using Gasoline.Core;

namespace Gasoline.Events
{
    /// <summary>
    /// Muda o clima: liga chuva/poeira, escurece a luz, liga névoa e mexe na
    /// aderência de todos os carros. Usado pela fase de tempestade da máquina de
    /// estados do mapa.
    /// </summary>
    public class WeatherAction : TrackAction
    {
        [Header("Partículas")]
        public GameObject[] enableFX = new GameObject[0];
        public GameObject[] disableFX = new GameObject[0];

        [Header("Iluminação")]
        public Light sun;
        public float sunIntensity = 0.55f;
        public Color ambientColor = new Color(0.35f, 0.37f, 0.45f);
        [Min(0.05f)] public float lerpDuration = 3f;

        [Header("Pista")]
        [Range(0.3f, 1.2f)] public float gripMultiplier = 0.72f;

        [Header("Névoa")]
        public bool enableFog = true;
        public Color fogColor = new Color(0.55f, 0.58f, 0.65f);
        public float fogDensity = 0.012f;

        private float _startIntensity = 1f;
        private Color _startAmbient = Color.gray;

        protected override void Execute()
        {
            for (int i = 0; i < enableFX.Length; i++)
                if (enableFX[i] != null) enableFX[i].SetActive(true);

            for (int i = 0; i < disableFX.Length; i++)
                if (disableFX[i] != null) disableFX[i].SetActive(false);

            if (sun != null) _startIntensity = sun.intensity;
            _startAmbient = RenderSettings.ambientLight;

            if (enableFog)
            {
                RenderSettings.fog = true;
                RenderSettings.fogColor = fogColor;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogDensity = fogDensity;
            }

            ApplyGrip(gripMultiplier);
            StartCoroutine(Fade());
        }

        private IEnumerator Fade()
        {
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / lerpDuration;
                float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));

                if (sun != null) sun.intensity = Mathf.Lerp(_startIntensity, sunIntensity, e);
                RenderSettings.ambientLight = Color.Lerp(_startAmbient, ambientColor, e);

                yield return null;
            }
        }

        private void ApplyGrip(float grip)
        {
            RaceDirector director = RaceDirector.Instance;
            if (director == null) return;

            for (int i = 0; i < director.Participants.Count; i++)
            {
                RaceParticipant p = director.Participants[i];
                if (p != null && p.car != null) p.car.gripMultiplier = grip;
            }
        }
    }
}
