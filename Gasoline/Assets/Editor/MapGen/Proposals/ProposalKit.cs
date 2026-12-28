using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Gasoline.MapFlow;
using Gasoline.Proposals;
using Gasoline.Track;
using Gasoline.UI;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Peças simples dos mapas de proposta (versão de teste, sem arte final): caixas, cones e cilindros
    /// facetados, juntos por cor numa malha só para não pesar.
    /// </summary>
    public static class ProposalKit
    {
        public const string PreviewDir = "Assets/Textures/StagePreviews";

        /// <summary>Junta formas de uma mesma cor numa malha facetada.</summary>
        public class Shapes
        {
            private readonly List<Vector3> v = new List<Vector3>();
            private readonly List<int> t = new List<int>();
            public int Count { get { return v.Count; } }

            /// <summary>Quadrilátero visto do lado em que a, b, c, d giram no sentido horário.</summary>
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { Tri(a, b, c); Tri(a, c, d); }
            public void Tri(Vector3 a, Vector3 b, Vector3 c) { t.Add(v.Count); t.Add(v.Count + 1); t.Add(v.Count + 2); v.Add(a); v.Add(b); v.Add(c); }

            public void Box(Vector3 center, Vector3 size, Quaternion q)
            {
                Vector3 h = size * 0.5f;
                Vector3[] p = new Vector3[8];
                for (int i = 0; i < 8; i++)
                    p[i] = center + q * new Vector3((i & 1) == 0 ? -h.x : h.x, (i & 2) == 0 ? -h.y : h.y, (i & 4) == 0 ? -h.z : h.z);
                Quad(p[2], p[6], p[7], p[3]); Quad(p[0], p[1], p[5], p[4]);   // cima, baixo
                Quad(p[0], p[2], p[3], p[1]); Quad(p[5], p[7], p[6], p[4]);   // frente, trás
                Quad(p[4], p[6], p[2], p[0]); Quad(p[1], p[3], p[7], p[5]);   // lados
            }

            /// <summary>Tronco de cone de pé (raio de cima 0 = cone).</summary>
            public void Cone(Vector3 foot, float bottom, float top, float height, int sides, float yaw = 0f)
            {
                Vector3 up = Vector3.up * height;
                for (int i = 0; i < sides; i++)
                {
                    Vector3 a = Dir(yaw + 360f * i / sides), b = Dir(yaw + 360f * (i + 1) / sides);
                    if (top <= 0.001f) Tri(foot + b * bottom, foot + a * bottom, foot + up);
                    else
                    {
                        Quad(foot + b * bottom, foot + a * bottom, foot + up + a * top, foot + up + b * top);
                        Tri(foot + up, foot + up + b * top, foot + up + a * top);
                    }
                }
            }

            private static Vector3 Dir(float deg) { return new Vector3(Mathf.Cos(deg * Mathf.Deg2Rad), 0f, Mathf.Sin(deg * Mathf.Deg2Rad)); }

            public GameObject Build(string name, string mapId, Material mat, Transform parent, bool collider)
            {
                if (v.Count == 0) return null;
                Mesh m = new Mesh();
                m.indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
                m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
                m = MapAssets.SaveMesh(m, mapId, name);
                GameObject go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = m;
                go.AddComponent<MeshRenderer>().sharedMaterial = mat;
                if (collider) go.AddComponent<MeshCollider>().sharedMesh = m;
                return go;
            }
        }

        public static Material Mat(MapBuildContext ctx, string name, Color c, float smooth = 0.05f)
        {
            return MapAssets.SolidMaterial("PR_" + ctx.blueprint.trackId + "_" + name, c, smooth);
        }

        /// <summary>Asfalto sem faixas nem textura: cor lisa, para neve, terra e bancada.</summary>
        public static void PlainRoad(MapBuildContext ctx, Color c, float smooth = 0.05f)
        {
            Material m = Mat(ctx, "Road", c, smooth);
            foreach (MeshRenderer r in ctx.trackRoot.GetComponentsInChildren<MeshRenderer>(true))
            {
                Material[] all = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < all.Length; i++) if (all[i] == ctx.roadMaterial) { all[i] = m; changed = true; }
                if (changed) r.sharedMaterials = all;
            }
        }

        public static void HideGantry(MapBuildContext ctx)
        {
            Transform g = ctx.trackRoot.Find("StartGantry");
            if (g != null) g.gameObject.SetActive(false);
        }

        /// <summary>Pórtico simples de duas colunas e faixa, na largura da pista, com letras por cima.</summary>
        public static void Arch(MapBuildContext ctx, int node, string text, Color color)
        {
            Quaternion q = Quaternion.LookRotation(Flat(ctx.NodeFwd(node)));
            float half = ctx.HalfWidth + ctx.blueprint.shoulderWidth + 1.2f;
            Vector3 p = ctx.NodePos(node);
            Shapes s = new Shapes();
            s.Box(p + q * new Vector3(-half, 4.5f, 0f), new Vector3(1.6f, 11f, 1.6f), q);
            s.Box(p + q * new Vector3(half, 4.5f, 0f), new Vector3(1.6f, 11f, 1.6f), q);
            s.Box(p + q * new Vector3(0f, 10.5f, 0f), new Vector3(half * 2f + 3f, 3.6f, 1.4f), q);
            s.Build("Arch_" + node, ctx.blueprint.trackId, Mat(ctx, "Arch" + node, color), ctx.decorRoot, false);
            Text(ctx, text, p + q * new Vector3(0f, 10.5f, -0.85f), q, 26f);
        }

        /// <summary>Texto no mundo. A frente dele fica virada para quem olha na direção de q.</summary>
        public static void Text(MapBuildContext ctx, string text, Vector3 pos, Quaternion q, float size)
        {
            GameObject go = ctx.PlaceEmpty("Text_" + text, pos, q, ctx.decorRoot);
            TMPro.TextMeshPro t = go.AddComponent<TMPro.TextMeshPro>();
            t.text = text; t.fontSize = size; t.alignment = TMPro.TextAlignmentOptions.Center;
            t.color = Color.white; t.fontStyle = TMPro.FontStyles.Bold;
            t.rectTransform.sizeDelta = new Vector2(40f, 6f);
        }

        /// <summary>Colunas embaixo da pista elevada, do chão até o asfalto.</summary>
        public static void Pillars(MapBuildContext ctx, Shapes s, List<Vector3> line, float groundY, float every, System.Func<Vector3, bool> skip)
        {
            float walked = every;
            for (int i = 1; i < line.Count; i++)
            {
                walked += Vector3.Distance(line[i], line[i - 1]);
                Vector3 p = line[i];
                if (walked < every || p.y - groundY < 2.5f || (skip != null && skip(p))) continue;
                walked = 0f;
                float h = p.y - 0.6f - groundY;
                Quaternion q = Quaternion.LookRotation(Flat(p - line[i - 1]));
                s.Box(new Vector3(p.x, groundY + h * 0.5f, p.z), new Vector3(7f, h, 4f), q);
            }
        }

        public static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.forward; }

        /// <summary>Muro com colisor, visível, de a até b.</summary>
        public static void Wall(MapBuildContext ctx, string name, Vector3 a, Vector3 b, float height, Material mat, Transform parent)
        {
            Vector3 along = b - a;
            if (along.magnitude < 0.2f) return;
            MeshKit.BuildBox(name, (a + b) * 0.5f + Vector3.up * height * 0.5f, new Vector3(0.8f, height, along.magnitude + 0.5f),
                             Quaternion.LookRotation(along), mat, parent);
        }

        /// <summary>Trecho escorregadio com marca no chão, entre dois nós da linha.</summary>
        public static void Slippery(MapBuildContext ctx, string name, Vector3 pos, Vector3 fwd, Vector2 size, float grip, Material mat)
        {
            Quaternion q = Quaternion.LookRotation(fwd);
            GameObject go = MeshKit.BuildBox(name, pos + Vector3.up * 0.04f, new Vector3(size.x, 0.05f, size.y), q, mat, ctx.trackRoot, false);
            GameObject zone = ctx.PlaceEmpty(name + "_Zone", pos + q * Vector3.up * 1.5f, q, ctx.trackRoot);
            BoxCollider box = zone.AddComponent<BoxCollider>();
            box.isTrigger = true; box.size = new Vector3(size.x, 4f, size.y);
            zone.AddComponent<SurfaceZone>().gripMultiplier = grip;
        }

        /// <summary>Faz bots sorteados entrarem numa rota alternativa.</summary>
        public static void Chooser(MapBuildContext ctx, string routeId, int entryNode, float chance)
        {
            int node = entryNode - 4;
            GameObject go = ctx.PlaceEmpty("Chooser_" + routeId, ctx.NodePos(node) + Vector3.up * 2f, ctx.NodeRot(node), ctx.trackRoot);
            BoxCollider box = go.AddComponent<BoxCollider>();
            box.isTrigger = true; box.size = new Vector3(ctx.blueprint.roadWidth + 6f, 6f, 2f);
            RouteChooser c = go.AddComponent<RouteChooser>();
            c.track = ctx.track; c.routeId = routeId; c.botChance = chance;
        }

        /// <summary>Nó mais perto em 3D (a pista passa por cima dela mesma na cozinha).</summary>
        public static int Nearest(IList<Vector3> pts, Vector3 p)
        {
            int best = 0;
            for (int i = 1; i < pts.Count; i++) if ((pts[i] - p).sqrMagnitude < (pts[best] - p).sqrMagnitude) best = i;
            return best;
        }

        /// <summary>Fração da volta mais perto de um ponto, para usar antes de gerar.</summary>
        public static float TNear(MapBlueprint bp, Vector3 p)
        {
            List<Vector3> pts, tans;
            if (bp.pointToPoint) Gasoline.Util.TrackSpline.SampleOpen(bp.controlPoints, bp.nodeSpacing, out pts, out tans);
            else Gasoline.Util.TrackSpline.Sample(bp.controlPoints, bp.nodeSpacing, out pts, out tans);
            return (float)Nearest(pts, p) / pts.Count;
        }

        public static void Say(MapBuildContext ctx, string name, int lap, string message)
        {
            TrackEventTriggerOnLap(ctx, name, lap, message);
        }

        private static void TrackEventTriggerOnLap(MapBuildContext ctx, string name, int lap, string message)
        {
            Gasoline.Events.TrackEventTrigger t = ctx.NewTrigger("Trigger_" + name);
            t.eventId = name; t.hudMessage = message; t.mode = Gasoline.Events.TrackTriggerMode.OnLap; t.lap = lap; t.oneShot = true;
        }

        // ------------------------------------------------------------------
        // Prévia e escolha de fase
        // ------------------------------------------------------------------

        /// <summary>Foto 16:9 da cena aberta, usada na escolha de fase.</summary>
        public static void Preview(string trackId, Vector3 from, Vector3 to, float fov = 60f)
        {
            Shot(PreviewDir + "/" + trackId + ".png", from, to, fov, 1920, 1080);
            MobileFlowSetup.ImportPreview(trackId);
        }

        public static void Shot(string file, Vector3 from, Vector3 to, float fov, int w, int h)
        {
            GameObject g = new GameObject("tmpShot") { hideFlags = HideFlags.HideAndDontSave };
            Camera c = g.AddComponent<Camera>();
            c.farClipPlane = 1500f; c.fieldOfView = fov;
            if (Camera.main != null) { c.clearFlags = Camera.main.clearFlags; c.backgroundColor = Camera.main.backgroundColor; }
            g.transform.position = from; g.transform.LookAt(to);
            RenderTexture rt = new RenderTexture(w, h, 24) { antiAliasing = 4 };
            c.targetTexture = rt; c.Render(); RenderTexture.active = rt;
            Texture2D t = new Texture2D(w, h, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = null;
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllBytes(file, file.EndsWith(".jpg") ? t.EncodeToJPG(90) : t.EncodeToPNG());
            Object.DestroyImmediate(g); Object.DestroyImmediate(rt); Object.DestroyImmediate(t);
        }

        /// <summary>Acrescenta as três propostas na escolha de fase, sem recriar a tela.</summary>
        [MenuItem("Gasoline/Mapas/Propostas/Pôr as 3 na escolha de fase", false, 44)]
        public static void AddToStageSelect()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/StageSelect.unity");
            StageSelectScreen screen = Object.FindFirstObjectByType<StageSelectScreen>();
            foreach (string id in new[] { "avalanche", "ferrovelho", "cozinha" })
                if (!screen.trackIds.Contains(id)) screen.trackIds.Add(id);
            EditorUtility.SetDirty(screen);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        [MenuItem("Gasoline/Mapas/Propostas/Gerar Avalanche na Serra", false, 40)]
        public static void MenuA() { if (Ask()) BlueprintAvalanche.Generate(); }
        [MenuItem("Gasoline/Mapas/Propostas/Gerar Ferro-Velho em 8", false, 41)]
        public static void MenuB() { if (Ask()) BlueprintJunkyard.Generate(); }
        [MenuItem("Gasoline/Mapas/Propostas/Gerar Cozinha Gigante", false, 42)]
        public static void MenuC() { if (Ask()) BlueprintKitchen.Generate(); }
        private static bool Ask() { return EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo(); }
    }
}
