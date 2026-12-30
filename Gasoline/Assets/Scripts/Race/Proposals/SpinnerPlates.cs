using System.Collections.Generic;
using UnityEngine;
using Gasoline.Combat;
using Gasoline.Core;

namespace Gasoline.Proposals
{
    /// <summary>
    /// Placas giratórias de pinball: penduradas num eixo (X local), disparam a girar quando um carro ou a bola passa por
    /// baixo, tanto mais rápido quanto a velocidade de quem passou, e vão parando até pender de novo. Não seguram ninguém.
    /// </summary>
    public class SpinnerPlates : MonoBehaviour
    {
        public Transform[] plates = new Transform[0];
        [Tooltip("Meia largura de cada placa e altura até onde quem passa conta.")]
        public float half = 3.3f, below = 9f;
        [Tooltip("Bolas que também giram as placas.")]
        public Transform[] balls = new Transform[0];
        public ParticleSystem sparks;
        public float gain = 0.05f;

        private Renderer[] _look;
        private Quaternion[] _rest;
        private float[] _angle, _speed, _wait;
        private Vector3[] _was;
        private readonly Dictionary<RaceParticipant, float> _paid = new Dictionary<RaceParticipant, float>();
        private Transform _cam;
        /// <summary>Quantas vezes alguma placa disparou (para os testes).</summary>
        public int Spins { get; private set; }

        private void Awake()
        {
            int n = plates.Length;
            _look = new Renderer[n]; _rest = new Quaternion[n]; _angle = new float[n]; _speed = new float[n]; _wait = new float[n]; _was = new Vector3[balls.Length];
            for (int i = 0; i < n; i++) { _look[i] = plates[i].GetComponent<Renderer>(); _rest[i] = plates[i].rotation; }
            for (int i = 0; i < balls.Length; i++) _was[i] = balls[i].position;
        }

        private bool Pass(Vector3 at, Vector3 v, float wide)
        {
            bool any = false;
            for (int i = 0; i < plates.Length; i++)
            {
                Vector3 l = Quaternion.Inverse(_rest[i]) * (at - plates[i].position);
                float along = Vector3.Dot(v, _rest[i] * Vector3.forward);
                if (Mathf.Abs(l.x) > half + wide || l.y > 3f || l.y < -below || Mathf.Abs(l.z) > 0.8f + Mathf.Abs(along) * Time.fixedDeltaTime || Mathf.Abs(along) < 2f || Time.time < _wait[i]) continue;
                _wait[i] = Time.time + 0.25f; any = true; Spins++;
                _speed[i] = -Mathf.Sign(along) * Mathf.Clamp(Mathf.Abs(along) * 42f, 500f, 1900f);
                if (sparks != null) { sparks.transform.position = plates[i].position; sparks.Emit(5); }
            }
            return any;
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            var cars = SceneryHit.Cars;
            for (int c = 0; c < cars.Count; c++)
            {
                RaceParticipant p = cars[c];
                if (p == null || !Pass(p.bodyRigidbody.position, p.sphereRigidbody.linearVelocity, 0.6f)) continue;
                float free;
                if (_paid.TryGetValue(p, out free) && Time.time < free) continue;
                _paid[p] = Time.time + 1.5f;
                CarBoost b = BoostCombat.Instance != null ? BoostCombat.Instance.Of(p) : null;
                if (b != null) b.Gain(gain, CarBoost.Source.Energy);
            }
            for (int i = 0; i < balls.Length; i++)
            {
                Vector3 q = balls[i].position;
                if (balls[i].gameObject.activeInHierarchy) Pass(q, (q - _was[i]) / dt, 2.5f);
                _was[i] = q;
            }
            for (int i = 0; i < plates.Length; i++)
            {
                if (_speed[i] == 0f && Mathf.Abs(_angle[i]) < 0.01f) continue;
                // roda solta; quando perde embalo, pesa como um pêndulo até a face mais perto
                float home = Mathf.DeltaAngle(_angle[i] * 2f, 0f) * 0.5f, slow = Mathf.Clamp01(1f - Mathf.Abs(_speed[i]) / 260f);
                _speed[i] = (_speed[i] + home * 30f * slow * dt) * Mathf.Exp(-(0.55f + 1.6f * slow) * dt);
                _angle[i] += _speed[i] * dt;
                if (Mathf.Abs(_speed[i]) < 1f && Mathf.Abs(home) < 0.5f) { _angle[i] += home; _speed[i] = 0f; }
            }
        }

        private void LateUpdate()
        {
            if (_cam == null && Camera.main != null) _cam = Camera.main.transform;
            for (int i = 0; i < plates.Length; i++)
            {
                if (_speed[i] != 0f) plates[i].rotation = _rest[i] * Quaternion.Euler(_angle[i], 0f, 0f);
                // nunca passa na frente da lente
                bool near = _cam != null && (_cam.position - plates[i].position).sqrMagnitude < 26f;
                if (_look[i].enabled == near) _look[i].enabled = !near;
            }
        }
    }
}
