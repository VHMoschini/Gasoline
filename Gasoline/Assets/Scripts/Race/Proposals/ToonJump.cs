using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Gasoline.Core;
using Gasoline.FX;

namespace Gasoline.Proposals
{
    /// <summary>
    /// Salto de desenho animado: o carro estica na saída, sobe rápido, para no alto se debatendo, embica e despenca, achata no
    /// chão e quica uma vez. O caminho é calculado (a gravidade do carro fica em zero, como no RoofJump), então todos pousam no
    /// mesmo lugar. A deformação é só no desenho do carro, depois do CarBodyFeel e do CarToonFeel.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    [DefaultExecutionOrder(500)]
    public class ToonJump : MonoBehaviour
    {
        [Tooltip("Ponto do pouso, na altura do asfalto. O +Z dele é o sentido da pista.")]
        public Transform landing;
        public float seconds = 2.5f;
        [Tooltip("Quanto sobe acima da rampa (m).")]
        public float height = 13f;
        [Tooltip("Parte do tempo gasta subindo e parada no alto; o resto é a queda.")]
        [Range(0.1f, 0.6f)] public float rise = 0.40f;
        [Range(0f, 0.4f)] public float hang = 0.26f;
        [Range(0f, 1f)] public float keepLateral = 0.5f;
        public float minSpeed = 4f, bounce = 4.5f;
        public ParticleSystem takeoff, landed;

        /// <summary>Pousos completos (para teste).</summary>
        public int Landings { get; private set; }

        public bool Flying(RaceParticipant p) { for (int i = 0; i < _all.Count; i++) if (_all[i].p == p) return true; return false; }

        private class Flight { public RaceParticipant p; public Transform visual; public float t, squash, squashV; public bool air = true; }
        private readonly List<Flight> _all = new List<Flight>();

        private void Awake() { GetComponent<BoxCollider>().isTrigger = true; }

        private void OnTriggerEnter(Collider other)
        {
            RaceParticipant p = other.GetComponentInParent<RaceParticipant>();
            if (p == null || p.car == null || p.sphereRigidbody == null || p.bodyRigidbody == null || p.sphereRigidbody.isKinematic) return;
            for (int i = 0; i < _all.Count; i++) if (_all[i].p == p) return;
            if (p.car.gravity <= 0f || Vector3.Dot(p.sphereRigidbody.linearVelocity, transform.forward) < minSpeed) return;
            StartCoroutine(Fly(p));
        }

        /// <summary>Altura (0 a 1 = do ponto mais baixo ao mais alto) no instante u do voo.</summary>
        private float Up(float u)
        {
            if (u < rise) { float k = 1f - u / rise; return 1f - k * k * k; }
            if (u < rise + hang) return 1f;
            float f = (u - rise - hang) / (1f - rise - hang); return 1f - f * f * (0.45f + 0.55f * f);
        }

        /// <summary>Avanço: sai forte, quase para no alto e dispara na queda.</summary>
        private float Along(float u)
        {
            float a = rise, b = rise + hang;
            if (u < a) { float k = 1f - u / a; return 0.46f * (1f - Mathf.Pow(k, 1.7f)); }
            if (u < b) return Mathf.Lerp(0.46f, 0.60f, (u - a) / hang);
            float f = (u - b) / (1f - b); return Mathf.Lerp(0.60f, 1f, 0.5f * f + 0.5f * f * f);
        }

        private Vector3 At(Vector3 from, Vector3 to, float u)
        {
            Vector3 q = Vector3.Lerp(from, to, Along(u)); float top = Mathf.Max(from.y, to.y) + height;
            q.y = u < rise + hang ? Mathf.Lerp(from.y, top, Up(u)) : Mathf.Lerp(to.y, top, Up(u));
            // respira parado no alto
            if (u > rise * 0.8f && u < rise + hang) q.y += Mathf.Sin((u - rise * 0.8f) / (hang + rise * 0.2f) * Mathf.PI) * 0.7f;
            return q;
        }

        private IEnumerator Fly(RaceParticipant p)
        {
            Rigidbody sphere = p.sphereRigidbody, body = p.bodyRigidbody;
            CarToonFeel feel = p.car.GetComponentInChildren<CarToonFeel>();
            Flight f = new Flight { p = p, visual = feel != null ? feel.visual : null, squashV = 7f };
            _all.Add(f);
            float gravity = p.car.gravity; p.car.gravity = 0f;
            p.safetyGraceUntil = Mathf.Max(p.safetyGraceUntil, Time.time + seconds + 1.2f);
            if (p.IsLocalPlayer) RaceSignals.RaiseCameraShake(0.6f, 0.35f);
            if (takeoff != null) takeoff.Play(true);

            SphereCollider ball = sphere.GetComponent<SphereCollider>();
            float rest = ball != null ? ball.radius * sphere.transform.lossyScale.y : 0.5f;
            Vector3 from = sphere.position;
            float side = Vector3.Dot(from - transform.position, transform.right) * keepLateral;
            Vector3 to = landing.position + landing.right * side + Vector3.up * rest, flat = landing.forward;
            WaitForFixedUpdate step = new WaitForFixedUpdate();
            bool done = false;
            while (p != null && !sphere.isKinematic && (sphere.position - from).sqrMagnitude < 200f * 200f)
            {
                f.t = Mathf.Min(1f, f.t + Time.fixedDeltaTime / seconds);
                Vector3 want = At(from, to, f.t), v = Vector3.ClampMagnitude((want - sphere.position) / Time.fixedDeltaTime, 95f);
                sphere.linearVelocity = v; body.linearVelocity = v; body.angularVelocity = Vector3.zero;
                // bico: para cima na subida, no nível parado no alto e para baixo na queda
                float nose = f.t < rise ? Mathf.Lerp(-34f, -8f, f.t / rise) : f.t < rise + hang ? Mathf.Lerp(-8f, 6f, (f.t - rise) / hang) : f.t < 0.93f ? 38f : 4f;
                body.MoveRotation(Quaternion.Slerp(body.rotation, Quaternion.LookRotation(flat) * Quaternion.Euler(nose, 0f, 0f), f.t > 0.93f ? 0.4f : 0.14f));
                yield return step;
                if (f.t >= 1f) { done = true; break; }
            }
            f.air = false;
            if (p == null) { _all.Remove(f); yield break; }
            p.car.gravity = gravity;
            if (done)
            {
                Vector3 go = flat * Mathf.Max(30f, Vector3.Dot(sphere.linearVelocity, flat) * 0.8f) + Vector3.up * bounce;
                sphere.linearVelocity = go; body.linearVelocity = go;
                f.squash = -0.42f; f.squashV = 0f; Landings++;
                if (landed != null) { landed.transform.position = body.position; landed.Play(true); }
                if (p.IsLocalPlayer) RaceSignals.RaiseCameraShake(1f, 0.45f);
            }
            yield return new WaitForSeconds(0.9f);   // a mola ainda balança
            _all.Remove(f);
        }

        private void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.033f), m = FXQuality.Motion;
            for (int i = 0; i < _all.Count; i++)
            {
                Flight f = _all[i];
                float goal = !f.air ? 0f : f.t < rise ? 0.30f * (1f - f.t / rise) : f.t < rise + hang ? -0.10f : 0.34f;   // estica na subida e na queda, encolhe parado
                f.squashV += (170f * (goal - f.squash) - 13f * f.squashV) * dt; f.squash += f.squashV * dt;
                if (f.visual == null) continue;
                float s = Mathf.Clamp(f.squash, -0.45f, 0.5f) * m;
                // no ar estica no comprimento; no chão achata na altura
                Vector3 k = f.air ? new Vector3(1f - s * 0.45f, 1f - s * 0.45f, 1f + s) : new Vector3(1f - s * 0.7f, 1f + s, 1f - s * 0.5f);
                f.visual.localScale = Vector3.Scale(f.visual.localScale, k);
                if (!f.air) continue;
                float still = Mathf.Clamp01((f.t - rise * 0.75f) / 0.08f) * Mathf.Clamp01((rise + hang - f.t) / 0.05f);   // se debate parado no alto
                float w = Time.time * 21f;
                f.visual.localRotation *= Quaternion.Euler(Mathf.Sin(w * 0.8f) * 7f * still * m, Mathf.Sin(w * 0.55f) * 6f * still * m, Mathf.Sin(w) * 13f * still * m);
            }
        }

        private void OnDrawGizmos()
        {
            if (landing == null) return;
            Gizmos.color = Color.yellow; Vector3 a = transform.position;
            for (int i = 1; i <= 30; i++) { Vector3 b = At(transform.position, landing.position, i / 30f); Gizmos.DrawLine(a, b); a = b; }
        }
    }
}
