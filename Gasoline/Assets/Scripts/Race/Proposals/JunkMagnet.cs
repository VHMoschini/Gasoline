using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Gasoline.Core;
using Gasoline.Track;

namespace Gasoline.Proposals
{
    /// <summary>
    /// Ímã do guindaste do ferro-velho. Passeia entre as paradas e levanta quem fica devagar embaixo dele.
    /// Solta um pouco adiante, na própria pista: atrasa o carro e desfaz o engarrafamento do cruzamento.
    /// A partir de <see cref="turboLap"/> pega também quem passa sem embalo.
    /// </summary>
    public class JunkMagnet : MonoBehaviour
    {
        public TrackDefinition track;
        public Transform head;
        public Transform mastTop;
        public Transform boom;
        [Tooltip("Cabine e mastro: giram junto com a lança.")]
        public Transform turret;
        [Tooltip("Marca no chão: mostra o alcance.")]
        public Transform shadow;
        public Transform[] stops = new Transform[0];

        public float height = 15f;
        public float radius = 8f;
        public float turboRadius = 11f;
        [Tooltip("Abaixo desta velocidade (m/s) o ímã pega.")]
        public float grabBelow = 16f;
        public float turboGrabBelow = 38f;
        public float grabAfter = 0.6f;
        public float dwellSeconds = 4.5f;
        public float moveSeconds = 2.4f;
        public float holdSeconds = 1.7f;
        public int turboLap = 3;
        public int maxCars = 3;

        private readonly Dictionary<RaceParticipant, float> _under = new Dictionary<RaceParticipant, float>();
        private readonly Dictionary<RaceParticipant, float> _immune = new Dictionary<RaceParticipant, float>();
        private int _stop, _holding;
        private float _t;
        private bool _turbo;
        private Vector3 _ground;

        /// <summary>Quantos carros já levantou (para os testes).</summary>
        public int Caught { get; private set; }

        private void Start() { if (stops.Length > 0) { _ground = stops[0].position; Pose(); } }

        private void FixedUpdate()
        {
            RaceDirector d = RaceDirector.Instance;
            if (d == null || stops.Length == 0) return;
            float dt = Time.fixedDeltaTime;

            _t += dt;
            if (_t > dwellSeconds + moveSeconds) { _t = 0f; _stop = (_stop + 1) % stops.Length; }
            float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(dwellSeconds, dwellSeconds + moveSeconds, _t));
            _ground = Vector3.Lerp(stops[_stop].position, stops[(_stop + 1) % stops.Length].position, k);
            Pose();
            if (!d.IsRacing || d.RaceTime < 4f) return;

            RaceParticipant leader = d.Leader;
            if (!_turbo && leader != null && leader.lap >= turboLap)
            {
                _turbo = true;
                RaceSignals.RaiseTrackEventFired("magnet_turbo", "ÍMÃ TURBINADO! NÃO PERCA O EMBALO!");
                RaceSignals.RaiseCameraShake(0.5f, 0.5f);
            }

            float reach = _turbo ? turboRadius : radius, slow = _turbo ? turboGrabBelow : grabBelow;
            for (int i = 0; i < d.Participants.Count; i++)
            {
                RaceParticipant p = d.Participants[i];
                if (p == null) continue;
                float until;
                bool safe = _immune.TryGetValue(p, out until) && Time.time < until;
                Vector3 delta = p.transform.position - _ground;
                delta.y = 0f;
                if (safe || delta.sqrMagnitude > reach * reach || p.SpeedKmh / 3.6f > slow) { _under[p] = 0f; continue; }
                float time;
                _under.TryGetValue(p, out time);
                _under[p] = time += dt;
                if (time >= (_turbo ? grabAfter * 0.5f : grabAfter) && _holding < maxCars && CarGrab.CanGrab(p)) StartCoroutine(Lift(p));
            }
        }

        private void Pose()
        {
            head.position = _ground + Vector3.up * height;
            if (shadow != null)
            {
                shadow.position = _ground + Vector3.up * 0.06f;
                float size = (_turbo ? turboRadius : radius) * 2f;
                shadow.localScale = new Vector3(size, shadow.localScale.y, size);
            }
            if (boom != null && mastTop != null)
            {
                Vector3 to = head.position + Vector3.up * (mastTop.position.y - head.position.y) - mastTop.position;
                boom.SetPositionAndRotation(mastTop.position + to * 0.5f, Quaternion.LookRotation(to));
                Vector3 s = boom.localScale;
                s.z = to.magnitude + 3f;
                boom.localScale = s;
                to.y = 0f;
                if (turret != null && to.sqrMagnitude > 0.01f) turret.rotation = Quaternion.LookRotation(to);
            }
        }

        private IEnumerator Lift(RaceParticipant p)
        {
            Caught++;
            int slot = _holding++;
            _immune[p] = Time.time + holdSeconds + 6f;
            _under[p] = 0f;
            CarGrab.Hold(p, holdSeconds);
            if (p.IsLocalPlayer)
            {
                RaceSignals.RaiseTrackEventFired("magnet_caught", "O ÍMÃ GOSTOU DE VOCÊ!");
                RaceSignals.RaiseCameraShake(0.6f, 0.4f);
            }

            Vector3 from = p.bodyRigidbody.position;
            Quaternion turn = p.bodyRigidbody.rotation;
            Vector3 hang = Quaternion.Euler(0f, slot * 120f, 0f) * Vector3.forward * (slot == 0 ? 0.5f : 2.8f) + Vector3.down * 2.6f;
            for (float t = 0f; t < holdSeconds; t += Time.fixedDeltaTime)
            {
                // sobe devagar e gruda de repente, como ímã de verdade
                float k = Mathf.Pow(Mathf.Clamp01(t / 0.6f), 3f);
                Quaternion swing = turn * Quaternion.Euler(Mathf.Sin(t * 9f) * 14f, 0f, Mathf.Cos(t * 8f) * 14f);
                CarGrab.Move(p, Vector3.Lerp(from, head.position + hang, k), swing);
                yield return new WaitForFixedUpdate();
                if (p == null) { _holding--; yield break; }
            }

            _holding--;
            Vector3 pos;
            Quaternion rot;
            // adiante no caminho que o carro vinha seguindo: no cruzamento, o nó mais perto pode ser o da outra pista
            TrackReset.FindSpot(track, RaceDirector.Instance.Participants, p, p.NodeHint + 9, out pos, out rot);
            CarGrab.Release(p, pos + Vector3.up * 2f, rot, 20f);
        }
    }
}
