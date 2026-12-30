using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Gasoline.Core;
using Gasoline.Track;

namespace Gasoline.Proposals
{
    /// <summary>
    /// Bola de neve gigante que desce a pista atrás dos carros e cresce no caminho. Quem ela alcança fica
    /// uns instantes em cima dela, afunda na neve e é arremessado num arco por cima da pista. Cai longe, já andando,
    /// e a bola perde o fôlego por uns segundos: dá para retomar antes de ela encostar de novo.
    ///
    /// Persegue o jogador: longe demais, acelera; colada nele, alivia um pouco.
    /// </summary>
    public class Snowball : MonoBehaviour
    {
        public TrackDefinition track;
        [Tooltip("Malha de 1 m de diâmetro. É ela que rola e cresce.")]
        public Transform ball;
        public ParticleSystem spray;
        [Tooltip("Monte de neve que ela empurra: malha de raio 1, aberta para trás.")]
        public Transform wake;

        [Header("Tamanho (raio, m)")]
        public float startRadius = 5f;
        public float endRadius = 11f;

        [Header("Perseguição (m/s e m)")]
        public float startDelay = 1.5f;
        public float baseSpeed = 39f;
        public float closeSpeed = 31f;
        public float maxSpeed = 60f;
        [Tooltip("Mais perto que isto do jogador, usa closeSpeed.")]
        public float closeGap = 32f;
        [Tooltip("Mais longe que isto do jogador, corre mais que ele.")]
        public float farGap = 95f;
        [Tooltip("Metros do traçado em que ela para (antes da chegada).")]
        public float stopAt = 3000f;
        [Tooltip("Metros do traçado da linha de chegada: quem é cuspido cai sempre antes dela, para cruzar andando.")]
        public float finishAt = 99999f;

        [Header("Quem é pego")]
        public float carrySeconds = 1.6f;
        [Tooltip("Metros livres entre a bola e o carro na hora em que ele toca o chão.")]
        public float throwAhead = 80f;
        public float throwSpeed = 46f;
        public float throwSeconds = 1.35f;
        public float throwHeight = 8f;
        [Tooltip("Depois de arremessar o jogador, a bola anda no máximo a esta velocidade por este tempo.")]
        public float restSpeed = 25f;
        public float restSeconds = 4f;
        public float immuneSeconds = 4f;

        private readonly Dictionary<RaceParticipant, float> _immune = new Dictionary<RaceParticipant, float>();
        private float _s, _speed, _radius, _nextWarning, _nextShake, _restUntil;
        private bool _stopped;
        private Transform _cam;
        private MeshRenderer[] _skins;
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
                if (GapToPlayer > farGap) target = Mathf.Max(baseSpeed, prey.SpeedKmh / 3.6f + 8f);
                else if (GapToPlayer < closeGap) target = closeSpeed;
            }
            if (Time.time < _restUntil) target = Mathf.Min(target, restSpeed);
            if (_s >= stopAt) target = 0f;
            _speed = Mathf.MoveTowards(_speed, Mathf.Min(target, maxSpeed), (target < 1f ? 60f : target < _speed ? 26f : 11f) * dt);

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
            // a bola passa por cima da câmera ao pegar o jogador: por dentro ela não é desenhada
            if (_cam == null && Camera.main != null) _cam = Camera.main.transform;
            if (_skins == null) _skins = GetComponentsInChildren<MeshRenderer>(true);
            bool inside = _cam != null && (_cam.position - ball.position).sqrMagnitude < _radius * _radius * 1.35f;
            for (int i = 0; i < _skins.Length; i++) if (_skins[i].forceRenderingOff != inside) _skins[i].forceRenderingOff = inside;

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
            if (wake != null)
            {
                float push = Mathf.Clamp01(_speed / 20f), beat = 1f + Mathf.Sin(_s * 0.9f) * 0.05f;
                wake.SetPositionAndRotation(p, Quaternion.LookRotation(fwd));
                wake.localScale = new Vector3(_radius * 1.02f, _radius * Mathf.Lerp(0.35f, 0.8f, push) * beat, _radius * 0.95f);
            }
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
            _immune[p] = Time.time + carrySeconds + throwSeconds + immuneSeconds;
            CarGrab.Hold(p, carrySeconds + throwSeconds);
            if (p.IsLocalPlayer) _restUntil = Time.time + carrySeconds + throwSeconds + restSeconds;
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
                // antecipação: nos últimos instantes o carro afunda na neve, e aí ela o cospe
                float sink = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(carrySeconds - 0.42f, carrySeconds - 0.06f, t)) * 1.5f;
                Vector3 top = ball.position + (Vector3.up * 0.94f + fwd * 0.34f).normalized * (_radius + 0.6f - sink);
                float k = Mathf.SmoothStep(0f, 1f, t / 0.45f);
                Quaternion wobble = Quaternion.LookRotation(fwd) * Quaternion.Euler(Mathf.Sin(t * 11f) * 9f, Mathf.Sin(t * 7f) * 25f, Mathf.Sin(t * 13f) * 12f);
                CarGrab.Move(p, Vector3.Lerp(from, top, k), Quaternion.Slerp(turn, wobble, k));
                yield return new WaitForFixedUpdate();
                if (p == null) yield break;
            }

            // o arco segue a curva da pista: o carro nunca cruza o cenário
            float s0 = _s + _radius * 0.34f, rolls = (p.IsLocalPlayer ? restSpeed : _speed) * throwSeconds;
            float s1 = Mathf.Max(s0 + 4f, Mathf.Min(_s + rolls + _radius + throwAhead, Mathf.Min(finishAt - 14f, track.ActiveLength - 8f)));
            from = p.bodyRigidbody.position; turn = p.bodyRigidbody.rotation;
            Point(s0, out pos, out fwd);
            Vector3 off = from - pos;
            if (p.IsLocalPlayer) RaceSignals.RaiseCameraShake(0.8f, 0.35f);
            for (float t = 0f; t < throwSeconds; t += Time.fixedDeltaTime)
            {
                float k = t / throwSeconds;
                Point(Mathf.Lerp(s0, s1, k), out pos, out fwd);
                Vector3 at = pos + off * (1f - k) + Vector3.up * (throwHeight * 4f * k * (1f - k) + 0.4f * k);
                Quaternion face = Quaternion.LookRotation(fwd) * Quaternion.Euler(Mathf.Lerp(-22f, 10f, k), 0f, Mathf.Sin(k * Mathf.PI) * 14f);
                CarGrab.Move(p, at, Quaternion.Slerp(turn, face, k * 5f));
                yield return new WaitForFixedUpdate();
                if (p == null) yield break;
            }

            Point(s1, out pos, out fwd);
            CarGrab.Release(p, pos, Quaternion.LookRotation(fwd), throwSpeed);
            if (p.IsLocalPlayer) RaceSignals.RaiseCameraShake(0.7f, 0.4f);
        }
    }
}
