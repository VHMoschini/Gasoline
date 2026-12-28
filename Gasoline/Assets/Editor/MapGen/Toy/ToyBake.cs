using System.Collections.Generic;
using System.IO;
using Unity.Collections;
using UnityEditor;
using UnityEngine;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Luz assada por raios, sem lightmap da Unity: sol com borda macia, céu (oclusão) e, em ambiente
    /// fechado, a claridade de uma janela. Vai para a cor dos vértices ou para uma textura por superfície.
    /// </summary>
    public class ToyBake
    {
        private const int Layer = 31;
        public Vector3 toSun = Vector3.up;
        public float sunSoft = 0.025f;
        public int sunRays = 5, skyRays = 20;
        public float skyReach = 40f;
        /// <summary>Janela: centro e meias medidas. Sem janela, tudo zero.</summary>
        public Vector3 windowCenter, windowRight, windowUp;
        public float windowGain;

        private readonly List<GameObject> _casters = new List<GameObject>();

        public void Cast(GameObject go) { MeshFilter f = go.GetComponent<MeshFilter>(); if (f != null && f.sharedMesh != null) Cast(f.sharedMesh, go.transform.localToWorldMatrix); }

        public void Cast(Mesh mesh, Matrix4x4 m)
        {
            GameObject g = new GameObject("tmpCaster") { hideFlags = HideFlags.HideAndDontSave, layer = Layer };
            g.transform.SetPositionAndRotation(m.GetColumn(3), m.rotation); g.transform.localScale = m.lossyScale;
            g.AddComponent<MeshCollider>().sharedMesh = mesh;
            _casters.Add(g);
        }

        public void Done() { foreach (GameObject g in _casters) Object.DestroyImmediate(g); _casters.Clear(); }

        /// <summary>sky e sun de 0 a 1 para cada ponto. jitter = padrão 4x4 para borrar depois (texturas).</summary>
        public void Sample(IList<Vector3> p, IList<Vector3> n, float[] sky, float[] sun, int jitterWidth = 0)
        {
            Physics.SyncTransforms();
            Vector3 s1 = Vector3.Cross(toSun, Vector3.up).normalized, s2 = Vector3.Cross(toSun, s1);
            Vector2[] win = { new Vector2(-0.75f, -0.5f), new Vector2(-0.25f, 0.5f), new Vector2(0.25f, -0.5f), new Vector2(0.75f, 0.5f), new Vector2(-0.5f, 0.1f), new Vector2(0.5f, -0.1f) };
            int nw = windowGain > 0f ? win.Length : 0, per = sunRays + skyRays + nw, chunk = 900000 / per;
            QueryParameters qp = new QueryParameters(1 << Layer, false, QueryTriggerInteraction.Ignore, true);
            for (int at = 0; at < p.Count; at += chunk)
            {
                int count = Mathf.Min(chunk, p.Count - at);
                NativeArray<RaycastCommand> cmd = new NativeArray<RaycastCommand>(count * per, Allocator.TempJob);
                NativeArray<RaycastHit> hit = new NativeArray<RaycastHit>(count * per, Allocator.TempJob);
                for (int i = 0; i < count; i++)
                {
                    Vector3 nn = n[at + i], o = p[at + i] + nn * 0.12f;
                    float turn = 0f;
                    if (jitterWidth > 0) { int x = (at + i) % jitterWidth, y = (at + i) / jitterWidth; turn = ((x & 3) * 4 + (y & 3)) * 0.3927f * 1.618f; }
                    int k = i * per;
                    for (int r = 0; r < sunRays; r++)
                    {
                        float a = r * 2.39996f + turn, q = sunSoft * Mathf.Sqrt((r + 0.5f) / sunRays);
                        cmd[k++] = new RaycastCommand(o, (toSun + (s1 * Mathf.Cos(a) + s2 * Mathf.Sin(a)) * q).normalized, qp, 900f);
                    }
                    Vector3 t1 = Vector3.Cross(nn, Mathf.Abs(nn.y) < 0.9f ? Vector3.up : Vector3.right).normalized, t2 = Vector3.Cross(nn, t1);
                    for (int r = 0; r < skyRays; r++)
                    {
                        float u = (r + 0.5f) / skyRays, a = r * 2.39996f + turn, rad = Mathf.Sqrt(u);
                        cmd[k++] = new RaycastCommand(o, (t1 * Mathf.Cos(a) + t2 * Mathf.Sin(a)) * rad + nn * Mathf.Sqrt(1f - u), qp, skyReach);
                    }
                    for (int r = 0; r < nw; r++)
                    {
                        Vector3 d = windowCenter + windowRight * win[r].x + windowUp * win[r].y - o; float len = d.magnitude;
                        cmd[k++] = new RaycastCommand(o, d / len, qp, len);
                    }
                }
                RaycastCommand.ScheduleBatch(cmd, hit, 256).Complete();
                for (int i = 0; i < count; i++)
                {
                    int k = i * per; float a = 0f, b = 0f, w = 0f;
                    for (int r = 0; r < sunRays; r++) if (hit[k++].colliderInstanceID == 0) a++;
                    for (int r = 0; r < skyRays; r++, k++) b += hit[k].colliderInstanceID == 0 ? 1f : 0.75f * hit[k].distance / skyReach;
                    for (int r = 0; r < nw; r++, k++)
                    {
                        if (hit[k].colliderInstanceID != 0) continue;
                        Vector3 d = cmd[k].direction; float len = cmd[k].distance;
                        w += Mathf.Clamp01(Vector3.Dot(d, n[at + i]) * 0.8f + 0.2f) / (1f + len * len / 9000f);
                    }
                    sun[at + i] = a / sunRays;
                    float open = b / skyRays;
                    sky[at + i] = nw > 0 ? Mathf.Clamp01(0.12f + open * (0.72f + windowGain * w / nw)) : open;
                }
                cmd.Dispose(); hit.Dispose();
            }
        }

        /// <summary>Escreve a luz na cor dos vértices: rgb escurece com o céu fechado, alfa = sol.</summary>
        public void Vertices(IEnumerable<GameObject> set, float depth = 0.6f)
        {
            foreach (GameObject go in set)
            {
                Mesh m = go.GetComponent<MeshFilter>().sharedMesh;
                List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); List<Color32> c = new List<Color32>();
                m.GetVertices(v); m.GetNormals(n); m.GetColors(c);
                float[] sky = new float[v.Count], sun = new float[v.Count];
                Sample(v, n, sky, sun);
                for (int i = 0; i < v.Count; i++)
                {
                    float k = Mathf.Lerp(1f - depth, 1f, sky[i]);
                    c[i] = new Color32((byte)(c[i].r * Mathf.Pow(k, 0.85f)), (byte)(c[i].g * k), (byte)(c[i].b * Mathf.Pow(k, 0.95f)), (byte)(sun[i] * 255f));
                }
                m.SetColors(c); EditorUtility.SetDirty(m);
            }
        }

        /// <summary>Retângulo com textura que repete e luz assada em textura própria.</summary>
        public class Plane { public string name; public Vector3 origin, u, v; public Material mat; public int w, h; public string path; public Mesh mesh; }

        public Plane MakePlane(string dir, string mapId, string name, Vector3 origin, Vector3 u, Vector3 v, string tex, float tileU, float tileV, float pxPerMeter, Transform parent, float gloss, float sheen)
        {
            Plane p = new Plane { name = name, origin = origin, u = u, v = v };
            p.w = Mathf.Clamp(Mathf.RoundToInt(u.magnitude * pxPerMeter / 4f) * 4, 32, 2048); p.h = Mathf.Clamp(Mathf.RoundToInt(v.magnitude * pxPerMeter / 4f) * 4, 32, 2048);
            Mesh m = new Mesh();
            m.vertices = new[] { origin, origin + v, origin + u + v, origin + u };
            m.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 }; m.RecalculateNormals(); m.RecalculateBounds();
            p.mesh = MapAssets.SaveMesh(m, mapId, "Plane_" + name);
            p.mat = ToyBatcher.Mat(dir, "Plane_" + name, "Gasoline/ToyPlane");
            p.mat.mainTexture = Texture(dir + tex); p.mat.mainTextureScale = new Vector2(u.magnitude / tileU, v.magnitude / tileV);
            p.mat.SetFloat("_Gloss", gloss); p.mat.SetFloat("_Sheen", sheen);
            p.path = dir + "Light_" + name + ".png";
            ToyBatcher.Renderer("Plane_" + name, p.mesh, p.mat, parent, true);
            return p;
        }

        public void Bake(Plane p)
        {
            int count = p.w * p.h; Vector3 n = Vector3.Cross(p.v, p.u).normalized;
            Vector3[] pos = new Vector3[count], nn = new Vector3[count]; float[] sky = new float[count], sun = new float[count];
            for (int y = 0; y < p.h; y++) for (int x = 0; x < p.w; x++) { pos[y * p.w + x] = p.origin + p.u * ((x + 0.5f) / p.w) + p.v * ((y + 0.5f) / p.h); nn[y * p.w + x] = n; }
            Sample(pos, nn, sky, sun, p.w);
            sky = Blur(Blur(sky, p.w, p.h), p.w, p.h); sun = Blur(sun, p.w, p.h);
            p.mat.SetTexture("_Light", SaveLight(p.path, sky, sun, p.w, p.h));
            EditorUtility.SetDirty(p.mat);
        }

        public static Texture2D SaveLight(string path, float[] sky, float[] sun, int w, int h)
        {
            Color32[] px = new Color32[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32((byte)(Mathf.Clamp01(sky[i]) * 255f), (byte)(Mathf.Clamp01(sun[i]) * 255f), 0, 255);
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false); t.SetPixels32(px);
            File.WriteAllBytes(path, t.EncodeToPNG()); Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path);
            TextureImporter ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.wrapMode = TextureWrapMode.Clamp; ti.mipmapEnabled = true; ti.npotScale = TextureImporterNPOTScale.None; ti.maxTextureSize = 2048; ti.alphaSource = TextureImporterAlphaSource.None;
            ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Média 4x4: apaga o padrão de sorteio dos raios.</summary>
        public static float[] Blur(float[] a, int w, int h)
        {
            float[] b = new float[a.Length];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float s = 0f;
                    for (int j = -2; j < 2; j++) for (int i = -2; i < 2; i++) s += a[Mathf.Clamp(y + j, 0, h - 1) * w + Mathf.Clamp(x + i, 0, w - 1)];
                    b[y * w + x] = s / 16f;
                }
            return b;
        }

        public static Texture2D Texture(string path)
        {
            TextureImporter ti = (TextureImporter)AssetImporter.GetAtPath(path);
            if (ti.anisoLevel != 8 || ti.wrapMode != TextureWrapMode.Repeat) { ti.anisoLevel = 8; ti.wrapMode = TextureWrapMode.Repeat; ti.mipmapEnabled = true; ti.SaveAndReimport(); }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
