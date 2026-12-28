using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Gasoline.Core;
using Gasoline.Events;

namespace Gasoline.Kaiju
{
    /// <summary>
    /// O que o Kaiju faz na corrida. Volta 1: nada pela baía só com os olhos de fora.
    /// Depois as ações do mapa (KaijuCueAction) chamam Rise, SmashBridge e FireBeam.
    /// Ele não tem colisor: o estrago na pista vem das ações do mapa.
    /// </summary>
    public class KaijuShow : MonoBehaviour
    {
        public KaijuRig rig;

        [Header("Nado")]
        public Vector3 swimCenter;
        public Vector2 swimRadius = new Vector2(40f, 55f);
        public float swimSpeed = 0.16f;

        [Header("Pontos (posição e direção do corpo)")]
        public Transform risePoint;
        public Transform smashPoint, standPoint;
        public float riseSeconds = 3.2f, walkSeconds = 5f, turnSeconds = 1.8f;

        [Header("Ponte")]
        [Tooltip("Disparadas no instante em que os braços batem.")]
        public List<TrackAction> smashActions = new List<TrackAction>();

        [Header("Raio")]
        public Transform mouth;
        public Transform beam;
        public Transform beamFrom, beamTo;
        public EnergyStrip strip;
        public float chargeSeconds = 1.6f, sweepSeconds = 1.5f;

        [Header("Água")]
        public Transform foam;
        public float waterY = -0.35f;

        private Coroutine _act;
        private bool _swimming = true, _smashed;
        private int _steps;
        private Transform _aim;

        private void Start()
        {
            _aim = new GameObject("KaijuAim").transform;
            _aim.SetParent(transform.parent, false);
            if (beam != null) beam.gameObject.SetActive(false);
            Swim();
        }

        private void Update()
        {
            if (_swimming) Swim();
            RaceDirector d = RaceDirector.Instance;
            if (rig.lookAt != _aim) rig.lookAt = d != null && d.LocalPlayer != null ? d.LocalPlayer.transform : null;

            if (rig.StepCount != _steps)
            {
                _steps = rig.StepCount;
                RaceSignals.RaiseCameraShake(0.45f, 0.3f);
            }
            if (foam != null)
            {
                // anel de espuma na linha d'água, mais largo quando o corpo sai
                Vector3 p = transform.position;
                float s = Mathf.Lerp(0.75f, 1.25f, Mathf.InverseLerp(-75f, -40f, p.y)) * (1f + 0.05f * Mathf.Sin(Time.time * 3f));
                foam.position = new Vector3(p.x, waterY + 0.12f, p.z) + transform.forward * 4f;
                foam.localScale = new Vector3(s, 1f, s);
                foam.Rotate(0f, 14f * Time.deltaTime, 0f);
            }
        }

        private void Swim()
        {
            float a = Time.time * swimSpeed;
            Vector3 tangent = new Vector3(-Mathf.Sin(a) * swimRadius.x, 0f, Mathf.Cos(a) * swimRadius.y);
            transform.SetPositionAndRotation(
                swimCenter + new Vector3(Mathf.Cos(a) * swimRadius.x, Mathf.Sin(Time.time * 0.8f) * 1.2f, Mathf.Sin(a) * swimRadius.y),
                Quaternion.LookRotation(tangent));
        }

        private void Act(IEnumerator routine)
        {
            _swimming = false;
            if (_act != null) StopCoroutine(_act);
            rig.lookAt = null;
            rig.walk = rig.roar = rig.raise = rig.slam = rig.glow = 0f;
            if (beam != null) beam.gameObject.SetActive(false);
            _act = StartCoroutine(routine);
        }

        public void Rise() { if (_swimming) Act(RiseRoutine()); }
        public void SmashBridge() { if (!_smashed) Act(SmashRoutine()); }
        public void FireBeam() { Act(BeamRoutine()); }

        // ------------------------------------------------------------------

        private IEnumerator Move(Transform to, float seconds, float walk)
        {
            Vector3 p0 = transform.position;
            Quaternion q0 = transform.rotation;
            for (float t = 0f; t < 1f; )
            {
                t = Mathf.Min(1f, t + Time.deltaTime / seconds);
                float s = Mathf.SmoothStep(0f, 1f, t);
                transform.SetPositionAndRotation(Vector3.Lerp(p0, to.position, s), Quaternion.Slerp(q0, to.rotation, s));
                rig.walk = walk * Mathf.Clamp01(Mathf.Min(t, 1f - t) * 6f);
                yield return null;
            }
            rig.walk = 0f;
        }

        private IEnumerator Roar(float hold)
        {
            RaceSignals.RaiseCameraShake(0.7f, hold + 0.4f);
            for (float t = 0f; t < 1f; t += Time.deltaTime * 4f) { rig.roar = t; yield return null; }
            rig.roar = 1f;
            yield return new WaitForSeconds(hold);
            for (float t = 1f; t > 0f; t -= Time.deltaTime * 2.5f) { rig.roar = t; yield return null; }
            rig.roar = 0f;
        }

        private IEnumerator RiseRoutine()
        {
            RaceSignals.RaiseCameraShake(0.9f, riseSeconds);
            yield return Move(risePoint, riseSeconds, 0f);
            yield return Roar(1.3f);
        }

        private IEnumerator SmashRoutine()
        {
            yield return Move(smashPoint, walkSeconds, 1f);
            _smashed = true;
            for (float t = 0f; t < 1f; t += Time.deltaTime * 2.6f) { rig.raise = t; yield return null; }
            Vector3 p0 = transform.position;
            bool hit = false;
            for (float t = 0f; t < 1f; t += Time.deltaTime * 3.4f)
            {
                rig.raise = 1f - t;
                rig.slam = t * t;
                transform.position = p0 + transform.forward * (12f * t);
                if (!hit && t > 0.75f) { hit = true; Impact(); }
                yield return null;
            }
            if (!hit) Impact();
            rig.raise = 0f;
            rig.slam = 1f;
            yield return new WaitForSeconds(0.35f);
            for (float t = 1f; t > 0f; t -= Time.deltaTime * 2.5f) { rig.slam = t; yield return null; }
            rig.slam = 0f;
            // vira de frente para quem vem e fica com a rota entre as pernas
            yield return Move(standPoint, turnSeconds, 0.8f);
            yield return Roar(1.5f);
        }

        private void Impact()
        {
            for (int i = 0; i < smashActions.Count; i++) if (smashActions[i] != null) smashActions[i].Fire();
        }

        private IEnumerator BeamRoutine()
        {
            // se a volta 2 foi pulada (corrida curta), ele aparece direto no lugar
            if (!_smashed) { _smashed = true; Impact(); yield return Move(standPoint, 2f, 1f); }
            _aim.position = beamFrom.position;
            rig.lookAt = _aim;
            for (float t = 0f; t < 1f; t += Time.deltaTime / chargeSeconds) { rig.roar = t * 0.35f; rig.glow = t; yield return null; }

            rig.roar = 0.9f;
            if (beam != null) beam.gameObject.SetActive(true);
            RaceSignals.RaiseCameraShake(1f, sweepSeconds + 0.3f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / sweepSeconds)
            {
                _aim.position = Vector3.Lerp(beamFrom.position, beamTo.position, t);
                if (strip != null) strip.Reveal(t);
                Stretch();
                yield return null;
            }
            if (strip != null) strip.Reveal(1f);
            if (beam != null) beam.gameObject.SetActive(false);
            for (float t = 0.9f; t > 0f; t -= Time.deltaTime * 2f) { rig.roar = rig.glow = t; yield return null; }
            rig.roar = rig.glow = 0f;
            rig.lookAt = null;
        }

        /// <summary>Cilindro de 1 m em +Z esticado da boca até o alvo, girando.</summary>
        private void Stretch()
        {
            if (beam == null) return;
            Vector3 d = _aim.position - mouth.position;
            float w = 2.6f * (1f + 0.18f * Mathf.Sin(Time.time * 40f));
            beam.SetPositionAndRotation(mouth.position, Quaternion.LookRotation(d) * Quaternion.Euler(0f, 0f, Time.time * 700f));
            beam.localScale = new Vector3(w, w, d.magnitude);
        }
    }
}
