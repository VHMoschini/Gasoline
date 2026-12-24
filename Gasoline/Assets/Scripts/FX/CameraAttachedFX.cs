using UnityEngine;

namespace Gasoline.FX
{
    /// <summary>
    /// Prende um efeito de tela inteira (chuva) à câmera quando ele é ligado, em
    /// espaço local, com contagem de partículas por perfil de qualidade.
    ///
    /// Antes a chuva da Rodovia (FX_Rain_01) ficava parada em (120, 40, 150),
    /// escalada 12x, com até 4.000 partículas e 8.000/s de respingo: só chovia num
    /// canto do mapa e era o pior overdraw do projeto. Aqui ela segue a câmera num
    /// volume à frente dela e fica em 150 / 400 / 800 partículas vivas.
    /// O WeatherAction continua só dando SetActive(true) no objeto.
    /// </summary>
    public class CameraAttachedFX : MonoBehaviour
    {
        [Tooltip("Posição local em relação à câmera.")]
        public Vector3 localOffset = new Vector3(0f, 10f, 14f);
        [Tooltip("Tamanho da caixa de emissão (m).")]
        public Vector3 emitBox = new Vector3(34f, 1f, 34f);

        [Header("Sistema principal (gotas)")]
        public ParticleSystem main;
        public Vector3Int maxAlive = new Vector3Int(150, 400, 800);

        [Header("Sistemas secundários (respingos): desligados no Baixo")]
        public ParticleSystem[] secondary = new ParticleSystem[0];
        public Vector3Int secondaryMax = new Vector3Int(0, 30, 60);

        private void OnEnable()
        {
            Camera cam = Camera.main;
            if (cam != null)
            {
                transform.SetParent(cam.transform, false);
                transform.localPosition = localOffset;
                transform.localRotation = Quaternion.identity;
                transform.localScale = Vector3.one;
            }
            Configure();
        }

        private void Configure()
        {
            if (main != null)
            {
                int max = FXQuality.Pick(maxAlive.x, maxAlive.y, maxAlive.z);
                ParticleSystem.MainModule m = main.main;
                m.maxParticles = max;
                m.simulationSpace = ParticleSystemSimulationSpace.Local;
                m.scalingMode = ParticleSystemScalingMode.Hierarchy;
                float life = Mathf.Max(0.2f, m.startLifetime.constantMax);
                ParticleSystem.EmissionModule e = main.emission;
                e.rateOverTimeMultiplier = max / life;
                ParticleSystem.ShapeModule s = main.shape;
                s.enabled = true;
                s.shapeType = ParticleSystemShapeType.Box;
                s.scale = emitBox;
                s.position = Vector3.zero;
                s.rotation = Vector3.zero;
                main.Play(false);
            }

            int sec = FXQuality.Pick(secondaryMax.x, secondaryMax.y, secondaryMax.z);
            for (int i = 0; i < secondary.Length; i++)
            {
                ParticleSystem ps = secondary[i];
                if (ps == null) continue;
                if (sec <= 0)
                {
                    ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                    ps.gameObject.SetActive(false);
                    continue;
                }
                ParticleSystem.MainModule m = ps.main;
                m.maxParticles = sec;
                float life = Mathf.Max(0.1f, m.startLifetime.constantMax);
                ParticleSystem.EmissionModule e = ps.emission;
                e.rateOverTimeMultiplier = sec / life;
            }
        }
    }
}
