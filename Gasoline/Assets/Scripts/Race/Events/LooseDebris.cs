using System.Collections.Generic;
using UnityEngine;
using Gasoline.Core;
using Gasoline.Proposals;

namespace Gasoline.Events
{
    /// <summary>
    /// Entulho leve que voa quando um carro bate nele, em vez de parar o carro como uma parede. Cai e rola no chão
    /// normalmente, mas não colide com os carros: quem encosta perde um pouco de embalo e a peça sai voando.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class LooseDebris : MonoBehaviour
    {
        [Tooltip("Quanto da velocidade do carro sobra em cada batida.")] public float keep = 0.82f;
        private readonly SceneryHit _hit = new SceneryHit();
        private readonly HashSet<RaceParticipant> _known = new HashSet<RaceParticipant>();
        private Rigidbody _rb;
        private Collider[] _mine;
        private float _radius = 0.8f, _free;

        private void Start()
        {
            _rb = GetComponent<Rigidbody>();
            _mine = GetComponentsInChildren<Collider>();
            if (_mine.Length == 0) return;
            Vector3 e = _mine[0].bounds.extents;
            _radius = Mathf.Clamp((e.x + e.y + e.z) / 3f, 0.5f, 1.4f);
        }

        /// <summary>Desliga a colisão desta peça com um carro.</summary>
        private void Ignore(RaceParticipant p)
        {
            foreach (Rigidbody r in new[] { p.bodyRigidbody, p.sphereRigidbody })
                foreach (Collider theirs in r.GetComponentsInChildren<Collider>(true))
                    foreach (Collider c in _mine) if (c != null) Physics.IgnoreCollision(c, theirs, true);
        }

        private void FixedUpdate()
        {
            IReadOnlyList<RaceParticipant> cars = SceneryHit.Cars;
            for (int i = 0; i < cars.Count; i++)
            {
                RaceParticipant p = cars[i];
                if (p == null || p.bodyRigidbody == null || p.sphereRigidbody == null) continue;
                if (_known.Add(p)) Ignore(p);
                if (Time.time < _free) continue;
                Vector3 l = Quaternion.Inverse(p.bodyRigidbody.rotation) * (_rb.worldCenterOfMass - p.bodyRigidbody.position);
                if (Mathf.Abs(l.x) > 1.9f + _radius || Mathf.Abs(l.z) > 3.9f + _radius || Mathf.Abs(l.y) > 2.2f + _radius) continue;

                _free = Time.time + 0.6f;
                Vector3 v = p.sphereRigidbody.linearVelocity;
                Vector3 side = p.bodyRigidbody.rotation * Vector3.right * (l.x < 0f ? -1f : 1f);
                float speed = new Vector2(v.x, v.z).magnitude;
                _rb.linearVelocity = new Vector3(v.x, 0f, v.z) * 0.75f + side * (4f + speed * 0.22f) + Vector3.up * (4f + speed * 0.14f);
                _rb.angularVelocity = Random.onUnitSphere * 9f;
                if (speed > 8f && _hit.Ready(p)) _hit.Push(p, Vector3.zero, keep, 0.6f, 0.5f);
            }
        }
    }
}
