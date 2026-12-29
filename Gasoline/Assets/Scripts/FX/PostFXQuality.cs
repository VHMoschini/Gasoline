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
    /// Mapa noturno usa Race_Night_*: câmera HDR, ACES e neon acima de 1 para o bloom pegar.
    /// Médio e Alto: motion blur próprio de uma passada (CameraBlur), se o jogador deixar ligado nas OPÇÕES.
    /// Nunca AO, SSR, lens distortion nem o motion blur do pacote no celular.
    /// </summary>
    [RequireComponent(typeof(PostProcessLayer))]
    public class PostFXQuality : MonoBehaviour
    {
        public PostProcessVolume volume;
        public PostProcessProfile mobileProfile;
        public PostProcessProfile highProfile;

        [Header("Noite (câmera HDR + ACES)")]
        public bool hdr;
        [Tooltip("Quanto o neon passa de 1 (só com HDR).")]
        public float emissive = 0.5f;

        [Header("Pulso de boost (só Alto)")]
        public float boostAberration = 0.35f;
        public float boostPulseTime = 0.7f;

        private static readonly int EmissiveId = Shader.PropertyToID("_GasEmissive");
        private static readonly int ShaftOffId = Shader.PropertyToID("_GasShaftOff");
        private PostProcessLayer _layer;
        private FXQuality.Tier _tier = (FXQuality.Tier)(-1);
        private ChromaticAberration _ca;
        private CameraBlur _blur;
        private CarFeelState _player;
        private float _lookTimer;
        private float _pulse;

        private void Awake()
        {
            _layer = GetComponent<PostProcessLayer>();
        }

        private void OnDisable()
        {
            Shader.SetGlobalFloat(EmissiveId, 0f);
            Shader.SetGlobalFloat(ShaftOffId, 0f);
            _tier = (FXQuality.Tier)(-1);
            if (_player != null) _player.BoostStarted -= OnBoost;
            _player = null;
            CameraBlur.Car = null;
        }

        private void Apply(FXQuality.Tier tier)
        {
            _tier = tier;
            _ca = null;
            _blur = null;
            bool on = tier != FXQuality.Tier.Low && volume != null;
            _layer.enabled = on;
            GetComponent<Camera>().allowHDR = on && hdr;
            Shader.SetGlobalFloat(EmissiveId, on && hdr ? emissive : 0f);
            Shader.SetGlobalFloat(ShaftOffId, tier == FXQuality.Tier.Low ? 1f : 0f);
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

            // também na cópia: o asset do perfil não guarda o borrão
            PostProcessProfile copy = volume.profile;
            if (copy == null) return;
            _blur = copy.AddSettings<CameraBlur>();
            _blur.shutter.overrideState = _blur.maxLength.overrideState = true;
            _blur.enabled.Override(false);
        }

        private void OnBoost()
        {
            _pulse = 1f;
        }

        private void Update()
        {
            FXQuality.Tier tier = FXQuality.Current;
            if (tier != _tier) Apply(tier);

            if (_blur != null) _blur.enabled.value = GameSettings.MotionBlur && !FXQuality.ReduceMotion;
            if (_ca == null && _blur == null) return;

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
                        CameraBlur.Car = d.LocalPlayer.car.transform;
                    }
                }
            }

            if (_ca != null && _pulse > 0f)
            {
                _pulse = Mathf.Max(0f, _pulse - Time.deltaTime / boostPulseTime);
                float e = _pulse * _pulse;
                _ca.intensity.value = e * boostAberration;
            }
        }
    }
}
