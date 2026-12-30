using UnityEngine;
using Gasoline.Core;

namespace Gasoline.FX
{
    /// <summary>
    /// Deformação de desenho animado do carro: estica, achata e balança numa mola; e o "virou panqueca", em que ele
    /// anda achatado e devagar por um instante e depois estufa de volta com um pulinho. Só o desenho deforma, depois
    /// do CarBodyFeel e do CarToonFeel.
    /// </summary>
    [DefaultExecutionOrder(510)]
    public class CarCartoon : MonoBehaviour
    {
        private RaceParticipant _p;
        private Transform _visual;
        private float _s, _v, _flatUntil = -1f, _crawl;

        public bool Flat { get { return Time.time < _flatUntil; } }

        public static CarCartoon Of(RaceParticipant p)
        {
            CarCartoon c = p.GetComponent<CarCartoon>();
            if (c != null) return c;
            c = p.gameObject.AddComponent<CarCartoon>(); c._p = p;
            CarToonFeel feel = p.GetComponentInChildren<CarToonFeel>();
            c._visual = feel != null ? feel.visual : null;
            return c;
        }

        /// <summary>Tranco na mola: positivo estica no comprimento, negativo achata na altura.</summary>
        public void Kick(float speed) { _v += speed; }

        /// <summary>Achata por alguns segundos, com a velocidade limitada (m/s).</summary>
        public void Pancake(float seconds, float crawl) { _flatUntil = Time.time + seconds; _crawl = crawl; _s = -0.5f; _v = 0f; }

        private void FixedUpdate()
        {
            if (_flatUntil < 0f || _p == null || _p.sphereRigidbody == null || _p.sphereRigidbody.isKinematic) return;
            Vector3 v = _p.sphereRigidbody.linearVelocity;
            if (Time.time >= _flatUntil)
            {
                _flatUntil = -1f; _v += 9f;
                v.y = Mathf.Max(v.y, 5.5f);
                _p.sphereRigidbody.linearVelocity = v; _p.bodyRigidbody.linearVelocity = v;
                return;
            }
            Vector3 flat = new Vector3(v.x, 0f, v.z);
            if (flat.magnitude <= _crawl) return;
            flat = flat.normalized * Mathf.Lerp(flat.magnitude, _crawl, 0.25f);
            v.x = flat.x; v.z = flat.z;
            _p.sphereRigidbody.linearVelocity = v; _p.bodyRigidbody.linearVelocity = v;
        }

        private void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.033f), goal = Flat ? -0.72f : 0f;
            _v += (190f * (goal - _s) - 11f * _v) * dt; _s = Mathf.Clamp(_s + _v * dt, -0.82f, 0.45f);
            if (_visual == null || (Mathf.Abs(_s) < 0.002f && Mathf.Abs(_v) < 0.02f)) return;
            Vector3 k = _s >= 0f ? new Vector3(1f - _s * 0.4f, 1f - _s * 0.4f, 1f + _s) : new Vector3(1f - _s * 0.5f, 1f + _s, 1f - _s * 0.3f);
            _visual.localScale = Vector3.Scale(_visual.localScale, k);
        }
    }
}
