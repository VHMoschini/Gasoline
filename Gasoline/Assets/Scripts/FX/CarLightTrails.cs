using UnityEngine;

namespace Gasoline.FX
{
    /// <summary>
    /// Rastro de luz das duas lanternas, como foto de longa exposição. Cresce com a velocidade,
    /// abre no drift e muda de cor no boost. Reto e devagar quase não aparece, para a tela respirar.
    /// Um material só para todos os carros.
    /// </summary>
    public class CarLightTrails : MonoBehaviour
    {
        public CarFeelState state;
        public CarLook look;
        public Material material;
        [Tooltip("Posição das lanternas no espaço do carro.")]
        public Vector3 leftLight = new Vector3(-0.72f, -0.35f, -2f), rightLight = new Vector3(0.72f, -0.35f, -2f);
        public float width = 0.38f;
        [Tooltip("Duração do rastro (s): jogador e rivais.")]
        public Vector2 time = new Vector2(0.3f, 0.5f);
        public Color tail = new Color(1f, 0.10f, 0.13f);
        public Color boost = new Color(0.25f, 0.75f, 1f);

        private TrailRenderer[] _trails;
        private Vector3 _last;
        private float _power;
        private Color _color;
        private bool _hidden;
        private MeshRenderer _body;

        private void Start()
        {
            if (state == null) state = GetComponentInParent<CarFeelState>();
            if (state == null || state.Participant == null || material == null ||
                (FXQuality.IsLow && !state.IsLocalPlayer)) { enabled = false; return; }
            Transform body = state.Body != null ? state.Body.transform : transform;
            _trails = new[] { Make(body, leftLight, "LightTrail_L"), Make(body, rightLight, "LightTrail_R") };
            _last = body.position;
            _color = tail;
            if (look != null) _body = look.paint;
        }

        private TrailRenderer Make(Transform parent, Vector3 at, string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            TrailRenderer t = go.AddComponent<TrailRenderer>();
            t.sharedMaterial = material;
            t.minVertexDistance = 0.9f;
            t.alignment = LineAlignment.View;
            t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            t.receiveShadows = false;
            t.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.25f));
            t.emitting = false;
            return t;
        }

        private void LateUpdate()
        {
            Transform body = _trails[0].transform.parent;
            Vector3 p = body.position;
            bool jumped = (p - _last).sqrMagnitude > 64f;   // respawn: não riscar o mapa inteiro
            _last = p;

            float speed = Mathf.InverseLerp(0.22f, 0.8f, state.SpeedRatio);
            float target = Mathf.Clamp01(speed * 0.55f + state.Drift01 * 0.45f + (state.IsBoosting ? 0.5f : 0f));
            float k = 1f - Mathf.Exp(-8f * Time.deltaTime);
            _power = Mathf.Lerp(_power, target, k);
            _color = Color.Lerp(_color, state.IsBoosting ? boost : tail, k);
            bool visible = _body == null || _body.enabled;

            float life = (state.IsLocalPlayer ? time.x : time.y) * Mathf.Lerp(0.4f, 1f, FXQuality.Motion);
            for (int i = 0; i < _trails.Length; i++)
            {
                TrailRenderer t = _trails[i];
                if (jumped || (!visible && !_hidden)) t.Clear();
                t.emitting = visible && _power > 0.04f;
                t.time = life;
                t.widthMultiplier = width * Mathf.Lerp(0.6f, 1.35f, _power);
                Color c = _color * (0.5f + 0.5f * _power);
                c.a = 1f;
                t.startColor = c;
                c.a = 0f;
                t.endColor = c;
            }
            _hidden = !visible;
        }
    }
}
