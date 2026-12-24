using UnityEngine;
using Gasoline.Core;

namespace Gasoline.FX
{
    /// <summary>
    /// Linhas de velocidade presas à câmera (P2.9): um ParticleSystem filho da Main
    /// Camera, em espaço local, com partículas finas (stretched billboard, aditivo)
    /// nascendo num anel à frente e passando pelas bordas da tela.
    /// Emissão = max(0, Speed01 - início) normalizado × taxa, mais forte no boost.
    /// Limite por faixa: Baixo 10, Médio 25, Alto 40 partículas. 1 draw call.
    /// Lê o CarFeelState do jogador local (RaceDirector.LocalPlayer).
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public class SpeedLinesFX : MonoBehaviour
    {
        public CarFeelState state;
        [Range(0f, 1f)] public float startAt = 0.7f;
        public float maxRate = 60f;
        public float boostRate = 90f;
        public Vector3Int maxParticles = new Vector3Int(10, 25, 40);

        private ParticleSystem _ps;
        private ParticleSystem.EmissionModule _emission;
        private float _lookTimer;
        private FXQuality.Tier _tier = (FXQuality.Tier)(-1);

        private void Awake()
        {
            _ps = GetComponent<ParticleSystem>();
            _emission = _ps.emission;
            _emission.rateOverTimeMultiplier = 0f;
        }

        private void Update()
        {
            if (state == null)
            {
                _lookTimer -= Time.unscaledDeltaTime;
                if (_lookTimer > 0f) return;
                _lookTimer = 0.5f;
                RaceDirector d = RaceDirector.Instance;
                if (d != null && d.LocalPlayer != null && d.LocalPlayer.car != null)
                    state = d.LocalPlayer.car.GetComponent<CarFeelState>();
                if (state == null) return;
                if (!_ps.isPlaying) _ps.Play();
            }

            FXQuality.Tier tier = FXQuality.Current;
            if (tier != _tier)
            {
                _tier = tier;
                ParticleSystem.MainModule main = _ps.main;
                main.maxParticles = FXQuality.Pick(maxParticles.x, maxParticles.y, maxParticles.z);
            }

            float k = Mathf.Clamp01((state.Speed01 - startAt) / Mathf.Max(0.01f, 1f - startAt));
            float rate = k * k * maxRate;
            if (state.IsBoosting) rate = Mathf.Max(rate, boostRate);
            _emission.rateOverTimeMultiplier = rate;
        }
    }
}
