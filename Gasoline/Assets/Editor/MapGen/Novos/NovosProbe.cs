using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Gasoline.Core;
using Gasoline.Kaiju;
using Gasoline.Proposals;
using Gasoline.Track;
using Object = UnityEngine.Object;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Corrida inteira com os bots em cada cena, sem janela: voltas, reposicionamentos (onde), atalhos usados e
    /// encontrões dos eventos. Sem -quit: Unity -batchmode -nographics -projectPath . -executeMethod
    /// Gasoline.EditorTools.NovosProbe.Batch -scene Assets/a.unity,Assets/b.unity [-film pasta, tirando o -nographics]
    /// </summary>
    [InitializeOnLoad]
    public static class NovosProbe
    {
        private const string Key = "gasoline.novosProbe";

        static NovosProbe()
        {
            if (!Application.isBatchMode || !SessionState.GetBool(Key, false)) return;
            EditorApplication.playModeStateChanged += s =>
            {
                if (s == PlayModeStateChange.EnteredEditMode) Next();
                if (s == PlayModeStateChange.EnteredPlayMode) RaceDirector.Instance.StartCoroutine(Run());
            };
        }

        public static void Batch() { SessionState.SetBool(Key, true); Next(); }

        private static void Next()
        {
            string[] a = Environment.GetCommandLineArgs();
            string[] scenes = a[Array.IndexOf(a, "-scene") + 1].Split(',');
            int at = SessionState.GetInt(Key + ".at", 0);
            if (at >= scenes.Length) { EditorApplication.Exit(0); return; }
            SessionState.SetInt(Key + ".at", at + 1);
            EditorSceneManager.OpenScene(scenes[at]);
            EditorApplication.EnterPlaymode();
        }

        /// <summary>De onde olhar o grande acontecimento de cada mapa.</summary>
        private static readonly Dictionary<string, Vector3[]> Stage = new Dictionary<string, Vector3[]>
        {
            { "saopaulo", new[] { new Vector3(38f, 15f, 171f), new Vector3(-90f, 1f, 192f) } },
            { "riviera", new[] { new Vector3(-75f, 26f, -75f), new Vector3(5f, 6f, -10f) } },
            { "atlantida", new[] { new Vector3(45f, 32f, 215f), new Vector3(-15f, 24f, 145f) } },
            { "lua", new[] { new Vector3(-30f, 62f, -95f), new Vector3(-112f, 5f, 30f) } },
            { "pinball", new[] { new Vector3(0f, 95f, -230f), new Vector3(0f, 25f, 60f) } },
        };

        private static void SnapStage(string id, string path)
        {
            Camera c = Camera.main; if (c == null) return;
            Vector3 p = c.transform.position; Quaternion q = c.transform.rotation;
            c.transform.position = Stage[id][0]; c.transform.rotation = Quaternion.LookRotation(Stage[id][1] - Stage[id][0]);
            Snap(path); c.transform.position = p; c.transform.rotation = q;
        }

        /// <summary>Foto da câmera do jogo (com -film pasta e sem -nographics).</summary>
        private static void Snap(string path)
        {
            Camera c = Camera.main; if (c == null) return;
            RenderTexture rt = RenderTexture.GetTemporary(960, 540, 24), was = c.targetTexture; Texture2D t = new Texture2D(960, 540, TextureFormat.RGB24, false);
            c.targetTexture = rt; c.Render(); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); RenderTexture.active = null; c.targetTexture = was;
            System.IO.File.WriteAllBytes(path, t.EncodeToJPG(85)); RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t);
        }

        private static ToonJump _jump; private static WarningSign _sign; private static AnimalCrossing _zoo; private static float _next, _signAt = -9f; private static int _seen, _jumps, _signs, _geysers; private static Geyser _geyser;

        /// <summary>Leva o jogador de teste até a rampa do salto e até o bicho mais perto.</summary>
        private static void Steer(RaceParticipant me, ref Vector3 goal)
        {
            Vector3 q = me.transform.position;
            if (_jump != null && _jump.gameObject.activeInHierarchy)
            {
                Vector3 l = _jump.transform.InverseTransformPoint(q);
                if (l.z < 0f && l.z > -122f && Mathf.Abs(l.x) < 16f) goal = _jump.transform.TransformPoint(new Vector3(0f, 0f, l.z + 24f));
            }
            TreasureChest box = Object.FindFirstObjectByType<TreasureChest>();
            if (box != null) foreach (Transform o in box.chests) { Vector3 to = o.position - q; if (to.magnitude < 40f && Vector3.Dot(to.normalized, me.transform.forward) > 0.75f) { goal = o.position; return; } }
            if (_zoo == null || _signs > 0) return;
            if (Vector3.Distance(q, _zoo.transform.position) < 34f && Vector3.Dot(_zoo.transform.position - q, me.transform.forward) > 0f)   // põe a fila no meio da pista na hora certa
            {
                System.Reflection.BindingFlags any = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                typeof(AnimalCrossing).GetField("_head", any).SetValue(_zoo, 6f); typeof(AnimalCrossing).GetField("_rest", any).SetValue(_zoo, 0f);
            }
            foreach (AnimalCrossing.Beast b in _zoo.animals) { Vector3 to = b.body.position - q; if (to.magnitude < 45f && Vector3.Dot(to.normalized, me.transform.forward) > 0.7f) { goal = b.body.position; break; } }
        }

        /// <summary>Fotos dos momentos curtos: o salto (câmera do jogo e de lado) e a placa na tela.</summary>
        private static void Moments(RaceParticipant me, string[] args, int film)
        {
            if (_jump == null) _jump = Object.FindFirstObjectByType<ToonJump>(FindObjectsInactive.Include);
            if (_zoo == null) { _zoo = Object.FindFirstObjectByType<AnimalCrossing>(); if (_zoo != null) _sign = _zoo.GetComponent<WarningSign>(); }
            if (film < 0 || me == null) return;
            if (_sign != null && _sign.Shown > _seen) { _seen = _sign.Shown; _signAt = Time.time; }
            string dir = args[film + 1] + "/";
            if (Time.time > _nextNew) New(me, dir);
            if (_geyser == null) _geyser = Object.FindFirstObjectByType<Geyser>();
            if (_geyser != null && _geysers < 9 && Time.time > _next && Time.timeSinceLevelLoad > 8f)
            {
                float t = Mathf.Repeat(Time.time + _geyser.phase, _geyser.every);
                if (t < 4f)
                {
                    _next = Time.time + 0.42f; Camera c = Camera.main; Vector3 p = c.transform.position; Quaternion q = c.transform.rotation; Vector3 at = _geyser.transform.position;
                    c.transform.position = at + new Vector3(16f, 7f, 16f); c.transform.LookAt(at + Vector3.up * 2.5f); Snap(dir + "geiser_" + (_geysers++) + "_" + t.ToString("0.0") + ".jpg"); c.transform.SetPositionAndRotation(p, q);
                }
            }
            if (_jump != null && _jumps < 24 && Time.time > _next && me.transform.position.x > _jump.transform.position.x - 46f && _jump.gameObject.activeInHierarchy && (_jump.Flying(me) || Mathf.Abs(_jump.transform.InverseTransformPoint(me.transform.position).x) < 6f) && Vector3.Distance(me.transform.position, _jump.transform.position) < 95f)
            {
                _next = Time.time + 0.2f; Snap(dir + "salto_" + _jumps.ToString("00") + "a.jpg");
                Camera c = Camera.main; Vector3 p = c.transform.position; Quaternion q = c.transform.rotation; Vector3 at = me.transform.position;
                c.transform.position = at + new Vector3(2f, 1.5f, -11f); c.transform.LookAt(at + Vector3.up * 0.4f); Snap(dir + "salto_" + _jumps.ToString("00") + "b.jpg"); c.transform.SetPositionAndRotation(p, q); _jumps++;
            }
            if (_sign != null && Time.time - _signAt < 2.2f && _signs < 8 && Time.time > _next)
            {
                _next = Time.time + 0.25f; Canvas s = _sign.GetComponentInChildren<Canvas>(); if (s == null) return;
                s.renderMode = RenderMode.ScreenSpaceCamera; s.worldCamera = Camera.main; s.planeDistance = 1f; Canvas.ForceUpdateCanvases(); Snap(dir + "placa_" + (_signs++) + ".jpg"); s.renderMode = RenderMode.ScreenSpaceOverlay;
            }
        }

        private static int _extraSeen; private static float _extraNear = 999f, _nextNew; private static readonly Dictionary<string, int> _taken = new Dictionary<string, int>();

        private static void Look(string dir, string name, int max, Vector3 at, Vector3 from)
        {
            int n; _taken.TryGetValue(name, out n); if (n >= max) return; _taken[name] = n + 1; _nextNew = Time.time + 0.45f;
            Snap(dir + name + "_" + n.ToString("00") + "a.jpg"); Camera c = Camera.main; Vector3 p = c.transform.position; Quaternion q = c.transform.rotation;
            c.transform.position = at + from; c.transform.LookAt(at + Vector3.up * 1.5f); Snap(dir + name + "_" + n.ToString("00") + "b.jpg"); c.transform.SetPositionAndRotation(p, q);
        }

        /// <summary>Avisos de tentáculo, cometa e bola, placas girando e baús: câmera do jogo e de perto.</summary>
        private static void New(RaceParticipant me, string dir)
        {
            Vector3 q = me.transform.position, f = me.transform.forward;
            OctopusBoss boss = Object.FindFirstObjectByType<OctopusBoss>();
            if (boss != null) foreach (OctopusBoss.Arm a in boss.arms) if (a.mark != null && a.mark.gameObject.activeSelf && Vector3.Distance(q, a.mark.position) < 80f && Vector3.Dot(a.mark.position - q, f) > 0f) Look(dir, "tentaculo", 9, a.mark.position, a.mark.right * 20f + Vector3.up * 11f - a.mark.forward * 6f);
            MeteorShower m = Object.FindFirstObjectByType<MeteorShower>();
            if (m != null) for (int i = 0; i < m.marks.Length; i++) if (m.marks[i].gameObject.activeSelf || m.waves[i].gameObject.activeSelf) { Look(dir, "cometa", 14, m.marks[i].position, -m.marks[i].forward * 24f + Vector3.up * 9f + m.marks[i].right * 12f); if (m.rocks[i].gameObject.activeSelf && Vector3.Distance(m.rocks[i].position, m.marks[i].position) < 120f) Look(dir, "rocha", 3, m.rocks[i].position, Vector3.Cross(Vector3.up, m.rocks[i].forward).normalized * 26f); break; }
            SteelBalls b = Object.FindFirstObjectByType<SteelBalls>();
            if (b != null) { if (b.Warning) Look(dir, "bola", 12, b.mark.position, -b.mark.right * 28f + Vector3.up * 12f); else if (Time.timeSinceLevelLoad > 14f) Look(dir, "solta", 5, b.balls[0].position, new Vector3(9f, 5f, -12f)); }
            SpinnerPlates s = Object.FindFirstObjectByType<SpinnerPlates>();
            if (s != null) for (int i = 1; i < 9; i += 3) if ((s.plates[i].position - q).magnitude < 26f) Look(dir, "placas", 6, s.plates[i].position, -f * 17f + Vector3.up * 1.5f);
            TreasureChest t = Object.FindFirstObjectByType<TreasureChest>();
            if (t != null) for (int i = 0; i < t.chests.Length; i++) if ((t.chests[i].position - q).magnitude < 14f) Look(dir, "bau", 6, t.chests[i].position, t.chests[i].forward * 6f + Vector3.up * 3f);
        }

        private static void Slab()   // corte da subida do túnel: altura e o que trava uma esfera
        {
            Vector3[] q = NovosTrackData.SaoPauloTunel; StringBuilder b = new StringBuilder("[Slab]\n");
            for (int i = 20; i < 31; i++) for (int e = 0; e < 4; e++)
            {
                Vector3 f = (q[i + 1] - q[i]), at = q[i] + f * (e / 4f); f.y = 0f; f.Normalize(); Vector3 r = Vector3.Cross(Vector3.up, f); b.Append(i + "." + e + " ref" + at.y.ToString("0.0") + ":");
                for (int l = -8; l <= 8; l += 2) { RaycastHit h; Vector3 o = at + r * l; b.Append(Physics.Raycast(o + Vector3.up * 5f, Vector3.down, out h, 12f, ~0, QueryTriggerInteraction.Ignore) ? " " + h.point.y.ToString("0.00") + (h.collider.name.StartsWith("Surface") ? "" : h.collider.name) : " --"); if (Physics.SphereCast(o + Vector3.up * 1.6f - f, 0.6f, f + Vector3.up * 0.2f, out h, 3f, ~0, QueryTriggerInteraction.Ignore) && h.normal.y < 0.7f) b.Append("!" + h.collider.name + h.normal.ToString("F1")); }
                b.Append("\n");
            }
            Debug.Log(b.ToString());
        }

        private static IEnumerator Run()
        {
            Time.captureFramerate = 60;
            Dictionary<Transform, Vector3> movers = new Dictionary<Transform, Vector3>();
            foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) movers[r.transform] = r.transform.position;
            StringBuilder log = new StringBuilder();
            RaceDirector d = RaceDirector.Instance;
            for (int i = 0; i < 60; i++) yield return null;
            d.HoldIntro(false);
            for (int i = 0; i < 900 && !d.IsRacing; i++) { if (i == 60) d.StartRace(); yield return null; }
            RaceParticipant me = d.LocalPlayer;
            ScriptedInputProvider pad = null;
            if (me != null) { pad = me.gameObject.AddComponent<ScriptedInputProvider>(); me.car.inputProvider = pad; me.SetInputProvider(pad); }
            Dictionary<string, int> resets = new Dictionary<string, int>();
            int total = 0;
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-slab") >= 0) Slab();
            _nextNew = 0f; _taken.Clear();
            Dictionary<RaceParticipant, Queue<string>> trail = new Dictionary<RaceParticipant, Queue<string>>(); StringBuilder why = new StringBuilder();
            RaceSignals.ParticipantExploded += (w, by, cause) => why.AppendLine("    explodiu " + w.displayName + " por " + cause + " em " + w.transform.position.ToString("F0"));
            RaceSignals.ParticipantRespawned += w =>
            {
                if (trail.TryGetValue(w, out Queue<string> last)) why.AppendLine("    t=" + Time.timeSinceLevelLoad.ToString("0") + " rota " + (GameObject.Find("GateLook_iate") != null ? "fechada" : "aberta") + " antes de voltar, " + w.displayName + ": " + string.Join(" | ", last));
                total++;
                string k = (w == me ? "jogador" : "bot") + " nó " + w.NodeHint / 5 * 5;
                resets[k] = resets.TryGetValue(k, out int n) ? n + 1 : 1;
            };
            float begin = Time.time, fast = 0f, real = Time.realtimeSinceStartup;
            Dictionary<RaceParticipant, float> air = new Dictionary<RaceParticipant, float>();
            string where = "";
            float longest = 0f, alt = 0f, frames = 0f;
            string[] args = Environment.GetCommandLineArgs(); int film = Array.IndexOf(args, "-film"), shot = 0, rams = 0;
            GrandEvent big = Object.FindFirstObjectByType<GrandEvent>(); int act = 0;
            Dictionary<string, float> slow = new Dictionary<string, float>();
            HashSet<string> used = new HashSet<string>();
            while (d.IsRacing && Time.time - begin < 230f && Time.realtimeSinceStartup - real < (film >= 0 ? 240f : 100f))
            {
                bool all = true;
                foreach (RaceParticipant p in d.Participants)
                {
                    if (!p.finished) all = false;
                    if (Time.frameCount % 20 == 0) { if (!trail.TryGetValue(p, out Queue<string> q0)) trail[p] = q0 = new Queue<string>(); q0.Enqueue(p.transform.position.ToString("F0") + " " + p.SpeedKmh.ToString("0"));
                        if (p.SpeedKmh < 6f && Time.timeSinceLevelLoad > 12f && !p.finished)   // parado: em quê?
                        {
                            string near = p.displayName + " parado em " + p.transform.position.ToString("F1") + " virado " + p.transform.forward.ToString("F2") + ":"; foreach (Collider o in Physics.OverlapSphere(p.transform.position + Vector3.up * 0.5f, 2.6f)) if (o.attachedRigidbody != p.sphereRigidbody && o.attachedRigidbody != p.bodyRigidbody) near += " " + o.name + (o.isTrigger ? "(t)" : "") + (o.transform.parent != null ? "<" + o.transform.parent.name : "");
                            why.AppendLine("    " + near);
                        } if (q0.Count > 12) q0.Dequeue(); }
                    fast = Mathf.Max(fast, p.SpeedKmh);
                    float t = 0f; air.TryGetValue(p, out t);
                    air[p] = p.car.grounded() ? 0f : t + Time.deltaTime;
                    if (air[p] > longest + 0.5f || (air[p] > longest && longest > 0.5f)) { longest = air[p]; where = p.displayName + " nó " + p.NodeHint + " pos " + p.transform.position.ToString("F0") + " " + p.SpeedKmh.ToString("0") + " km/h, corrida " + d.RaceTime.ToString("0") + " s, terminou " + p.finished; }
                    frames++;
                    if (!p.finished && p.SpeedKmh < 12f && Time.time - begin > 6f) { string k = "nó " + p.NodeHint / 3 * 3; float q; slow.TryGetValue(k, out q); slow[k] = q + Time.deltaTime; }
                    if (d.track.branches.Count > 0 && d.track.IsOnAlternate(p.transform.position)) { alt++; used.Add(p.displayName); }
                }
                if (all) break;
                if (film >= 0 && frames > 0f && Time.time - begin > shot * 4f && shot < 50) Snap(args[film + 1] + "/" + d.track.trackId + "_" + (shot++).ToString("00") + ".jpg");
                if (film >= 0 && big != null && big.Started && big.Clock > act * 1.3f && act < 17) { SnapStage(d.track.trackId, args[film + 1] + "/ev_" + d.track.trackId + "_" + act + ".jpg"); Snap(args[film + 1] + "/eg_" + d.track.trackId + "_" + act + ".jpg"); act++; }
                Moments(me, args, film);
                SteelBalls loose = Object.FindFirstObjectByType<SteelBalls>();
                if (loose != null) for (int i = loose.extraFrom; i < loose.balls.Length; i++) if (loose.balls[i].gameObject.activeSelf)
                {
                    Vector3 q = loose.balls[i].position; _extraSeen++;
                    for (int n = 0; n < d.track.ActiveNodeCount; n++) { Vector3 a = d.track.GetActiveNode(n).position, b = d.track.GetActiveNode((n + 1) % d.track.ActiveNodeCount).position - a; a.y = b.y = 0f; Vector3 o = new Vector3(q.x, 0f, q.z) - a; _extraNear = Mathf.Min(_extraNear, (o - b * Mathf.Clamp01(Vector3.Dot(o, b) / Mathf.Max(0.01f, b.sqrMagnitude))).magnitude); }
                }
                if (pad != null)
                {
                    Vector3 goal = d.track.GetActiveNode(me.NodeHint + 4).position;
                    if (Array.IndexOf(args, "-ram") >= 0)   // mira no que boia: prova a batida
                        foreach (Torrent w in Object.FindObjectsByType<Torrent>(FindObjectsSortMode.None)) foreach (Transform o in w.floats)
                        {
                            Vector3 to = o.position - me.transform.position;
                            if (!o.gameObject.activeSelf || to.magnitude > 45f || Vector3.Dot(to.normalized, me.transform.forward) < 0.75f) continue;
                            goal = o.position; if (film >= 0 && to.magnitude < 12f && rams < 24 && Time.frameCount % 5 == 0) Snap(args[film + 1] + "/ram_" + d.track.trackId + "_" + (rams++).ToString("00") + ".jpg"); break;
                        }
                    if (Array.IndexOf(args, "-moments") >= 0) Steer(me, ref goal);
                    Vector3 aim = goal - me.transform.position, l = Quaternion.Inverse(me.bodyRigidbody.rotation) * aim;
                    pad.Set(Mathf.Atan2(l.x, l.z) * Mathf.Rad2Deg / 18f, me.SpeedKmh > 140f ? 0.4f : 1f, 0f);
                }
                yield return null;
            }
            log.AppendLine(d.track.trackId + ": " + (Time.time - begin).ToString("0") + " s de corrida em " + (Time.realtimeSinceStartup - real).ToString("0") + " s reais, máxima " + fast.ToString("0") + " km/h, maior tempo no ar " + longest.ToString("0.0") + " s (" + where + "), gravidade do carro " + (me != null ? me.car.gravity.ToString("0.0") : "?"));
            foreach (RaceParticipant p in d.Participants)
                log.AppendLine("  " + p.displayName + (p == me ? " (jogador)" : "") + ": volta " + p.lap + ", terminou " + p.finished + ", melhor " + (p.bestLapTime < 9999f ? p.bestLapTime.ToString("0.0") : "-") + ", total " + p.totalTime.ToString("0") + (p.finished ? "" : ", checkpoints " + p.checkpointsThisLap + ", último " + p.lastCheckpointOrder));
            log.AppendLine("  reposicionamentos " + total + ", tempo em atalho " + (100f * alt / Mathf.Max(1f, frames)).ToString("0") + "% por " + used.Count + " carros");
            foreach (KeyValuePair<string, int> e in resets) log.AppendLine("    " + e.Key + ": " + e.Value);
            log.Append(why);
            string still = ""; float sum = 0f; foreach (KeyValuePair<string, float> e in slow) { sum += e.Value; if (e.Value > 1.5f) still += " " + e.Key + "=" + e.Value.ToString("0") + "s"; }
            log.AppendLine("  parados " + sum.ToString("0") + " s:" + still);
            foreach (MonoBehaviour m in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                System.Reflection.PropertyInfo h = m.GetType().GetProperty("Hits");
                if (h != null && m.GetType().Namespace == "Gasoline.Proposals") log.AppendLine("  " + m.GetType().Name + " " + m.name + ": " + h.GetValue(m) + " encontrões");
            }
            SteelBalls sb = Object.FindFirstObjectByType<SteelBalls>(); if (sb != null) log.AppendLine("  bola: " + sb.Bounces + " quiques, " + sb.Crossings + " travessias; extras: " + _extraSeen + " quadros em jogo, a menor distância até o eixo da pista foi " + _extraNear.ToString("0.0") + " m (borda em " + sb.edge.ToString("0.0") + ", raio " + sb.radius.ToString("0.0") + ")"); SpinnerPlates sp = Object.FindFirstObjectByType<SpinnerPlates>(); if (sp != null) log.AppendLine("  placas giraram " + sp.Spins + " vezes");
            if (_jump != null) log.AppendLine("  saltos completos: " + _jump.Landings); if (_sign != null) log.AppendLine("  placa apareceu: " + _sign.Shown + ", voltas à pista: " + _zoo.Returns);
            foreach (Transform m in movers.Keys)   // peça assada no lote estático não sai do lugar no desenho, mesmo que o transform ande
                if (m != null && ((m.position - movers[m]).sqrMagnitude > 0.01f)) foreach (MeshRenderer r in m.GetComponents<MeshRenderer>()) if (r.isPartOfStaticBatch) log.AppendLine("  PRESO NO LOTE ESTÁTICO: " + m.name + " andou " + (m.position - movers[m]).ToString("F1") + " e o desenho ficou");
            Debug.Log("[NovosProbe]\n" + log + "[NovosProbe FIM]");
            EditorApplication.ExitPlaymode();
        }
    }
}
