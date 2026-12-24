using System.IO;
using UnityEngine;
using Gasoline.Track;

namespace Gasoline.EditorTools
{
    /// <summary>Fotos de conferência da ilha: do alto e na altura da câmera de corrida. Não salva nada na cena.</summary>
    public static class IslandShots
    {
        /// <summary>Uma folha 2 x 3. Valor >= 0: metros da largada, câmera de corrida. Negativo: ângulo aéreo.</summary>
        public static void Sheet(string file, float[] at, int w = 800, int h = 450)
        {
            TrackDefinition track = Object.FindFirstObjectByType<TrackDefinition>();
            GameObject go = new GameObject("tmpShot"); go.hideFlags = HideFlags.HideAndDontSave;
            Camera cam = go.AddComponent<Camera>(); cam.farClipPlane = 700f; cam.nearClipPlane = 0.3f; cam.fieldOfView = 68f;
            int rows = Mathf.CeilToInt(at.Length / 2f);
            Texture2D sheet = new Texture2D(at.Length == 1 ? w : w * 2, h * rows, TextureFormat.RGB24, false);
            RenderTexture rt = new RenderTexture(w, h, 24); rt.antiAliasing = 4;
            cam.targetTexture = rt;
            for (int i = 0; i < at.Length; i++)
            {
                if (at[i] >= 5000f)   // 5000 + nó do desvio
                {
                    TrackNode[] c = track.branches[0].nodes; int k = Mathf.Min((int)at[i] - 5000, c.Length - 5);
                    go.transform.position = c[k].position + Vector3.up * 4.2f;
                    go.transform.LookAt(c[k + 4].position + Vector3.up * 2.4f);
                }
                else if (at[i] >= 0f)
                {
                    int n = track.nodes.Count, k = Mathf.RoundToInt(at[i] / IslandTrackData.Total * n) % n;
                    TrackNode a = track.nodes[k], b = track.nodes[(k + 4) % n];
                    go.transform.position = a.position + Vector3.up * 4.2f;
                    go.transform.LookAt(b.position + Vector3.up * 2.2f);
                }
                else
                {
                    cam.farClipPlane = 1600f;
                    float ang = -at[i] * Mathf.Deg2Rad;
                    go.transform.position = new Vector3(10f + Mathf.Cos(ang) * 400f, 260f, 195f + Mathf.Sin(ang) * 400f);
                    go.transform.LookAt(new Vector3(10f, 0f, 190f));
                }
                bool fog = RenderSettings.fog; if (at[i] < 0f) RenderSettings.fog = false;
                cam.Render(); RenderSettings.fog = fog; cam.farClipPlane = 700f;
                RenderTexture.active = rt;
                sheet.ReadPixels(new Rect(0, 0, w, h), at.Length == 1 ? 0 : (i % 2) * w, (rows - 1 - i / 2) * h);
            }
            RenderTexture.active = null;
            File.WriteAllBytes(file, sheet.EncodeToJPG(88));
            Object.DestroyImmediate(go); Object.DestroyImmediate(rt); Object.DestroyImmediate(sheet);
        }
    }
}
