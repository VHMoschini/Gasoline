using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Cenário do Neon Touge: rua de letreiros, garagem em espiral, via expressa e morro de cerejeiras.
    /// Só lê o traçado pronto do MapBuildContext; a física da pista continua a do gerador.
    /// </summary>
    public class TokyoDresser
    {
        protected struct Glow { public Vector3 p; public Color c; public float r; }
        protected struct Footprint { public Vector3 p; public float r; }

        protected readonly MapBuildContext ctx;
        protected readonly TokyoBatcher kit = new TokyoBatcher();
        protected readonly List<Glow> glows = new List<Glow>();
        protected readonly List<Footprint> built = new List<Footprint>();
        protected readonly List<Vector3> loop;
        protected readonly float edge;   // borda externa do acostamento
        protected int helixStart, helixEnd, tougeStart, tougeEnd;

        protected static readonly Rect Conc = TokyoBatcher.Solid(0, 0), Dark = TokyoBatcher.Solid(1, 0), Metal = TokyoBatcher.Solid(3, 0);
        protected static readonly Rect Leaf = TokyoBatcher.Solid(0, 3), Tile = TokyoBatcher.Px(1024 + 256, 1792, 128, 128), Hazard = TokyoBatcher.Px(1024 + 128, 1792, 128, 128);
        protected static readonly Color[] Neon =
        {
            new Color(1f, 0.25f, 0.6f), new Color(0.2f, 0.85f, 1f), new Color(1f, 0.65f, 0.2f), new Color(1f, 0.25f, 0.2f),
            new Color(0.65f, 0.35f, 1f), new Color(0.3f, 1f, 0.55f), new Color(1f, 0.95f, 0.9f), new Color(0.3f, 0.5f, 1f)
        };

        public TokyoBatcher Kit { get { return kit; } }

        public TokyoDresser(MapBuildContext ctx)
        {
            this.ctx = ctx;
            edge = ctx.HalfWidth + ctx.blueprint.shoulderWidth;
            loop = new List<Vector3>(ctx.points);
            loop.Add(ctx.points[0]);
        }

        public virtual void Dress()
        {
            FindSections();
            Elevated();
            Hill();
            Sidewalks();
            StreetFurniture();
            Alley();
            StreetBuildings();
            CityBlocks();
            Garage();
            TougeProps();
            Transform root = ctx.PlaceEmpty("TokyoCity", Vector3.zero, Quaternion.identity, ctx.decorRoot).transform;
            int tris = kit.Triangles;
            int meshes = kit.Flush(ctx, root);
            RoadVisual();
            Debug.Log("[Tokyo] " + meshes + " malhas de cenário, " + tris + " triângulos, " + glows.Count + " luzes assadas no asfalto.");
        }

        // ---------- Andares de cima (somem com o carro embaixo) ----------

        protected int floorFrom = -1, floorTo = -1;   // nós da pista que passam por cima de outro trecho
        private readonly SortedDictionary<string, float> _slabs = new SortedDictionary<string, float>();
        private const int FloorStep = 5;

        /// <summary>A partir daqui, as peças pertencem ao pedaço de andar deste nó (ou à cidade, se ele não estiver no alto).</summary>
        protected void OnFloor(int node)
        {
            kit.floor = floorFrom >= 0 && node >= floorFrom && node <= floorTo ? "U" + ((node - floorFrom) / FloorStep).ToString("00") : "";
        }

        /// <summary>Laje, placa ou coluna que não é pista: some só pela altura.</summary>
        protected void OnSlab(float y)
        {
            kit.floor = "S" + Mathf.RoundToInt(y * 10f).ToString("000");
            _slabs[kit.floor] = y;
        }

        protected void OffFloor() { kit.floor = ""; }

        /// <summary>Emendas do asfalto: um pedaço por trecho de andar, para poder sumir junto com a laje.</summary>
        protected List<int> FloorCuts(int from, int to)
        {
            List<int> c = new List<int> { from };
            for (int i = floorFrom; floorFrom >= 0 && i < floorTo + 1; i += FloorStep) if (i > from && i < to) c.Add(i);
            if (floorFrom >= 0 && floorTo + 1 > from && floorTo + 1 < to) c.Add(floorTo + 1);
            c.Add(to);
            return c;
        }

        protected string FloorRoadName(string plain, int node)
        {
            return floorFrom >= 0 && node >= floorFrom && node <= floorTo ? "RoadVisual_U" + ((node - floorFrom) / FloorStep).ToString("00") : plain + (node == 0 ? "" : "_" + node);
        }

        /// <summary>Liga o componente às malhas prontas. Depois do NightGlowSetup, que cria um halo por malha.</summary>
        public void InstallFloors(int pathFrom, int pathTo, params Transform[] onRoof)
        {
            if (floorFrom < 0) return;
            GameObject go = ctx.PlaceEmpty("UPPER FLOORS", Vector3.zero, Quaternion.identity, ctx.eventsRoot);
            Gasoline.Track.UpperFloors f = go.AddComponent<Gasoline.Track.UpperFloors>();
            List<Vector3> path = new List<Vector3>(); List<float> along = new List<float>();
            for (int i = pathFrom; i <= pathTo; i++)
            {
                along.Add(path.Count == 0 ? 0f : along[along.Count - 1] + Vector3.Distance(path[path.Count - 1], ctx.NodePos(i)));
                path.Add(ctx.NodePos(i));
            }
            f.path = path.ToArray();
            Renderer[] all = ctx.root.GetComponentsInChildren<Renderer>(true);
            List<Gasoline.Track.UpperFloors.Piece> pieces = new List<Gasoline.Track.UpperFloors.Piece>();
            System.Func<string, Renderer[]> named = tag => System.Array.FindAll(all, r => r.name.StartsWith("City_" + tag + "_") || r.name.StartsWith("Glow_" + tag + "_") || r.name == "RoadVisual_" + tag);
            for (int k = 0; floorFrom + k * FloorStep <= floorTo; k++)
            {
                int a = floorFrom + k * FloorStep, b = Mathf.Min(a + FloorStep, floorTo + 1);
                string tag = "U" + k.ToString("00");
                float y = Mathf.Min(ctx.NodePos(a).y, ctx.NodePos(b).y);
                pieces.Add(new Gasoline.Track.UpperFloors.Piece { name = tag, y = y, from = along[Mathf.Clamp(a - pathFrom, 0, along.Count - 1)], to = along[Mathf.Clamp(b - pathFrom, 0, along.Count - 1)], parts = named(tag) });
            }
            foreach (KeyValuePair<string, float> s in _slabs) pieces.Add(new Gasoline.Track.UpperFloors.Piece { name = s.Key, y = s.Value, parts = named(s.Key) });
            foreach (Transform t in onRoof) pieces.Add(new Gasoline.Track.UpperFloors.Piece { name = t.name, y = t.GetComponentsInChildren<Renderer>(true)[0].bounds.min.y, parts = t.GetComponentsInChildren<Renderer>(true) });
            f.pieces = pieces.ToArray();
            string o = ""; foreach (Gasoline.Track.UpperFloors.Piece p in pieces) o += " " + p.name + "(" + p.y.ToString("0.0") + " m, " + p.parts.Length + ")";
            Debug.Log("[Tokyo] andares que somem:" + o);
        }

        public virtual void InstallFloors() { InstallFloors(helixStart - 12, floorTo); }

        // ------------------------------------------------------------------

        protected void FindSections()
        {
            int n = ctx.NodeCount;
            for (int i = 1; i < n; i++)
            {
                if (helixStart == 0 && ctx.NodePos(i).y > 0.4f) helixStart = i;
                if (helixEnd == 0 && ctx.NodePos(i).y > 13.9f) helixEnd = i;
                if (helixEnd > 0 && tougeStart == 0 && ctx.NodePos(i).y < 13.9f && i > helixEnd + 6) tougeStart = i;
                if (tougeStart > 0 && ctx.NodePos(i).y > 0.3f) tougeEnd = i;
            }
            // do meio da segunda volta até a via expressa sair de cima da garagem
            Vector3 garage = new Vector3(213f, 0f, 150f);
            for (int i = helixStart; i < tougeStart; i++)
            {
                Vector3 p = ctx.NodePos(i);
                if (floorFrom < 0 && p.y > 6.5f) floorFrom = i;
                if (floorFrom >= 0 && new Vector2(p.x - garage.x, p.z - garage.z).magnitude < 62f) floorTo = i;
            }
        }

        protected bool IsElevatedDeck(int i) { return i >= helixStart && i < tougeStart; }

        protected void AddGlow(Vector3 p, Color c, float r) { glows.Add(new Glow { p = p, c = c, r = r }); }

        protected float RoadDistance(Vector3 p) { float y; return MapBuildContext.DistanceToPolyline(loop, p, out y); }

        protected float AlleyDistance(Vector3 p)
        {
            float y;
            return ctx.detourCorridors.Count == 0 ? 999f : MapBuildContext.DistanceToPolyline(ctx.detourCorridors[0].points, p, out y);
        }

        protected float TurnRadius(int i, out float side)
        {
            Vector3 a = ctx.NodeFwd(i - 1), b = ctx.NodeFwd(i + 1);
            a.y = 0f; b.y = 0f;
            float ang = Vector3.SignedAngle(a, b, Vector3.up);
            side = Mathf.Sign(ang);   // + = curva à direita
            float len = Vector3.Distance(ctx.NodePos(i - 1), ctx.NodePos(i + 1));
            return Mathf.Abs(ang) < 0.5f ? 9999f : len / (Mathf.Abs(ang) * Mathf.Deg2Rad);
        }

        // ---------- Partes elevadas: laje, mureta, pilares ----------

        protected void Elevated()
        {
            int n = ctx.NodeCount;
            Color white = Color.white, dim = new Color(0.55f, 0.55f, 0.65f);
            for (int i = 0; i < n; i++)
            {
                Vector3 p0 = ctx.NodePos(i), p1 = ctx.NodePos(i + 1);
                Vector3 r0 = ctx.NodeRight(i), r1 = ctx.NodeRight(i + 1);
                bool deck = IsElevatedDeck(i);
                bool rail = i >= helixStart && i <= tougeEnd;
                OnFloor(i);

                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 a = p0 + r0 * (s * edge), b = p1 + r1 * (s * edge);
                    if (rail && !ctx.InsideDetour(a, 0.5f) && !ctx.InsideDetour(b, 0.5f))
                    {
                        // mureta com filete de neon: ciano na expressa, rosa no touge
                        Vector3 oa = r0 * (s * 0.45f), ob = r1 * (s * 0.45f), up = Vector3.up * 1.05f, dn = Vector3.down * 0.5f;
                        Rect strip = TokyoBatcher.Solid(i < tougeStart ? 1 : 0, 1);
                        Face(a + dn, b + dn, up - dn, Conc, white, s > 0);
                        Face(a + Vector3.up * 0.72f - oa * 0.1f, b + Vector3.up * 0.72f - ob * 0.1f, Vector3.up * 0.14f, strip, white, s > 0);
                        Top(a + up, b + up, a + up + oa, b + up + ob, Conc, white, s > 0);
                        if (!deck) Face(a + oa + dn * 2f, b + ob + dn * 2f, up - dn * 2f, Conc, dim, s < 0);
                    }
                    if (deck)
                    {
                        Vector3 oa = a + r0 * (s * 0.45f), ob = b + r1 * (s * 0.45f);
                        float bottom = Mathf.Min(1.4f, p0.y + 0.6f);
                        Face(oa + Vector3.down * bottom, ob + Vector3.down * bottom, Vector3.up * (bottom + 1.05f), Conc, dim, s < 0);
                        if (i % 2 == 0) Face(oa + r0 * (s * 0.05f) + Vector3.down * 0.9f, ob + r1 * (s * 0.05f) + Vector3.down * 0.9f, Vector3.up * 0.25f, TokyoBatcher.Solid(4, 1), white, s < 0);
                    }
                    if (rail && i % 3 == 0) AddGlow(a + Vector3.up, i < tougeStart ? Neon[1] * 0.45f : Neon[0] * 0.4f, 9f);
                }

                if (deck && p0.y > 2f)
                {
                    float w = edge + 0.45f;
                    Vector3 d = Vector3.down * 1.4f;
                    // fundo da laje, visto de baixo
                    kit.Quad(p0 + r0 * w + d, p1 + r1 * w + d, p1 - r1 * w + d, p0 - r0 * w + d, Conc, new Color(0.45f, 0.42f, 0.6f));
                }

                // pilares da expressa (a hélice se apoia no miolo da garagem)
                if (deck && i > helixEnd + 1 && i % 4 == 0)
                {
                    float gy = Mathf.Max(ctx.blueprint.groundY, HillHeight(p0) - 1f);
                    float top = p0.y - 1.4f;
                    if (top - gy > 6f && LowerRoadClear(p0, 4f))
                    {
                        kit.Box(new Vector3(p0.x, (gy + top) * 0.5f, p0.z), new Vector3(3f, top - gy, 2.4f), ctx.NodeRot(i), Conc, new Color(0.8f, 0.75f, 0.95f));
                        kit.Box(new Vector3(p0.x, top - 0.8f, p0.z), new Vector3(20f, 1.6f, 2.8f), ctx.NodeRot(i), Conc, new Color(0.7f, 0.65f, 0.9f));
                        kit.Box(new Vector3(p0.x, gy + 3f, p0.z), new Vector3(3.1f, 0.3f, 2.5f), ctx.NodeRot(i), TokyoBatcher.Solid(i % 8 == 0 ? 0 : 1, 1), Color.white);
                    }
                }
            }
            OffFloor();
        }

        /// <summary>Face vertical entre a e b subindo "up". facesLeft: a normal aponta para a esquerda do sentido da pista.</summary>
        protected void Face(Vector3 a, Vector3 b, Vector3 up, Rect uv, Color c, bool facesLeft)
        {
            if (facesLeft) kit.Quad(a, a + up, b + up, b, uv, c);
            else kit.Quad(b, b + up, a + up, a, uv, c);
        }

        protected void Top(Vector3 a, Vector3 b, Vector3 a2, Vector3 b2, Rect uv, Color c, bool outIsRight)
        {
            if (outIsRight) kit.Quad(a, b, b2, a2, uv, c);
            else kit.Quad(a2, b2, b, a, uv, c);
        }

        protected bool LowerRoadClear(Vector3 p, float half)
        {
            for (int k = 0; k < ctx.NodeCount; k++)
            {
                Vector3 q = ctx.NodePos(k);
                if (q.y > p.y - 4f) continue;
                q.y = p.y;
                if (Vector3.Distance(q, p) < edge + half) return false;
            }
            return AlleyDistance(p) > 10f + half;
        }

        // ---------- Morro do touge ----------

        protected const float HillX0 = -260f, HillX1 = 96f, HillZ0 = -8f, HillZ1 = 330f;

        protected float HillHeight(Vector3 p)
        {
            if (p.x < HillX0 || p.x > HillX1 || p.z < HillZ0 || p.z > HillZ1) return -50f;
            float sum = 0f, w = 0f, near = 9999f, nearY = 0f;
            for (int i = tougeStart - 2; i < ctx.NodeCount + 34; i++)
            {
                Vector3 q = ctx.NodePos(i);
                if (IsElevatedDeck(ctx.Wrap(i)) && ctx.Wrap(i) < tougeStart - 2) continue;
                float d2 = (q.x - p.x) * (q.x - p.x) + (q.z - p.z) * (q.z - p.z);
                float k = 1f / (d2 * d2 + 50f);
                sum += q.y * k; w += k;
                if (d2 < near) { near = d2; nearY = q.y; }
            }
            // âncoras no nível da cidade: o morro morre antes do bairro
            for (int i = 0; i < 9; i++)
            {
                float z = 40f + i * 32f;
                float d2 = (92f - p.x) * (92f - p.x) + (z - p.z) * (z - p.z);
                float k = 1f / (d2 * d2 + 50f);
                sum += -1.5f * k; w += k;
            }
            float h = sum / w;
            near = Mathf.Sqrt(near);
            float outside = Mathf.Clamp01((near - 24f) / 40f);
            float bump = (Mathf.PerlinNoise(p.x * 0.021f + 7f, p.z * 0.021f + 3f) - 0.25f) * 22f * outside;
            // a encosta sobe para o norte e o oeste, e fica baixa do lado da cidade
            float city = Mathf.Clamp01((40f - p.x) / 70f) * Mathf.Clamp01((p.z - 30f) / 40f);
            h += bump * city;
            float exp = 9999f, ey = 0f;
            for (int i = helixEnd; i < tougeStart; i++)
            {
                Vector3 q = ctx.NodePos(i);
                float d = new Vector2(q.x - p.x, q.z - p.z).magnitude;
                if (d < exp) { exp = d; ey = q.y; }
            }
            if (exp < 34f) h = Mathf.Min(h, ey - 3f);
            float flat = 1f - Mathf.Clamp01((near - 19f) / 9f);
            h = Mathf.Lerp(h, nearY - 0.75f, flat);
            float rim = Mathf.Min(Mathf.Min(p.x - HillX0, HillX1 - p.x), HillZ1 - p.z) / 40f;
            return Mathf.Lerp(-1.2f, h, Mathf.Clamp01(rim));
        }

        protected void Hill()
        {
            const float step = 6f;
            int nx = Mathf.RoundToInt((HillX1 - HillX0) / step), nz = Mathf.RoundToInt((HillZ1 - HillZ0) / step);
            Vector3[,] g = new Vector3[nx + 1, nz + 1];
            Color[,] c = new Color[nx + 1, nz + 1];
            for (int x = 0; x <= nx; x++)
                for (int z = 0; z <= nz; z++)
                {
                    Vector3 p = new Vector3(HillX0 + x * step, 0f, HillZ0 + z * step);
                    p.y = HillHeight(p);
                    g[x, z] = p;
                    float noise = Mathf.PerlinNoise(p.x * 0.05f, p.z * 0.05f + 20f);
                    Color grass = Color.Lerp(new Color(0.55f, 0.75f, 0.85f), new Color(1.1f, 1.1f, 0.8f), noise);
                    // pétalas caídas perto da pista
                    float d = RoadDistance(p);
                    if (d > 14f && d < 34f) grass = Color.Lerp(grass, new Color(1.7f, 0.95f, 1.5f), 0.5f * noise);
                    c[x, z] = grass * 1.7f;
                }
            for (int x = 0; x < nx; x++)
                for (int z = 0; z < nz; z++)
                {
                    float top = Mathf.Max(Mathf.Max(g[x, z].y, g[x + 1, z].y), Mathf.Max(g[x, z + 1].y, g[x + 1, z + 1].y));
                    if (top < ctx.blueprint.groundY) continue;
                    kit.Quad(g[x, z], g[x, z + 1], g[x + 1, z + 1], g[x + 1, z], Leaf, c[x, z], c[x, z + 1], c[x + 1, z + 1], c[x + 1, z]);
                }
        }

        // ---------- Calçada e mobiliário ----------

        protected bool Street(int i)
        {
            i = ctx.Wrap(i);
            return i < helixStart || i > tougeEnd;
        }

        protected void Sidewalks()
        {
            for (int i = 0; i < ctx.NodeCount; i++)
            {
                if (!Street(i) || !Street(i + 1)) continue;
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 a = ctx.SidePoint(i, s * edge), b = ctx.SidePoint(i + 1, s * edge);
                    Vector3 a2 = ctx.SidePoint(i, s * (edge + 5.2f)), b2 = ctx.SidePoint(i + 1, s * (edge + 5.2f));
                    if (ctx.InsideDetour(a, 0.5f) || ctx.InsideDetour(b, 0.5f) || ctx.InsideDetour(a2, 0f) || ctx.InsideDetour(b2, 0f)) continue;
                    Vector3 h = Vector3.up * 0.22f;
                    Face(a + Vector3.down * 0.4f, b + Vector3.down * 0.4f, Vector3.up * 0.62f, Metal, Color.white, s > 0);
                    Top(a + h, b + h, a2 + h, b2 + h, Tile, new Color(0.95f, 0.85f, 1.05f), s > 0);
                    Face(a2 + Vector3.down * 1.2f, b2 + Vector3.down * 1.2f, Vector3.up * 1.42f, Dark, Color.white, s < 0);
                }
            }
        }

        protected Quaternion FacingRoad(int node, int side)
        {
            // a frente das peças do kit é o +Z local
            return Quaternion.LookRotation(-ctx.NodeRight(node) * side, Vector3.up);
        }

        protected void StreetFurniture()
        {
            float walked = 0f;
            int lamp = 0;
            for (int i = 0; i < ctx.NodeCount; i++)
            {
                walked += Vector3.Distance(ctx.NodePos(i), ctx.NodePos(i + 1));
                float side;
                float radius = TurnRadius(i, out side);
                OnFloor(i);

                // chevrons na parte de fora das curvas de drift
                if (radius < 60f && !(i > helixStart + 3 && i < helixEnd - 3 && i % 2 == 0))
                {
                    int s = side > 0f ? -1 : 1;
                    Vector3 p = ctx.SidePoint(i, s * (edge + 0.9f), Street(i) ? 0.2f : 0.9f);
                    if (!ctx.InsideDetour(p, 1f))
                    {
                        Quaternion look = Quaternion.LookRotation(-ctx.NodeFwd(i) * 0.8f - ctx.NodeRight(i) * s, Vector3.up);
                        kit.Add("TK_Chevron", p, look, new Vector3(side > 0f ? 1f : -1f, 1f, 1f) * 1.25f, Color.white);
                        AddGlow(ctx.SidePoint(i, s * (edge - 1f), 1f), Neon[3] * 0.5f, 9f);
                    }
                }

                if (walked < 27f) continue;
                walked = 0f;
                lamp++;
                if (i >= tougeStart && i <= tougeEnd) continue;
                int ls = lamp % 2 == 0 ? 1 : -1;
                if (radius < 60f) ls = side > 0f ? 1 : -1;   // por dentro, para não tapar o chevron
                Vector3 lp = ctx.SidePoint(i, ls * (edge + (Street(i) ? 0.8f : 0.3f)), Street(i) ? 0.2f : 0.9f);
                if (ctx.InsideDetour(lp, 1f)) continue;
                kit.Add("TK_Lamp", lp, FacingRoad(i, ls));
                AddGlow(ctx.SidePoint(i, ls * (edge - 3f), 3f), new Color(1f, 0.85f, 0.75f) * 0.8f, 13f);
            }

            OffFloor();

            // pórticos: avenida e expressa
            Vector3[] gantries = { new Vector3(42f, 0f, 0f), new Vector3(104f, 14f, 220f), new Vector3(0f, 14f, 218f) };
            for (int g = 0; g < gantries.Length; g++)
            {
                int i = Nearest3D(gantries[g]);
                OnFloor(i);
                kit.Add("TK_Gantry", ctx.NodePos(i) + Vector3.down * 0.6f, Quaternion.LookRotation(-ctx.NodeFwd(i), Vector3.up), new Vector3(0.93f, 1.08f, 1f), Color.white);
            }

            OffFloor();
            // faixas do cruzamento (scramble) e largada quadriculada
            Stripes(Nearest3D(new Vector3(188f, 0f, 0f)));
            Stripes(Nearest3D(new Vector3(245f, 0f, 62f)));
            Vector3 c = ctx.NodePos(Nearest3D(new Vector3(231f, 0f, 13f)));
            for (int k = -4; k <= 4; k++)
            {
                Quaternion q = Quaternion.Euler(0f, 45f, 0f);
                Ground(c + q * new Vector3(k * 2.1f, 0f, 0f), q, 1.05f, 7f, Metal);
            }
            Quaternion sr = ctx.NodeRot(0);
            for (int k = 0; k < 7; k++)
                Ground(ctx.NodePos(0) + ctx.NodeRight(0) * ((k - 3) * 3f), sr, 3f, 3f, TokyoBatcher.Px(1024 + 384, 1792, 128, 128));
        }

        protected void Stripes(int node)
        {
            for (int k = -5; k <= 5; k++)
                Ground(ctx.SidePoint(node, k * 1.9f), ctx.NodeRot(node), 0.95f, 6f, Metal);
        }

        protected void Ground(Vector3 p, Quaternion q, float w, float l, Rect uv)
        {
            Vector3 r = q * Vector3.right * w * 0.5f, f = q * Vector3.forward * l * 0.5f, u = Vector3.up * 0.035f;
            kit.Quad(p - r - f + u, p - r + f + u, p + r + f + u, p + r - f + u, uv, new Color(1.9f, 1.9f, 2f));
        }

        public int Nearest3D(Vector3 p)
        {
            int best = 0; float bd = float.MaxValue;
            for (int i = 0; i < ctx.NodeCount; i++)
            {
                float d = (ctx.NodePos(i) - p).sqrMagnitude;
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        // ---------- Beco (yokocho) ----------

        protected void Alley()
        {
            if (ctx.detourCorridors.Count == 0) return;
            List<Vector3> pts = ctx.detourCorridors[0].points;
            float half = ctx.detourCorridors[0].halfWidth;
            int count = 0;
            for (int i = 1; i < pts.Count - 1; i++)
            {
                Vector3 f = (pts[i + 1] - pts[i - 1]).normalized, r = Vector3.Cross(Vector3.up, f).normalized;
                if (RoadDistance(pts[i]) < edge + half + 1f) continue;
                if (++count % 3 == 1)
                {
                    kit.Add("TK_Lanterns", pts[i], Quaternion.LookRotation(f, Vector3.up), new Vector3((half + 0.6f) / 14.8f, 1f, 1f), Color.white);
                    AddGlow(pts[i] + Vector3.up * 5f, new Color(1f, 0.4f, 0.2f) * 1.1f, 14f);
                }
                if (count % 2 == 0)
                {
                    int s = count % 4 == 0 ? 1 : -1;
                    Vector3 p = pts[i] + r * (s * (half + 1.7f));
                    if (RoadDistance(p) > edge + 3f)
                    {
                        kit.Add("TK_Yatai", p, Quaternion.LookRotation(-r * s, Vector3.up), 1f, "yatai");
                        AddGlow(p + Vector3.up * 2f, Neon[2], 9f);
                    }
                }
            }

            Row[] rows = { new Row(), new Row() };
            for (int i = 1; i < pts.Count - 1; i++)
                for (int k = 0; k < 6; k++)
                {
                    Vector3 f = (pts[i + 1] - pts[i - 1]).normalized, r = Vector3.Cross(Vector3.up, f).normalized;
                    for (int s = 0; s < 2; s++)
                        TryBuilding(rows[s], Vector3.Lerp(pts[i], pts[i + 1], k / 6f), r, s * 2 - 1, half + 3.6f, rows[s].n % 2 == 0);
                }
        }

        // ---------- Prédios ----------

        protected static readonly string[] Wide = { "TK_Bld_01", "TK_Bld_02", "TK_Bld_04", "TK_Bld_05", "TK_Bld_07", "TK_Bld_08", "TK_Bld_09" };
        protected static readonly string[] Slim = { "TK_Bld_03", "TK_Bld_06", "TK_Bld_10" };

        /// <summary>Próximo prédio de cada fila. Fica na espera até caber: se testasse vários, os estreitos ganhavam sempre.</summary>
        protected class Row { public string next; public string last = ""; public int misses; public int n; }

        protected string Draw(Row row, bool slim)
        {
            row.n++;
            string[] list = slim || row.n % 3 == 0 ? Slim : Wide;
            string name = list[ctx.RangeInt(0, list.Length)];
            if (name == row.last) name = list[(System.Array.IndexOf(list, name) + 1) % list.Length];
            return name;
        }

        protected void StreetBuildings()
        {
            int from = tougeEnd + 2 - ctx.NodeCount;
            const int sub = 6;
            for (int s = -1; s <= 1; s += 2)
            {
                Row row = new Row();
                for (int i = from; i < helixStart + 1; i++)
                    for (int k = 0; k < sub; k++)
                    {
                        Vector3 p = Vector3.Lerp(ctx.NodePos(i), ctx.NodePos(i + 1), k / (float)sub);
                        Vector3 r = Vector3.Slerp(ctx.NodeRight(i), ctx.NodeRight(i + 1), k / (float)sub);
                        TryBuilding(row, p, r, s, edge + 5.2f, false);
                    }
            }
        }

        protected void TryBuilding(Row row, Vector3 onRoad, Vector3 right, int side, float setback, bool slim)
        {
            if (row.next == null) row.next = Draw(row, slim);
            string name = row.next;
            float w = Footwidth(name), d = 13f;
            Vector3 center = onRoad + right * side * (setback + d * 0.5f);
            center.y = 0.2f;
            Quaternion rot = Quaternion.LookRotation(-right * side, Vector3.up);
            if (!Free(center, rot, w, d, edge + 4.4f, 11.2f))
            {
                // não coube em ~28 m de rua: troca por um estreito
                if (++row.misses > 28) { row.misses = 0; row.next = Slim[ctx.RangeInt(0, Slim.Length)]; }
                return;
            }
            row.misses = 0; row.next = null; row.last = name;
            kit.Add(name, center, rot, new Vector3(1f, ctx.Range(0.94f, 1.08f), 1f), Color.white);
            Occupy(center, rot, w, d);
            AddGlow(onRoad + right * side * (setback - 3f) + Vector3.up * 3f, Neon[ctx.RangeInt(0, 8)], 15f);
            if (ctx.Chance(0.45f))
                kit.Add("TK_Vending", onRoad + right * side * (setback - 0.8f) + rot * Vector3.right * (w * 0.3f) + Vector3.up * 0.22f, rot);
        }

        protected static float Footwidth(string name)
        {
            switch (name)
            {
                case "TK_Bld_05": case "TK_Bld_08": return 24f;
                case "TK_Bld_03": case "TK_Bld_06": case "TK_Bld_10": return 8f;
                default: return name.StartsWith("TK_Far") ? 28f : 16f;
            }
        }

        protected bool Free(Vector3 c, Quaternion q, float w, float d, float clearRoad, float clearAlley)
        {
            int nx = Mathf.Max(2, Mathf.CeilToInt(w / 5f)), nz = Mathf.Max(2, Mathf.CeilToInt(d / 5f));
            for (int x = 0; x <= nx; x++)
                for (int z = 0; z <= nz; z++)
                {
                    Vector3 p = c + q * new Vector3((x / (float)nx - 0.5f) * w, 0f, (z / (float)nz - 0.5f) * d);
                    if (RoadDistance(p) < clearRoad) return false;
                    if (AlleyDistance(p) < clearAlley) return false;
                    for (int k = 0; k < built.Count; k++)
                        if ((built[k].p - p).sqrMagnitude < built[k].r * built[k].r) return false;
                }
            return true;
        }

        protected void Occupy(Vector3 c, Quaternion q, float w, float d)
        {
            // círculos de 4 m cobrindo a planta: barato e suficiente para não encavalar
            for (float x = -w * 0.5f + 3.6f; x <= w * 0.5f - 3.5f; x += 4f)
                for (float z = -d * 0.5f + 3.6f; z <= d * 0.5f - 3f; z += 3f)
                    built.Add(new Footprint { p = c + q * new Vector3(x, 0f, z), r = 3.9f });
        }

        public void Reserve(Vector3 p, float r) { built.Add(new Footprint { p = new Vector3(p.x, 0.2f, p.z), r = r }); }

        protected void CityBlocks()
        {
            // segunda fila, em grade
            for (float x = -110f; x <= 380f; x += 27f)
                for (float z = -130f; z <= 330f; z += 27f)
                {
                    Vector3 p = new Vector3(x + ctx.Range(-3f, 3f), 0f, z + ctx.Range(-3f, 3f));
                    if (HillHeight(p) > -1f || ctx.Chance(0.12f)) continue;
                    float near = RoadDistance(p);
                    if (near > 120f) continue;
                    string name = Wide[ctx.RangeInt(0, Wide.Length)];
                    float w = Footwidth(name);
                    // vira a frente para o lado da pista mais próxima
                    Vector3 to = loop[ctx.NodeNear(p)] - p; to.y = 0f;
                    Quaternion q = Mathf.Abs(to.x) > Mathf.Abs(to.z) ? Quaternion.LookRotation(new Vector3(Mathf.Sign(to.x), 0f, 0f)) : Quaternion.LookRotation(new Vector3(0f, 0f, Mathf.Sign(to.z)));
                    if (!Free(p, q, w, 13f, 23f, 14f)) continue;
                    kit.Add(name, p + Vector3.down * 0.6f, q, new Vector3(1f, ctx.Range(0.9f, 1.25f), 1f), new Color(0.85f, 0.85f, 0.95f));
                    Occupy(p, q, w, 13f);
                }

            // torres de fundo em anel, dos dois lados do circuito
            for (int i = 0; i < 64; i++)
            {
                float a = i / 64f * Mathf.PI * 2f;
                float rad = 1f + ctx.Range(0f, 0.35f);
                Vector3 p = new Vector3(60f + Mathf.Cos(a) * 340f * rad, -1f, 95f + Mathf.Sin(a) * 270f * rad);
                if (p.x < -170f && p.z > 60f) continue;   // lado do morro: horizonte aberto, com a lua
                if (!Free(p, Quaternion.identity, 30f, 30f, 60f, 60f)) continue;
                kit.Add("TK_Far_0" + (1 + ctx.RangeInt(0, 6)), p, Quaternion.Euler(0f, ctx.RangeInt(0, 4) * 90f, 0f));
                built.Add(new Footprint { p = p, r = 24f });
            }
        }

        protected void Garage()
        {
            Vector3 c = new Vector3(213f, -0.6f, 150f);
            kit.Add("TK_GarageCore", c, Quaternion.Euler(0f, 20f, 0f));
            for (int i = 0; i < 10; i++)
            {
                float a = i / 10f * Mathf.PI * 2f;
                Vector3 p = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 16.6f;
                Quaternion turn = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
                kit.Box(p + Vector3.up * 2.4f, new Vector3(1.4f, 4.8f, 1.4f), turn, Conc, new Color(0.9f, 0.85f, 1f));
                OnSlab(7f);
                kit.Box(p + Vector3.up * 9.4f, new Vector3(1.4f, 9.2f, 1.4f), turn, Conc, new Color(0.9f, 0.85f, 1f));
                OffFloor();
            }
            for (int i = helixStart; i < helixEnd; i += 2) AddGlow(ctx.NodePos(i) + Vector3.up * 2f, Neon[i % 4 == 0 ? 0 : 1] * 0.7f, 14f);
        }

        // ---------- Touge: torii, cerejeiras, lanternas ----------

        protected void TougeProps()
        {
            Vector3[] gates = { new Vector3(-58f, 11.2f, 139f), new Vector3(-66f, 4.5f, 83f) };
            for (int g = 0; g < gates.Length; g++)
            {
                int i = Nearest3D(gates[g]);
                kit.Add("TK_Torii", ctx.NodePos(i) + Vector3.down * 0.8f, Quaternion.LookRotation(-ctx.NodeFwd(i), Vector3.up));
                AddGlow(ctx.NodePos(i) + Vector3.up * 3f, new Color(1f, 0.45f, 0.2f), 16f);
            }

            // pagode no miolo do primeiro grampo
            Vector3 pag = new Vector3(-74.6f, 0f, 169.3f);
            if (kit.Has("TK_Pagoda"))
            {
                pag.y = HillHeight(pag) - 0.3f;
                kit.Add("TK_Pagoda", pag, Quaternion.Euler(0f, 90f, 0f), 1f, "pagoda");
                Reserve(pag, 10f);
            }

            float walked = 0f;
            int k = 0;
            for (int i = tougeStart; i <= tougeEnd + 4; i++)
            {
                walked += Vector3.Distance(ctx.NodePos(i), ctx.NodePos(i + 1));
                if (walked < 9f) continue;
                walked = 0f; k++;
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 p = ctx.SidePoint(i, s * (edge + ctx.Range(4.5f, 7.5f)));
                    if (RoadDistance(p) < edge + 3.8f) continue;
                    p.y = HillHeight(p) - 0.2f;
                    if ((k + (s > 0 ? 1 : 0)) % 2 == 0) Tree("TK_Sakura", p, ctx.Range(0.9f, 1.25f));
                    else
                    {
                        Vector3 l = ctx.SidePoint(i, s * (edge + 1.6f)); l.y = Mathf.Max(HillHeight(l), ctx.NodePos(i).y - 0.8f);
                        kit.Add("TK_StoneLantern", l, Quaternion.identity, 1.15f);
                        AddGlow(ctx.SidePoint(i, s * (edge - 1.5f), 1.5f), new Color(1f, 0.6f, 0.25f) * 0.9f, 11f);
                    }
                }
            }

            for (int t = 0; t < 260; t++)
            {
                Vector3 p = new Vector3(ctx.Range(HillX0 + 20f, 50f), 0f, ctx.Range(24f, HillZ1 - 30f));
                if (RoadDistance(p) < edge + 11f) continue;
                p.y = HillHeight(p);
                if (p.y < 0.4f) continue;
                p.y -= 0.3f;
                Tree("TK_SakuraLow", p, ctx.Range(0.9f, 1.6f));
            }
        }

        protected void Tree(string mesh, Vector3 p, float scale)
        {
            for (int i = 0; i < built.Count; i++)
            {
                Vector3 d = built[i].p - p; d.y = 0f;
                if (d.magnitude < built[i].r + 1.5f) return;
            }
            built.Add(new Footprint { p = new Vector3(p.x, 0.2f, p.z), r = 3.5f * scale });
            float v = ctx.Range(0.85f, 1.15f);
            kit.Add(mesh, p, Quaternion.Euler(0f, ctx.Range(0f, 360f), 0f), Vector3.one * scale, new Color(v, v * ctx.Range(0.9f, 1f), v), "sakura");
        }

        // ---------- Asfalto visual ----------

        /// <summary>
        /// A pista do gerador continua sendo o colisor; por cima entra uma malha mais densa com a luz
        /// dos letreiros assada por vértice. Funciona também na hélice, onde um lightmap de cima não serve.
        /// </summary>
        protected void RoadVisual()
        {
            Material m = RoadMaterial();
            List<List<Vector3>> lines = new List<List<Vector3>>();
            List<List<Vector3>> tans = new List<List<Vector3>>();
            List<float> widths = new List<float>();
            List<Vector3> tl = new List<Vector3>(ctx.tangents); tl.Add(ctx.tangents[0]);
            lines.Add(loop); tans.Add(tl); widths.Add(ctx.blueprint.roadWidth);
            for (int b = 0; b < ctx.track.branches.Count; b++)
            {
                List<Vector3> p = new List<Vector3>(), t = new List<Vector3>();
                for (int i = 0; i < ctx.track.branches[b].nodes.Length; i++)
                { p.Add(ctx.track.branches[b].nodes[i].position); t.Add(ctx.track.branches[b].nodes[i].forward); }
                lines.Add(p); tans.Add(t); widths.Add(ctx.track.branches[b].nodes[0].width);
            }

            Renderer[] old = ctx.trackRoot.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < old.Length; i++)
                if (System.Array.IndexOf(old[i].sharedMaterials, ctx.roadMaterial) >= 0) old[i].enabled = false;

            for (int k = 0; k < lines.Count; k++)
            {
                // a pista principal sai em pedaços onde passa por cima de outra; os metros seguem contínuos para as faixas casarem
                List<int> cuts = k == 0 ? FloorCuts(0, lines[k].Count - 1) : new List<int> { 0, lines[k].Count - 1 };
                float metres = 0f;
                for (int c = 0; c + 1 < cuts.Count; c++)
                {
                int a = cuts[c], count = cuts[c + 1] - a + 1;
                string name = k == 0 ? FloorRoadName("RoadVisual_0", a) : "RoadVisual_" + k;
                Mesh mesh = BuildVisual(lines[k].GetRange(a, count), tans[k].GetRange(a, count), widths[k], ctx.blueprint.shoulderWidth, ctx.blueprint.shoulderDrop, k == 0 ? 0f : -0.012f, metres);
                for (int i = a; i < cuts[c + 1]; i++) metres += Vector3.Distance(lines[k][i], lines[k][i + 1]);
                mesh = MapAssets.SaveMesh(mesh, ctx.blueprint.trackId, name);
                GameObject go = new GameObject(name);
                go.transform.SetParent(ctx.trackRoot, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = m;
                r.shadowCastingMode = ShadowCastingMode.Off;
                go.isStatic = true;
                }
            }
        }

        protected Mesh BuildVisual(List<Vector3> pts, List<Vector3> tans, float width, float shoulder, float drop, float lift, float metres = 0f)
        {
            float half = width * 0.5f;
            float[] lat = { -half - shoulder, -half, -half * 0.66f, -half * 0.33f, 0f, half * 0.33f, half * 0.66f, half, half + shoulder };
            int cols = lat.Length;
            const int sub = 3;   // ~2 m por anel
            List<Vector3> v = new List<Vector3>(); List<Vector2> uv = new List<Vector2>(); List<Color> c = new List<Color>(); List<int> t = new List<int>();
            float dist = metres;
            for (int i = 0; i < pts.Count; i++)
                for (int k = 0; k < (i == pts.Count - 1 ? 1 : sub); k++)
                {
                    float f = k / (float)sub;
                    Vector3 r0 = Vector3.Cross(Vector3.up, tans[i]).normalized;
                    Vector3 r1 = i + 1 < pts.Count ? Vector3.Cross(Vector3.up, tans[i + 1]).normalized : r0;
                    Vector3 q0 = pts[i], q1 = i + 1 < pts.Count ? pts[i + 1] : q0;
                    for (int x = 0; x < cols; x++)
                    {
                        float y = (x == 0 || x == cols - 1) ? -drop : 0f;
                        // interpola as bordas, igual aos triângulos do colisor
                        Vector3 p = Vector3.Lerp(q0 + r0 * lat[x], q1 + r1 * lat[x], f) + Vector3.up * (y + lift);
                        v.Add(p);
                        uv.Add(new Vector2(lat[x] / width + 0.5f, (dist + f * Vector3.Distance(q0, q1)) / 12f));
                        c.Add(Light(p));
                    }
                    if (k == sub - 1 || i == pts.Count - 1) dist += Vector3.Distance(q0, q1);
                }
            int rows = v.Count / cols;
            for (int i = 0; i < rows - 1; i++)
                for (int x = 0; x < cols - 1; x++)
                {
                    int a = i * cols + x, b = a + cols;
                    t.Add(a); t.Add(b); t.Add(b + 1); t.Add(a); t.Add(b + 1); t.Add(a + 1);
                }
            Mesh m = new Mesh();
            m.indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            m.SetVertices(v); m.SetUVs(0, uv); m.SetColors(c); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        protected Color Light(Vector3 p)
        {
            Color sum = Color.black;
            for (int i = 0; i < glows.Count; i++)
            {
                Vector3 d = glows[i].p - p;
                if (Mathf.Abs(d.y) > 8f) continue;   // não vaza de uma volta da hélice para a outra
                float k = 1f - d.magnitude / glows[i].r;
                if (k > 0f) sum += glows[i].c * (k * k);
            }
            float max = Mathf.Max(sum.r, Mathf.Max(sum.g, sum.b));
            if (max > 1f) sum /= max;
            sum.a = 1f;
            return sum;
        }

        protected Material RoadMaterial()
        {
            string dir = TokyoBatcher.ArtDir;
            string np = dir + "TK_Puddles.png";
            if (!System.IO.File.Exists(np))
            {
                const int S = 256;
                Texture2D tx = new Texture2D(S, S, TextureFormat.RGB24, false);
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float h = 0f, amp = 0.55f, fr = 4f;
                        for (int o = 0; o < 3; o++) { h += amp * Mathf.PerlinNoise(x / (float)S * fr + o * 17f, y / (float)S * fr); amp *= 0.55f; fr *= 2f; }
                        h = Mathf.Clamp01(h);
                        tx.SetPixel(x, y, new Color(h, h, h));
                    }
                System.IO.File.WriteAllBytes(np, tx.EncodeToPNG());
                Object.DestroyImmediate(tx);
                AssetDatabase.ImportAsset(np);
                TextureImporter ti = (TextureImporter)AssetImporter.GetAtPath(np);
                ti.wrapMode = TextureWrapMode.Mirror;   // espelhada: sem emenda visível
                ti.SaveAndReimport();
            }
            string path = dir + "TK_Road.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Gasoline/NeonRoad")); AssetDatabase.CreateAsset(m, path); }
            m.mainTexture = ctx.roadMaterial.mainTexture;
            m.SetTexture("_Noise", AssetDatabase.LoadAssetAtPath<Texture2D>(np));
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Fotografa a rua pronta num cubemap: é o reflexo do asfalto molhado e da lataria dos carros.</summary>
        public static void BakeCity(MapBuildContext ctx, Vector3 eye)
        {
            string path = TokyoBatcher.ArtDir + "TK_CityReflection.cubemap";
            Cubemap cube = new Cubemap(128, TextureFormat.RGB24, true);
            GameObject go = new GameObject("tmpCubeCam");
            Camera cam = go.AddComponent<Camera>();
            go.transform.position = eye;
            cam.farClipPlane = 900f; cam.nearClipPlane = 0.5f;
            cam.RenderToCubemap(cube);
            Object.DestroyImmediate(go);
            cube.SmoothEdges(4);
            cube.Apply(true);
            Cubemap old = AssetDatabase.LoadAssetAtPath<Cubemap>(path);
            if (old != null) { EditorUtility.CopySerialized(cube, old); cube = old; EditorUtility.SetDirty(old); }
            else AssetDatabase.CreateAsset(cube, path);
            AssetDatabase.LoadAssetAtPath<Material>(TokyoBatcher.ArtDir + "TK_Road.mat").SetTexture("_Cube", cube);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = cube;
            RenderSettings.reflectionIntensity = 0.9f;
        }
    }
}
