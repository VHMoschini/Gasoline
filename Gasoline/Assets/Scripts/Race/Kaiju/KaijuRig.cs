using UnityEngine;

namespace Gasoline.Kaiju
{
    /// <summary>
    /// Boneco articulado do Kaiju: gira os ossos nas juntas, sem Animator.
    /// Quem decide o que ele faz é o KaijuShow; aqui só existe a pose.
    /// </summary>
    public class KaijuRig : MonoBehaviour
    {
        [Header("Ossos (montados pelo gerador do mapa)")]
        public Transform body;
        public Transform head, lids, jaw;
        public Transform armUpL, armLoL, legL, armUpR, armLoR, legR;
        public Transform[] tail = new Transform[0];

        [Header("Pose (0 a 1, escrita pelo KaijuShow)")]
        public float walk;
        public float roar;
        [Tooltip("Braços para o alto, preparando o golpe.")] public float raise;
        [Tooltip("Golpe para baixo.")] public float slam;
        [Tooltip("Passos por segundo com walk = 1.")] public float stepRate = 0.85f;
        [Tooltip("Cristais das costas: 0 = brilho normal, 1 = carregando o raio.")] public float glow;
        public Renderer skin;
        public Transform lookAt;

        /// <summary>Muda a cada passo: o KaijuShow usa para tremer o chão.</summary>
        public int StepCount { get; private set; }

        private static readonly int GlowId = Shader.PropertyToID("_Glow");
        private MaterialPropertyBlock _block;
        private Vector3 _bodyBase;
        private float _phase, _yaw, _pitch, _nextBlink, _blink;

        private void Awake()
        {
            _bodyBase = body.localPosition;
            _nextBlink = Time.time + 2f;
        }

        private void LateUpdate()
        {
            float t = Time.time, dt = Time.deltaTime;
            int before = Mathf.FloorToInt(_phase);
            _phase += dt * stepRate * walk;
            if (Mathf.FloorToInt(_phase) != before) StepCount++;

            float swing = Mathf.Sin(_phase * Mathf.PI);
            float breath = Mathf.Sin(t * 1.3f);

            legL.localRotation = Quaternion.Euler(-26f * swing * walk, 0f, 0f);
            legR.localRotation = Quaternion.Euler(26f * swing * walk, 0f, 0f);

            float lean = 3f * walk - 9f * roar - 10f * raise + 38f * slam;
            body.localPosition = _bodyBase + Vector3.up * (Mathf.Abs(Mathf.Cos(_phase * Mathf.PI)) * 1.6f * walk + breath * 0.25f);
            body.localRotation = Quaternion.Euler(lean, 6f * swing * walk, 3f * swing * walk);

            // braços: balanço, rugido aberto, golpe
            float up = -22f * roar - 105f * raise - 45f * slam;
            float open = 34f * roar;
            armUpL.localRotation = Quaternion.Euler(up + 16f * swing * walk + breath * 2f, 0f, -open);
            armUpR.localRotation = Quaternion.Euler(up - 16f * swing * walk + breath * 2f, 0f, open);
            // parado, os braços pendem; no golpe e no rugido o cotovelo dobra para a frente
            float bend = Mathf.Max(raise, slam);
            armLoL.localRotation = Quaternion.Euler(-10f - 55f * bend - 30f * raise + 12f * slam - 38f * roar * (1f - bend) + breath * 2f, 0f, 0f);
            armLoR.localRotation = armLoL.localRotation;

            if (skin != null)
            {
                if (_block == null) _block = new MaterialPropertyBlock();
                _block.SetFloat(GlowId, 1f + 0.15f * Mathf.Sin(t * 2.2f) + 1.6f * glow);
                skin.SetPropertyBlock(_block);
            }

            Look(dt, lean);
            jaw.localRotation = Quaternion.Euler(30f * roar + 2f + breath * 1.5f, 0f, 0f);

            if (t > _nextBlink) { _blink = 1f; _nextBlink = t + Random.Range(1.8f, 4.5f); }
            _blink = Mathf.MoveTowards(_blink, 0f, dt * 5f);
            lids.localRotation = Quaternion.Euler(Mathf.Lerp(-66f, 0f, Mathf.Max(_blink, slam * 0.6f)), 0f, 0f);

            for (int i = 0; i < tail.Length; i++)
                tail[i].localRotation = Quaternion.Euler(1.5f + Mathf.Sin(t * 0.9f - i * 0.5f) * 1.5f,
                                                         Mathf.Sin(t * 1.1f - i * 0.65f) * (3f + i * 1.4f), 0f);
        }

        private void Look(float dt, float lean)
        {
            float yaw = 0f, pitch = 0f;
            if (lookAt != null)
            {
                Vector3 d = transform.InverseTransformDirection(lookAt.position - head.position);
                yaw = Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -65f, 65f);
                pitch = Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -20f, 40f);
            }
            float k = 1f - Mathf.Exp(-4f * dt);
            _yaw = Mathf.Lerp(_yaw, yaw, k);
            _pitch = Mathf.Lerp(_pitch, pitch, k);
            head.localRotation = Quaternion.Euler(_pitch - lean * 0.6f - 14f * roar, _yaw, 0f);
        }
    }
}
