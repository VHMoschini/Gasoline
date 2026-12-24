using UnityEngine;
using UnityEngine.Rendering.PostProcessing;
using Gasoline.Core;

namespace Gasoline.FX
{
    /// <summary>
    /// Pós-processamento por perfil de qualidade (P0.6), na Main Camera dos mapas.
    ///
    ///   Baixo: PostProcessLayer desligado (custo zero).
    ///   Médio: Race_Mobile (Bloom fastMode leve + Color Grading LDR + vinheta leve).
    ///   Alto:  Race_High (o mesmo com bloom completo) + pulso de aberração
    ///          cromática (fastMode) no boost do jogador.
    /// Nunca AO, SSR, lens distortion nem motion blur no celular.
    /// </summary>
    [RequireComponent(typeof(PostProcessLayer))]
    public class PostFXQuality : MonoBehaviour
    {
        public PostProcessVolume volume;
        public PostProcessProfile mobileProfile;
        public PostProcessProfile highProfile;

        [Header("Pulso de boost (só Alto)")]
        public float boostAberration = 0.35f;
        public float boostPulseTime = 0.7f;

        private PostProcessLayer _layer;
        private FXQuality.Tier _tier = (FXQuality.Tier)(-1);
        private ChromaticAberration _ca;
        private CarFeelState _player;
        private float _lookTimer;
        private float _pulse;

        private void Awake()
        {
            _layer = GetComponent<PostProcessLayer>();
        }

        private void OnDisable()
        {
            if (_player != null) _player.BoostStarted -= OnBoost;
            _player = null;
        }

        private void Apply(FXQuality.Tier tier)
        {
            _tier = tier;
            _ca = null;
            bool on = tier != FXQuality.Tier.Low && volume != null;
            _layer.enabled = on;
            if (volume != null) volume.enabled = on;
            if (!on) return;

            volume.profile = null;   // descarta a cópia de tempo de jogo anterior
            if (tier == FXQuality.Tier.High && highProfile != null)
            {
                volume.sharedProfile = highProfile;
                // cópia em tempo de jogo só para o pulso, sem tocar no asset
                PostProcessProfile runtime = volume.profile;
                if (runtime.TryGetSettings(out _ca))
                {
                    _ca.enabled.Override(true);
                    _ca.intensity.Override(0f);
                }
            }
            else
            {
                volume.sharedProfile = mobileProfile;
            }
        }

        private void OnBoost()
        {
            _pulse = 1f;
        }

        private void Update()
        {
            FXQuality.Tier tier = FXQuality.Current;
            if (tier != _tier) Apply(tier);

            if (_ca == null) return;

            if (_player == null)
            {
                _lookTimer -= Time.unscaledDeltaTime;
                if (_lookTimer <= 0f)
                {
                    _lookTimer = 0.5f;
                    RaceDirector d = RaceDirector.Instance;
                    if (d != null && d.LocalPlayer != null && d.LocalPlayer.car != null)
                    {
                        _player = d.LocalPlayer.car.GetComponent<CarFeelState>();
                        if (_player != null) _player.BoostStarted += OnBoost;
                    }
                }
            }

            if (_pulse > 0f)
            {
                _pulse = Mathf.Max(0f, _pulse - Time.deltaTime / boostPulseTime);
                float e = _pulse * _pulse;
                _ca.intensity.value = e * boostAberration;
            }
        }
    }
}
