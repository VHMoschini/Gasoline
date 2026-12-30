using UnityEngine;

namespace Gasoline.FX
{
    /// <summary>
    /// Poeira que atravessa a pista: nuvens baixas e largas levadas pelo vento e grãos que brilham na luz.
    /// Nasce num volume à frente da câmera e fica parada no mundo, então o carro passa por dentro dela.
    /// </summary>
    public class DustHaze : MonoBehaviour
    {
        public Material cloud, grain;
        public Color cloudColor = new Color(0.85f, 0.55f, 0.42f, 0.2f);
        public Color grainColor = new Color(1f, 0.8f, 0.5f, 0.8f);
        public Vector3 wind = new Vector3(4.5f, 0.15f, 2.2f);
        [Tooltip("Nuvens vivas em qualidade baixa, média e alta.")] public Vector3Int clouds = new Vector3Int(8, 24, 38);
        [Tooltip("Grãos vivos em qualidade baixa, média e alta.")] public Vector3Int grains = new Vector3Int(40, 110, 200);
        [Tooltip("Largura, altura e profundidade do volume (m).")] public Vector3 box = new Vector3(80f, 4f, 105f);

        private static readonly int FloorId = Shader.PropertyToID("_DustFloor");
        private Transform _cam;
        private ParticleSystem _a, _b;

        private void Start()
        {
            _a = Make("Nuvens", cloud, cloudColor, FXQuality.Pick(clouds.x, clouds.y, clouds.z), 5f, new Vector2(11f, 24f), box, 1f, 0);
            _b = Make("Graos", grain, grainColor, FXQuality.Pick(grains.x, grains.y, grains.z), 2.6f, new Vector2(0.07f, 0.2f), new Vector3(34f, 7f, 55f), 1.6f, 1);
        }

        private ParticleSystem Make(string name, Material mat, Color color, int max, float life, Vector2 size, Vector3 volume, float speed, int order)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop();
            ParticleSystem.MainModule m = ps.main;
            m.loop = true; m.playOnAwake = false; m.maxParticles = max; m.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.7f, life);
            m.startSpeed = 0f; m.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y); m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            Color dim = color; dim.a *= 0.45f;
            m.startColor = new ParticleSystem.MinMaxGradient(dim, color);
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule e = ps.emission; e.rateOverTime = max / (life * 0.85f);
            ParticleSystem.ShapeModule s = ps.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = volume;
            ParticleSystem.VelocityOverLifetimeModule v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
            v.x = new ParticleSystem.MinMaxCurve(wind.x * speed * 0.6f, wind.x * speed); v.y = new ParticleSystem.MinMaxCurve(-wind.y, wind.y * 3f * speed); v.z = new ParticleSystem.MinMaxCurve(wind.z * speed * 0.6f, wind.z * speed);
            ParticleSystem.ColorOverLifetimeModule c = ps.colorOverLifetime; c.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.65f), new GradientAlphaKey(0f, 1f) });
            c.color = g;
            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat; r.sortingOrder = order; r.maxParticleSize = 3f;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            ps.Play();
            return ps;
        }

        private void LateUpdate()
        {
            if (_cam == null) { if (Camera.main == null) return; _cam = Camera.main.transform; }
            // altura da pista embaixo do jogador: a nuvem desmancha antes de cortar o asfalto, também em cima da mesa
            Gasoline.Core.RaceDirector d = Gasoline.Core.RaceDirector.Instance;
            float floor = d != null && d.LocalPlayer != null ? d.LocalPlayer.transform.position.y - 0.4f : 0f;
            Shader.SetGlobalFloat(FloorId, floor);
            Vector3 f = _cam.forward; f.y = 0f; f.Normalize();
            Quaternion q = Quaternion.LookRotation(f);
            _a.transform.SetPositionAndRotation(new Vector3(_cam.position.x, floor + box.y * 0.5f + 0.5f, _cam.position.z) + f * (box.z * 0.5f + 12f), q);
            _b.transform.SetPositionAndRotation(_cam.position + f * 26f - Vector3.up * 1f, q);
        }
    }
}
