using System.IO;
using UnityEditor;
using UnityEngine;

namespace Gasoline.EditorTools
{
    /// <summary>Fotos de conferência da cena aberta, sem entrar em Play. Cada vista: "nome x y z alvoX alvoY alvoZ fov".</summary>
    public static class ToyShots
    {
        public static string Take(string folder, int w, int h, params string[] views)
        {
            Camera main = Camera.main;
            GameObject go = new GameObject("tmpShot") { hideFlags = HideFlags.HideAndDontSave };
            Camera c = go.AddComponent<Camera>();
            if (main != null) c.CopyFrom(main);
            c.nearClipPlane = 0.3f; c.farClipPlane = 4000f; c.allowMSAA = true;
            RenderTexture rt = new RenderTexture(w, h, 24) { antiAliasing = 4 };
            Texture2D t = new Texture2D(w, h, TextureFormat.RGB24, false);
            foreach (string v in views)
            {
                string[] s = v.Split(' '); float[] f = new float[7];
                for (int i = 0; i < 7; i++) f[i] = float.Parse(s[i + 1], System.Globalization.CultureInfo.InvariantCulture);
                Vector3 p = new Vector3(f[0], f[1], f[2]);
                c.transform.SetPositionAndRotation(p, Quaternion.LookRotation(new Vector3(f[3], f[4], f[5]) - p));
                c.fieldOfView = f[6]; c.targetTexture = rt; c.Render();
                RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(folder, s[0] + ".jpg"), t.EncodeToJPG(88));
            }
            c.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(t); Object.DestroyImmediate(go);
            return "ok";
        }
    }
}
