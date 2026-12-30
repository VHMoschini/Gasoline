using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using K = Gasoline.EditorTools.ProposalKit;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Gera avalanche, ferrovelho e cozinha sem abrir a janela da Unity:
    /// Unity -batchmode -quit -projectPath . -executeMethod Gasoline.EditorTools.RevisaoTools.Batch -maps a,b -shots pasta
    /// [-views arquivo com linhas "mapa nome x y z alvoX alvoY alvoZ fov"] [-only fotos] [-finish 1]
    /// </summary>
    public static class RevisaoTools
    {
        /// <summary>Foto da escolha de fase: de onde, para onde.</summary>
        /// <summary>De onde sai a imagem de cada fase no menu: posição, alvo e lente.</summary>
        private static readonly Dictionary<string, string> Cover = new Dictionary<string, string>
        {
            { "avalanche", "capa @2085 -46 31 2190 -4 0 58" }, { "ferrovelho", "capa -64 30 -34 16 3 14 60" }, { "cozinha", "capa 105 62 -155 -10 15 30 60" }
        };

        private static string Arg(string name)
        {
            string[] a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, name);
            return i >= 0 ? a[i + 1] : "";
        }

        private static string Generate(string id)
        {
            switch (id)
            {
                case "avalanche": return BlueprintAvalanche.Generate();
                case "ferrovelho": return BlueprintJunkyard.Generate();
                case "cozinha": return BlueprintKitchen.Generate();
                case "neontouge": return BlueprintTokyo.Generate();
                case "neonkaiju": return BlueprintKaiju.Generate();
            }
            throw new ArgumentException(id);
        }

        /// <summary>"nome @metros lateral altura metros lateral altura fov" vira posição no mundo, medida pela pista.</summary>
        private static string Place(string line)
        {
            string[] w = line.Split(' ');
            if (!w[1].StartsWith("@")) return line;
            Gasoline.Track.TrackDefinition t = UnityEngine.Object.FindFirstObjectByType<Gasoline.Track.TrackDefinition>();
            Func<int, string> at = k =>
            {
                float m = float.Parse(w[k].TrimStart('@'), Inv), lat = float.Parse(w[k + 1], Inv), up = float.Parse(w[k + 2], Inv); int i = 0;
                while (i < t.ActiveNodeCount - 2 && t.GetActiveNode(i + 1).distance < m) i++;
                Gasoline.Track.TrackNode n = t.GetActiveNode(i); Vector3 p = n.position + n.forward * (m - n.distance) + Vector3.Cross(Vector3.up, n.forward).normalized * lat + Vector3.up * up;
                return string.Format(Inv, "{0} {1} {2}", p.x, p.y, p.z);
            };
            return w[0] + " " + at(1) + " " + at(4) + " " + w[7];
        }

        private static readonly System.Globalization.CultureInfo Inv = System.Globalization.CultureInfo.InvariantCulture;

        /// <summary>O que a câmera do jogo desenha de fato, medido a cada 60 m de pista.</summary>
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

        public static void Batch()
        {
            string dir = Arg("-shots"), views = Arg("-views");
            foreach (string id in Arg("-maps").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string scene = AssetDatabase.LoadAssetAtPath<Gasoline.Core.TrackCatalog>("Assets/Generated/Config/TrackCatalog.asset").Find(id).sceneName;
                if (Arg("-only") == "fotos") EditorSceneManager.OpenScene("Assets/Scenes/" + scene + ".unity"); else Generate(id);
                long tris = 0; int count = 0;
                foreach (MeshFilter f in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
                {
                    MeshRenderer r = f.GetComponent<MeshRenderer>();
                    if (r == null || !r.enabled || f.sharedMesh == null) continue;
                    count++; for (int s = 0; s < f.sharedMesh.subMeshCount; s++) tris += f.sharedMesh.GetIndexCount(s) / 3;
                }
                Debug.Log("[Revisao] " + id + ": " + count + " malhas visíveis, " + tris + " triângulos" + InView());
                if (views != "")
                {
                    List<string> mine = new List<string>();
                    foreach (string l in File.ReadAllLines(views)) if (l.StartsWith(id + " ")) mine.Add(id + "_" + Place(l.Substring(id.Length + 1)));
                    if (mine.Count > 0) ToyShots.Take(dir, 1280, 720, mine.ToArray());
                }
                if (Arg("-finish") != "" && Cover.ContainsKey(id))
                {
                    string[] c = Place(Cover[id]).Split(' '); Func<int, float> f = i => float.Parse(c[i], Inv);
                    K.Preview(id, new Vector3(f(1), f(2), f(3)), new Vector3(f(4), f(5), f(6)), f(7));
                }
            }
            AssetDatabase.SaveAssets();
        }
    }
}
