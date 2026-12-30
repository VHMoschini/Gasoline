using UnityEngine;
using Gasoline.Core;

namespace Gasoline.Proposals
{
    /// <summary>Palheta de pinball: quando um carro entra na zona, ela bate e lança o carro na direção da pista (+Z deste objeto).</summary>
    public class Flipper : MonoBehaviour
    {
        public Transform blade;
        [Tooltip("Zona, em espaço local: meia largura e meio comprimento.")]
        public Vector2 zone = new Vector2(9f, 5f);
        public float swing = 62f, launch = 20f, lift = 5f;

        private readonly SceneryHit _hit = new SceneryHit();
        private Quaternion _rest;
        private float _t = 1f;
        public int Hits { get { return _hit.Count; } }

        private void Awake() { _rest = blade.localRotation; }

        private void FixedUpdate()
        {
            _t = Mathf.Min(1f, _t + Time.fixedDeltaTime / 0.55f);
            float k = _t < 0.18f ? _t / 0.18f : 1f - Mathf.SmoothStep(0f, 1f, (_t - 0.18f) / 0.82f);
            blade.localRotation = _rest * Quaternion.Euler(0f, k * swing, 0f);
            var cars = SceneryHit.Cars;
            for (int c = 0; c < cars.Count; c++)
            {
                RaceParticipant p = cars[c];
                if (p == null) continue;
                Vector3 l = transform.InverseTransformPoint(p.bodyRigidbody.position);
                if (Mathf.Abs(l.x) > zone.x || Mathf.Abs(l.z) > zone.y || Mathf.Abs(l.y) > 4f || !_hit.Ready(p)) continue;
                _hit.Push(p, transform.forward * launch + Vector3.up * lift, 1f, 2f, 0.5f);
                _t = 0f;
            }
        }
    }
}
