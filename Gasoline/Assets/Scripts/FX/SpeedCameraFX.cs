using Cinemachine;
using UnityEngine;
using Gasoline.Util;

namespace Gasoline.FX
{
    /// <summary>
    /// Câmera com sensação de velocidade, na vcam do prefab do carro (CM vcam1).
    ///
    ///  - FOV pela velocidade (64° parado, 78° no máximo) e "kick" de +8° no boost
    ///    (0.15 s para abrir, 0.6 s para voltar, ease-out).
    ///  - Damping no Transposer (a câmera "fica para trás" ao acelerar) e um offset
    ///    lateral leve na direção do drift.
    ///  - Trauma no CameraShaker para batida, aterrissagem e boost do PRÓPRIO carro,
    ///    mais uma vibração mínima em alta velocidade.
    ///
    /// Só lê o CarFeelState. Nos carros da IA a vcam inteira é desligada pelo
    /// RaceSpawner, então isto só roda no carro local.
    /// </summary>
    [RequireComponent(typeof(CinemachineVirtualCamera))]
    public class SpeedCameraFX : MonoBehaviour
    {
        public CarFeelState state;

        [Header("FOV")]
        public float baseFov = 64f;
        public float maxSpeedFov = 78f;
        [Tooltip("Curva de Speed01 para o FOV (entrada 0..1).")]
        public AnimationCurve speedToFov = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        public float boostKickFov = 8f;
        public float boostKickIn = 0.15f;
        public float boostKickOut = 0.6f;
        [Tooltip("Suavização do FOV pela velocidade (s).")]
        public float fovSmoothing = 0.25f;

        [Header("Damping do Transposer")]
        public bool applyDamping = true;
        public float xDamping = 0.25f;
        [Tooltip("Sem uso com a CameraAnchor: a altura já chega suavizada, e atraso só na posição entortava a mira.")]
        public float yDamping = 0.2f;
        public float zDamping = 0.35f;
        public float yawDamping = 1.0f;

        [Header("Drift")]
        [Tooltip("Deslocamento lateral máximo da câmera em drift (m).")]
        public float driftSideOffset = 0.6f;
        public float driftOffsetSmoothing = 0.35f;

        [Header("Tremor (trauma 0..1)")]
        public float boostTrauma = 0.22f;
        public float impactTraumaPerMS = 0.035f;
        public float landingTraumaPerMS = 0.03f;
        [Tooltip("Vibração de fundo na velocidade máxima (trauma).")]
        public float highSpeedBaseline = 0.14f;

        private CinemachineVirtualCamera _vcam;
        private CinemachineTransposer _transposer;
        private Vector3 _baseOffset;
        private float _fovSmoothed;
        private float _fovVel;
        private float _kick;          // 0..1
        private float _kickTimer = -1f;
        private float _side;
        private float _sideVel;

        private void Awake()
        {
            _vcam = GetComponent<CinemachineVirtualCamera>();
            if (state == null) state = GetComponentInParent<CarFeelState>();
            _transposer = _vcam.GetCinemachineComponent<CinemachineTransposer>();
            if (_transposer != null)
            {
                _baseOffset = _transposer.m_FollowOffset;
                if (applyDamping)
                {
                    _transposer.m_XDamping = xDamping;
                    _transposer.m_YDamping = 0f;
                    _transposer.m_ZDamping = zDamping;
                    _transposer.m_YawDamping = yawDamping;
                }
            }
            _fovSmoothed = baseFov;
        }

        // no Start: a vcam dos rivais já foi desligada pelo RaceSpawner
        private void Start()
        {
            if (state == null || _vcam.Follow == null) return;
            CameraAnchor.Attach(_vcam, _vcam.Follow);
            // o modo automático troca de relógio quando os quadros batem com a física, e o carro treme na tela
            CinemachineBrain brain = CinemachineCore.Instance.BrainCount > 0 ? CinemachineCore.Instance.GetActiveBrain(0) : null;
            if (brain != null) brain.m_UpdateMethod = CinemachineBrain.UpdateMethod.LateUpdate;
        }

        private void OnEnable()
        {
            if (state == null) return;
            state.BoostStarted += OnBoost;
            state.Impact += OnImpact;
            state.Landed += OnLanded;
        }

        private void OnDisable()
        {
            if (state == null) return;
            state.BoostStarted -= OnBoost;
            state.Impact -= OnImpact;
            state.Landed -= OnLanded;
            if (CameraShaker.Instance != null) CameraShaker.Instance.baseline = 0f;
        }

        private void OnBoost()
        {
            _kickTimer = 0f;
            CameraShaker.AddTrauma(boostTrauma, 0.35f);
        }

        private void OnImpact(Vector3 point, Vector3 normal, float dv)
        {
            CameraShaker.AddTrauma(Mathf.Clamp(dv * impactTraumaPerMS, 0.08f, 0.6f), 0.45f);
        }

        private void OnLanded(float vy)
        {
            if (vy < 3f) return;
            CameraShaker.AddTrauma(Mathf.Clamp(vy * landingTraumaPerMS, 0.05f, 0.5f), 0.4f);
        }

        private void LateUpdate()
        {
            if (state == null) return;
            float dt = Time.deltaTime;

            // FOV pela velocidade
            float target = Mathf.Lerp(baseFov, maxSpeedFov, speedToFov.Evaluate(state.Speed01));
            _fovSmoothed = Mathf.SmoothDamp(_fovSmoothed, target, ref _fovVel, fovSmoothing, Mathf.Infinity, dt);

            // kick do boost: sobe em kickIn (ease-out), desce em kickOut (ease-out)
            if (_kickTimer >= 0f)
            {
                _kickTimer += dt;
                if (_kickTimer < boostKickIn)
                {
                    float u = _kickTimer / boostKickIn;
                    _kick = 1f - (1f - u) * (1f - u);
                }
                else
                {
                    float u = Mathf.Clamp01((_kickTimer - boostKickIn) / boostKickOut);
                    _kick = (1f - u) * (1f - u);
                    if (u >= 1f) _kickTimer = -1f;
                }
            }
            else _kick = 0f;

            LensSettings lens = _vcam.m_Lens;
            lens.FieldOfView = _fovSmoothed + _kick * boostKickFov;
            _vcam.m_Lens = lens;

            // offset lateral no drift
            if (_transposer != null)
            {
                float sideTarget = Mathf.Sign(state.SlipAngleDeg) * state.Drift01 * driftSideOffset;
                _side = Mathf.SmoothDamp(_side, sideTarget, ref _sideVel, driftOffsetSmoothing, Mathf.Infinity, dt);
                Vector3 off = _baseOffset;
                off.x += _side;
                _transposer.m_FollowOffset = off;
            }

            // vibração mínima em alta velocidade
            CameraShaker shaker = CameraShaker.Instance;
            if (shaker != null)
            {
                float hs = Mathf.InverseLerp(0.7f, 1f, state.Speed01) * highSpeedBaseline;
                if (state.IsBoosting) hs = Mathf.Max(hs, highSpeedBaseline * 1.1f);
                shaker.baseline = hs;
            }
        }
    }
}
