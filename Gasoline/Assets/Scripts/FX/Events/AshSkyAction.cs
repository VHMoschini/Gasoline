using System.Collections;
using UnityEngine;
using Gasoline.FX;

namespace Gasoline.Events
{
    /// <summary>Leva o céu da ilha (shader IslandSky) do azul para o céu de cinza da erupção.</summary>
    public class AshSkyAction : TrackAction
    {
        [Range(0f, 1f)] public float target = 1f;
        [Min(0.05f)] public float duration = 4f;

        protected override void Execute() { StartCoroutine(Fade()); }

        private IEnumerator Fade()
        {
            float from = Shader.GetGlobalFloat(IslandProps.AshId);
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                Shader.SetGlobalFloat(IslandProps.AshId, Mathf.SmoothStep(from, target, t / duration));
                yield return null;
            }
            Shader.SetGlobalFloat(IslandProps.AshId, target);
        }

        public override void Revert() { Shader.SetGlobalFloat(IslandProps.AshId, 0f); }
    }
}
