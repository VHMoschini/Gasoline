using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Pincel dos mapas novos: formas simples com cor no vértice, juntas numa malha por célula do mapa e um
    /// material só (Gasoline/ToyFine). Um mapa inteiro sai em poucas chamadas de desenho.
    /// </summary>
    public class Paint
    {
        private class Bucket
        {
            public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            public readonly List<Vector2> uv = new List<Vector2>(), u2 = new List<Vector2>();   // u2 = metros na face
            public readonly List<Color32> c = new List<Color32>();
            public readonly List<int> t = new List<int>();
        }

        private readonly Dictionary<string, Bucket> _buckets = new Dictionary<string, Bucket>();
        private readonly float _cell;
        public int Triangles;
        /// <summary>Luz própria das próximas formas (0 a 1).</summary>
        public float glow;
        /// <summary>Material das próximas formas: quadro da folha NV_Mats (só o shader ToyMat lê).</summary>
        public int tex;
        public const int Liso = 0, Reboco = 1, Cantaria = 2, Telha = 3, Tabua = 4, Grama = 5, Rocha = 6, Areia = 7, Calcada = 8, Folha = 9, Concreto = 10, Coral = 11, Azulejo = 12, Pele = 13, Marmore = 14, Casca = 15;
        private float Glow { get { return Mathf.Clamp01(glow) + tex * 2f; } }
        /// <summary>Balanço ao vento, ou brilho, conforme o material.</summary>
        public float wind;
        /// <summary>Quanto o pé das formas escurece.</summary>
        public float shade = 0.22f;

        public Paint(float cell = 160f) { _cell = cell; }

        /// <summary>Material do cenário: grão, reflexo e luz assada (ToyFine). Com vento, uv.x balança; sem vento, uv.x é brilho.</summary>
        public static Material Mat(string mapId, float windAmount = 0f, float rim = 0.2f, string dir = "Assets/Generated/Maps/Materials/", string name = null)
        {
            if (name == null) MapAssets.EnsureFolder("Assets/Generated/Maps/Materials");
            Material m = ToyBatcher.Fine(dir, name ?? "NV_" + mapId, 0.07f, 0.07f, windAmount > 0f ? 0f : 1f, windAmount);
            m.shader = Shader.Find("Gasoline/ToyNovo");
            m.SetTexture("_Noise", Noise()); m.SetFloat("_Tile", 7f); m.SetFloat("_Grain", 0.07f); m.SetFloat("_Wear", 0.10f); m.SetFloat("_Macro", 0.22f); m.SetFloat("_Bump", 0.16f); m.SetFloat("_Cell", 0f);
            m.SetFloat("_Rim", rim); m.SetFloat("_Brush", 0f);
            return m;
        }

        /// <summary>Material com texturas por face (ToyMat). sea = fundo do mar, com a malha de luz.</summary>
        public static Material Rich(Material m, float tex = 1f, float relief = 1f, float macro = 0.22f, float sea = 0f)
        {
            m.shader = Shader.Find("Gasoline/ToyMat");
            m.SetTexture("_Mats", Mats()); m.SetTexture("_Noise", Noise()); m.SetFloat("_Tex", tex); m.SetFloat("_Relief", relief); m.SetFloat("_Macro", macro); m.SetFloat("_Tile", 7f);
            m.SetFloat("_Caustic", sea); m.SetFloat("_UseCaustics", sea > 0f ? 1f : 0f); if (sea > 0f) m.EnableKeyword("_CAUSTICS"); else m.DisableKeyword("_CAUSTICS");
            UnityEditor.EditorUtility.SetDirty(m); return m;
        }

        /// <summary>Folha de materiais (ArtSource/NovosMapas/materiais.py), importada como 16 quadros de 512.</summary>
        public static Texture2DArray Mats()
        {
            const string path = "Assets/Art/Novos/NV_Mats.png";
            TextureImporter ti = (TextureImporter)AssetImporter.GetAtPath(path);
            if (ti.textureShape != TextureImporterShape.Texture2DArray || ti.sRGBTexture)
            {
                TextureImporterSettings s = new TextureImporterSettings(); ti.ReadTextureSettings(s);
                s.textureShape = TextureImporterShape.Texture2DArray; s.flipbookColumns = 4; s.flipbookRows = 4; s.sRGBTexture = false; s.alphaIsTransparency = false; s.mipmapEnabled = true; s.wrapMode = TextureWrapMode.Repeat; s.aniso = 4; s.filterMode = FilterMode.Trilinear;
                ti.SetTextureSettings(s); ti.maxTextureSize = 2048;
                foreach (string os in new[] { "Android", "iPhone" }) { TextureImporterPlatformSettings q = ti.GetPlatformTextureSettings(os); q.overridden = true; q.maxTextureSize = 2048; q.format = TextureImporterFormat.ASTC_6x6; ti.SetPlatformTextureSettings(q); }
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2DArray>(path);
        }

        /// <summary>Coordenadas em metros no plano da face. round = superfície redonda: o rumo anda de 45 em 45 graus, para os vizinhos emendarem.</summary>
        private static void Metres(Bucket k, Vector3[] q, Vector3 n, bool round)
        {
            float h = Mathf.Sqrt(n.x * n.x + n.z * n.z); bool flat = h < 0.12f || (round && n.y > 0.55f);
            Vector3 o = flat ? Vector3.back : new Vector3(n.x / h, 0f, n.z / h);
            if (round && !flat) { float a = Mathf.Round(Mathf.Atan2(o.z, o.x) / (Mathf.PI / 4f)) * Mathf.PI / 4f; o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); }
            Vector3 t = new Vector3(-o.z, 0f, o.x);
            foreach (Vector3 v in q) k.u2.Add(flat ? new Vector2(v.x, v.z) : new Vector2(Vector3.Dot(v, t), Mathf.Abs(n.y) < 0.35f ? v.y : -Vector3.Dot(v, o) * (1f + 0.4f * Mathf.Abs(n.y))));
        }

        /// <summary>Textura de ruído dos mapas novos (ArtSource/NovosMapas/ruido.py): dado, não cor.</summary>
        public static Texture2D Noise()
        {
            const string path = "Assets/Art/Novos/NV_Noise.png";
            TextureImporter ti = (TextureImporter)AssetImporter.GetAtPath(path);
            if (ti.sRGBTexture || ti.wrapMode != TextureWrapMode.Repeat || ti.alphaIsTransparency) { ti.sRGBTexture = false; ti.alphaIsTransparency = false; ti.wrapMode = TextureWrapMode.Repeat; ti.mipmapEnabled = true; ti.anisoLevel = 4; ti.SaveAndReimport(); }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ---------- ruído ----------

        /// <summary>Soma de oitavas, de -1 a 1. scale = metros da ondulação maior.</summary>
        public static float Fbm(float x, float z, float scale, int octaves = 4, float seed = 0f)
        {
            float s = 0f, w = 1f, all = 0f, f = 1f / scale;
            for (int i = 0; i < octaves; i++) { s += (Mathf.PerlinNoise(x * f + seed + i * 17.3f + 500f, z * f - seed + i * 9.1f + 500f) * 2f - 1f) * w; all += w; w *= 0.5f; f *= 2.07f; }
            return s / all;
        }

        private static float Fbm3(Vector3 q, float seed) { return (Fbm(q.x + q.y * 0.7f, q.z - q.y * 0.6f, 1.3f, 3, seed) + Fbm(q.y, q.x - q.z, 1.1f, 2, seed + 40f)) * 0.6f; }

        /// <summary>Pedra: esfera deformada por ruído, com faces planas e topo mais claro. Cada semente dá uma pedra diferente.</summary>
        public void Rock(Vector3 center, Vector3 radii, Color color, float seed, float rough = 0.42f, int sides = 9, int rings = 6, Quaternion? turn = null)
        {
            Quaternion q = turn ?? Quaternion.identity;
            Vector3[,] v = new Vector3[sides + 1, rings + 1];
            for (int j = 0; j <= rings; j++) for (int i = 0; i <= sides; i++)
            {
                float a = Mathf.PI * 2f * (i % sides) / sides + (j % 2) * Mathf.PI / sides, b = Mathf.PI * j / rings;
                Vector3 d = new Vector3(Mathf.Cos(a) * Mathf.Sin(b), Mathf.Cos(b), Mathf.Sin(a) * Mathf.Sin(b));
                float r = 1f + Fbm3(d * 1.4f + Vector3.one * seed, seed) * rough * 1.6f;
                v[i, j] = center + q * Vector3.Scale(radii, d * r);
            }
            for (int j = 0; j < rings; j++) for (int i = 0; i < sides; i++)
            {
                Vector3 mid = (v[i, j] + v[i + 1, j + 1]) * 0.5f; float up = Mathf.Clamp01((mid.y - center.y) / Mathf.Max(0.01f, radii.y) * 0.5f + 0.5f);
                Color c = Dark(color, Mathf.Lerp(0.62f, 1.12f, up) * (1f + 0.10f * Fbm(mid.x * 3f, mid.z * 3f + mid.y, 7f, 2, seed)));
                if (j > 0) Tri(v[i, j], v[i + 1, j], v[i + 1, j + 1], mid - center, c);
                if (j < rings - 1) Tri(v[i, j], v[i + 1, j + 1], v[i, j + 1], mid - center, Dark(c, 0.95f));
            }
        }

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 dir, Color color)
        {
            Vector3 n = Vector3.Cross(b - a, c - a); if (n.sqrMagnitude < 1e-9f) return;
            if (Vector3.Dot(n, dir) < 0f) { Vector3 x = b; b = c; c = x; n = -n; }
            n.Normalize(); Bucket k = Get(a, 3); int s = k.v.Count;
            foreach (Vector3 q in new[] { a, b, c }) { k.v.Add(q); k.n.Add(n); k.c.Add(color); k.uv.Add(new Vector2(wind, Glow)); k.t.Add(s++); }
            Metres(k, new[] { a, b, c }, n, true);
            Triangles++;
        }

        /// <summary>
        /// Prédio procedural: embasamento com lojas, corpo com pilastras, sacadas ou faixas, recuo no alto, platibanda e telhado
        /// com caixa d'água e antena. seed decide a planta; far tira o que não se lê de longe.
        /// </summary>
        public void Block(Vector3 foot, Vector3 size, float yaw, Color wall, Color trim, Color glass, int seed, bool far)
        {
            System.Random r = new System.Random(seed * 7919 + 13); Func<float, float, float> R = (a, b) => a + (float)r.NextDouble() * (b - a); int body = tex;
            Quaternion q = Quaternion.Euler(0f, yaw, 0f); int kind = r.Next(4); float floor = far ? 6.4f : 3.6f, baseH = R(5f, 8f), y = 0f;
            int steps = size.y > 34f ? 1 + r.Next(3) : 1; float w = size.x, d = size.z, left = size.y - baseH;
            if (!far)
            {
                Box(foot + Vector3.up * baseH * 0.5f, new Vector3(w + 1f, baseH, d + 1f), q, trim);
                for (int s = 0; s < 4; s++)
                {
                    Quaternion t = q * Quaternion.Euler(0f, 90f * s, 0f); float half = (s % 2 == 0 ? w : d) * 0.5f, deep = (s % 2 == 0 ? d : w) * 0.5f + 0.56f; int n = Mathf.Max(2, Mathf.RoundToInt(half / 2.6f));
                    for (int i = 0; i < n; i++) { float x0 = -half + (i + 0.12f) * half * 2f / n, x1 = -half + (i + 0.88f) * half * 2f / n; tex = 0; Quad(foot + t * new Vector3(x0, 0.4f, -deep), foot + t * new Vector3(x0, baseH - 2f, -deep), foot + t * new Vector3(x1, baseH - 2f, -deep), foot + t * new Vector3(x1, 0.4f, -deep), Dark(glass, R(0.7f, 1.2f))); }
                    tex = body;
                }
            }
            y = far ? 0f : baseH; if (far) left = size.y;
            for (int k = 0; k < steps; k++)
            {
                float h = k == steps - 1 ? left : left * R(0.5f, 0.68f); left -= h;
                Box(foot + Vector3.up * (y + h * 0.5f), new Vector3(w, h, d), q, wall);
                for (int s = 0; s < 4; s++)
                {
                    Quaternion t = q * Quaternion.Euler(0f, 90f * s, 0f); float half = (s % 2 == 0 ? w : d) * 0.5f, deep = (s % 2 == 0 ? d : w) * 0.5f;
                    Action<float, float, float, float, float, Color> pane = (x0, x1, a, b, lift, c) => { tex = c == wall ? body : 0; Quad(foot + t * new Vector3(x0, a, -deep - lift), foot + t * new Vector3(x0, b, -deep - lift), foot + t * new Vector3(x1, b, -deep - lift), foot + t * new Vector3(x1, a, -deep - lift), c); tex = body; };
                    int bays = Mathf.Max(2, Mathf.RoundToInt(half / (far ? 4.4f : 2.7f))); float bay = half * 2f / bays;
                    if (kind == 3 && s % 2 == 1) { pane(-half * 0.16f, half * 0.16f, y + 1f, y + h - 1f, 0.05f, Dark(wall, 0.86f)); continue; }   // empena cega
                    if (kind == 1) for (int i = 0; i < bays; i++) pane(-half + (i + 0.2f) * bay, -half + (i + 0.8f) * bay, y + 1f, y + h - 1.4f, 0.05f, Dark(glass, R(0.8f, 1.15f)));
                    for (float z = y + 1f; z < y + h - floor * 0.7f; z += floor)
                    {
                        if (kind == 1) { pane(-half, half, z - 0.5f, z + 0.35f, 0.09f, Dark(trim, 0.95f)); continue; }
                        if (far || kind == 2) { pane(-half * 0.94f, half * 0.94f, z, z + floor * 0.52f, 0.05f, Dark(glass, R(0.85f, 1.12f))); continue; }
                        for (int i = 0; i < bays; i++) pane(-half + (i + 0.22f) * bay, -half + (i + 0.78f) * bay, z, z + floor * 0.56f, 0.05f, r.NextDouble() < 0.12 ? new Color(0.86f, 0.8f, 0.66f) : Dark(glass, R(0.75f, 1.2f)));
                        if (kind == 0 && s == 0) Box(foot + t * new Vector3(0f, z - 0.4f, -deep - 0.7f), new Vector3(half * 1.1f, 0.9f, 1.4f), t, trim);
                    }
                    if (kind != 1) for (int i = 0; i <= bays; i += far ? 2 : 1) pane(-half + i * bay - 0.28f, -half + i * bay + 0.28f, y, y + h, 0.12f, Dark(wall, 0.93f));
                }
                y += h; Box(foot + Vector3.up * (y + 0.35f), new Vector3(w + 0.9f, 1.1f, d + 0.9f), q, trim);
                w *= R(0.62f, 0.84f); d *= R(0.62f, 0.84f);
            }
            Vector3 roof = foot + Vector3.up * (y + 0.8f);
            Box(roof + q * new Vector3(R(-0.2f, 0.2f) * w, 1.6f, R(-0.2f, 0.2f) * d), new Vector3(w * 0.4f, 3.4f, d * 0.4f), q, Dark(wall, 0.88f));
            if (far) return;
            if (r.Next(2) == 0) Cone(roof + q * new Vector3(w * 0.3f, 0f, -d * 0.25f), 1.7f, 1.7f, 3f, 9, new Color(0.34f, 0.5f, 0.66f));
            for (int i = 0; i < 3; i++) Box(roof + q * new Vector3(R(-0.42f, 0.42f) * w, 0.5f, R(-0.42f, 0.42f) * d), new Vector3(1.8f, 1.2f, 1.4f), q, new Color(0.7f, 0.72f, 0.74f));
            if (r.Next(3) == 0) Bar(roof, roof + Vector3.up * R(6f, 12f), 0.4f, new Color(0.75f, 0.25f, 0.2f), 0.12f);
        }

        // ---------- corredor de corrida ----------

        /// <summary>Quanto um ponto invade o corredor da pista e para que lado sair (zero = livre). Ligado pelo NovosKit na malha do cenário.</summary>
        public Func<Vector3, Vector3> guard;
        /// <summary>Se há pista perto deste ponto, neste raio.</summary>
        public Func<Vector3, float, bool> close;
        public readonly Dictionary<string, int> Moved = new Dictionary<string, int>();

        // ---------- peças de kit (malha do Blender) ----------

        private class Part { public Vector3[] v, n; public Vector2[] uv, u2; public Color32[] c; public int[] t; }
        private static readonly Dictionary<Mesh, Part> _parts = new Dictionary<Mesh, Part>();
        public ToyBatcher kit;
        public readonly Dictionary<string, int> Used = new Dictionary<string, int>();

        /// <summary>Copia uma peça do kit para a malha do mapa. scale pode ser diferente por eixo.</summary>
        public void Piece(string name, Vector3 pos, Quaternion rot, Vector3 scale, float tint = 1f)
        {
            Mesh m = kit != null ? kit.MeshOf(name) : null;
            if (m == null) return;
            Part s;
            if (!_parts.TryGetValue(m, out s))
            {
                s = new Part { v = m.vertices, n = m.normals, uv = m.uv, u2 = m.uv2, c = m.colors32, t = m.triangles };
                _parts[m] = s;
            }
            Matrix4x4 x = Matrix4x4.TRS(pos, rot, scale), nm = x.inverse.transpose;
            if (guard != null && close(pos, Vector3.Scale(m.bounds.extents + Abs(m.bounds.center), scale).magnitude))
            {
                bool moved = false;
                for (int pass = 0; pass < 5; pass++)
                {
                    Vector3 worst = Vector3.zero;
                    foreach (Vector3 u in s.v) { Vector3 g = guard(x.MultiplyPoint3x4(u)); if (g.sqrMagnitude > worst.sqrMagnitude) worst = g; }
                    if (worst == Vector3.zero) break;
                    if (pass == 4) { Count(name + " (tirada)"); return; }
                    pos += worst * 1.08f; x = Matrix4x4.TRS(pos, rot, scale); moved = true;
                }
                if (moved) Count(name);
            }
            Bucket k = Get(pos, s.v.Length);
            int start = k.v.Count;
            for (int i = 0; i < s.v.Length; i++)
            {
                k.v.Add(x.MultiplyPoint3x4(s.v[i])); k.n.Add(nm.MultiplyVector(s.n[i]).normalized);
                k.uv.Add(s.uv.Length > i ? s.uv[i] : Vector2.zero); k.u2.Add(s.u2.Length > i ? new Vector2(s.u2[i].x * scale.x, s.u2[i].y * scale.y) : Vector2.zero);
                Color32 c = s.c[i];
                k.c.Add(new Color32((byte)Mathf.Min(255f, c.r * tint), (byte)Mathf.Min(255f, c.g * tint), (byte)Mathf.Min(255f, c.b * tint), 255));
            }
            for (int i = 0; i < s.t.Length; i++) k.t.Add(start + s.t[i]);
            Triangles += s.t.Length / 3;
            int had; Used.TryGetValue(name, out had); Used[name] = had + s.t.Length / 3;
        }

        public void Piece(string name, Vector3 pos, Quaternion rot, float scale = 1f, float tint = 1f) { Piece(name, pos, rot, Vector3.one * scale, tint); }

        private void Count(string name) { int n; Moved.TryGetValue(name, out n); Moved[name] = n + 1; }
        private static Vector3 Abs(Vector3 v) { return new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z)); }

        private Bucket Get(Vector3 p, int extra)
        {
            string id = Mathf.FloorToInt(p.x / _cell) + "_" + Mathf.FloorToInt(p.z / _cell);
            Bucket b;
            int part = 0;
            while (_buckets.TryGetValue(id + "_" + part, out b) && b.v.Count + extra > 65000) part++;
            if (b == null) _buckets[id + "_" + part] = b = new Bucket();
            return b;
        }

        private static Color Dark(Color c, float k) { return new Color(c.r * k, c.g * k, c.b * k, 1f); }

        /// <summary>Quadrilátero com cor por canto. A normal é a de quem vê a, b, c, d no sentido horário.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ca, Color cb, Color cc, Color cd)
        {
            Bucket k = Get((a + c) * 0.5f, 4);
            int s = k.v.Count;
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-8f) n = Vector3.Cross(c - a, d - a);
            n.Normalize();
            k.v.Add(a); k.v.Add(b); k.v.Add(c); k.v.Add(d);
            k.c.Add(ca); k.c.Add(cb); k.c.Add(cc); k.c.Add(cd);
            for (int i = 0; i < 4; i++) { k.n.Add(n); k.uv.Add(new Vector2(wind, Glow)); }
            Metres(k, new[] { a, b, c, d }, n, false);
            k.t.Add(s); k.t.Add(s + 1); k.t.Add(s + 2); k.t.Add(s); k.t.Add(s + 2); k.t.Add(s + 3);
            Triangles += 2;
        }

        /// <summary>Quadrilátero com normal por canto: superfície redonda.</summary>
        public void Soft(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd, Color ca, Color cb, Color cc, Color cd)
        {
            Bucket k = Get((a + c) * 0.5f, 4);
            int s = k.v.Count;
            k.v.Add(a); k.v.Add(b); k.v.Add(c); k.v.Add(d);
            k.n.Add(na.normalized); k.n.Add(nb.normalized); k.n.Add(nc.normalized); k.n.Add(nd.normalized);
            k.c.Add(ca); k.c.Add(cb); k.c.Add(cc); k.c.Add(cd);
            for (int i = 0; i < 4; i++) k.uv.Add(new Vector2(wind, Glow));
            Metres(k, new[] { a, b, c, d }, (na + nb + nc + nd).normalized, true);
            k.t.Add(s); k.t.Add(s + 1); k.t.Add(s + 2); k.t.Add(s); k.t.Add(s + 2); k.t.Add(s + 3);
            Triangles += 2;
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color) { Quad(a, b, c, d, color, color, color, color); }

        /// <summary>Quadrilátero que olha para o lado de dir, em qualquer ordem de cantos.</summary>
        public void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 dir, Color ab, Color cd)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), dir) >= 0f) Quad(a, b, c, d, ab, ab, cd, cd);
            else Quad(d, c, b, a, cd, cd, ab, ab);
        }

        public void Box(Vector3 center, Vector3 size, Quaternion q, Color color)
        {
            Vector3 h = size * 0.5f;
            Vector3[] p = new Vector3[8];
            for (int i = 0; i < 8; i++)
                p[i] = center + q * new Vector3((i & 1) == 0 ? -h.x : h.x, (i & 2) == 0 ? -h.y : h.y, (i & 4) == 0 ? -h.z : h.z);
            Color lo = Dark(color, 1f - shade);
            Quad(p[2], p[6], p[7], p[3], color);
            Quad(p[0], p[1], p[5], p[4], Dark(color, 0.6f));
            Quad(p[0], p[2], p[3], p[1], lo, color, color, lo);
            Quad(p[5], p[7], p[6], p[4], lo, color, color, lo);
            Quad(p[4], p[6], p[2], p[0], lo, color, color, lo);
            Quad(p[1], p[3], p[7], p[5], lo, color, color, lo);
        }

        public void Box(Vector3 center, Vector3 size, Color color) { Box(center, size, Quaternion.identity, color); }
        public void Box(Vector3 center, Vector3 size, float yaw, Color color) { Box(center, size, Quaternion.Euler(0f, yaw, 0f), color); }

        /// <summary>Barra reta entre dois pontos.</summary>
        public void Bar(Vector3 a, Vector3 b, float thick, Color color, float thickEnd = -1f)
        {
            Vector3 d = b - a;
            if (d.sqrMagnitude < 0.0001f) return;
            Quaternion q = Quaternion.LookRotation(d, Mathf.Abs(d.normalized.y) > 0.98f ? Vector3.forward : Vector3.up);
            float e = thickEnd < 0f ? thick : thickEnd;
            Vector3 r = q * Vector3.right, u = q * Vector3.up;
            Vector3[] s = { -r - u, -r + u, r + u, r - u };
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = s[i] * 0.5f, n = s[(i + 1) % 4] * 0.5f;
                Quad(a + p * thick, b + p * e, b + n * e, a + n * thick, color);
            }
            Quad(b + s[0] * e * 0.5f, b + s[3] * e * 0.5f, b + s[2] * e * 0.5f, b + s[1] * e * 0.5f, color);
        }

        /// <summary>Tronco de cone de pé, com q opcional (o eixo é o Y de q).</summary>
        public void Cone(Vector3 foot, float bottom, float top, float height, int sides, Color color, Quaternion? turn = null)
        {
            Quaternion q = turn ?? Quaternion.identity;
            Vector3 up = q * Vector3.up * height;
            Color lo = Dark(color, 1f - shade);
            for (int i = 0; i < sides; i++)
            {
                float a = Mathf.PI * 2f * i / sides, b = Mathf.PI * 2f * (i + 1) / sides;
                Vector3 da = q * new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), db = q * new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b));
                Vector3 lean = q * Vector3.up * ((bottom - top) / Mathf.Max(0.01f, height));
                Soft(foot + db * bottom, foot + da * bottom, foot + up + da * top, foot + up + db * top, db + lean, da + lean, da + lean, db + lean, lo, lo, color, color);
                if (top > 0.01f) Quad(foot + up, foot + up + db * top, foot + up + da * top, foot + up, color);
            }
        }

        /// <summary>Elipsoide de poucas faces, com sombra na barriga.</summary>
        public void Ball(Vector3 center, Vector3 radii, Color color, int sides = 10, int rings = 6, Quaternion? turn = null, float from = 0f, float to = 1f)
        {
            Quaternion q = turn ?? Quaternion.identity;
            System.Func<int, int, Vector3> at = (i, j) =>
            {
                float a = Mathf.PI * 2f * i / sides, b = Mathf.PI * Mathf.Lerp(from, to, j / (float)rings);
                return center + q * Vector3.Scale(radii, new Vector3(Mathf.Cos(a) * Mathf.Sin(b), Mathf.Cos(b), Mathf.Sin(a) * Mathf.Sin(b)));
            };
            for (int j = 0; j < rings; j++)
            {
                Color hi = Dark(color, Mathf.Lerp(1.04f, 1f - shade * 1.4f, j / (float)rings)), lo = Dark(color, Mathf.Lerp(1.04f, 1f - shade * 1.4f, (j + 1f) / rings));
                System.Func<Vector3, Vector3> nor = w => { Vector3 l = Quaternion.Inverse(q) * (w - center); return q * new Vector3(l.x / (radii.x * radii.x), l.y / (radii.y * radii.y), l.z / (radii.z * radii.z)); };
                for (int i = 0; i < sides; i++)
                {
                    Vector3 a = at(i, j), b = at(i + 1, j), c = at(i + 1, j + 1), d = at(i, j + 1);
                    Soft(a, b, c, d, nor(a), nor(b), nor(c), nor(d), hi, hi, lo, lo);
                }
            }
        }

        /// <summary>Telhado de duas águas em cima de uma caixa: base no centro de baixo.</summary>
        public void Roof(Vector3 foot, Vector3 size, Quaternion q, Color color)
        {
            float x = size.x * 0.5f, z = size.z * 0.5f;
            Vector3 a = foot + q * new Vector3(-x, 0f, -z), b = foot + q * new Vector3(x, 0f, -z), c = foot + q * new Vector3(x, 0f, z), d = foot + q * new Vector3(-x, 0f, z);
            Vector3 e = foot + q * new Vector3(0f, size.y, -z), f = foot + q * new Vector3(0f, size.y, z);
            Quad(a, d, f, e, color); Quad(c, b, e, f, color);
            Quad(a, e, b, b, Dark(color, 0.8f)); Quad(c, f, d, d, Dark(color, 0.8f));
        }

        /// <summary>
        /// Prédio: caixa com faixas de janela. style 0 = faixas corridas, 1 = janelas soltas, 2 = vidro com montantes.
        /// </summary>
        public void Tower(Vector3 foot, Vector3 size, float yaw, Color wall, Color glass, int style, float floor = 3.6f)
        {
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            int body = tex; if (style == 2) tex = 0;
            Box(foot + Vector3.up * size.y * 0.5f, size, q, style == 2 ? glass : wall); tex = 0;
            for (int side = 0; side < 4; side++)
            {
                Quaternion s = q * Quaternion.Euler(0f, 90f * side, 0f);
                float w = side % 2 == 0 ? size.x : size.z, d = (side % 2 == 0 ? size.z : size.x) * 0.5f + 0.06f;
                System.Action<float, float, float, float, Color> pane = (x0, x1, y0, y1, c) =>
                    Quad(foot + s * new Vector3(x0, y0, -d), foot + s * new Vector3(x0, y1, -d), foot + s * new Vector3(x1, y1, -d), foot + s * new Vector3(x1, y0, -d), c);
                float edge = w * 0.5f - 0.8f;
                if (style == 2)
                {
                    for (float x = -edge; x <= edge + 0.1f; x += Mathf.Max(3f, edge * 0.5f)) pane(x - 0.25f, x + 0.25f, 0f, size.y, wall);
                    for (float y = floor * 2f; y < size.y; y += floor * 3f) pane(-w * 0.5f, w * 0.5f, y, y + 0.5f, wall);
                    continue;
                }
                for (float y = floor + 0.6f; y < size.y - 1.5f; y += floor)
                {
                    if (style == 0) { pane(-edge, edge, y, y + floor * 0.5f, glass); continue; }
                    int n = Mathf.Max(1, Mathf.RoundToInt(edge * 2f / 4.2f));
                    for (int i = 0; i < n; i++) { float x = -edge + (i + 0.5f) * edge * 2f / n; pane(x - 0.75f, x + 0.75f, y, y + floor * 0.55f, glass); }
                }
            }
            tex = body;
        }

        public List<GameObject> Flush(string mapId, Transform parent, string group, Material mat)
        {
            List<GameObject> made = new List<GameObject>();
            foreach (KeyValuePair<string, Bucket> e in _buckets)
                made.Add(ToyBatcher.Renderer(group + "_" + e.Key, MapAssets.SaveMesh(ToMesh(e.Value, Vector3.zero), mapId, group + "_" + e.Key), mat, parent));
            _buckets.Clear();
            return made;
        }

        /// <summary>Peça solta, que se mexe: tudo o que foi pintado (em torno da origem) vira um objeto só.</summary>
        public GameObject Loose(string mapId, string name, Material mat, Transform parent, Vector3 pos, Quaternion rot)
        {
            Bucket all = new Bucket();
            foreach (Bucket b in _buckets.Values)
            {
                int s = all.v.Count;
                all.v.AddRange(b.v); all.n.AddRange(b.n); all.uv.AddRange(b.uv); all.u2.AddRange(b.u2); all.c.AddRange(b.c);
                foreach (int i in b.t) all.t.Add(s + i);
            }
            _buckets.Clear();
            GameObject go = ToyBatcher.Renderer(name, MapAssets.SaveMesh(ToMesh(all, Vector3.zero), mapId, name), mat, parent);
            go.isStatic = false;
            go.transform.SetPositionAndRotation(pos, rot);
            return go;
        }

        /// <summary>Outra cópia de uma peça solta, com a mesma malha.</summary>
        public static GameObject Copy(GameObject from, string name, Vector3 pos, Quaternion rot, float scale = 1f)
        {
            GameObject go = Object.Instantiate(from, from.transform.parent);
            go.name = name;
            go.transform.SetPositionAndRotation(pos, rot);
            go.transform.localScale = from.transform.localScale * scale;
            return go;
        }

        private static Mesh ToMesh(Bucket b, Vector3 origin)
        {
            Mesh m = new Mesh();
            if (b.v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(b.v); m.SetNormals(b.n); m.SetUVs(0, b.uv); m.SetUVs(1, b.u2); m.SetColors(b.c); m.SetTriangles(b.t, 0);
            m.RecalculateBounds();
            return m;
        }
    }
}
