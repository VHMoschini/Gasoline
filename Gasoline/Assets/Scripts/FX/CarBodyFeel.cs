using UnityEngine;

namespace Gasoline.FX
{
    /// <summary>
    /// Peso visual da carroceria (P2.8 e P2.12), num FILHO visual do BodyMesh
    /// (ex.: Mesh/Body/Hatchback). Nunca no collider e nunca no transform que o
    /// CarPhysics.Visuals() escreve, então soma em cima do que já existe.
    ///
    ///  - Aterrissagem: mergulho (pitch e afundada) com mola e overshoot, pela
    ///    velocidade vertical, mais uma nuvem de poeira nas rodas traseiras.
    ///  - Rolagem pela velocidade LATERAL (força real), para fora da curva. O
    ///    CarPhysics continua rolando pelo input; aqui é o complemento físico.
    ///  - Mergulho de frenagem quando o acelerador está negativo em movimento.
    /// Só lê o CarFeelState.
    /// </summary>
    public class CarBodyFeel : MonoBehaviour
    {
        public CarFeelState state;
        [Tooltip("Filho visual da carroceria (não o BodyMesh do CarPhysics).")]
        public Transform visual;

        [Header("Aterrissagem")]
        public float landPitchPerMS = 0.45f;
        public float landMaxPitch = 5f;
        public float landDropPerMS = 0.012f;
        public float landMaxDrop = 0.12f;
        public float stiffness = 180f;
        public float damping = 14f;
        public ParticleSystem[] landingDust = new ParticleSystem[0];
        public int dustPerWheel = 6;

        [Header("Rolagem e frenagem")]
        public float rollPerMS = 0.22f;
        public float maxRoll = 4f;
        public float brakePitch = 2f;
        public float lean = 8f;

        private Quaternion _baseRot;
        private Vector3 _basePos;
        private float _pitch, _pitchVel;
        private float _drop, _dropVel;
        private float _roll, _brake;

        private void Awake()
        {
            if (state == null) state = GetComponentInParent<CarFeelState>();
            if (visual != null)
            {
                _baseRot = visual.localRotation;
                _basePos = visual.localPosition;
            }
        }

        private void OnEnable()
        {
            if (state != null) state.Landed += OnLanded;
        }

        private void OnDisable()
        {
            if (state != null) state.Landed -= OnLanded;
            if (visual != null)
            {
                visual.localRotation = _baseRot;
                visual.localPosition = _basePos;
            }
        }

        private void OnLanded(float vy)
        {
            if (vy < 1.5f) return;
            // velocidade inicial na mola: o nariz desce (pitch +) e o carro afunda
            _pitchVel += Mathf.Min(vy * landPitchPerMS, landMaxPitch) * 12f;
            _dropVel -= Mathf.Min(vy * landDropPerMS, landMaxDrop) * 12f;

            if (!FXQuality.IsLow && vy > 4f)
            {
                int n = Mathf.RoundToInt(dustPerWheel * Mathf.Clamp01(vy / 12f)) + 2;
                for (int i = 0; i < landingDust.Length; i++)
                    if (landingDust[i] != null) landingDust[i].Emit(n);
            }
        }

        private void LateUpdate()
        {
            if (visual == null || state == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            // molas (semi-implícito)
            _pitchVel += (-stiffness * _pitch - damping * _pitchVel) * dt;
            _pitch += _pitchVel * dt;
            _dropVel += (-stiffness * _drop - damping * _dropVel) * dt;
            _drop += _dropVel * dt;

            // rolagem pela velocidade lateral (só no chão)
            float rollTarget = state.IsGrounded
                ? Mathf.Clamp(-state.LocalVelocity.x * rollPerMS, -maxRoll, maxRoll)
                : 0f;
            _roll = Mathf.Lerp(_roll, rollTarget, 1f - Mathf.Exp(-lean * dt));

            float brakeTarget = (state.Throttle < -0.1f && state.LocalVelocity.z > 5f && state.IsGrounded) ? brakePitch : 0f;
            _brake = Mathf.Lerp(_brake, brakeTarget, 1f - Mathf.Exp(-lean * dt));

            visual.localRotation = _baseRot * Quaternion.Euler(_pitch + _brake, 0f, _roll);
            visual.localPosition = _basePos + Vector3.up * _drop;
        }
    }
}
