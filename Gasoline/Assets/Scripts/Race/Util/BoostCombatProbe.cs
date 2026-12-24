using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Gasoline.Combat;
using Gasoline.Core;
using Gasoline.Events;

namespace Gasoline.Util
{
    /// <summary>
    /// Ferramenta de teste do protótipo de boost (não vai para a cena salva). Em Play, junto com o
    /// DemoAutopilot: escreve [BoostProbe] no Console com explosões, ganhos por fonte e resumo.
    /// </summary>
    public class BoostCombatProbe : MonoBehaviour, IVehicleInputProvider, IBoostInputProvider
    {
        [Tooltip("Aciona o transformador quando o jogador passa por ele (o piloto automático não mira nele).")]
        public bool useSign = true;

        [Tooltip("O piloto automático do jogador mira no rival à frente e usa o boost para bater.")]
        public bool attack = false;

        [Tooltip("Segundos entre encenações de ataque (0 = nenhuma).")]
        public float stageEvery = 0f;
        private float _nextStage;

        private ScriptedInputProvider _pilot;
        private float _steer;
        private bool _boost, _override;

        public float Horizontal { get { return _override ? _steer : (_pilot != null ? _pilot.horizontal : 0f); } }
        public float Vertical { get { return _override ? 1f : (_pilot != null ? _pilot.vertical : 0f); } }
        public float Handbrake { get { return _override ? 0f : (_pilot != null ? _pilot.handbrake : 0f); } }
        public bool Boost { get { return _boost; } }

        /// <summary>Com um rival de 5 a 45 m quase em linha reta, vira para ele e segura o boost.</summary>
        private void Attack(RaceParticipant p)
        {
            if (_pilot == null)
            {
                _pilot = p.GetComponent<ScriptedInputProvider>();
                if (_pilot == null) return;
                p.car.inputProvider = this;
            }
            _boost = _override = false;
            CarBoost me = BoostCombat.Instance.Of(p);
            Transform body = p.car.carBody.transform;
            foreach (CarBoost o in BoostCombat.Instance.Cars)
            {
                if (o == me || !o.CanBeHit) continue;
                Vector3 d = body.InverseTransformPoint(o.Position);
                float angle = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                if (d.z < 3f || d.z > 45f || Mathf.Abs(d.y) > 2f || Mathf.Abs(angle) > 14f) continue;
                if (!me.Active && me.Meter < 0.15f) continue;
                _boost = _override = true;
                _steer = Mathf.Clamp(angle / 12f, -0.8f, 0.8f);
                return;
            }
        }

        private class Stat
        {
            public float last, boostTime, drift, miss, draft, topSpeed;
            public int kills, deaths, respawns;
        }

        private readonly Dictionary<CarBoost, Stat> _stats = new Dictionary<CarBoost, Stat>();
        private SignDropInteraction _sign;
        private bool _down, _blocked;
        private float _signAt;
        public string Report = "";
        [Tooltip("Captura de tela quando algo explode perto do jogador (pasta; vazio = não).")]
        public string shots = "";
        private int _shot;

        private System.Collections.IEnumerator Shoot(string name)
        {
            yield return new WaitForSeconds(0.12f);
            ScreenCapture.CaptureScreenshot(shots + "/" + name + "_" + _shot++ + ".png");
        }

        private void OnEnable()
        {
            RaceSignals.ParticipantExploded += OnExploded;
            RaceSignals.ParticipantRespawned += OnRespawned;
            RaceSignals.RaceEnded += Summary;
            RaceSignals.MapPhaseChanged += OnPhase;
            RaceSignals.LapCompleted += OnLap;
            _sign = FindFirstObjectByType<SignDropInteraction>();
        }

        private void OnDisable()
        {
            RaceSignals.ParticipantExploded -= OnExploded;
            RaceSignals.ParticipantRespawned -= OnRespawned;
            RaceSignals.RaceEnded -= Summary;
            RaceSignals.MapPhaseChanged -= OnPhase;
            RaceSignals.LapCompleted -= OnLap;
        }

        private float T { get { return RaceDirector.Instance != null ? RaceDirector.Instance.RaceTime : 0f; } }

        private void Log(string s)
        {
            Report += "t=" + T.ToString("F1") + " " + s + "\n";
            Debug.Log("[BoostProbe] t=" + T.ToString("F1") + " " + s);
        }

        private Stat Of(CarBoost c)
        {
            Stat s;
            if (!_stats.TryGetValue(c, out s)) { s = new Stat(); s.last = c.Meter; _stats[c] = s; }
            return s;
        }

        private void OnPhase(string id) { Log("fase " + id); }

        private void OnLap(RaceParticipant p, int lap)
        {
            if (p.IsLocalPlayer) Log("jogador entrou na volta " + lap + " P" + p.racePosition);
        }

        private void OnExploded(RaceParticipant v, RaceParticipant by, string cause)
        {
            if (shots != "" && _shot < 12 && (v.IsLocalPlayer || (by != null && by.IsLocalPlayer))) StartCoroutine(Shoot(cause));
            CarBoost cv = BoostCombat.Instance.Of(v), cb = by != null ? BoostCombat.Instance.Of(by) : null;
            Of(cv).deaths++;
            if (cb != null) Of(cb).kills++;
            Log("EXPLODIU " + v.displayName + " por " + (by != null ? by.displayName : "-") + " (" + cause + ") em " +
                v.transform.position.ToString("F0") + (cb != null ? " v=" + (cb.Velocity.magnitude * 3.6f).ToString("F0") + "km/h" : ""));
        }

        private void OnRespawned(RaceParticipant p)
        {
            CarBoost c = BoostCombat.Instance.Of(p);
            if (c == null) return;
            Of(c).respawns++;
            Log("respawn " + p.displayName + " em " + p.transform.position.ToString("F0") + " grace=" + (Time.time < p.safetyGraceUntil));
        }

        private void FixedUpdate()
        {
            if (BoostCombat.Instance == null) return;
            foreach (CarBoost c in BoostCombat.Instance.Cars)
            {
                Stat s = Of(c);
                float gain = c.Meter - s.last;
                s.last = c.Meter;
                if (c.Active) s.boostTime += Time.fixedDeltaTime;
                s.topSpeed = Mathf.Max(s.topSpeed, c.Velocity.magnitude);
                if (gain <= 0f) continue;
                if (c.LastGain == CarBoost.Source.Drift) s.drift += gain;
                else if (c.LastGain == CarBoost.Source.NearMiss) s.miss += gain;
                else if (c.LastGain == CarBoost.Source.Draft) s.draft += gain;
            }
        }

        private void Update()
        {
            if (_sign == null || RaceDirector.Instance == null || RaceDirector.Instance.LocalPlayer == null) return;
            RaceParticipant p = RaceDirector.Instance.LocalPlayer;
            if (attack && RaceDirector.Instance.IsRacing) Attack(p);
            if (stageEvery > 0f && T > 5f && Time.time > _nextStage && Stage(20f) != null) _nextStage = Time.time + stageEvery;
            if (useSign && _sign.Ready && Vector3.Distance(p.transform.position, _sign.transform.position) < 11f)
            {
                Log("transformador acionado; carros: " + Positions());
                _signAt = Time.time;
                if (shots != "") StartCoroutine(Shoot("sinal"));
                _sign.Trigger(p);
            }
            if (_sign.Used && !_blocked && _sign.blockade.activeSelf)
            {
                _blocked = true;
                Log("barreira fechou +" + (Time.time - _signAt).ToString("F1") + "s; carros: " + Positions());
            }
            if (_sign.Down && !_down)
            {
                _down = true;
                if (shots != "") StartCoroutine(Shoot("queda"));
                Log("torre no chão, acertos=" + _sign.Hits + "; carros: " + Positions());
            }
        }

        /// <summary>Põe o jogador atrás do rival mais perto de uma reta, com o medidor cheio.</summary>
        public string Stage(float behind)
        {
            RaceDirector d = RaceDirector.Instance;
            RaceParticipant me = d.LocalPlayer;
            foreach (RaceParticipant p in d.Participants)
            {
                if (p == me || p.SpeedKmh < 150f || !BoostCombat.Instance.Of(p).CanBeHit) continue;
                Vector3 f = p.bodyRigidbody.linearVelocity.normalized;
                bool straight = true;
                for (int i = 2; i < 24; i += 3)
                    straight &= Vector3.Angle(d.track.GetActiveNode(p.NodeHint + i).forward, f) < 9f;
                if (!straight) continue;
                me.PlaceAt(p.bodyRigidbody.position - f * behind - Vector3.up, Quaternion.LookRotation(f));
                me.bodyRigidbody.linearVelocity = me.sphereRigidbody.linearVelocity = p.bodyRigidbody.linearVelocity;
                BoostCombat.Instance.Of(me).Gain(1f, CarBoost.Source.Draft);
                Log("palco: " + behind + " m atrás de " + p.displayName + " a " + p.SpeedKmh.ToString("F0") + " km/h");
                return p.displayName;
            }
            return null;
        }

        private static string Positions()
        {
            StringBuilder sb = new StringBuilder();
            foreach (RaceParticipant p in RaceDirector.Instance.Participants)
                sb.Append(p.displayName).Append(p.transform.position.ToString("F0")).Append(' ');
            return sb.ToString();
        }

        public void Summary()
        {
            StringBuilder sb = new StringBuilder("RESUMO\n");
            foreach (KeyValuePair<CarBoost, Stat> k in _stats)
            {
                Stat s = k.Value;
                RaceParticipant p = k.Key.Participant;
                sb.AppendFormat("{0} P{1} volta {2} melhor {3:F1}s | explodiu {4}, foi explodido {5}, respawns {6} | boost {7:F1}s topo {8:F0} km/h | drift {9:F2} raspão {10:F2} vácuo {11:F2}\n",
                    p.displayName, p.racePosition, p.lap, p.bestLapTime, s.kills, s.deaths, s.respawns, s.boostTime, s.topSpeed * 3.6f, s.drift, s.miss, s.draft);
            }
            Log(sb.ToString());
        }
    }
}
