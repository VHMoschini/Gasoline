using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Gasoline.Core;
using Gasoline.Track;

namespace Gasoline.Proposals
{
    /// <summary>
    /// Bola de neve gigante que desce a pista atrás dos carros e cresce no caminho. Quem ela alcança fica
    /// uns instantes em cima dela e é cuspido para a frente: perde tempo, mas continua na corrida.
    ///
    /// Persegue o jogador: longe demais, acelera; colada nele, alivia um pouco.
    /// </summary>
    public class Snowball : MonoBehaviour
    {
        public TrackDefinition track;
        [Tooltip("Malha de 1 m de diâmetro. É ela que rola e cresce.")]
        public Transform ball;
        public ParticleSystem spray;

        [Header("Tamanho (raio, m)")]
        public float startRadius = 5f;
        public float endRadius = 11f;

        [Header("Perseguição (m/s e m)")]
        public float startDelay = 1.5f;
        public float baseSpeed = 44f;
        public float closeSpeed = 38f;
        public float maxSpeed = 72f;
        [Tooltip("Mais perto que isto do jogador, usa closeSpeed.")]
        public float closeGap = 25f;
        [Tooltip("Mais longe que isto do jogador, corre mais que ele.")]
        public float farGap = 80f;
        [Tooltip("Metros do traçado em que ela para (antes da chegada).")]
        public float stopAt = 3000f;
        [Tooltip("Metros do traçado da linha de chegada: quem é cuspido cai sempre antes dela, para cruzar andando.")]
        public float finishAt = 99999f;

        [Header("Quem é pego")]
        public float carrySeconds = 1.6f;
        public float throwAhead = 34f;
        public float throwSpeed = 52f;
        public float immuneSeconds = 3f;

        private readonly Dictionary<RaceParticipant, float> _immune = new Dictionary<RaceParticipant, float>();
        private float _s, _speed, _radius, _nextWarning, _nextShake;
        private bool _stopped;
        private Gasoline.UI.RaceHUD _hud;

        public float Travelled { get { return _s; } }
        public float Speed { get { return _speed; } }
        /// <summary>Metros entre a frente da bola e o jogador.</summary>
        public float GapToPlayer { get; private set; }
        /// <summary>Quantas vezes ela pegou alguém (para os testes).</summary>
        public int Caught { get; private set; }

        private void Start()
        {
            _radius = startRadius;
            _s = startRadius + 2f;
            Place(0f);
            // parada não levanta neve (e a abertura do mapa mostra ela de frente)
            if (spray != null) spray.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void FixedUpdate()
        {
            RaceDirector d = RaceDirector.Instance;
            if (d == null || track == null || !d.IsRacing || d.RaceTime < startDelay) return;

            float dt = Time.fixedDeltaTime;
            RaceParticipant prey = d.LocalPlayer != null && !d.LocalPlayer.finished ? d.LocalPlayer : d.Leader;
            float target = baseSpeed;
            if (prey != null)
            {
                GapToPlayer = Along(prey) - _s - _radius;
                if (GapToPlayer > farGap) target = Mathf.Max(baseSpeed, prey.SpeedKmh / 3.6f + 12f);
                else if (GapToPlayer < closeGap) target = closeSpeed;
            }
            if (_s >= stopAt) target = 0f;
            _speed = Mathf.MoveTowards(_speed, Mathf.Min(target, maxSpeed), (target < 1f ? 60f : 14f) * dt);

            if (spray != null && !_stopped && _speed > 1f && !spray.isPlaying) spray.Play();

            float step = _speed * dt;
            _s = Mathf.Min(_s + step, track.ActiveLength - 5f);
            _radius = Mathf.Lerp(startRadius, endRadius, _s / Mathf.Max(1f, stopAt));
            Place(step);

            if (!_stopped && target < 1f && _speed < 0.5f)
            {
                _stopped = true;
                if (spray != null) spray.Stop();
                RaceSignals.RaiseTrackEventFired("avalanche_end", "A AVALANCHE PAROU!");
            }

            for (int i = 0; i < d.Participants.Count; i++)
            {
                RaceParticipant p = d.Participants[i];
                float until;
                if (p == null || (_immune.TryGetValue(p, out until) && Time.time < until)) continue;
                if (Along(p) < _s + _radius * 0.75f && CarGrab.CanGrab(p)) StartCoroutine(Swallow(p));
            }
            if (!_stopped) Threaten();
        }

        private void Threaten()
        {
            if (GapToPlayer > 45f || GapToPlayer < -5f) return;
            if (Time.time >= _nextShake)
            {
                _nextShake = Time.time + 0.25f;
                RaceSignals.RaiseCameraShake(Mathf.Lerp(0.5f, 0.1f, GapToPlayer / 45f), 0.3f);
            }
            if (GapToPlayer < 28f && Time.time >= _nextWarning)
            {
                _nextWarning = Time.time + 9f;
                RaceSignals.RaiseTrackEventFired("avalanche_close", "A AVALANCHE ESTÁ NA SUA COLA!");
            }
        }

        /// <summary>Ela vem por trás e a câmera olha para a frente: a distância aparece embaixo da porcentagem.</summary>
        private void LateUpdate()
        {
            RaceDirector d = RaceDirector.Instance;
            if (d == null || !d.IsRacing || _stopped || _speed < 1f) return;
            if (_hud == null) _hud = FindFirstObjectByType<Gasoline.UI.RaceHUD>();
            if (_hud == null || _hud.lapText == null) return;
            string color = GapToPlayer < 45f ? "#FF5A3C" : "#BFE6FF";
            _hud.lapText.text += "\n<color=" + color + ">AVALANCHE " + Mathf.Max(0, Mathf.RoundToInt(GapToPlayer)) + " m</color>";
        }

        private float Along(RaceParticipant p) { return (p.Progress - p.lap) * track.ActiveLength; }

        private void Place(float step)
        {
            Vector3 p, fwd;
            Point(_s, out p, out fwd);
            ball.position = p + Vector3.up * _radius * 0.93f;
            ball.localScale = Vector3.one * _radius * 2f;
            ball.Rotate(Vector3.Cross(Vector3.up, fwd).normalized, step / _radius * Mathf.Rad2Deg, Space.World);
            if (spray != null) spray.transform.SetPositionAndRotation(p + fwd * _radius * 0.5f + Vector3.up, Quaternion.LookRotation(fwd + Vector3.up * 0.6f));
        }

        private void Point(float s, out Vector3 position, out Vector3 forward)
        {
            int lo = 0, hi = track.ActiveNodeCount - 1;
            while (hi - lo > 1)
            {
                int mid = (lo + hi) / 2;
                if (track.GetActiveNode(mid).distance <= s) lo = mid; else hi = mid;
            }
            TrackNode a = track.GetActiveNode(lo), b = track.GetActiveNode(hi);
            float t = Mathf.InverseLerp(a.distance, b.distance, s);
            position = Vector3.Lerp(a.position, b.position, t);
            forward = Vector3.Slerp(a.forward, b.forward, t);
        }

        private IEnumerator Swallow(RaceParticipant p)
        {
            Caught++;
            _immune[p] = Time.time + carrySeconds + immuneSeconds;
            CarGrab.Hold(p, carrySeconds);
            if (p.IsLocalPlayer)
            {
                RaceSignals.RaiseTrackEventFired("avalanche_caught", "VIROU BONECO DE NEVE!");
                RaceSignals.RaiseCameraShake(1f, 0.6f);
            }

            Vector3 from = p.bodyRigidbody.position, pos, fwd;
            Quaternion turn = p.bodyRigidbody.rotation;
            for (float t = 0f; t < carrySeconds; t += Time.fixedDeltaTime)
            {
                Point(_s, out pos, out fwd);
                Vector3 top = ball.position + (Vector3.up * 0.94f + fwd * 0.34f).normalized * (_radius + 0.6f);
                float k = Mathf.SmoothStep(0f, 1f, t / 0.45f);
                Quaternion wobble = Quaternion.LookRotation(fwd) * Quaternion.Euler(Mathf.Sin(t * 11f) * 9f, Mathf.Sin(t * 7f) * 25f, Mathf.Sin(t * 13f) * 12f);
                CarGrab.Move(p, Vector3.Lerp(from, top, k), Quaternion.Slerp(turn, wobble, k));
                yield return new WaitForFixedUpdate();
                if (p == null) yield break;
            }

            Point(Mathf.Min(_s + _radius + throwAhead, Mathf.Min(finishAt - 14f, track.ActiveLength - 8f)), out pos, out fwd);
            CarGrab.Release(p, pos, Quaternion.LookRotation(fwd), throwSpeed);
            if (p.IsLocalPlayer) RaceSignals.RaiseCameraShake(0.7f, 0.4f);
        }
    }
}
