using System.Collections.Generic;
using UnityEngine;

namespace Gasoline.FX
{
    /// <summary>
    /// Áudio contínuo do carro (P1.4): motor com "marchas" e pneu proporcional ao
    /// drift. Substitui o CarPhysics.AudioManager sem editar o CarPhysics: as duas
    /// AudioSource antigas da raiz do prefab ficam DESLIGADAS (enabled = false) e o
    /// CarPhysics continua escrevendo pitch/mute nelas sem efeito nenhum.
    ///
    ///  - Motor: dente de serra em 5 faixas de velocidade (pitch 0.8 → 1.45 em cada
    ///    marcha, subindo um pouco por marcha), volume pela carga (acelerador),
    ///    +pitch no boost e em roda livre no ar.
    ///  - Pneu: volume = Drift01² e pitch = 0.9 + 0.3 × Drift01, com fade de 80 ms
    ///    (antes era mute liga/desliga).
    ///  - Vozes: o carro do jogador sempre toca; dos outros, só os N mais perto do
    ///    ouvinte (padrão 3) ficam audíveis. O resto pausa.
    ///
    /// Só lê o CarFeelState.
    /// </summary>
    public class CarAudio : MonoBehaviour
    {
        public CarFeelState state;
        public AudioSource engine;
        public AudioSource skid;

        [Header("Motor")]
        public int gears = 5;
        public float gearPitchLow = 0.8f;
        public float gearPitchHigh = 1.45f;
        public float pitchPerGear = 0.04f;
        public float idlePitch = 0.72f;
        public float boostPitch = 0.08f;
        public float airRevPitch = 0.12f;
        public Vector2 engineVolume = new Vector2(0.3f, 0.7f);
        public float pitchSmoothing = 0.06f;

        [Header("Pneu")]
        public float skidMaxVolume = 0.4f;
        public float skidFade = 0.08f;

        [Header("Vozes")]
        [Tooltip("Quantos carros (além do jogador) tocam motor ao mesmo tempo.")]
        public int audibleOthers = 3;

        private static readonly List<CarAudio> All = new List<CarAudio>();
        private static float _nextRank;
        private static Transform _listener;
        private static readonly System.Comparison<CarAudio> ByDistance = CompareDistance;

        private bool _audible = true;
        private float _distSqr;
        private float _pitch;
        private float _pitchVel;
        private float _skidVol;
        private bool _localConfigured;

        private void Awake()
        {
            if (state == null) state = GetComponentInParent<CarFeelState>();
            _pitch = idlePitch;
        }

        private void OnEnable()
        {
            All.Add(this);
            if (engine != null && !engine.isPlaying) engine.Play();
        }

        private void OnDisable()
        {
            All.Remove(this);
        }

        private void ConfigureForOwner()
        {
            if (_localConfigured || state == null) return;
            _localConfigured = true;
            bool local = state.IsLocalPlayer;
            // o motor do próprio carro fica "dentro da cabeça" (2D parcial);
            // os outros são 3D com doppler e rolloff
            float blend = local ? 0.25f : 1f;
            if (engine != null) { engine.spatialBlend = blend; engine.priority = local ? 32 : 160; }
            if (skid != null) { skid.spatialBlend = blend; skid.priority = local ? 40 : 180; }
        }

        private static int CompareDistance(CarAudio a, CarAudio b)
        {
            return a._distSqr.CompareTo(b._distSqr);
        }

        private static void Rank()
        {
            if (_listener == null)
            {
                AudioListener l = Object.FindFirstObjectByType<AudioListener>();
                if (l != null) _listener = l.transform;
            }
            Vector3 lp = _listener != null ? _listener.position : Vector3.zero;
            for (int i = 0; i < All.Count; i++)
                All[i]._distSqr = (All[i].transform.position - lp).sqrMagnitude;
            All.Sort(ByDistance);

            int others = 0;
            for (int i = 0; i < All.Count; i++)
            {
                CarAudio a = All[i];
                bool local = a.state != null && a.state.IsLocalPlayer;
                bool audible = local || others < a.audibleOthers;
                if (!local && audible) others++;
                a.SetAudible(audible);
            }
        }

        private void SetAudible(bool value)
        {
            if (value == _audible) return;
            _audible = value;
            if (engine != null)
            {
                if (value) engine.UnPause();
                else engine.Pause();
            }
            if (!value && skid != null && skid.isPlaying) skid.Pause();
        }

        private void Update()
        {
            if (state == null) return;
            ConfigureForOwner();

            if (Time.unscaledTime >= _nextRank)
            {
                _nextRank = Time.unscaledTime + 0.25f;
                Rank();
            }
            if (!_audible) return;

            float dt = Time.deltaTime;

            // ---- motor ----
            if (engine != null)
            {
                float s = Mathf.Clamp(state.SpeedRatio, 0f, 1.25f);
                float target;
                if (s < 0.02f) target = idlePitch;
                else
                {
                    float x = s * gears;
                    int g = Mathf.Min(Mathf.FloorToInt(x), gears - 1);
                    float inGear = Mathf.Clamp(x - g, 0f, 1.25f);
                    target = Mathf.Lerp(gearPitchLow, gearPitchHigh, inGear) + g * pitchPerGear;
                }
                float throttle = Mathf.Max(0f, state.Throttle);
                if (state.IsBoosting) target += boostPitch;
                if (!state.IsGrounded && throttle > 0.1f) target += airRevPitch;

                _pitch = Mathf.SmoothDamp(_pitch, target, ref _pitchVel, pitchSmoothing, Mathf.Infinity, dt);
                engine.pitch = _pitch;
                engine.volume = Mathf.Lerp(engineVolume.x, engineVolume.y, throttle);
            }

            // ---- pneu ----
            if (skid != null)
            {
                float d = state.Drift01;
                float targetVol = d * d * skidMaxVolume;
                _skidVol = Mathf.MoveTowards(_skidVol, targetVol, dt / Mathf.Max(0.01f, skidFade) * skidMaxVolume);
                skid.volume = _skidVol;
                skid.pitch = 0.9f + 0.3f * d;

                if (_skidVol > 0.005f)
                {
                    if (!skid.isPlaying) skid.Play();
                }
                else if (skid.isPlaying) skid.Pause();
            }
        }
    }
}
