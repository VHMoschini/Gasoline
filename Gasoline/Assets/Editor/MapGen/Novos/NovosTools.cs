using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Gasoline.Core;
using Gasoline.UI;
using Gasoline.Proposals;
using K = Gasoline.EditorTools.ProposalKit;

namespace Gasoline.EditorTools
{
    /// <summary>Menu dos cinco mapas novos (protótipos) e geração sem abrir a janela da Unity.</summary>
    public static class NovosTools
    {
        public static readonly string[] Ids = { "saopaulo", "riviera", "atlantida", "lua", "pinball" };

        /// <summary>Foto da escolha de fase: de onde, para onde, abertura.</summary>
        private static readonly Dictionary<string, Vector3[]> Views = new Dictionary<string, Vector3[]>
        {
            { "saopaulo", new[] { new Vector3(48f, 25f, 160f), new Vector3(-150f, 14f, 184f) } },
            { "riviera", new[] { new Vector3(-120f, 44f, -80f), new Vector3(30f, 10f, 40f) } },
            { "atlantida", new[] { new Vector3(55f, 12f, 88f), new Vector3(-20f, 20f, 30f) } },
            { "lua", new[] { new Vector3(-130f, 12f, -165f), new Vector3(10f, 16f, -60f) } },
            { "pinball", new[] { new Vector3(0f, 95f, -290f), new Vector3(0f, 10f, 20f) } },
        };

        public static string Generate(string id)
        {
            switch (id)
            {
                case "saopaulo": return BlueprintSaoPaulo.Generate();
                case "riviera": return BlueprintRiviera.Generate();
                case "atlantida": return BlueprintAtlantida.Generate();
                case "lua": return BlueprintLua.Generate();
                case "pinball": return BlueprintPinball.Generate();
            }
            throw new ArgumentException(id);
        }

        private static void Ask(string id) { if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) { Generate(id); Preview(id); } }
        [MenuItem("Gasoline/Mapas/Novos/Gerar São Paulo", false, 60)] public static void A() { Ask("saopaulo"); }
        [MenuItem("Gasoline/Mapas/Novos/Gerar Riviera", false, 61)] public static void B() { Ask("riviera"); }
        [MenuItem("Gasoline/Mapas/Novos/Gerar Atlântida", false, 62)] public static void C() { Ask("atlantida"); }
        [MenuItem("Gasoline/Mapas/Novos/Gerar Base na Lua", false, 63)] public static void D() { Ask("lua"); }
        [MenuItem("Gasoline/Mapas/Novos/Gerar Pinball Gigante", false, 64)] public static void E() { Ask("pinball"); }

        public static void Preview(string id) { K.Preview(id, Views[id][0], Views[id][1]); }

        [MenuItem("Gasoline/Mapas/Novos/Pôr na escolha de fase", false, 70)]
        public static void AddToStageSelect()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/StageSelect.unity");
            StageSelectScreen screen = UnityEngine.Object.FindFirstObjectByType<StageSelectScreen>();
            foreach (string id in Ids) if (!screen.trackIds.Contains(id)) screen.trackIds.Add(id);
            EditorUtility.SetDirty(screen);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static string Arg(string name)
        {
            string[] a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, name);
            return i >= 0 ? a[i + 1] : "";
        }

        /// <summary>
        /// Unity -batchmode -quit -projectPath . -executeMethod Gasoline.EditorTools.NovosTools.Batch -maps a,b -shots pasta
        /// [-views arquivo com linhas "mapa nome x y z alvoX alvoY alvoZ fov"] [-only fotos] [-finish 1]
        /// </summary>
        public static void Batch()
        {
            string dir = Arg("-shots"), views = Arg("-views");
            foreach (string id in Arg("-maps").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (Arg("-only") == "fotos") EditorSceneManager.OpenScene(AssetDatabase.LoadAssetAtPath<TrackCatalog>("Assets/Generated/Config/TrackCatalog.asset").Find(id).sceneName is string s ? "Assets/Scenes/" + s + ".unity" : "");
                else Generate(id);
                Debug.Log("[Novos] " + id + InView());
                if (views != "")
                {
                    List<string> mine = new List<string>();
                    foreach (string l in File.ReadAllLines(views)) if (l.StartsWith(id + " ")) mine.Add(id + "_" + l.Substring(id.Length + 1));
                    if (mine.Count > 0) ToyShots.Take(dir, 1280, 720, mine.ToArray());
                }
                if (Arg("-tour") != "") { Measure(id); Tour(id, Arg("-tour")); }
                if (Arg("-finish") != "") Preview(id);
            }
            if (Arg("-finish") != "") { Intros(); AddToStageSelect(); }
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Cenário dentro do corredor de corrida, em qualquer mapa: raios para a frente ao longo da pista e das rotas, até a mureta,
        /// em quatro alturas (do para-choque à câmera). Não mede o que está rente ao piso. -scene a,b -tour pasta
        /// </summary>
        public static void Invade()
        {
            string dir = Arg("-tour");
            foreach (string path in Arg("-scene").Split(','))
            {
                EditorSceneManager.OpenScene(path); Physics.queriesHitBackfaces = true;
                Gasoline.Track.TrackDefinition t = UnityEngine.Object.FindFirstObjectByType<Gasoline.Track.TrackDefinition>(); if (t == null) continue;
                HashSet<Collider> set = new HashSet<Collider>(); string id = t.trackId;
                foreach (MeshRenderer r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                {
                    MeshFilter mf = r.GetComponent<MeshFilter>(); if (!r.enabled || mf == null || mf.sharedMesh == null || r.GetComponent<TextMesh>() != null || r.bounds.size.magnitude > 3000f || r.GetComponentInParent<RaceParticipant>() != null) continue;
                    if (r.name.StartsWith("RoadVisual") || r.name.StartsWith("Branch_") || r.name.StartsWith("Road_")) continue;
                    MeshCollider c = r.gameObject.AddComponent<MeshCollider>(); c.sharedMesh = mf.sharedMesh; set.Add(c);
                }
                Physics.SyncTransforms();
                Dictionary<string, List<string>> bad = new Dictionary<string, List<string>>(); Dictionary<string, Vector3[]> where = new Dictionary<string, Vector3[]>();
                Action<string, IList<Gasoline.Track.TrackNode>, bool, float> walk = (name, n, closed, extra) =>
                {
                    for (int i = 0; i < (closed ? n.Count : n.Count - 1); i++)
                    {
                        Gasoline.Track.TrackNode a = n[i], b = n[(i + 1) % n.Count];
                        for (int lane = -5; lane <= 5; lane++) foreach (float h in new[] { 0.7f, 2f, 3.4f, 4.8f })
                        {
                            float wa = (a.width * 0.5f + extra) * lane / 5f, wb = (b.width * 0.5f + extra) * lane / 5f;
                            Vector3 u = a.position + a.Right * wa + Vector3.up * h, v = b.position + b.Right * wb + Vector3.up * h, d = v - u;
                            foreach (RaycastHit x in Physics.RaycastAll(u, d.normalized, d.magnitude, ~0, QueryTriggerInteraction.Ignore))
                            {
                                if (!set.Contains(x.collider)) continue;
                                string who = x.collider.name + (lane == -5 || lane == 5 ? " [beira]" : ""), at = name + i + "/" + lane + "@" + h.ToString("0.0");
                                List<string> l; if (!bad.TryGetValue(who, out l)) { bad[who] = l = new List<string>(); }
                                l.Add(at); string shot = name + (i / 4 * 4).ToString("000"); if (!where.ContainsKey(shot)) where[shot] = new[] { a.position - a.forward * 9f + Vector3.up * 4f, a.position + a.forward * 10f + Vector3.up };
                            }
                        }
                    }
                };
                walk("m", t.nodes, true, 1.8f);
                foreach (Gasoline.Track.TrackBranch b in t.branches) walk(b.routeId, b.nodes, false, 1.2f);
                string o = id + ": " + where.Count + " trechos\n"; foreach (var kv in bad) { HashSet<string> seen = new HashSet<string>(); string ex = ""; foreach (string e in kv.Value) if (seen.Add(e.Split('/')[0]) && seen.Count <= 12) ex += " " + e; o += "   " + kv.Key + ": " + kv.Value.Count + " em " + seen.Count + " nós |" + ex + "\n"; }
                File.AppendAllText(Path.Combine(dir, "invade.txt"), o);
                Func<Vector3, string> s = q => string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:0.00} {1:0.00} {2:0.00}", q.x, q.y, q.z);
                List<string> shots = new List<string>(); foreach (var kv in where) if (shots.Count < 40) shots.Add(id + "_i_" + kv.Key + " " + s(kv.Value[0]) + " " + s(kv.Value[1]) + " 66");
                if (shots.Count > 0) ToyShots.Take(dir, 640, 360, shots.ToArray());
            }
        }

        /// <summary>
        /// Conserto cirúrgico nos mapas antigos, direto na malha salva e sem regerar a cena: a calçada da pista principal não
        /// passa mais por cima das rotas, e pedra solta que avança no asfalto vai para fora da mureta.
        /// -scene caminhos -pieces nomes das malhas de pedra.
        /// </summary>
        public static void Tidy()
        {
            foreach (string path in Arg("-scene").Split(','))
            {
                EditorSceneManager.OpenScene(path);
                Gasoline.Track.TrackDefinition t = UnityEngine.Object.FindFirstObjectByType<Gasoline.Track.TrackDefinition>();
                foreach (MeshFilter f in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
                {
                    if (f.name == "Sidewalk" && t.branches.Count > 0) Cut(f, t);
                    else if (Array.IndexOf((Arg("-pieces") ?? "").Split(','), f.name) >= 0) Shift(f, t);
                }
            }
            AssetDatabase.SaveAssets();
        }

        private static void Cut(MeshFilter f, Gasoline.Track.TrackDefinition t)
        {
            Mesh m = f.sharedMesh; Vector3[] v = m.vertices; int gone = 0;
            for (int s = 0; s < m.subMeshCount; s++)
            {
                int[] tri = m.GetTriangles(s); List<int> keep = new List<int>();
                for (int i = 0; i < tri.Length; i += 3)
                {
                    bool inside = false;
                    foreach (Gasoline.Track.TrackBranch b in t.branches) for (int n = 0; n < b.nodes.Length && !inside; n++)
                        for (int k = 0; k < 4 && !inside; k++)
                        {
                            Vector3 q = f.transform.TransformPoint(k == 3 ? (v[tri[i]] + v[tri[i + 1]] + v[tri[i + 2]]) / 3f : v[tri[i + k]]) - b.nodes[n].position;
                            inside = Mathf.Abs(q.y) < 4f && new Vector2(q.x, q.z).magnitude < b.nodes[n].width * 0.5f;
                        }
                    if (inside) gone++; else { keep.Add(tri[i]); keep.Add(tri[i + 1]); keep.Add(tri[i + 2]); }
                }
                m.SetTriangles(keep, s);
            }
            EditorUtility.SetDirty(m); Debug.Log("[Tidy] " + t.trackId + "/" + f.name + ": " + gone + " triângulos de calçada tirados de cima das rotas, " + AssetDatabase.GetAssetPath(m));
        }

        private static void Shift(MeshFilter f, Gasoline.Track.TrackDefinition t)
        {
            Mesh m = f.sharedMesh; Vector3[] v = m.vertices; int[] up = new int[v.Length]; for (int i = 0; i < up.Length; i++) up[i] = i;
            Func<int, int> root = i => { while (up[i] != i) i = up[i] = up[up[i]]; return i; };
            Dictionary<Vector3, int> same = new Dictionary<Vector3, int>();
            for (int i = 0; i < v.Length; i++) { int o; if (same.TryGetValue(v[i], out o)) up[root(i)] = root(o); else same[v[i]] = i; }
            int[] tri = m.triangles; for (int i = 0; i < tri.Length; i += 3) { up[root(tri[i])] = root(tri[i + 1]); up[root(tri[i + 1])] = root(tri[i + 2]); }
            Dictionary<int, List<int>> part = new Dictionary<int, List<int>>();
            for (int i = 0; i < v.Length; i++) { List<int> l; if (!part.TryGetValue(root(i), out l)) part[root(i)] = l = new List<int>(); l.Add(i); }
            bool any = false;
            foreach (List<int> l in part.Values)
            {
                Bounds b = new Bounds(f.transform.TransformPoint(v[l[0]]), Vector3.zero); foreach (int i in l) b.Encapsulate(f.transform.TransformPoint(v[i]));
                Vector3 push = Vector3.zero;
                foreach (int i in l)
                {
                    Vector3 q = f.transform.TransformPoint(v[i]); Gasoline.Track.TrackNode a = t.nodes[0]; float near = 1e9f; foreach (Gasoline.Track.TrackNode o in t.nodes) { float e = (o.position - q).sqrMagnitude; if (e < near) { near = e; a = o; } }
                    float off = Vector3.Dot(q - a.position, a.Right), need = a.width * 0.5f + 1.9f - Mathf.Abs(off); if (need <= 0f || q.y < a.position.y + 0.35f || q.y > a.position.y + 5f || Mathf.Abs(Vector3.Dot(q - a.position, a.forward)) > 5f) continue;
                    if (need > push.magnitude) push = a.Right * Mathf.Sign(off) * need;
                }
                if (push == Vector3.zero) continue;
                if (b.size.x > 16f || b.size.z > 16f || b.size.y > 9f || b.size.magnitude < 1.5f) { Debug.Log("[Tidy] fica: " + b.center + " " + b.size + " " + push.magnitude); continue; }
                Debug.Log("[Tidy] " + t.trackId + "/" + f.name + ": peça em " + b.center + " tamanho " + b.size + " vai " + push.magnitude.ToString("0.0") + " m para fora");
                push = push * 1.05f; push.y = -0.2f; Vector3 local = f.transform.InverseTransformVector(push); foreach (int i in l) v[i] += local; any = true;
            }
            if (!any) return;
            m.vertices = v; m.RecalculateBounds(); EditorUtility.SetDirty(m); Debug.Log("[Tidy] gravada " + AssetDatabase.GetAssetPath(m));
        }

        /// <summary>
        /// Mede a pista a cada 0,5 m em sete faixas: degrau ou buraco no piso, diferença entre o desenho e a colisão, e cenário
        /// que invade o caminho (de cima e de frente). Escreve no log o que passar do limite.
        /// </summary>
        private static void Measure(string id)
        {
            Gasoline.Track.TrackDefinition t = UnityEngine.Object.FindFirstObjectByType<Gasoline.Track.TrackDefinition>();
            GrandEvent g = UnityEngine.Object.FindFirstObjectByType<GrandEvent>(FindObjectsInactive.Include);
            if (g != null) foreach (GrandEvent.Cue c in g.cues) { foreach (GameObject o in c.off) o.SetActive(false); foreach (GameObject o in c.on) o.SetActive(true); }
            if (g != null) foreach (GrandEvent.Actor a in g.actors) { a.what.SetPositionAndRotation(a.pos[a.pos.Length - 1], Quaternion.Euler(a.euler[a.euler.Length - 1])); if (a.hiddenAfter) a.what.gameObject.SetActive(false); }
            HashSet<Collider> solid = new HashSet<Collider>(), look = new HashSet<Collider>(), set = new HashSet<Collider>();
            foreach (MeshCollider c in UnityEngine.Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None)) if (!c.isTrigger && !c.name.Contains("Wall") && c.name != "Solid") solid.Add(c);
            foreach (MeshRenderer r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                MeshFilter mf = r.GetComponent<MeshFilter>(); if (!r.enabled || mf == null || mf.sharedMesh == null || r.GetComponent<TextMesh>() != null || r.bounds.size.magnitude > 2500f) continue;
                MeshCollider c = r.gameObject.AddComponent<MeshCollider>(); c.sharedMesh = mf.sharedMesh;
                if (r.name.StartsWith("RoadVisual_") || r.name.StartsWith("Branch_") || r.name == "Planks") look.Add(c); else set.Add(c);
            }
            Physics.SyncTransforms(); Physics.queriesHitBackfaces = true;
            Dictionary<string, List<string>> bad = new Dictionary<string, List<string>>();
            Action<string, string, float> note = (k, w, v) => { List<string> l; if (!bad.TryGetValue(k, out l)) bad[k] = l = new List<string>(); l.Add(w + "=" + v.ToString("0.00")); };
            Func<HashSet<Collider>, Vector3, float, float> down = (all, q, reach) => { float y = -999f; foreach (RaycastHit h in Physics.RaycastAll(q, Vector3.down, reach, ~0, QueryTriggerInteraction.Ignore)) if (all.Contains(h.collider)) y = Mathf.Max(y, h.point.y); return y; };
            Action<string, IList<Gasoline.Track.TrackNode>, bool, int> walk = (name, n, closed, skip) =>
            {
                for (int lane = -3; lane <= 3; lane++)
                {
                    float last = -999f, slope = 0f; Vector3 from = Vector3.zero; bool has = false;
                    for (int i = skip; i < (closed ? n.Count : n.Count - 1 - skip); i++)
                    {
                        Gasoline.Track.TrackNode a = n[i], b = n[(i + 1) % n.Count]; float seg = Vector3.Distance(a.position, b.position);
                        for (int k = 0; k < 12; k++)
                        {
                            float f = k / 12f, lat = lane / 3f * 0.93f * 0.5f; string at = name + i + "/" + lane;
                            Vector3 q = Vector3.Lerp(a.position + a.Right * lat * a.width, b.position + b.Right * lat * b.width, f);
                            float s = down(solid, q + Vector3.up * 1.6f, 4f), v = down(look, q + Vector3.up * 1.6f, 4f), o = down(set, q + Vector3.up * 4.5f, 4.5f);
                            if (s < -900f) note("buraco na colisão", at, 0f); else if (last > -900f) { float d = s - last; if (Mathf.Abs(d - slope) > 0.09f) note("degrau", at, d - slope); slope = Mathf.Lerp(slope, d, 0.5f); }
                            if (v < -900f) note("buraco no desenho", at, 0f); else if (s > -900f && Mathf.Abs(v - s) > 0.12f) note("desenho fora da colisão", at, v - s);
                            if (o > q.y + 0.2f) { string who = "?"; foreach (RaycastHit h in Physics.RaycastAll(q + Vector3.up * 4.5f, Vector3.down, 4.5f)) if (set.Contains(h.collider) && h.point.y > q.y + 0.2f) who = h.collider.name; note("cenário sobre a pista: " + who, at, o - q.y); }
                            last = s; Vector3 eye = q + Vector3.up * 1f;
                            if (has) { Vector3 d = eye - from; foreach (RaycastHit h in Physics.RaycastAll(from, d.normalized, d.magnitude, ~0, QueryTriggerInteraction.Ignore)) if (set.Contains(h.collider)) note("cenário na frente: " + h.collider.name, at, 1f); else if (h.collider.name.Contains("Wall") || h.collider.name == "Solid") note("parede atravessada: " + h.collider.name, at, 1f); }
                            from = eye; has = true;
                        }
                    }
                }
            };
            walk("m", t.nodes, true, 0);
            foreach (Gasoline.Track.TrackBranch b in t.branches) walk(b.routeId, b.nodes, false, 0);
            string r2 = ""; foreach (var kv in bad) { HashSet<string> seen = new HashSet<string>(); string ex = ""; foreach (string e in kv.Value) { string key = e.Split('/')[0]; if (seen.Add(key) && seen.Count <= 14) ex += " " + e; } r2 += "\n   " + kv.Key + ": " + kv.Value.Count + " |" + ex; }
            Debug.Log("[Medida] " + id + (r2 == "" ? " sem defeitos" : r2)); File.AppendAllText(Path.Combine(Arg("-tour"), "medida.txt"), id + r2 + "\n");
            EditorSceneManager.OpenScene(t.gameObject.scene.path);
        }

        /// <summary>
        /// Percorre a pista e as rotas na altura do carro, e olha cada boca de rota por quatro lados. Peças que só existem
        /// depois do acontecimento são ligadas (e os portões desligados) nas fotos das rotas.
        /// </summary>
        private static void Tour(string id, string dir)
        {
            Gasoline.Track.TrackDefinition t = UnityEngine.Object.FindFirstObjectByType<Gasoline.Track.TrackDefinition>();
            List<string> v = new List<string>();
            Func<Vector3, string> s = q => q.x.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " " + q.y.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " " + q.z.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
            Action<string, Vector3, Vector3, float> add = (n, a, b, f) => v.Add(id + "_" + n + " " + s(a) + " " + s(b) + " " + f.ToString("0"));
            for (int i = 0; i < t.nodes.Count; i += 5)
            {
                var n = t.nodes[i]; Vector3 f = n.forward;
                add("m" + i.ToString("000"), n.position - f * 7f + Vector3.up * 3.6f, n.position + f * 14f + Vector3.up * 0.8f, 66f);
            }
            ToyShots.Take(dir, 640, 360, v.ToArray()); v.Clear();
            GrandEvent g = UnityEngine.Object.FindFirstObjectByType<GrandEvent>(FindObjectsInactive.Include);
            if (g != null) foreach (GrandEvent.Cue c in g.cues) { foreach (GameObject o in c.off) o.SetActive(false); foreach (GameObject o in c.on) o.SetActive(true); }
            if (g != null) foreach (GrandEvent.Actor a in g.actors) { a.what.SetPositionAndRotation(a.pos[a.pos.Length - 1], Quaternion.Euler(a.euler[a.euler.Length - 1])); if (a.hiddenAfter) a.what.gameObject.SetActive(false); }
            foreach (Gasoline.Track.TrackBranch b in t.branches)
            {
                for (int i = 1; i < b.nodes.Length; i += 3) { var n = b.nodes[i]; add("r_" + b.routeId + i.ToString("00"), n.position - n.forward * 7f + Vector3.up * 3.6f, n.position + n.forward * 14f + Vector3.up * 0.8f, 66f); }
                for (int e = 0; e < 2; e++)
                {
                    var m = t.nodes[e == 0 ? b.entryNode : b.exitNode]; var k = b.nodes[e == 0 ? Mathf.Min(4, b.nodes.Length - 1) : Mathf.Max(0, b.nodes.Length - 5)];
                    Vector3 mid = (m.position + k.position) * 0.5f, f = m.forward, r = m.Right; string nm = "j_" + b.routeId + e;
                    add(nm + "a", mid - f * 24f + Vector3.up * 5f, mid + f * 6f, 66f); add(nm + "b", mid + f * 24f + Vector3.up * 5f, mid - f * 6f, 66f);
                    add(nm + "c", mid + Vector3.up * 46f - f * 14f, mid + f * 2f, 60f); add(nm + "d", mid + r * (Vector3.Dot(k.position - m.position, r) > 0f ? -20f : 20f) + Vector3.up * 7f, mid, 66f);
                }
            }
            if (v.Count > 0) ToyShots.Take(dir, 640, 360, v.ToArray());
            EditorSceneManager.OpenScene(t.gameObject.scene.path);
        }

        /// <summary>Peso do que cabe no quadro da câmera do jogo, a cada 60 m de pista.</summary>
        private static string InView()
        {
            Gasoline.Track.TrackDefinition t = UnityEngine.Object.FindFirstObjectByType<Gasoline.Track.TrackDefinition>(); Camera main = Camera.main;
            if (t == null || main == null) return "";
            MeshFilter[] all = UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None);
            GameObject g = new GameObject("tmp"); Camera c = g.AddComponent<Camera>(); c.farClipPlane = main.farClipPlane; c.nearClipPlane = 0.3f; c.fieldOfView = 68f; c.aspect = 16f / 9f;
            float next = 0f; long sum = 0, top = 0; int n = 0, calls = 0; float where = 0f;
            for (int i = 0; i < t.ActiveNodeCount; i++)
            {
                Gasoline.Track.TrackNode node = t.GetActiveNode(i); if (node.distance < next) continue; next = node.distance + 60f;
                g.transform.position = node.position - node.forward * 9f + Vector3.up * 4.5f; g.transform.rotation = Quaternion.LookRotation(node.forward + Vector3.down * 0.12f);
                Plane[] f = GeometryUtility.CalculateFrustumPlanes(c); long here = 0; int k = 0;
                foreach (MeshFilter m in all)
                {
                    MeshRenderer r = m.GetComponent<MeshRenderer>(); if (r == null || !r.enabled || m.sharedMesh == null || !GeometryUtility.TestPlanesAABB(f, r.bounds)) continue;
                    k++; for (int s = 0; s < m.sharedMesh.subMeshCount; s++) here += m.sharedMesh.GetIndexCount(s) / 3;
                }
                sum += here; n++; calls = Mathf.Max(calls, k); if (here > top) { top = here; where = node.distance; }
            }
            UnityEngine.Object.DestroyImmediate(g);
            return "; no quadro: média " + sum / Mathf.Max(1, n) / 1000 + "k, pico " + top / 1000 + "k aos " + (int)where + " m, até " + calls + " malhas";
        }

        // ---------- abertura ----------

        private static void Intros()
        {
            MapIntroShots all = AssetDatabase.LoadAssetAtPath<MapIntroShots>("Assets/Generated/Config/MapIntros.asset");
            Intro(all, "saopaulo",
                Cut("SÃO PAULO", new Vector3(-60f, 39f, -150f), new Vector3(60f, 36f, -150f), new Vector3(-10f, 35f, -150f), new Vector3(110f, 37f, -150f)),
                Cut("PONTE ESTAIADA", new Vector3(-215f, 24f, 200f), new Vector3(-330f, 30f, 150f), new Vector3(-250f, 16f, 201f), new Vector3(-340f, 34f, 140f)));
            Intro(all, "riviera",
                Cut("RIVIERA", new Vector3(-150f, 58f, -120f), new Vector3(40f, 12f, 50f), new Vector3(-90f, 40f, -100f), new Vector3(40f, 14f, 50f)),
                Cut("ESTRADA DO PENHASCO", new Vector3(110f, 50f, 205f), new Vector3(-60f, 34f, 210f), new Vector3(60f, 46f, 214f), new Vector3(-110f, 36f, 214f)));
            Intro(all, "atlantida",
                Cut("ATLÂNTIDA", new Vector3(200f, 45f, -150f), new Vector3(0f, 20f, 0f), new Vector3(165f, 32f, -130f), new Vector3(0f, 20f, 0f)),
                Cut("O TEMPLO DO POLVO", new Vector3(35f, 14f, 78f), new Vector3(0f, 26f, 0f), new Vector3(-15f, 11f, 66f), new Vector3(0f, 28f, 0f)));
            Intro(all, "lua",
                Cut("BASE NA LUA", new Vector3(20f, 26f, -110f), new Vector3(100f, 14f, 10f), new Vector3(45f, 18f, -95f), new Vector3(110f, 14f, 20f)),
                Cut("GRAVIDADE BAIXA", new Vector3(222f, 24f, -110f), new Vector3(235f, 8f, 0f), new Vector3(226f, 17f, -80f), new Vector3(235f, 8f, 30f)));
            Intro(all, "pinball",
                Cut("PINBALL GIGANTE", new Vector3(0f, 95f, -290f), new Vector3(0f, 25f, 60f), new Vector3(0f, 70f, -230f), new Vector3(0f, 25f, 60f)),
                Cut("A BOLA DE AÇO", new Vector3(-30f, 46f, 160f), new Vector3(-100f, 30f, 195f), new Vector3(-62f, 38f, 172f), new Vector3(-107f, 30f, 195f)));
            EditorUtility.SetDirty(all);
            AssetDatabase.SaveAssets();
        }

        private static void Intro(MapIntroShots all, string id, params MapIntroShots.Shot[] shots)
        {
            all.tracks.RemoveAll(t => t.trackId == id);
            all.tracks.Add(new MapIntroShots.Track { trackId = id, shots = new List<MapIntroShots.Shot>(shots) });
        }

        private static MapIntroShots.Shot Cut(string caption, Vector3 from, Vector3 lookFrom, Vector3 to, Vector3 lookTo)
        {
            return new MapIntroShots.Shot { caption = caption, from = from, lookFrom = lookFrom, to = to, lookTo = lookTo };
        }
    }
}
