using UnityEngine;
using Gasoline.Combat;
using Gasoline.Core;

namespace Gasoline.Proposals
{
    /// <summary>Rebatedores de pinball: jogam o carro para longe, acendem, estufam e dão um pouco de medidor. Um componente para todos.</summary>
    public class Bumper : MonoBehaviour
    {
        public Transform[] bumpers = new Transform[0];
        public float radius = 2.6f, push = 17f, lift = 4f, keepSpeed = 0.85f, gain = 0.06f;

        public ParticleSystem burst;

        private readonly SceneryHit _hit = new SceneryHit();
        private float[] _pop;
        public int Hits { get { return _hit.Count; } }

        private void Awake() { _pop = new float[bumpers.Length]; }

        private void FixedUpdate()
        {
            var cars = SceneryHit.Cars;
            for (int i = 0; i < bumpers.Length; i++)
            {
                if (_pop[i] > 0f)
                {
                    _pop[i] = Mathf.Max(0f, _pop[i] - Time.fixedDeltaTime / 0.35f);
                    float s = 1f + 0.35f * Mathf.Sin(_pop[i] * Mathf.PI) ;
                    bumpers[i].localScale = new Vector3(s, 2f - s, s);
                }
                for (int c = 0; c < cars.Count; c++)
                {
                    RaceParticipant p = cars[c];
                    if (p == null) continue;
                    Vector3 d = p.bodyRigidbody.position - bumpers[i].position;
                    if (Mathf.Abs(d.y) > 3.2f) continue;
                    d.y = 0f;
                    float reach = radius + 1.5f;
                    if (d.sqrMagnitude > reach * reach || !_hit.Ready(p)) continue;
                    // tira o que ia contra o rebatedor e joga para fora
                    Vector3 n = d.sqrMagnitude > 0.01f ? d.normalized : -p.bodyRigidbody.transform.forward;
                    float into = Mathf.Min(0f, Vector3.Dot(p.sphereRigidbody.linearVelocity, n));
                    _hit.Push(p, n * (push - into * 0.9f) + Vector3.up * lift, keepSpeed, 0.45f, 0.5f);
                    _pop[i] = 1f;
                    if (burst != null) { burst.transform.position = Vector3.Lerp(bumpers[i].position, p.bodyRigidbody.position, 0.6f) + Vector3.up; burst.Emit(12); }
                    CarBoost b = BoostCombat.Instance != null ? BoostCombat.Instance.Of(p) : null;
                    if (b != null) b.Gain(gain, CarBoost.Source.Energy);
                }
            }
        }
    }
}
