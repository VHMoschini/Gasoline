using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using Gasoline.Core;
using Gasoline.Util;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Conferência de corrida automática (só no Editor, em play mode): amostra os carros, o salto,
    /// quem parou e o custo de desenho. Escreve um CSV e um resumo.
    /// </summary>
    public static class IslandProbe
    {
        private static readonly StringBuilder log = new StringBuilder();
        private static readonly Dictionary<RaceParticipant, float> air = new Dictionary<RaceParticipant, float>(), still = new Dictionary<RaceParticipant, float>(), high = new Dictionary<RaceParticipant, float>();
        private static readonly Dictionary<RaceParticipant, Vector3> prev = new Dictionary<RaceParticipant, Vector3>(), from = new Dictionary<RaceParticipant, Vector3>();
        private static int frames, sumDraw, maxDraw, sumTri, maxTri; private static float maxDrawAt, last, nextShot, lastTrail;
        private static readonly Dictionary<RaceParticipant, List<string>> trail = new Dictionary<RaceParticipant, List<string>>();
        private static float wakeAt = -1f;
        private static string dir; private static float shotEvery;

        public static void Begin(string folder, float timeScale, float shotInterval)
        {
            dir = folder; shotEvery = shotInterval; nextShot = 0f; last = -1f; lastTrail = -1f; frames = sumDraw = maxDraw = sumTri = maxTri = 0;
            log.Length = 0; air.Clear(); still.Clear(); high.Clear(); prev.Clear(); from.Clear();
            trail.Clear(); wakeAt = -1f;
            EditorApplication.update -= Tick; RaceSignals.TrackEventFired -= OnEvent;   // chamada repetida não duplica
            GameObject old = GameObject.Find("tmpAutopilot"); if (old != null) Object.DestroyImmediate(old);
            GameObject go = new GameObject("tmpAutopilot");
            go.AddComponent<DemoAutopilot>().autopilotOnStart = true;
            Time.timeScale = timeScale;
            RaceSignals.TrackEventFired += OnEvent;
            EditorApplication.update += Tick;
        }

        /// <summary>Últimos segundos de um carro: posição, velocidade, inclinação e carro mais próximo.</summary>
        private static void Dump(RaceParticipant p) { List<string> t; if (trail.TryGetValue(p, out t)) { log.AppendLine("   " + string.Join(" | ", t.ToArray())); t.Clear(); } }

        private static void Shot(string file, Vector3 from, Vector3 to)
        {
            GameObject g = new GameObject("tmpCam"); Camera c = g.AddComponent<Camera>(); c.farClipPlane = 900f; c.fieldOfView = 60f; g.transform.position = from; g.transform.LookAt(to);
            RenderTexture rt = new RenderTexture(1600, 900, 24); rt.antiAliasing = 4; c.targetTexture = rt; c.Render(); RenderTexture.active = rt;
            Texture2D t = new Texture2D(1600, 900, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); RenderTexture.active = null;
            File.WriteAllBytes(dir + "/" + file, t.EncodeToJPG(90)); Object.DestroyImmediate(g); Object.DestroyImmediate(rt); Object.DestroyImmediate(t);
        }

        private static void OnEvent(string id, string msg) { if (id == "volcano_strike") wakeAt = RaceDirector.Instance.RaceTime + 1.6f; log.AppendLine("EVENTO " + id + " t=" + (RaceDirector.Instance != null ? RaceDirector.Instance.RaceTime : 0f).ToString("F1")); }

        private static float S(RaceParticipant p) { return p.NodeHint * 6f; }

        private static void Tick()
        {
            if (!Application.isPlaying) { EditorApplication.update -= Tick; RaceSignals.TrackEventFired -= OnEvent; return; }
            RaceDirector d = RaceDirector.Instance;
            if (d == null || d.RaceTime == last) return;
            float dt = last < 0f ? 0f : d.RaceTime - last; last = d.RaceTime;
            if (d.IsRacing)
            {
                frames++; int dr = UnityStats.drawCalls, tr = UnityStats.triangles;
                sumDraw += dr; sumTri += tr / 1000; if (dr > maxDraw) { maxDraw = dr; maxDrawAt = last; } if (tr / 1000 > maxTri) maxTri = tr / 1000;
            }
            if (wakeAt > 0f && last > wakeAt)
            {
                wakeAt = -1f; Shot("eruption_far.jpg", new Vector3(250f, 34f, 190f), new Vector3(170f, 42f, 319f));
                Shot("eruption_air.jpg", new Vector3(20f, 120f, 60f), new Vector3(140f, 40f, 300f));
            }
            foreach (RaceParticipant p in d.Participants)
            {
                if (p == null || p.car == null) continue;
                List<string> tr2; if (!trail.TryGetValue(p, out tr2)) trail[p] = tr2 = new List<string>();
                if (tr2.Count == 0 || last - lastTrail >= 0.24f)
                {
                    float near = 99f; foreach (RaceParticipant o2 in d.Participants) if (o2 != p && o2.car != null) near = Mathf.Min(near, Vector3.Distance(o2.car.transform.position, p.car.transform.position));
                    tr2.Add(last.ToString("F1") + " " + p.car.transform.position.ToString("F1") + " " + p.SpeedKmh.ToString("F0") + "km/h up" + p.car.transform.up.y.ToString("F1") + " y" + p.car.transform.eulerAngles.y.ToString("F0") + " perto" + near.ToString("F0"));
                    if (tr2.Count > 16) tr2.RemoveAt(0);
                }
                Vector3 q = p.car.transform.position; Vector3 o; if (!prev.TryGetValue(p, out o)) o = q;
                prev[p] = q;
                if (!d.IsRacing || p.finished) continue;
                if ((q - o).magnitude > 12f * Mathf.Max(1f, dt * 8f)) log.AppendLine("SALTOU-POSICAO " + p.displayName + " t=" + last.ToString("F1") + " de " + o.ToString("F0") + " para " + q.ToString("F0"));
                if ((q - o).magnitude > 12f * Mathf.Max(1f, dt * 8f)) Dump(p);
                float a; air.TryGetValue(p, out a);
                if (!p.car.grounded()) { if (a == 0f) from[p] = q; air[p] = a + dt; float h; high.TryGetValue(p, out h); high[p] = Mathf.Max(h, q.y); }
                else { if (a > 0.3f) log.AppendLine("VOO " + p.displayName + " v" + p.lap + " t=" + last.ToString("F1") + " " + a.ToString("F2") + "s " + Vector3.Distance(from[p], q).ToString("F0") + "m topo " + high[p].ToString("F1") + " em " + q.ToString("F0")); air[p] = 0f; high[p] = -99f; }
                float st; still.TryGetValue(p, out st);
                if (p.SpeedKmh < 12f && last > 4f) { still[p] = st + dt; } else { if (st > 1f) { log.AppendLine("PAROU " + p.displayName + " v" + p.lap + " t=" + last.ToString("F1") + " por " + st.ToString("F1") + "s em " + q.ToString("F0")); Dump(p); } still[p] = 0f; }
            }
            if (last - lastTrail >= 0.24f) lastTrail = last;
            if (shotEvery > 0f && last >= nextShot && d.IsRacing) { nextShot = last + shotEvery; ScreenCapture.CaptureScreenshot(dir + "/play_" + Mathf.RoundToInt(last).ToString("000") + ".png"); }
        }

        public static string Report()
        {
            StringBuilder b = new StringBuilder();
            RaceDirector d = RaceDirector.Instance;
            b.AppendLine("fase " + d.Phase + " t=" + d.RaceTime.ToString("F1") + " qualidade " + QualitySettings.names[QualitySettings.GetQualityLevel()] + " draws media " + (frames > 0 ? sumDraw / frames : 0) + " pico " + maxDraw + " (t=" + maxDrawAt.ToString("F0") + ") tris k media " + (frames > 0 ? sumTri / frames : 0) + " pico " + maxTri);
            foreach (RaceParticipant p in d.Participants)
            {
                b.Append(p.racePosition + " " + p.displayName + (p.IsLocalPlayer ? "*" : "") + " volta " + p.lap + " fim " + p.finished + " total " + p.totalTime.ToString("F1") + " voltas");
                foreach (float t in p.lapTimes) b.Append(" " + t.ToString("F1"));
                b.AppendLine(" pos " + p.car.transform.position.ToString("F0"));
            }
            b.Append(log);
            return b.ToString();
        }
    }
}
