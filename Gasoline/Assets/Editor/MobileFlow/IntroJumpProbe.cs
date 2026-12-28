using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Gasoline.Combat;
using Gasoline.Core;
using Gasoline.Track;
using Gasoline.UI;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Testes da abertura e do pulo, em Play. Intro() recarrega a cena, fotografa e mede cada corte.
    /// Jumps() liga o piloto automático e pula em intervalos, medindo cada pulo. O resultado fica em Report.
    /// </summary>
    public static class IntroJumpProbe
    {
        public static readonly StringBuilder Report = new StringBuilder();
        public static bool Running { get; private set; }

        private static string _folder, _tag, _phase;
        private static float[] _times;
        private static int _next, _batches, _shot;
        private static float _t0;

        public static void Intro(string scene, bool firstTime, string folder, params float[] photoTimes)
        {
            Stop();
            Report.Length = 0;
            string id = scene;
            TrackDefinition now = Object.FindFirstObjectByType<TrackDefinition>();
            _folder = folder; _tag = scene + (firstTime ? "_1a" : "_2a"); _times = photoTimes; _next = 0; _batches = 0; _shot = -1; _phase = "";
            if (firstTime && now != null) PlayerPrefs.DeleteKey("gasoline.introSeen." + now.trackId);
            SceneManager.LoadScene(id);
            _t0 = -1f;
            Running = true;
            EditorApplication.update += IntroTick;
        }

        private static void IntroTick()
        {
            if (!Application.isPlaying) { Stop(); return; }
            RaceDirector d = RaceDirector.Instance;
            if (d == null || d.Phase == RacePhase.Loading) return;
            if (_t0 < 0f) { if (Time.timeSinceLevelLoad > 1f) return; _t0 = Time.time; }
            float t = Time.time - _t0;
            MapIntro intro = Object.FindFirstObjectByType<MapIntro>();
            int shot = intro != null && intro.Playing ? intro.ShotIndex : 99;
            if (shot != _shot || d.Phase != _phase)
            {
                Report.AppendLine(t.ToString("0.00") + "s fase=" + d.Phase + " corte=" + shot + " (batches max do anterior " + _batches + ")");
                _shot = shot; _phase = d.Phase; _batches = 0;
            }
            _batches = Mathf.Max(_batches, UnityStats.batches);
            if (_next < _times.Length && t >= _times[_next])
            {
                ScreenCapture.CaptureScreenshot(Path.Combine(_folder, _tag + "_" + _next + ".png"));
                _next++;
            }
            if (d.IsRacing && t > 1f && _next >= _times.Length) Stop();
        }

        // ------------------------------------------------------------------

        private static float _every, _until, _nextJump, _startT, _speed, _maxH, _progress, _maxSide;
        private static int _resets, _count;
        private static bool _air;
        private static float _after;
        private static CarJump _jump;
        private static ScriptedInputProvider _input;

        public static void Jumps(float every, float seconds)
        {
            Stop();
            Report.Length = 0;
            Gasoline.Util.DemoAutopilot pilot = Object.FindFirstObjectByType<Gasoline.Util.DemoAutopilot>();
            if (pilot == null) { pilot = RaceDirector.Instance.gameObject.AddComponent<Gasoline.Util.DemoAutopilot>(); pilot.autopilotOnStart = true; }
            else pilot.SetActive(true);
            _every = every; _until = Time.time + seconds; _nextJump = Time.time + 1f; _jump = null; _count = 0; _resets = 0; _after = -1f; _air = false;
            RaceSignals.ParticipantRespawned += OnReset;
            Running = true;
            EditorApplication.update += JumpTick;
        }

        private static void OnReset(RaceParticipant p)
        {
            if (!p.IsLocalPlayer) return;
            _resets++;
            Report.AppendLine("   VOLTOU À PISTA t=" + Time.time.ToString("0.0") + " nó " + p.NodeHint + " y=" + p.transform.position.y.ToString("0.0"));
        }

        private static void JumpTick()
        {
            RaceDirector d = RaceDirector.Instance;
            if (!Application.isPlaying || d == null || Time.time > _until || d.Phase == RacePhase.Finished)
            {
                Report.AppendLine("FIM pulos=" + _count + " resets=" + _resets + " volta=" + (d != null && d.LocalPlayer != null ? d.LocalPlayer.lap : -1));
                Stop();
                return;
            }
            RaceParticipant p = d.LocalPlayer;
            if (!d.IsRacing || p == null) return;
            if (_jump == null || _input == null) { _jump = p.GetComponent<CarJump>(); _input = p.GetComponent<ScriptedInputProvider>(); if (_input == null) return; }
            TrackNode n = d.track.GetActiveNode(p.NodeHint);
            float speed = p.bodyRigidbody.linearVelocity.magnitude;
            _input.jump = false;
            if (Time.time >= _nextJump && !_jump.Jumping)
            {
                BoostCombat.Instance.Of(p).Gain(1f, CarBoost.Source.Energy);
                _input.jump = true;
                _nextJump = Time.time + 0.1f;
            }
            if (_jump.Jumping && !_air)
            {
                _air = true; _startT = Time.time; _speed = speed; _maxH = 0f; _maxSide = 0f; _count++;
                _nextJump = Time.time + _every;
            }
            if (_air)
            {
                _maxH = Mathf.Max(_maxH, _jump.Height);
                _maxSide = Mathf.Max(_maxSide, Mathf.Abs(Vector3.Dot(p.transform.position - n.position, n.Right)) - n.width * 0.5f);
                if (!_jump.Jumping)
                {
                    _air = false; _after = Time.time;
                    Report.AppendLine("nó " + p.NodeHint + " alt=" + _maxH.ToString("0.00") + " ar=" + (Time.time - _startT).ToString("0.00") + "s vel " +
                        _speed.ToString("0") + ">" + speed.ToString("0") + " borda=" + _maxSide.ToString("0.0") + " y=" + p.transform.position.y.ToString("0.0"));
                }
            }
        }

        // ------------------------------------------------------------------
        // Interrupções encenadas: alguém assume o carro no meio do pulo
        // ------------------------------------------------------------------

        private static readonly string[] Cases = { "nada", "ímã", "reset", "explosão", "rival embaixo", "ataque no chão", "ataque no pulo" };
        private static int _case;
        private static bool _acted;
        private static string _note;

        /// <summary>Precisa de um rival na corrida. O caso do ímã só roda em mapa com JunkMagnet.</summary>
        public static void Interrupt()
        {
            Stop();
            Report.Length = 0;
            _case = 0; _acted = false; _until = 0f; _note = "";
            Running = true;
            EditorApplication.update += InterruptTick;
        }

        private static object Call(object target, string method, params object[] args)
        {
            return target.GetType().GetMethod(method, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(target, args);
        }

        private static void InterruptTick()
        {
            RaceDirector d = RaceDirector.Instance;
            if (!Application.isPlaying || d == null || !d.IsRacing) { Report.AppendLine("FIM (corrida parou)"); Stop(); return; }
            RaceParticipant p = d.LocalPlayer, rival = d.Participants[0] == p ? d.Participants[1] : d.Participants[0];
            CarBoost boost = BoostCombat.Instance.Of(p);
            CarJump jump = boost.Jump;
            ScriptedInputProvider input = p.GetComponent<ScriptedInputProvider>();
            string name = Cases[_case];
            if (!_acted)
            {
                input.jump = false;
                if (boost.Exploded || boost.Protected || p.sphereRigidbody.isKinematic) return;
                Vector3 fwd = Vector3.ProjectOnPlane(p.transform.forward, Vector3.up).normalized, vel = p.bodyRigidbody.linearVelocity;
                if (name == "ataque no chão")
                {
                    if (jump.Jumping || !p.car.grounded() || vel.magnitude < 20f) return;
                    Attack(p, rival, fwd, vel, 0f);
                }
                else
                {
                    if (!jump.Jumping)
                    {
                        if (vel.magnitude < 20f) return;
                        boost.Gain(1f, CarBoost.Source.Energy);
                        input.jump = Time.frameCount % 4 < 2;   // aperta e solta até sair
                        return;
                    }
                    if (jump.Height < 1.5f) return;
                    if (name == "ímã")
                    {
                        Gasoline.Proposals.JunkMagnet m = Object.FindFirstObjectByType<Gasoline.Proposals.JunkMagnet>();
                        if (m != null) m.StartCoroutine((System.Collections.IEnumerator)Call(m, "Lift", p));
                        _note = "tem ímã=" + (m != null);
                    }
                    else if (name == "reset") _note = "aceitou=" + d.ResetToTrack(p);
                    else if (name == "explosão") _note = "explodiu=" + boost.Explode(null, "teste");
                    else if (name == "rival embaixo")
                    {
                        rival.PlaceAt(p.transform.position - Vector3.up * (jump.Height + 1.5f), p.transform.rotation);
                        rival.bodyRigidbody.linearVelocity = rival.sphereRigidbody.linearVelocity = new Vector3(vel.x, 0f, vel.z);
                    }
                    else if (name == "ataque no pulo") Attack(p, rival, fwd, vel, jump.Height);
                }
                _acted = true;
                _until = Time.time + 3.6f;
            }
            else if (Time.time > _until)
            {
                Report.AppendLine(name + ": " + _note + " | depois de 3,6 s: chão=" + p.car.grounded() + " vel=" + p.bodyRigidbody.linearVelocity.magnitude.ToString("0") +
                    " preso=" + p.sphereRigidbody.isKinematic + " ligado=" + p.car.enabled + " move=" + p.car.canMove + " pulando=" + jump.Jumping + " grav=" + p.car.gravity);
                _acted = false; _note = "";
                if (++_case >= Cases.Length) { Report.AppendLine("FIM"); Stop(); }
            }
        }

        private static void Attack(RaceParticipant p, RaceParticipant rival, Vector3 fwd, Vector3 vel, float height)
        {
            rival.PlaceAt(p.transform.position - fwd * 4f - Vector3.up * (height + 1f), Quaternion.LookRotation(fwd));
            rival.bodyRigidbody.linearVelocity = rival.sphereRigidbody.linearVelocity = fwd * (vel.magnitude + 12f);
            Physics.SyncTransforms();
            CarBoost attacker = BoostCombat.Instance.Of(rival);
            Call(attacker, "TryHit", 0.02f);
            _note = "altura=" + height.ToString("0.0") + " jogador explodiu=" + BoostCombat.Instance.Of(p).Exploded;
        }

        public static void Stop()
        {
            Running = false;
            EditorApplication.update -= InterruptTick;
            EditorApplication.update -= IntroTick;
            EditorApplication.update -= JumpTick;
            RaceSignals.ParticipantRespawned -= OnReset;
        }
    }
}
