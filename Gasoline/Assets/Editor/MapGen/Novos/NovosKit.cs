using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Gasoline.Combat;
using Gasoline.Kaiju;
using Gasoline.Proposals;
using Gasoline.Track;
using K = Gasoline.EditorTools.ProposalKit;
using Object = UnityEngine.Object;

namespace Gasoline.EditorTools
{
    /// <summary>Peças comuns dos mapas novos: céu, muretas, saias da pista, túnel, salto com rota própria e cidade.</summary>
    public class NovosKit
    {
        public readonly MapBuildContext ctx;
        public readonly MapBlueprint bp;
        public readonly string id;
        public readonly Paint p = new Paint();
        public readonly Material mat;
        public readonly Transform root;
        public readonly float edge;
        private readonly List<SceneryMotion.Item> _motion = new List<SceneryMotion.Item>();
        private readonly List<Vector3> _used = new List<Vector3>();   // x, z, raio

        public const string Art = "Assets/Art/Novos/";
        public float depth = 0.6f;
        private string _road;
        private readonly List<GameObject> _bake = new List<GameObject>();

        /// <summary>kit = nome do FBX em Assets/Art/Novos (sem extensão), prefix = começo do nome das peças e das texturas.</summary>
        public NovosKit(MapBuildContext c, float wind = 0f, float rim = 0.2f, string kit = null, string prefix = null)
        {
            ctx = c; bp = c.blueprint; id = bp.trackId;
            if (kit != null) p.kit = new ToyBatcher(Art, kit + ".fbx", prefix + "_", prefix + "_Kit", 160f, "Gasoline/ToyFine");
            mat = kit != null ? Paint.Mat(id, wind, rim, Art, prefix + "_Kit") : Paint.Mat(id, wind, rim);
            _road = prefix;
            root = c.PlaceEmpty("Scenery", Vector3.zero, Quaternion.identity, c.root).transform;   // fora do DECOR: o otimizador de lá prende no lugar tudo o que se mexe
            edge = c.HalfWidth + bp.shoulderWidth;
            web = new RoadWeb(c);
            foreach (TrackBranch br in c.track.branches)
            {
                List<Vector3> a = new List<Vector3>(), t = new List<Vector3>();
                foreach (TrackNode n in br.nodes) { a.Add(n.position); t.Add(n.forward); }
                web.Add(br.routeId, a, t, br.nodes[0].width);
            }
            p.guard = Inside; p.close = (q, r) => ctx.MinDistanceToRoads(q) < r + edge + 1f;
        }

        /// <summary>
        /// Regra dos mapas novos: nada do cenário entra no corredor (asfalto, zebra e mureta, até 6 m de altura, onde a câmera
        /// passa). Devolve o empurrão para fora. O que fica na pista de propósito é peça solta, com reação própria.
        /// </summary>
        private Vector3 Inside(Vector3 q)
        {
            Vector3 worst = Vector3.zero;
            foreach (RoadWeb.Lane l in AllLanes())
            {
                float y, off = l.Off(q, out y, 6f); if (Mathf.Abs(off) > l.Edge + 0.9f || q.y < y + 0.25f || q.y > y + 6f) continue;
                float need = l.Edge + 0.95f - Mathf.Abs(off); if (need * need <= worst.sqrMagnitude) continue;
                int best = 0; float d = 1e9f; for (int i = 0; i < l.pts.Count; i++) { float x = l.pts[i].x - q.x, z = l.pts[i].z - q.z, e = x * x + z * z; if (e < d) { d = e; best = i; } }
                worst = l.right[best] * (off < 0f ? -need : need);
            }
            return worst;
        }

        public static Color C(int hex) { return new Color((hex >> 16 & 255) / 255f, (hex >> 8 & 255) / 255f, (hex & 255) / 255f, 1f); }
        public static Quaternion Yaw(float y) { return Quaternion.Euler(0f, y, 0f); }

        public static void Detour(MapBlueprint bp, string routeId, float width, Vector3 from, Vector3 to, Vector3[] mid)
        {
            DetourSpec d = new DetourSpec();
            d.routeId = routeId; d.width = width; d.checkpoints = 0; d.gateAtEntry = false; d.alternate = true;
            d.entryT = K.TNear(bp, from); d.exitT = K.TNear(bp, to);
            d.controlPoints = mid;
            bp.detours.Add(d);
            bp.checkpointSkips.Add(new SegmentRange(d.entryT, d.exitT));
        }

        public Paint New() { return new Paint { kit = p.kit }; }
        public void Env(Color high, Color low) { mat.SetColor("_EnvHigh", high); mat.SetColor("_EnvLow", low); }
        public RouteChooser ChooserOf(string routeId) { return ctx.trackRoot.Find("Chooser_" + routeId).GetComponent<RouteChooser>(); }

        /// <summary>
        /// Muro que fecha uma boca de rota até o acontecimento: preenche a abertura na beirada da pista principal.
        /// where diz quais pontos da beirada fazem parte da abertura. Para abrir, desligue o objeto.
        /// </summary>
        public GameObject Gate(string name, Func<Vector3, bool> where, float height, Color a, Color b)
        {
            GameObject go = ctx.PlaceEmpty("Gate_" + name, Vector3.zero, Quaternion.identity, ctx.trackRoot);
            Paint own = New();
            int n = 0;
            foreach (RoadWeb.Run r in web.Runs(web.main, edge, q => where(q) ? -web.Free(web.main, q) : -1f, 4))
            {
                if (Vector3.Distance(r.a, r.b) < 0.35f) continue;
                K.Wall(ctx, "Solid", r.a, r.b, bp.wallHeight + 1f, ctx.wallMaterial, go.transform);
                go.transform.GetChild(go.transform.childCount - 1).GetComponent<Renderer>().enabled = false;
                own.Bar(r.a + r.ra * 0.4f + Vector3.up * 0.55f, r.b + r.rb * 0.4f + Vector3.up * 0.55f, 1.1f, n++ % 2 == 0 ? a : b);
            }
            Loose(own, "GateLook_" + name, Vector3.zero, Quaternion.identity, go.transform);
            return go;
        }

        public Func<Vector3, bool> Mouth(int corridor)
        {
            return q => { float y; return Mathf.Abs(web.side[corridor].Off(q, out y)) < web.side[corridor].Edge + 0.1f; };
        }

        /// <summary>Terreno em grade, com normais suaves. skip tira quadrados (mar, buraco).</summary>
        public void Land(float x0, float z0, int nx, int nz, float step, Func<float, float, float> height, Func<Vector3, float, Color> color, Func<Vector3, float, bool> skip, Func<Vector3, float, int> kind = null)
        {
            float[,] h = new float[nx + 3, nz + 3];
            for (int i = 0; i < nx + 3; i++) for (int j = 0; j < nz + 3; j++) h[i, j] = height(x0 + (i - 1) * step, z0 + (j - 1) * step);
            Func<int, int, Vector3> at = (i, j) => new Vector3(x0 + i * step, h[i + 1, j + 1], z0 + j * step);
            Func<int, int, Vector3> nor = (i, j) => new Vector3(h[i, j + 1] - h[i + 2, j + 1], 2f * step, h[i + 1, j] - h[i + 1, j + 2]).normalized;
            Color[,] c = new Color[nx + 1, nz + 1];
            for (int i = 0; i <= nx; i++) for (int j = 0; j <= nz; j++) c[i, j] = color(at(i, j), nor(i, j).y);
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    float top = Mathf.Max(Mathf.Max(at(i, j).y, at(i + 1, j).y), Mathf.Max(at(i, j + 1).y, at(i + 1, j + 1).y));
                    if (skip != null && skip((at(i, j) + at(i + 1, j + 1)) * 0.5f, top)) continue;
                    if (kind != null) p.tex = kind((at(i, j) + at(i + 1, j + 1)) * 0.5f, (nor(i, j).y + nor(i + 1, j + 1).y) * 0.5f);
                    p.Soft(at(i, j), at(i, j + 1), at(i + 1, j + 1), at(i + 1, j), nor(i, j), nor(i, j + 1), nor(i + 1, j + 1), nor(i + 1, j), c[i, j], c[i, j + 1], c[i + 1, j + 1], c[i + 1, j]);
                }
            p.tex = 0;
        }

        /// <summary>Altura das pistas por perto (média pesada pela distância) e a que distância está a mais próxima.</summary>
        public static float Near(IList<Vector3> nodes, float x, float z, out float best)
        {
            float w = 0f, sum = 0f; best = 9999f;
            for (int i = 0; i < nodes.Count; i++)
            {
                float dx = nodes[i].x - x, dz = nodes[i].z - z, d2 = dx * dx + dz * dz;
                if (d2 < best) best = d2;
                float u = 1f / (0.2f + d2 * d2 * 1e-4f);
                w += u; sum += u * nodes[i].y;
            }
            best = Mathf.Sqrt(best);
            return sum / w;
        }

        /// <summary>Pórtico da largada: duas torres e faixa quadriculada, sem nome de lugar.</summary>
        public void Start(Color body, Color a, Color b, int tex = 0)
        {
            Quaternion q = Quaternion.LookRotation(K.Flat(ctx.NodeFwd(0))); float half = edge + 1.4f; Vector3 o = ctx.NodePos(0);
            Func<float, float, float, Vector3> at = (x, y, z) => o + q * new Vector3(x, y, z);
            p.tex = tex;
            foreach (float s in new[] { -1f, 1f }) { p.Box(at(s * half, 4.5f, 0f), new Vector3(1.7f, 12f, 1.7f), q, body); p.Box(at(s * half, 10.9f, 0f), new Vector3(2.3f, 0.8f, 2.3f), q, a); }
            p.Box(at(0f, 9.6f, 0f), new Vector3(half * 2f, 3.4f, 1.1f), q, body); p.tex = 0;
            const int n = 18; float w = (half * 2f - 2f) / n;
            foreach (float z in new[] { -0.6f, 0.6f }) for (int i = 0; i < n; i++) for (int j = 0; j < 2; j++)
            { float x0 = -half + 1f + i * w, y0 = 8.4f + j * 1.2f; Color c = (i + j) % 2 == 0 ? a : b; p.Face(at(x0, y0, z), at(x0 + w, y0, z), at(x0 + w, y0 + 1.2f, z), at(x0, y0 + 1.2f, z), q * Vector3.forward * z, c, c); }
            p.glow = 1f; for (int i = 0; i < 5; i++) p.Ball(at((i - 2) * 2.4f, 7.55f, -0.5f), Vector3.one * 0.5f, C(0x59f08a), 10, 6); p.glow = 0f;
            p.Box(at(0f, 7.55f, 0f), new Vector3(13f, 1.3f, 0.7f), q, C(0x26262c));
        }

        // ---------- céu e chão ----------

        public Material Sky(string shader, Color top, Color mid, Color horizon, string dirName = "_SunDir", Vector3? dir = null)
        {
            Material m = ToyBatcher.Mat("Assets/Generated/Maps/Materials/", "NV_" + id + "_Sky", shader);
            m.SetColor("_Top", top); m.SetColor("_Mid", mid); m.SetColor("_Horizon", horizon);
            m.SetVector(dirName, dir ?? -ctx.sun.transform.forward);
            RenderSettings.skybox = m;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = bp.ambientColor;
            ctx.mainCamera.clearFlags = CameraClearFlags.Skybox;
            return m;
        }

        public void HideGround() { ctx.root.Find("Ground").GetComponent<Renderer>().enabled = false; }

        public void Sea(float y, float size, Color near, Color far, float glint = 0.5f, float scale = 0.12f)
        {
            Material m = ToyBatcher.Mat("Assets/Generated/Maps/Materials/", "NV_" + id + "_Sea", "Gasoline/SimpleSea");
            m.SetColor("_Deep", near); m.SetColor("_Far", far); m.SetFloat("_Glint", glint); m.SetFloat("_Scale", scale); m.SetTexture("_Noise", Paint.Noise());
            GameObject go = ToyBatcher.Renderer("Sea", MapAssets.SaveMesh(MeshKit.BuildGround(size, 8, 0f), id, "Sea"), m, root);
            go.transform.position = new Vector3(0f, y, 0f);
        }

        public Color Shade(Color c, float amount) { float k = 1f + ctx.Range(-amount, amount); return new Color(c.r * k, c.g * k, c.b * k, 1f); }
        public Color Pick(Color[] all) { return all[ctx.rng.Next(all.Length)]; }

        // ---------- pista ----------

        public readonly RoadWeb web;

        public static Vector3 Right(Vector3 fwd) { return Vector3.Cross(Vector3.up, fwd).normalized; }
        public bool Open(Vector3 v) { return ctx.InsideDetour(v, 0.5f) || ctx.InsideWallGap(v); }

        private IEnumerable<RoadWeb.Lane> AllLanes() { yield return web.main; foreach (RoadWeb.Lane l in web.side) yield return l; }

        /// <summary>Calçada por fora da mureta da pista principal, aparada na boca das rotas.</summary>
        public void Walk(float wide, Color color)
        {
            foreach (RoadWeb.Run r in web.Runs(web.main, edge + 0.7f, q => web.ToSide(q) - web.main.sh - 1f, 3))
            {
                Vector3 up = Vector3.up * 0.12f, a = r.a + up, b = r.b + up, c = b + r.rb * (wide - 0.7f), d = a + r.ra * (wide - 0.7f);
                Func<Vector3, Vector3, Vector3> trim = (i, o) => { for (int k = 0; k < 6 && web.ToSide(o) < web.main.sh + 1f; k++) o = Vector3.Lerp(o, i, 0.4f); return o; };
                c = trim(b, c); d = trim(a, d); p.tex = Paint.Calcada;
                p.Face(a, b, c, d, Vector3.up, color, color); p.Face(d, c, c + Vector3.down * 0.9f, d + Vector3.down * 0.9f, r.ra, color, color);
            }
            p.tex = 0;
        }

        /// <summary>Lateral da pista até o chão, contínua entre a principal e as rotas. slope = quanto abre por metro de altura (0 = parede).</summary>
        public void SkirtAll(Func<Vector3, float> floor, float slope, Color top, Color low, float extra = 0f, bool under = false)
        {
            p.tex = skirtTex;
            foreach (RoadWeb.Lane l in AllLanes())
            {
                RoadWeb.Lane own = l;
                foreach (RoadWeb.Run r in web.Runs(l, l.Edge, q => web.Free(own, q)))
                {
                    Vector3 u = r.a + r.ra * (extra + 0.9f) + Vector3.down * 0.2f, v = r.b + r.rb * (extra + 0.9f) + Vector3.down * 0.2f;
                    float hu = u.y - floor(u), hv = v.y - floor(v);
                    if (hu < 0.05f && hv < 0.05f) continue;
                    Vector3 du = u + r.ra * hu * slope + Vector3.down * hu, dv = v + r.rb * hv * slope + Vector3.down * hv;
                    p.Face(u, v, dv, du, r.ra + Vector3.up * 0.2f, top, low);
                }
                if (!under) continue;
                for (int i = 0; i < l.Segs; i++)   // fundo da laje, de fora a fora
                {
                    float w = l.Edge + 0.9f + extra; Vector3 a = l.Flat(i, 0f, -w), b = l.Flat(i, 0f, w), c = l.Flat(i, 1f, w), d = l.Flat(i, 1f, -w);
                    a.y = floor(a + Vector3.down * 0.2f); b.y = floor(b + Vector3.down * 0.2f); c.y = floor(c + Vector3.down * 0.2f); d.y = floor(d + Vector3.down * 0.2f);
                    if (!l.main && web.ToMain(l.pts[i]) < l.Edge) continue;
                    p.Face(a, b, c, d, Vector3.down, low, low);
                }
            }
            p.tex = 0;
        }
        /// <summary>Material da lateral da pista e dos pilares.</summary>
        public int skirtTex = Paint.Concreto;

        /// <summary>Amortecedor listrado na ponta entre a pista e a rota: mostra de longe onde o caminho se divide.</summary>
        public void Noses(Color a, Color b)
        {
            foreach (KeyValuePair<Vector3, Vector3> n in web.Noses())
            {
                Vector3 at = n.Key + n.Value * 1.5f;                 for (int i = 0; i < 4; i++) p.Cone(at + Vector3.up * (0.4f * i - 0.1f), 0.95f, 0.95f, 0.4f, 14, i % 2 == 0 ? a : b);
                p.Cone(at + Vector3.up * 1.5f, 0.95f, 0.5f, 0.18f, 14, b);
            }
        }

        public void Pillars(IList<Vector3> line, float every, float groundY, Color color, Vector3 size, Func<Vector3, bool> skip = null)
        {
            float walked = every; p.tex = skirtTex;
            for (int i = 1; i < line.Count; i++)
            {
                walked += Vector3.Distance(line[i], line[i - 1]);
                Vector3 q = line[i];
                float h = q.y - 1.6f - groundY;
                if (walked < every || h < 2.5f || (skip != null && skip(q))) continue;
                walked = 0f;
                Quaternion r = Quaternion.LookRotation(K.Flat(q - line[i - 1]));
                p.Box(new Vector3(q.x, groundY + h * 0.5f, q.z), new Vector3(size.x, h, size.z), r, color);
                p.Box(new Vector3(q.x, q.y - 2.2f, q.z), new Vector3(edge * 1.7f, 1.4f, size.z * 1.3f), r, color);
            }
            p.tex = 0;
        }

        /// <summary>Ponto da abóbada: parede quase reta até a altura da câmera e teto arredondado. a = 0 direita, pi esquerda.</summary>
        public Vector3 Vault(int i, float a, float half, float height)
        {
            float x = Mathf.Cos(a), y = Mathf.Max(0f, Mathf.Sin(a));
            return ctx.NodePos(i) + ctx.NodeRight(i) * Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), 0.42f) * half + Vector3.up * (Mathf.Pow(y, 0.8f) * height - 0.4f);
        }

        /// <summary>Arcos em volta da pista de um nó a outro. solid = casca inteira (túnel); senão só aros (vidro).</summary>
        public void Tunnel(int from, int to, float half, float height, bool solid, int ringEvery, Color inner, Color outer, Color ring, float ringGlow, Paint into = null)
        {
            Paint p = into ?? this.p;
            const int n = 10;
            Func<int, int, float, Vector3> at = (i, k, grow) =>
            {
                float a = Mathf.PI * k / n;
                return Vault(i, a, half + grow, height + grow);
            };
            for (int i = from; i < to; i++)
                for (int k = 0; k < n; k++)
                {
                    Vector3 mid = (at(i, k, 0f) + at(i, k + 1, 0f)) * 0.5f, inward = ctx.NodePos(i) + Vector3.up * 3f - mid;
                    if (solid)
                    {
                        p.Face(at(i, k, 0f), at(i, k + 1, 0f), at(i + 1, k + 1, 0f), at(i + 1, k, 0f), inward, inner, inner);
                        p.Face(at(i, k, 1.5f), at(i, k + 1, 1.5f), at(i + 1, k + 1, 1.5f), at(i + 1, k, 1.5f), -inward, outer, outer);
                    }
                    if ((i - from) % ringEvery != 0) continue;
                    p.glow = ringGlow;
                    Vector3 f = ctx.NodeFwd(i) * 0.5f;
                    p.Face(at(i, k, -0.35f) - f, at(i, k + 1, -0.35f) - f, at(i, k + 1, -0.35f) + f, at(i, k, -0.35f) + f, inward, ring, ring);
                    if (!solid || i == from) p.Face(at(i, k, -0.35f) - f, at(i, k + 1, -0.35f) - f, at(i, k + 1, solid ? 2.2f : 0.5f) - f, at(i, k, solid ? 2.2f : 0.5f) - f, -f, ring, ring);
                    if (!solid || i + ringEvery >= to) p.Face(at(i, k, -0.35f) + f, at(i, k + 1, -0.35f) + f, at(i, k + 1, solid ? 2.2f : 0.5f) + f, at(i, k, solid ? 2.2f : 0.5f) + f, f, ring, ring);
                    p.glow = 0f;
                }
        }

        // ---------- rotas ----------

        /// <summary>Registra uma rota alternativa montada à mão, sem asfalto próprio.</summary>
        public void Free(TrackBranch br) { ctx.track.branches.Add(br); }

        // ---------- lugar livre ----------

        public bool Free(Vector3 q, float radius, float roadGap = 2f)
        {
            if (ctx.MinDistanceToRoads(q) < radius + edge + roadGap) return false;
            foreach (Vector3 u in _used) if (new Vector2(u.x - q.x, u.y - q.z).sqrMagnitude < (u.z + radius) * (u.z + radius)) return false;
            return true;
        }

        public void Take(Vector3 q, float radius) { _used.Add(new Vector3(q.x, q.z, radius)); }

        /// <summary>Fileira de construções dos dois lados da pista. build(pé, frente para a pista, largura, profundidade).</summary>
        public void Row(int from, int to, float setback, Vector2 width, Vector2 depth, Func<int, bool> skip, Action<Vector3, Quaternion, float, float> build)
        {
            foreach (float s in new[] { -1f, 1f })
            {
                float walked = 0f, next = 0f;
                for (int i = from; i < to; i++)
                {
                    walked += Vector3.Distance(ctx.NodePos(i), ctx.NodePos(i + 1));
                    if (walked < next || (skip != null && skip(ctx.Wrap(i)))) continue;
                    float w = ctx.Range(width.x, width.y), d = ctx.Range(depth.x, depth.y), r = Mathf.Max(w, d) * 0.5f;
                    Vector3 q = ctx.SidePoint(i, s * (edge + setback + d * 0.5f));
                    if (ctx.MinDistanceToRoads(q) < edge + setback + d * 0.5f - 1.5f) continue;
                    bool clash = false;
                    foreach (Vector3 u in _used) if (new Vector2(u.x - q.x, u.y - q.z).magnitude < (u.z + r) * 0.86f) { clash = true; break; }
                    if (clash) continue;
                    Take(q, r);
                    build(q, Quaternion.LookRotation(ctx.NodeRight(i) * -s), w, d);
                    next = walked + w + 1f;
                }
            }
        }

        // ---------- peças que se mexem ----------

        public GameObject Loose(Paint own, string name, Vector3 pos, Quaternion rot, Transform parent = null)
        {
            return own.Loose(id, name, mat, parent != null ? parent : root, pos, rot);
        }

        /// <summary>Peça do kit que se mexe.</summary>
        public GameObject kitLoose(string piece, Vector3 pos, Quaternion rot, Transform parent = null, string name = null)
        {
            Paint own = New();
            own.Piece(piece, Vector3.zero, Quaternion.identity);
            return Loose(own, name ?? piece, pos, rot, parent);
        }

        /// <summary>Braço parado: tubo com a mesma pele do Limb passando pelos pontos dados (liga o corpo do polvo às juntas).</summary>
        public GameObject Hose(string name, Vector3[] knots, float[] radii, Color skin, Color spot, Color belly, Material m, int seed, bool cups)
        {
            const int sides = 14, sub = 6; List<Vector3> path = new List<Vector3>(); List<float> rad = new List<float>(); int last = knots.Length - 1;
            for (int i = 0; i < last; i++) for (int j = 0; j < sub; j++)
            {
                float u = j / (float)sub; Vector3 a = knots[Mathf.Max(0, i - 1)], b = knots[i], c = knots[i + 1], d = knots[Mathf.Min(last, i + 2)];
                path.Add(0.5f * (2f * b + (c - a) * u + (2f * a - 5f * b + 4f * c - d) * u * u + (3f * b - a - 3f * c + d) * u * u * u)); rad.Add(Mathf.Lerp(radii[i], radii[i + 1], u));
            }
            path.Add(knots[last]); rad.Add(radii[last]);
            List<Vector3> v = new List<Vector3>(), nn = new List<Vector3>(); List<Vector2> uv = new List<Vector2>(), u2 = new List<Vector2>(); List<Color32> col = new List<Color32>(); List<int> t = new List<int>();
            float run = 0f, cup = 1f, turns = Mathf.Max(1f, Mathf.Round(Mathf.PI * 2f * radii[0] * 0.7f / 5f)) * 5f;
            for (int i = 0; i < path.Count; i++)
            {
                Vector3 f = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(0, i - 1)]).normalized, r = Vector3.Cross(Vector3.up, f).normalized, up = Vector3.Cross(f, r); if (i > 0) run += Vector3.Distance(path[i], path[i - 1]);
                for (int s = 0; s <= sides; s++)
                {
                    float a = Mathf.PI * 2f * s / sides, x = Mathf.Cos(a), y = Mathf.Sin(a), under = Mathf.Clamp01(-y * 1.6f - 0.25f), dots = Mathf.PerlinNoise(run * 0.32f + seed * 5f, x * 1.7f + 3f + seed); Vector3 n = r * x + up * y;
                    v.Add(path[i] + n * rad[i] * (y < 0f ? 1f - 0.18f * under : 1f)); nn.Add(n); uv.Add(new Vector2(0.34f, Paint.Pele * 2f + 0.16f)); u2.Add(new Vector2(turns * s / sides, run)); Color q = Color.Lerp(Color.Lerp(skin, spot, Mathf.SmoothStep(0f, 1f, (dots - 0.52f) * 7f)), belly, under); q.a = 1f - 0.45f * under; col.Add(q);
                }
                if (i > 0) for (int s = 0; s < sides; s++) { int b = i * 0 + (v.Count - (sides + 1)) + s, a = _hosePrev + s; foreach (int e in new[] { a, a + 1, b + 1, a, b + 1, b }) t.Add(e); }
                _hosePrev = v.Count - (sides + 1);
                if (!cups || run < cup) continue;
                cup = run + rad[i] * 0.95f;
                foreach (float s in new[] { -1f, 1f })   // ventosas na barriga
                {
                    float e = rad[i] * 0.34f; Vector3 o = path[i] + r * s * rad[i] * 0.42f - up * rad[i] * 0.74f; int k0 = v.Count;
                    for (int g = 0; g < 3; g++) for (int j = 0; j < 8; j++)
                    {
                        float a = j * Mathf.PI / 4f, d = g == 0 ? 1f : g == 1 ? 0.92f : 0.35f, y = g == 0 ? 0f : g == 1 ? -e * 0.5f : -e * 0.2f; Vector3 w = r * Mathf.Cos(a) + f * Mathf.Sin(a);
                        v.Add(o + w * e * d + up * y); nn.Add(g == 0 ? w : -up); uv.Add(new Vector2(0.34f, 0.12f)); u2.Add(Vector2.zero); Color q = g == 2 ? Color.Lerp(belly, skin, 0.75f) : Color.Lerp(belly, Color.white, 0.35f); q.a = 0.6f; col.Add(q);
                    }
                    for (int g = 0; g < 2; g++) for (int j = 0; j < 8; j++) { int a = k0 + g * 8 + j, b = k0 + g * 8 + (j + 1) % 8; foreach (int x in new[] { a, b, b + 8, a, b + 8, a + 8 }) t.Add(x); }
                    for (int j = 1; j < 7; j++) { t.Add(k0 + 16); t.Add(k0 + 16 + j); t.Add(k0 + 17 + j); }
                }
            }
            Mesh mesh = new Mesh(); mesh.SetVertices(v); mesh.SetNormals(nn); mesh.SetUVs(0, uv); mesh.SetUVs(1, u2); mesh.SetColors(col); mesh.SetTriangles(t, 0); mesh.RecalculateBounds();
            return ToyBatcher.Renderer(name, MapAssets.SaveMesh(mesh, id, name), m, root);
        }
        private int _hosePrev;

        /// <summary>
        /// Bicho de peças do kit com juntas: uma malha só, um desenho só. A primeira peça é o corpo; as outras giram no ponto dado.
        /// Devolve as juntas, na ordem das peças (a 0 é o próprio objeto).
        /// </summary>
        public Transform[] Rigged(string name, string[] pieces, Vector3[] pivots, float scale, Vector3 pos, Quaternion rot, Transform parent)
        {
            GameObject go = ctx.PlaceEmpty(name, pos, rot, parent != null ? parent : root);
            Transform[] bones = new Transform[pieces.Length]; Matrix4x4[] bind = new Matrix4x4[pieces.Length];
            List<Vector3> v = new List<Vector3>(), nn = new List<Vector3>(); List<Vector2> uv = new List<Vector2>(), u2 = new List<Vector2>(); List<Color32> col = new List<Color32>(); List<int> t = new List<int>(); List<BoneWeight> w = new List<BoneWeight>();
            for (int i = 0; i < pieces.Length; i++)
            {
                Mesh m = p.kit.MeshOf(pieces[i]); int s = v.Count; Vector3 at = pivots[i] * scale;
                bones[i] = i == 0 ? go.transform : ctx.PlaceEmpty("J" + i, pos + rot * at, rot, go.transform).transform; bind[i] = Matrix4x4.Translate(-at);
                foreach (Vector3 q in m.vertices) { v.Add(q * scale + at); w.Add(new BoneWeight { boneIndex0 = i, weight0 = 1f }); }
                nn.AddRange(m.normals); uv.AddRange(m.uv); u2.AddRange(m.uv2); col.AddRange(m.colors32); foreach (int q in m.triangles) t.Add(s + q);
            }
            Mesh mesh = new Mesh(); mesh.SetVertices(v); mesh.SetNormals(nn); mesh.SetUVs(0, uv); if (u2.Count == v.Count) mesh.SetUVs(1, u2); mesh.SetColors(col); mesh.SetTriangles(t, 0); mesh.boneWeights = w.ToArray(); mesh.bindposes = bind; mesh.RecalculateBounds();
            SkinnedMeshRenderer sk = go.AddComponent<SkinnedMeshRenderer>();
            sk.sharedMesh = MapAssets.SaveMesh(mesh, id, name); sk.bones = bones; sk.rootBone = go.transform; sk.sharedMaterial = mat; sk.quality = SkinQuality.Bone1;
            sk.shadowCastingMode = ShadowCastingMode.Off; sk.receiveShadows = false; sk.lightProbeUsage = LightProbeUsage.Off; sk.reflectionProbeUsage = ReflectionProbeUsage.Off;
            Bounds b = mesh.bounds; b.Expand(b.size.magnitude * 0.4f); sk.localBounds = b;
            return bones;
        }

        public void Move(GameObject what, SceneryMotion.Kind kind, float amount, float speed, float phase = 0f, Vector3? center = null, float rise = 0f)
        {
            _motion.Add(new SceneryMotion.Item { what = what.transform, kind = kind, amount = amount, speed = speed, phase = phase, center = center ?? Vector3.zero, rise = rise });
        }

        public ParticleSystem Puff(string name, Color color, float size, float speed, float life, float rate, float radius, float gravity, Vector3 pos, Transform parent)
        {
            GameObject go = ctx.PlaceEmpty(name, pos, Quaternion.Euler(-90f, 0f, 0f), parent != null ? parent : root);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule m = ps.main;
            m.startColor = color; m.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size); m.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.6f, speed);
            m.startLifetime = life; m.gravityModifier = gravity; m.maxParticles = 60; m.playOnAwake = false; m.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule e = ps.emission; e.rateOverTime = rate;
            ParticleSystem.ShapeModule sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 14f; sh.radius = radius;
            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            Material puff = ToyBatcher.Mat("Assets/Generated/Maps/Materials/", "NV_Puff", "Gasoline/ToonPuff");
            puff.mainTexture = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/FX/FX_ToonPuff.png");
            puff.SetColor("_Shade", new Color(0.72f, 0.72f, 0.8f)); puff.SetFloat("_Env", 0.2f);
            r.sharedMaterial = puff; r.maxParticleSize = 1.2f;
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            ParticleSystem.SizeOverLifetimeModule grow = ps.sizeOverLifetime; grow.enabled = true; grow.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.35f), new Keyframe(0.2f, 0.9f), new Keyframe(1f, 1.2f)));
            ParticleSystem.ColorOverLifetimeModule fade = ps.colorOverLifetime; fade.enabled = true; Gradient gr = new Gradient();
            gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) }); fade.color = gr;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return ps;
        }

        public static Material DomeMat()
        {
            Material m = ToyBatcher.Mat("Assets/Generated/Maps/Materials/", "NV_Dome", "Gasoline/Bubble");
            m.mainTexture = null; m.color = new Color(0.72f, 0.96f, 1f, 0.34f);
            return m;
        }

        public static Material BubbleMat()
        {
            Material m = ToyBatcher.Mat(Art, "NV_Bubble", "Gasoline/Bubble");
            m.mainTexture = ToyBake.Texture(Art + "NV_Bubble.png");
            return m;
        }

        /// <summary>Bolhas de verdade: transparentes, com brilho na borda, que crescem e balançam ao subir.</summary>
        public ParticleSystem Bubbles(string name, float size, float speed, float life, float rate, float radius, Vector3 pos, Transform parent, int max = 40)
        {
            GameObject go = ctx.PlaceEmpty(name, pos, Quaternion.Euler(-90f, 0f, 0f), parent != null ? parent : root);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule m = ps.main;
            m.startColor = Color.white; m.startSize = new ParticleSystem.MinMaxCurve(size * 0.35f, size); m.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.55f, speed);
            m.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.7f, life); m.maxParticles = max; m.playOnAwake = false; m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.gravityModifier = -0.08f;
            ParticleSystem.EmissionModule e = ps.emission; e.rateOverTime = rate;
            ParticleSystem.ShapeModule sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 11f; sh.radius = radius;
            ParticleSystem.SizeOverLifetimeModule z = ps.sizeOverLifetime; z.enabled = true;
            z.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.25f), new Keyframe(0.25f, 0.8f), new Keyframe(0.9f, 1.15f), new Keyframe(0.95f, 1.45f), new Keyframe(1f, 0f)));
            ParticleSystem.NoiseModule n = ps.noise; n.enabled = true; n.strength = 1.6f; n.frequency = 0.5f; n.quality = ParticleSystemNoiseQuality.Low;
            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = BubbleMat(); r.shadowCastingMode = ShadowCastingMode.Off; r.sortMode = ParticleSystemSortMode.Distance; r.maxParticleSize = 1.5f;
            return ps;
        }

        /// <summary>
        /// Tentáculo de uma malha só, presa a muitas juntas, com ventosas embaixo e a ponta afinando. O +Z do pai aponta
        /// para a ponta; o −Y é o lado das ventosas.
        /// </summary>
        public Tentacle Limb(string name, Transform parent, float length, float r0, float r1, int joints, Color skin, Color spot, Color belly, Material m, int seed)
        {
            const int sides = 12; int rings = joints * 3;
            Transform[] j = new Transform[joints]; Matrix4x4[] bind = new Matrix4x4[joints];
            float part = length / joints; Transform up = parent;
            for (int i = 0; i < joints; i++)
            {
                j[i] = ctx.PlaceEmpty("J" + i, parent.TransformPoint(0f, 0f, i * part), parent.rotation, up).transform; up = j[i];
                bind[i] = Matrix4x4.Translate(new Vector3(0f, 0f, -i * part));
            }
            List<Vector3> v = new List<Vector3>(), nn = new List<Vector3>(); List<Vector2> uv = new List<Vector2>(), u2 = new List<Vector2>(); List<Color32> col = new List<Color32>(); List<BoneWeight> w = new List<BoneWeight>(); List<int> t = new List<int>();
            float turns = Mathf.Max(1f, Mathf.Round(Mathf.PI * 2f * r0 * 0.7f / 5f)) * 5f;   // pele: 5 m por repetição, número inteiro em volta
            Func<float, float> rad = u => Mathf.Lerp(r0, r1, Mathf.Pow(u, 0.8f)) * (u > 0.94f ? Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((u - 0.94f) / 0.06f, 2f))) : 1f);
            Action<float> weigh = z =>
            {
                float f = z / part - 0.5f; int a = Mathf.Clamp(Mathf.FloorToInt(f), 0, joints - 1), b = Mathf.Clamp(a + 1, 0, joints - 1); float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(f - a));
                w.Add(new BoneWeight { boneIndex0 = a, weight0 = 1f - k, boneIndex1 = b, weight1 = k });
            };
            for (int i = 0; i <= rings; i++)
                for (int s = 0; s <= sides; s++)
                {
                    float u = i / (float)rings, a = Mathf.PI * 2f * s / sides, r = rad(u), c = Mathf.Cos(a), q = Mathf.Sin(a);
                    float under = Mathf.Clamp01(-q * 1.6f - 0.25f), dots = Mathf.PerlinNoise(u * 22f + seed * 5f, c * 1.7f + 3f + seed);
                    v.Add(new Vector3(c * r, q * r * (1f - 0.18f * under), u * length)); nn.Add(new Vector3(c, q, 0.06f).normalized);
                    uv.Add(new Vector2(0.34f, Paint.Pele * 2f + 0.16f)); u2.Add(new Vector2(turns * s / sides, u * length)); col.Add(Color.Lerp(Color.Lerp(skin, spot, Mathf.SmoothStep(0f, 1f, (dots - 0.52f) * 7f)), belly, under)); weigh(u * length);
                }
            for (int i = 0; i < rings; i++) for (int s = 0; s < sides; s++) { int a = i * (sides + 1) + s, b = a + sides + 1; foreach (int x in new[] { a, a + 1, b + 1, a, b + 1, b }) t.Add(x); }
            int tip = v.Count; v.Add(new Vector3(0f, 0f, -r0 * 0.7f)); nn.Add(Vector3.back); uv.Add(new Vector2(0.34f, Paint.Pele * 2f + 0.16f)); u2.Add(Vector2.zero); col.Add(skin); weigh(0f);
            for (int s = 0; s < sides; s++) { t.Add(tip); t.Add(s + 1); t.Add(s); }
            // ventosas: duas fileiras de copinhos
            for (float z = r0 * 0.6f; z < length * 0.93f; z += rad(z / length) * 0.95f)
                foreach (float s in new[] { -1f, 1f })
                {
                    float r = rad(z / length), e = r * 0.36f; int start = v.Count; Vector3 o = new Vector3(s * r * 0.42f, -r * 0.76f, z);
                    for (int g = 0; g < 3; g++) for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.PI / 4f, d = g == 0 ? 1f : g == 1 ? 0.92f : 0.35f, y = g == 0 ? 0f : g == 1 ? -e * 0.5f : -e * 0.2f;
                        v.Add(o + new Vector3(Mathf.Cos(a) * e * d, y, Mathf.Sin(a) * e * d)); nn.Add(g == 0 ? new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) : Vector3.down);
                        uv.Add(new Vector2(0.34f, 0.12f)); u2.Add(Vector2.zero); col.Add(g == 2 ? Color.Lerp(belly, skin, 0.75f) : Color.Lerp(belly, Color.white, 0.35f)); weigh(z);
                    }
                    for (int g = 0; g < 2; g++) for (int i = 0; i < 8; i++) { int a = start + g * 8 + i, b = start + g * 8 + (i + 1) % 8; foreach (int x in new[] { a, b, b + 8, a, b + 8, a + 8 }) t.Add(x); }
                    for (int i = 1; i < 7; i++) { t.Add(start + 16); t.Add(start + 16 + i); t.Add(start + 17 + i); }
                }
            Mesh mesh = new Mesh();
            mesh.SetVertices(v); mesh.SetNormals(nn); mesh.SetUVs(0, uv); mesh.SetUVs(1, u2); mesh.SetColors(col); mesh.SetTriangles(t, 0); mesh.boneWeights = w.ToArray(); mesh.bindposes = bind; mesh.RecalculateBounds();
            GameObject go = ctx.PlaceEmpty("Limb", parent.position, parent.rotation, parent);
            SkinnedMeshRenderer sk = go.AddComponent<SkinnedMeshRenderer>();
            sk.sharedMesh = MapAssets.SaveMesh(mesh, id, name); sk.bones = j; sk.rootBone = parent; sk.sharedMaterial = m; sk.quality = SkinQuality.Bone2;
            sk.shadowCastingMode = ShadowCastingMode.Off; sk.receiveShadows = false; sk.lightProbeUsage = LightProbeUsage.Off; sk.reflectionProbeUsage = ReflectionProbeUsage.Off;
            sk.localBounds = new Bounds(new Vector3(0f, length * 0.35f, length * 0.4f), Vector3.one * length * 1.9f);
            Tentacle te = parent.gameObject.AddComponent<Tentacle>();
            te.joints = j; te.seed = seed;
            for (int i = 0; i < joints; i++) j[i].localRotation = Quaternion.Euler(i == 0 ? -58f : 9f, 0f, 0f);   // pose do editor; no jogo o Tentacle assume
            return te;
        }

        /// <summary>Placa de turbo desenhada no piso, acompanhando a curva e a ladeira, no lugar do bloco liso do gerador.</summary>
        private void Pads()
        {
            foreach (KeyValuePair<RoadWeb.Lane, int> e in _pads) PadLook(e.Key, e.Value, e.Key.half * 0.62f);
            Transform all = ctx.trackRoot.Find("BoostPads"); if (all == null) return;
            foreach (BoostPad pad in all.GetComponentsInChildren<BoostPad>())
            {
                pad.GetComponent<MeshRenderer>().enabled = false;
                PadLook(web.main, ctx.NodeNear(pad.transform.position), ctx.HalfWidth * 0.5f);
            }
        }

        /// <summary>Placa de turbo numa rota (o gerador só põe na pista principal).</summary>
        public void PadOn(RoadWeb.Lane l, int node)
        {
            Vector3 f = l.pts[node + 1] - l.pts[node - 1];
            GameObject go = ctx.PlaceEmpty("BoostPad_" + l.name + "_" + node, web.At(l, node, 0f, 0f), Quaternion.LookRotation(f), ctx.trackRoot);
            BoxCollider b = go.AddComponent<BoxCollider>(); b.isTrigger = true; b.size = new Vector3(l.half * 1.3f, 7f, 7f);
            BoostPad pad = go.AddComponent<BoostPad>(); pad.speedMultiplier = 1.55f; pad.duration = 1.8f; pad.instantPush = 14f;
            _pads.Add(new KeyValuePair<RoadWeb.Lane, int>(l, node));
        }
        private readonly List<KeyValuePair<RoadWeb.Lane, int>> _pads = new List<KeyValuePair<RoadWeb.Lane, int>>();

        private void PadLook(RoadWeb.Lane l, int n, float w)
        {
            Color plate = C(0x1c2440), line = C(0x35e0ff), arrow = C(0xffd23f);
            Func<float, float, float, Vector3> at = (m, x, up) => { float t = m / 6f; int i = Mathf.FloorToInt(t); return web.At(l, l.closed ? ctx.Wrap(n + i) : Mathf.Clamp(n + i, 0, l.Segs - 1), t - i, x) + Vector3.up * up; };
            Action<float, float, float, float, float, Color> strip = (m0, m1, x0, x1, up, c) => { for (int i = 0; i < 6; i++) { float a = Mathf.Lerp(m0, m1, i / 6f), b = Mathf.Lerp(m0, m1, (i + 1) / 6f); p.Face(at(a, x0, up), at(a, x1, up), at(b, x1, up), at(b, x0, up), Vector3.up, c, c); } };
            strip(-4f, 4f, -w, 0f, 0.10f, plate); strip(-4f, 4f, 0f, w, 0.10f, plate);
            p.glow = 0.9f;
            foreach (float s in new[] { -1f, 1f })
            {
                strip(-4f, 4f, s * w, s * (w - 0.35f), 0.12f, line);
                for (int k = 0; k < 3; k++)
                {
                    float m = -3.2f + k * 2.3f;   // meia seta, da ponta no meio até a beira
                    for (int i = 0; i < 3; i++) { float x0 = (w - 0.9f) * i / 3f, x1 = (w - 0.9f) * (i + 1) / 3f, d0 = 2.2f * (1f - i / 3f), d1 = 2.2f * (1f - (i + 1) / 3f); p.Face(at(m + d0, s * x0, 0.13f), at(m + d1, s * x1, 0.13f), at(m + d1 + 1.1f, s * x1, 0.13f), at(m + d0 + 1.1f, s * x0, 0.13f), Vector3.up, arrow, arrow); }
                }
            }
            p.glow = 0f;
        }

        /// <summary>Junta as malhas, liga os movimentos e a arma de boost dos mapas.</summary>
        public void Finish()
        {
            Pads(); Road();
            int tris = p.Triangles;
            string out1 = ""; foreach (KeyValuePair<string, int> e in p.Moved) out1 += " " + e.Key + "=" + e.Value;
            Debug.Log("[Novos] " + id + ": peças afastadas do corredor da pista:" + (out1 == "" ? " nenhuma" : out1));
            List<GameObject> made = p.Flush(id, root, "Set", mat);
            Bake(made);
            if (_motion.Count > 0) root.gameObject.AddComponent<SceneryMotion>().items = _motion.ToArray();
            Debug.Log("[Novos] " + id + ": " + tris + " triângulos de cenário em " + made.Count + " malhas, " + ctx.track.branches.Count + " rota(s) alternativa(s).");
        }

        /// <summary>Força da malha de luz do fundo do mar no asfalto (0 = desligada).</summary>
        public float roadSea;

        /// <summary>Troca o asfalto do gerador pela fita com textura do mapa (Assets/Art/Novos/XX_Road.png).</summary>
        private void Road()
        {
            if (_road == null) return;
            Material m = ToyBatcher.Mat(Art, _road + "_Road", "Gasoline/ToyRoadNovo");
            m.mainTexture = ToyBake.Texture(Art + _road + "_Road.png");
            m.SetTexture("_Noise", Paint.Noise()); m.SetColor("_Dust", roadDust); m.SetFloat("_Macro", 0.4f); m.SetFloat("_Cell", roadCrack); m.SetFloat("_Caustic", roadSea); m.SetFloat("_UseCaustics", roadSea > 0f ? 1f : 0f); if (roadSea > 0f) m.EnableKeyword("_CAUSTICS"); else m.DisableKeyword("_CAUSTICS");
            m.SetFloat("_Glow", roadGlow); m.SetFloat("_Gloss", roadGloss); m.SetFloat("_Sheen", roadSheen);
            new ToyTrack(ctx, m).HideOriginal(ctx.trackRoot);
            web.Solid(); web.Draw(m, 10);
            foreach (TrackBranch br in ctx.track.branches)   // os nós das rotas seguem a altura final do piso
            {
                RoadWeb.Lane l = web.side.Find(x => x.name == br.routeId); if (l == null || l.pts.Count != br.nodes.Length) continue;
                for (int i = 0; i < br.nodes.Length; i++) br.nodes[i].position = i < l.Segs ? web.At(l, i, 0f, 0f) : web.At(l, i - 1, 1f, 0f);
            }
        }

        /// <summary>Areia, pó ou desgaste espalhado por ruído sobre o asfalto (a = quanto) e rachaduras.</summary>
        public Color roadDust = new Color(0.36f, 0.35f, 0.35f, 0.35f);
        public float roadCrack = 0.25f;
        public float roadGlow = 0f, roadGloss = 0.3f, roadSheen = 0.22f;

        /// <summary>Peça que fica parada até o acontecimento: também recebe luz assada, mas não faz sombra nos outros.</summary>
        public GameObject Baked(GameObject go) { _bake.Add(go); return go; }

        private void Bake(List<GameObject> set)
        {
            ToyBake b = new ToyBake { toSun = -ctx.sun.transform.forward, skyReach = 34f, skyRays = 12, sunRays = 4, sunSoft = 0.03f };
            foreach (GameObject g in set) b.Cast(g);
            foreach (GameObject g in web.made) b.Cast(g);
            b.Vertices(set, depth);
            b.Vertices(web.made, 0.5f);
            if (_bake.Count > 0) b.Vertices(_bake, depth);
            b.Done();
        }

        public static void Combat(MapBuildContext ctx) { BoostCombatSetup.InstallCombat(ctx.root); }
    }
}
