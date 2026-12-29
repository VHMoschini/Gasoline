using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using Gasoline.AI;
using Gasoline.Combat;
using Gasoline.Core;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Mede, em Play e com a corrida rodando, o pulo por cima de um rival e o turbo no ar.
    /// Todos os casos saem do mesmo lugar: o ponto é a maior reta da pista.
    /// </summary>
    public static class AirProbe
    {
        public static readonly StringBuilder Report = new StringBuilder();
        public static bool Done;

        public struct Case { public float speed, rival, gap; public bool boost; public int level; }

        /// <summary>Cada caso: velocidade do jogador, do rival, distância (m), turbo (0/1) e opção de altura (1 a 3).</summary>
        public static void Run(string photo, params float[] n)
        {
            Report.Length = 0;
            Done = false;
            Case[] cases = new Case[n.Length / 5];
            for (int i = 0; i < cases.Length; i++)
                cases[i] = new Case { speed = n[i * 5], rival = n[i * 5 + 1], gap = n[i * 5 + 2], boost = n[i * 5 + 3] > 0f, level = (int)n[i * 5 + 4] };
            RaceDirector.Instance.StartCoroutine(Steps(cases, photo));
        }

        private static void Park(RaceParticipant p)
        {
            AIDriver ai = p.GetComponent<AIDriver>();
            if (ai != null) ai.enabled = false;
            ScriptedInputProvider s = p.GetComponent<ScriptedInputProvider>();
            if (s != null) s.Reset();
        }

        private static void Push(RaceParticipant p, Vector3 v)
        {
            v.y = p.sphereRigidbody.linearVelocity.y;
            p.sphereRigidbody.linearVelocity = p.bodyRigidbody.linearVelocity = v;
        }

        /// <summary>O ponto do traçado com os 130 m seguintes mais retos e planos.</summary>
        private static Gasoline.Track.TrackNode Straight(Gasoline.Track.TrackDefinition track)
        {
            Gasoline.Track.TrackNode best = track.GetActiveNode(0);
            float least = float.MaxValue;
            for (int i = 0; i < track.ActiveNodeCount; i++)
            {
                Gasoline.Track.TrackNode a = track.GetActiveNode(i);
                float worst = 0f, done = 0f;
                for (int k = i + 1; done < 130f && k < i + track.ActiveNodeCount; k++)
                {
                    Gasoline.Track.TrackNode b = track.GetActiveNode(k);
                    done += Vector3.Distance(b.position, track.GetActiveNode(k - 1).position);
                    Vector3 to = b.position - a.position;
                    worst = Mathf.Max(worst, Vector3.Cross(a.forward, to).magnitude);
                }
                if (worst < least) { least = worst; best = a; }
            }
            Report.AppendLine("impulso " + GameSettings.JumpPush + ", reta em " + best.position + ", desvio " + least.ToString("0.0") + " m");
            return best;
        }

        private static IEnumerator Steps(Case[] cases, string photo)
        {
            RaceDirector d = RaceDirector.Instance;
            RaceParticipant p = d.LocalPlayer, rival = null;
            int saved = GameSettings.JumpPower;
            Gasoline.Track.TrackNode from = Straight(d.track);
            Vector3 start = from.position;
            Vector3 fwd = Vector3.ProjectOnPlane(from.forward, Vector3.up).normalized;
            Quaternion rot = Quaternion.LookRotation(fwd);
            foreach (RaceParticipant o in d.Participants)
            {
                Park(o);
                if (o == p) continue;
                if (rival == null) rival = o;
                else { o.PlaceAt(start - fwd * (40f + 12f * o.gridSlot), rot); o.safetyGraceUntil = Time.time + 999f; }
            }
            ScriptedInputProvider input = p.GetComponent<ScriptedInputProvider>();
            if (input == null) input = p.gameObject.AddComponent<ScriptedInputProvider>();
            MonoBehaviour before = p.car.inputProvider;
            p.car.inputProvider = input;
            CarBoost boost = BoostCombat.Instance.Of(p);
            WaitForFixedUpdate step = new WaitForFixedUpdate();

            for (int i = 0; i < cases.Length; i++)
            {
                Case c = cases[i];
                GameSettings.JumpPower = c.level;
                input.Reset();
                p.safetyGraceUntil = rival.safetyGraceUntil = Time.time + 999f;
                rival.PlaceAt(start + fwd * c.gap, rot);
                p.PlaceAt(start, rot);
                for (float t = 0f; t < 1.7f; t += Time.fixedDeltaTime) yield return step;   // assenta e passa a espera do pulo
                float y0 = p.transform.position.y;
                Push(p, fwd * c.speed);
                Push(rival, fwd * c.rival);
                boost.Gain(1f, CarBoost.Source.Energy);
                input.vertical = 1f;
                input.boost = c.boost;
                yield return step;
                input.jump = true;

                float top = 0f, over = -99f, slow = 999f, air = 0f, landAlong = 0f;
                bool flew = false, landed = false;
                string trace = "";
                int next = 0;
                for (float t = 0f; t < 2.6f; t += Time.fixedDeltaTime)
                {
                    yield return step;
                    if (t > 0.1f) input.jump = false;
                    Vector3 r = rival.transform.position - p.transform.position;
                    float along = Vector3.Dot(r, fwd);
                    if (!landed && c.rival > 0f && along > 0f) Push(rival, fwd * c.rival);
                    top = Mathf.Max(top, p.transform.position.y - y0);
                    if (Mathf.Abs(along) < 3.8f) over = over < -90f ? -r.y : Mathf.Min(over, -r.y);
                    if (t >= next * 0.2f && next < 13) { next++; trace += " " + Vector3.Dot(p.bodyRigidbody.linearVelocity, fwd).ToString("0") + "/" + (p.transform.position.y - y0).ToString("0.0") + (r.magnitude < 7f ? "[rival " + along.ToString("0.0") + "/" + r.y.ToString("0.0") + "]" : ""); }
                    slow = Mathf.Min(slow, Vector3.Dot(p.bodyRigidbody.linearVelocity, fwd));
                    if (boost.Jump.Jumping) { flew = true; air += Time.fixedDeltaTime; }
                    else if (flew && !landed) { landed = true; landAlong = along; }
                    if (photo != null && i == 0 && Mathf.Abs(t - 0.3f) < Time.fixedDeltaTime * 0.5f)
                        ScreenCapture.CaptureScreenshot(Path.Combine(photo, "pulo_sobre_rival.png"));
                }
                float left = Vector3.Dot(rival.transform.position - p.transform.position, fwd);
                Report.AppendLine(c.speed + " m/s sobre " + c.rival + " a " + c.gap + " m turbo=" + c.boost + " altura=" + c.level +
                    " | subiu " + top.ToString("0.0") + " ar " + air.ToString("0.00") + "s folga " + over.ToString("0.0") +
                    " vel min " + slow.ToString("0") + " fim " + p.bodyRigidbody.linearVelocity.magnitude.ToString("0") +
                    " passou=" + (left < 0f) + " andou " + Vector3.Dot(p.transform.position - start, fwd).ToString("0") + " explodiu rival=" + BoostCombat.Instance.Of(rival).Exploded +
                    "\n    vel/altura a cada 0,2 s:" + trace);
                p.sphereRigidbody.linearVelocity = p.bodyRigidbody.linearVelocity = Vector3.zero;
            }
            GameSettings.JumpPower = saved;
            input.Reset();
            p.car.inputProvider = before;
            Done = true;
        }
    }
}
