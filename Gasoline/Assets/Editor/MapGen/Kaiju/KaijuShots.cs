using System.IO;
using UnityEngine;
using Gasoline.Track;

namespace Gasoline.EditorTools
{
    /// <summary>Fotos de conferência do Neon Kaiju. Não salva nada na cena.</summary>
    public static class KaijuShots
    {
        /// <summary>Folha de 2 colunas. Cada 6 números: posição e alvo da câmera.</summary>
        public static void Sheet(string file, float[] v, int w = 800, int h = 450)
        {
            int n = v.Length / 6, rows = Mathf.CeilToInt(n / 2f);
            GameObject go = new GameObject("tmpShot");
            go.hideFlags = HideFlags.HideAndDontSave;
            Camera cam = go.AddComponent<Camera>();
            cam.farClipPlane = 1500f; cam.nearClipPlane = 0.3f; cam.fieldOfView = 68f;
            RenderTexture rt = new RenderTexture(w, h, 24);
            rt.antiAliasing = 4;
            cam.targetTexture = rt;
            Texture2D sheet = new Texture2D(n == 1 ? w : w * 2, h * rows, TextureFormat.RGB24, false);
            for (int i = 0; i < n; i++)
            {
                Vector3 p = new Vector3(v[i * 6], v[i * 6 + 1], v[i * 6 + 2]);
                go.transform.position = p;
                go.transform.LookAt(new Vector3(v[i * 6 + 3], v[i * 6 + 4], v[i * 6 + 5]));
                bool fog = RenderSettings.fog;
                if (p.y > 90f) RenderSettings.fog = false;
                cam.Render();
                RenderSettings.fog = fog;
                RenderTexture.active = rt;
                sheet.ReadPixels(new Rect(0, 0, w, h), n == 1 ? 0 : (i % 2) * w, (rows - 1 - i / 2) * h);
            }
            RenderTexture.active = null;
            File.WriteAllBytes(file, sheet.EncodeToJPG(88));
            Object.DestroyImmediate(go); Object.DestroyImmediate(rt); Object.DestroyImmediate(sheet);
        }

        /// <summary>Câmera de corrida nos nós pedidos.</summary>
        public static float[] AtNodes(params int[] nodes)
        {
            TrackDefinition t = Object.FindFirstObjectByType<TrackDefinition>();
            float[] v = new float[nodes.Length * 6];
            for (int i = 0; i < nodes.Length; i++)
            {
                int c = t.nodes.Count;
                Vector3 a = t.nodes[nodes[i] % c].position + Vector3.up * 3.6f, b = t.nodes[(nodes[i] + 4) % c].position + Vector3.up * 2.4f;
                v[i * 6] = a.x; v[i * 6 + 1] = a.y; v[i * 6 + 2] = a.z; v[i * 6 + 3] = b.x; v[i * 6 + 4] = b.y; v[i * 6 + 5] = b.z;
            }
            return v;
        }
    }
}
