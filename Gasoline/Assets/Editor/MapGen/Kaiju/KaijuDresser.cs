using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Gasoline.Kaiju;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Cenário do Neon Kaiju. Usa as ferramentas e as peças do Neon Touge (TokyoDresser) mais o kit do
    /// Kaiju, com arranjo próprio: garagem de dois andares, baía, ponte, píer e parque.
    /// </summary>
    public class KaijuDresser : TokyoDresser
    {
        private const string KJ = "kaiju";
        public static readonly Rect Bay = Rect.MinMaxRect(-8f, 212f, 350f, 640f);   // x, z
        private const float WaterY = -0.35f;

        private int rampStart, garageIn, garageOut, lowEnd, bridgeA, bridgeB;

        /// <summary>Tudo que some quando a ponte cai: asfalto visual, muretas, cabos e paredes.</summary>
        public Transform BridgeSection { get; private set; }

        public KaijuDresser(MapBuildContext ctx) : base(ctx)
        {
            kit.LoadKit(KaijuKit.Fbx, KJ, KaijuKit.Batched);
        }

        public override void Dress()
        {
            int n = ctx.NodeCount;
            for (int i = 1; i < n; i++)
            {
                if (rampStart == 0 && ctx.NodePos(i).y > 0.15f) rampStart = i;
                if (ctx.NodePos(i).y > 0.25f) lowEnd = i;
            }
            garageIn = Nearest3D(new Vector3(210f, 0f, 66f));
            garageOut = Nearest3D(new Vector3(214f, 14f, 193f));
            bridgeA = ctx.NodeAt(ctx.blueprint.chunkedSegments[0].fromT);
            bridgeB = ctx.NodeAt(ctx.blueprint.chunkedSegments[0].toT);
            for (int i = garageIn; i <= garageOut; i++) if (ctx.NodePos(i).y > 4f) { floorFrom = i; break; }
            floorTo = garageOut;
            BridgeSection = ctx.PlaceEmpty("BridgeSection", Vector3.zero, Quaternion.identity, ctx.eventsRoot).transform;

            Reserve(new Vector3(182f, 0f, 133f), 74f);
            Reserve(new Vector3(-75f, 0f, 245f), 46f);

            LevelPier();
            Decks();
            GarageInside();
            RoofExit();
            Bridge();
            Pier();
            PierRamp();
            Shore();
            Street();
            Park();
            Skyline();

            Transform root = ctx.PlaceEmpty("KaijuCity", Vector3.zero, Quaternion.identity, ctx.decorRoot).transform;
            int tris = kit.Triangles;
            int meshes = kit.Flush(ctx, root);
            Water(root);
            Asphalt();
            Debug.Log("[Kaiju] " + meshes + " malhas de cenário, " + tris + " triângulos, " + glows.Count + " luzes assadas.");
        }

        // ---------- Consultas ----------

        private bool InGarage(int i) { return i >= garageIn && i <= garageOut; }
        private bool OnBridgeGap(int i) { return i >= bridgeA && i < bridgeB; }
        private static bool InBay(Vector3 p, float margin)
        {
            return p.x > Bay.xMin - margin && p.x < Bay.xMax + margin && p.z > Bay.yMin - margin && p.z < Bay.yMax + margin;
        }

        /// <summary>Há um andar por cima deste nó?</summary>
        private bool HasAbove(int i, out float gap) { int j; return HasAbove(i, out gap, out j); }

        private bool HasAbove(int i, out float gap, out int over)
        {
            Vector3 p = ctx.NodePos(i);
            gap = 0f; over = -1;
            for (int j = garageIn; j <= garageOut; j++)
            {
                Vector3 q = ctx.NodePos(j);
                float dy = q.y - p.y;
                if (dy < 5f || dy > 9f) continue;
                if (new Vector2(q.x - p.x, q.z - p.z).magnitude < 4f) { gap = dy; over = j; return true; }
            }
            return false;
        }

        /// <summary>Nenhum outro asfalto na mesma altura passa por este ponto.</summary>
        private bool ClearAtLevel(Vector3 p, float height)
        {
            for (int k = 0; k < ctx.NodeCount; k++)
            {
                Vector3 q = ctx.NodePos(k);
                if (q.y < p.y - 5f || q.y > p.y + height - 1f) continue;
                if (new Vector2(q.x - p.x, q.z - p.z).magnitude < edge + 0.3f) return false;
            }
            return true;
        }

        // ---------- Pista elevada ----------

        private void Decks()
        {
            Color white = Color.white, dim = new Color(0.55f, 0.55f, 0.65f);
            for (int i = rampStart - 1; i <= lowEnd; i++)
            {
                Vector3 p0 = ctx.NodePos(i), p1 = ctx.NodePos(i + 1), r0 = ctx.NodeRight(i), r1 = ctx.NodeRight(i + 1);
                if (OnBridgeGap(i)) continue;
                OnFloor(i);
                bool garage = InGarage(i);
                bool solid = p0.y < (garage ? 2f : 6.3f);   // baixo: aterro; alto: laje com pilares
                Rect strip = garage ? Tk(i % 12 < 6 ? 0 : 1) : p0.y > 6.3f ? Tk(1) : Tk(2);
                Color glow = garage ? Neon[i % 12 < 6 ? 0 : 1] : p0.y > 6.3f ? Neon[1] : Neon[2];
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 a = p0 + r0 * (s * edge), b = p1 + r1 * (s * edge);
                    if (ctx.InsideDetour(a, 0.5f) || ctx.InsideDetour(b, 0.5f) || ctx.InsideWallGap(a) || ctx.InsideWallGap(b)) continue;
                    Vector3 oa = r0 * (s * 0.45f), ob = r1 * (s * 0.45f), up = Vector3.up * 1.05f, dn = Vector3.down * 0.5f;
                    Face(a + dn, b + dn, up - dn, Conc, white, s > 0);
                    Face(a + Vector3.up * 0.72f - oa * 0.1f, b + Vector3.up * 0.72f - ob * 0.1f, Vector3.up * 0.14f, strip, white, s > 0);
                    Top(a + up, b + up, a + up + oa, b + up + ob, Conc, white, s > 0);
                    float bottom = solid ? p0.y + 1f : 1.2f, bottomB = solid ? p1.y + 1f : 1.2f;
                    Vector3 ea = a + oa + up, eb = b + ob + up, la = a + oa + Vector3.down * bottom, lb = b + ob + Vector3.down * bottomB;
                    if (s < 0) kit.Quad(la, ea, eb, lb, Conc, dim); else kit.Quad(lb, eb, ea, la, Conc, dim);
                    if (i % 2 == 0) Face(a + oa * 1.1f + Vector3.up * 0.2f, b + ob * 1.1f + Vector3.up * 0.2f, Vector3.up * 0.25f, strip, white, s < 0);
                    if (i % 3 == 0) AddGlow(a + Vector3.up, glow * 0.45f, 9f);
                }
                if (!solid)
                {
                    float w = edge + 0.45f;
                    Vector3 d = Vector3.down * 1.2f;
                    kit.Quad(p0 + r0 * w + d, p1 + r1 * w + d, p1 - r1 * w + d, p0 - r0 * w + d, Conc, new Color(0.5f, 0.47f, 0.65f));
                }
                if (!solid && !garage && i % 4 == 0 && LowerRoadClear(p0, 4f)) Pillar(p0, ctx.NodeRot(i), i % 8 == 0 ? 0 : 1);
            }
            OffFloor();
        }

        private static Rect Tk(int column) { return TokyoBatcher.Solid(column, 1); }

        private void Pillar(Vector3 deck, Quaternion rot, int neon)
        {
            float gy = ctx.blueprint.groundY, top = deck.y - 1.2f;
            kit.Box(new Vector3(deck.x, (gy + top) * 0.5f, deck.z), new Vector3(3f, top - gy, 2.4f), rot, Conc, new Color(0.8f, 0.75f, 0.95f));
            kit.Box(new Vector3(deck.x, top - 0.6f, deck.z), new Vector3(20f, 1.2f, 2.8f), rot, Conc, new Color(0.7f, 0.65f, 0.9f));
            kit.Box(new Vector3(deck.x, gy + 2f, deck.z), new Vector3(3.1f, 0.3f, 2.5f), rot, Tk(neon), Color.white);
        }

        // ---------- Garagem ----------

        private static readonly Color[] Paint =
        {
            new Color(0.95f, 0.25f, 0.3f), new Color(0.2f, 0.6f, 1f), new Color(1f, 0.75f, 0.15f),
            new Color(0.9f, 0.9f, 0.95f), new Color(0.55f, 0.3f, 0.9f), new Color(0.25f, 0.85f, 0.55f), new Color(0.25f, 0.25f, 0.3f)
        };

        private void Car(Vector3 p, float yaw)
        {
            kit.Add("KJ_Car" + (char)('A' + ctx.RangeInt(0, 3)), p, Quaternion.Euler(0f, yaw, 0f), Vector3.one * 1.2f, Paint[ctx.RangeInt(0, Paint.Length)], KJ);
        }

        private void GarageInside()
        {
            for (int i = garageIn; i <= garageOut; i++)
            {
                float gap; int over;
                if (!HasAbove(i, out gap, out over)) continue;
                Vector3 p = ctx.NodePos(i);
                if (i % 2 == 0)
                {
                    OnFloor(over);
                    kit.Add("KJ_CeilLight", p + Vector3.up * (gap - 1.35f), ctx.NodeRot(i), 1f, KJ);
                    AddGlow(p + Vector3.up * 2.5f, new Color(0.95f, 0.9f, 1f) * 0.55f, 12f);
                }
                if (i % 3 != 0) continue;
                OnFloor(i);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 c = ctx.SidePoint(i, s * (edge + 1.1f));
                    if (ClearAtLevel(c, gap - 1.2f)) kit.Add("KJ_Column", c, ctx.NodeRot(i), new Vector3(1f, (gap - 1.2f) / 6f, 1f), Color.white, KJ);
                }
            }

            // miolo: um piso por andar, com carros parados
            for (int f = 0; f < 3; f++)
            {
                float y = f * 7f;
                if (f == 0) OffFloor(); else OnSlab(y);
                kit.Box(new Vector3(182f, y - 0.65f, 133f), new Vector3(27.5f, 1.2f, 46f), Quaternion.identity, Conc, new Color(0.75f, 0.72f, 0.9f));
                for (int k = 0; k < 7; k++)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        if (f == 2 && k > 3) continue;   // em cima, o fundo é da placa
                        Vector3 p = new Vector3(182f + s * 8.5f, y, 113f + k * 6.4f);
                        if (ctx.Chance(0.78f)) Car(p, 90f * s + ctx.Range(-4f, 4f));
                        else if (f < 2) kit.Add("KJ_Free", p + Vector3.up * 2.6f, Quaternion.Euler(0f, 90f * s, 0f), 1f, KJ);
                    }
                if (f < 2)
                    for (int k = 0; k < 4; k++)
                        for (int s = -1; s <= 1; s += 2)
                            kit.Add("KJ_Column", new Vector3(182f + s * 3.4f, y, 114f + k * 12.6f), Quaternion.identity, new Vector3(1f, 5.75f / 6f, 1f), Color.white, KJ);
            }

            // número do andar no fim da reta, de frente para quem chega
            for (int f = 0; f < 2; f++)
            {
                if (f == 0) OffFloor(); else OnSlab(7f);
                kit.Add("KJ_Floor" + (f + 1), new Vector3(210f, f * 7f + 3.2f, 191f), Quaternion.Euler(0f, 180f, 0f), 1.5f, KJ);
            }
            OnSlab(14f);
            kit.Add("KJ_Floor3", new Vector3(196f, 16.6f, 152f), Quaternion.Euler(0f, 180f, 0f), 1.4f, KJ);

            // placa gigante no telhado e outra na entrada
            Quaternion south = Quaternion.Euler(0f, 180f, 0f);
            kit.Add("KJ_SignP", new Vector3(182f, 14f, 150f), south, 1.7f, KJ);
            OffFloor();
            kit.Add("KJ_SignP", new Vector3(231f, -0.6f, 58f), south, 1.25f, KJ);
            Reserve(new Vector3(231f, 0f, 58f), 9f);
            kit.Add("KJ_Gate", ctx.NodePos(garageIn), south, new Vector3(2.45f, 1.2f, 1.2f), Color.white, KJ);
        }

        // ---------- Saída secreta do telhado ----------

        private void RoofExit()
        {
            OnSlab(14f);
            // piso um dedo abaixo da pista: o muro da curva abre aqui (wallGaps) e o tapume esconde a rampa
            kit.Box(new Vector3(210f, 13.26f, 215.7f), new Vector3(22.4f, 1.2f, 51.6f), Quaternion.identity, Conc, new Color(0.7f, 0.68f, 0.85f));
            Side(198.9f, RoofLeft.z, 241f);
            Side(221.1f, RoofRight.z, 241f);
            // emenda da mureta da curva com as laterais da saída
            Vector3 before, after;
            RoofGap(out before, out after);
            Rail(before, RoofLeft);
            Rail(RoofRight, after);
            for (int s = -1; s <= 1; s += 2)
                foreach (float z in new[] { 216f, 238f })
                    kit.Box(new Vector3(210f + s * 8f, 5.9f, z), new Vector3(1.6f, 13.6f, 1.6f), Quaternion.identity, Conc, new Color(0.8f, 0.75f, 0.95f));
            OffFloor();
            for (int k = 0; k < 4; k++) AddGlow(new Vector3(210f, 15.5f, 224f + k * 5f), Neon[2] * 0.8f, 10f);
        }

        public static readonly Vector3 RoofLeft = new Vector3(198.9f, 14f, 195f), RoofRight = new Vector3(221.1f, 14f, 221.5f);

        /// <summary>Últimos pontos com parede antes e depois da abertura da curva (borda esquerda).</summary>
        public void RoofGap(out Vector3 before, out Vector3 after)
        {
            before = after = Vector3.zero;
            bool inside = false;
            for (int i = 1; i < ctx.NodeCount; i++)
            {
                Vector3 p = ctx.SidePoint(i, -edge);
                bool gap = ctx.InsideWallGap(p);
                if (gap && !inside) before = ctx.SidePoint(i - 1, -edge);
                if (!gap && inside) after = p;
                inside = gap;
            }
        }

        private void Rail(Vector3 a, Vector3 b)
        {
            Quaternion q = Quaternion.LookRotation(b - a);
            Vector3 c = (a + b) * 0.5f + Vector3.up * 0.4f;
            kit.Box(c, new Vector3(0.45f, 1.3f, Vector3.Distance(a, b) + 0.3f), q, Conc, Color.white);
            kit.Box(c + Vector3.up * 0.2f, new Vector3(0.55f, 0.16f, Vector3.Distance(a, b)), q, Tk(2), Color.white);
        }

        private void Side(float x, float z0, float z1)
        {
            Vector3 c = new Vector3(x, 14.4f, (z0 + z1) * 0.5f);
            kit.Box(c, new Vector3(0.45f, 1.3f, z1 - z0), Quaternion.identity, Conc, Color.white);
            kit.Box(c + Vector3.up * 0.2f, new Vector3(0.55f, 0.16f, z1 - z0), Quaternion.identity, Tk(2), Color.white);
        }

        // ---------- Ponte ----------

        private void Bridge()
        {
            float[] towers = { 146f, 44f };
            for (int t = 0; t < 2; t++)
            {
                int i = Nearest3D(new Vector3(towers[t], 9f, 480f));
                kit.Add("KJ_BridgeTower", ctx.NodePos(i), ctx.NodeRot(i), 1f, KJ);
            }

            KaijuKit.Quads q = new KaijuKit.Quads();
            Color dim = new Color(0.55f, 0.55f, 0.65f);
            for (int i = bridgeA; i < bridgeB; i++)
            {
                Vector3 p0 = ctx.NodePos(i), p1 = ctx.NodePos(i + 1), r0 = ctx.NodeRight(i), r1 = ctx.NodeRight(i + 1), up = Vector3.up;
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 a = p0 + r0 * (s * edge), b = p1 + r1 * (s * edge);
                    q.Both(a - up * 0.5f, a + up * 1.05f, b + up * 1.05f, b - up * 0.5f, Conc, dim);
                    Vector3 oa = a - r0 * (s * 0.06f), ob = b - r1 * (s * 0.06f), na = a + r0 * (s * 0.06f), nb = b + r1 * (s * 0.06f);
                    q.Both(oa + up * 0.72f, oa + up * 0.86f, ob + up * 0.86f, ob + up * 0.72f, Tk(1), Color.white);
                    q.Both(na + up * 0.3f, na + up * 0.6f, nb + up * 0.6f, nb + up * 0.3f, Tk(0), Color.white);
                    if (i % 3 == 0) AddGlow(a + up, Neon[1] * 0.45f, 9f);
                }
            }
            // cabo principal: parábola de torre a torre, com pendurais
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 16; k++)
                {
                    Vector3 a = Cable(k / 16f, s), b = Cable((k + 1) / 16f, s), h = Vector3.up * 0.28f;
                    q.Both(a - h, a + h, b + h, b - h, Tk(0), Color.white);
                    if (k > 0) q.Both(new Vector3(a.x - 0.08f, 9.5f, a.z), a + Vector3.left * 0.08f, a + Vector3.right * 0.08f, new Vector3(a.x + 0.08f, 9.5f, a.z), Conc, Color.white);
                }
            Material loose = AssetDatabase.LoadAssetAtPath<Material>(TokyoBatcher.ArtDir + "TK_NeonLoose.mat");
            KaijuKit.Object("Rails", q.Save(ctx.blueprint.trackId, "BridgeRails"), loose, BridgeSection);

            // paredes do trecho que cai (o gerador só faz parede no asfalto contínuo)
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 a = ctx.SidePoint(bridgeA, s * (edge + 0.8f)), b = ctx.SidePoint(bridgeB, s * (edge + 0.8f));
                GameObject w = ctx.PlaceEmpty("Wall", (a + b) * 0.5f + Vector3.up * 2.5f, Quaternion.LookRotation(b - a), BridgeSection);
                w.AddComponent<BoxCollider>().size = new Vector3(1.6f, 6f, Vector3.Distance(a, b) + 1f);
            }
        }

        private static Vector3 Cable(float t, int side)
        {
            float u = t * 2f - 1f;
            return new Vector3(Mathf.Lerp(146f, 44f, t), 14f + 31f * u * u, 480f + side * 15.4f);
        }

        // ---------- Píer (rota entre as pernas) ----------

        private const float PierLevel = 2.6f, RampRise = 1.55f;
        private static readonly Vector2 PierFlat = new Vector2(142f, 44f);    // x em que a descida acaba e em que a subida começa
        private static readonly Vector2 Ramp = new Vector2(127f, 114f);       // pé e ponta da rampinha: o salto passa entre as pernas

        private List<Vector3> _old;           // eixo do píer como o gerador fez
        private float[] _main;                // 1 = anel ainda em cima da pista principal

        /// <summary>
        /// Emenda do píer: enquanto qualquer parte dele estiver sobre a pista principal, as duas têm exatamente a mesma altura;
        /// só depois de largar a pista ele desce (e o contrário na volta). Antes havia um degrau de até 1,6 m nas duas pontas.
        /// </summary>
        private void LevelPier()
        {
            List<Vector3> pts = ctx.detourCorridors[0].points;
            _old = new List<Vector3>(pts);
            int n = pts.Count;
            _main = new float[n];
            int a = 0, b = n - 1;
            for (int i = 0; i < n; i++)
            {
                Vector3 r = Vector3.Cross(Vector3.up, (pts[Mathf.Min(i + 1, n - 1)] - pts[Mathf.Max(i - 1, 0)]).normalized).normalized;
                bool on = false;
                for (int k = -4; k <= 4; k++) { float y; if (MainRoad(pts[i] + r * (ctx.detourCorridors[0].halfWidth * k / 4f), out y) < edge + 0.8f) on = true; }
                if (on && i < n / 2) a = i; else if (on && b == n - 1) b = i;
            }
            float ya, yb; MainRoad(pts[a], out ya); MainRoad(pts[b], out yb);
            float[] h = new float[n], along = new float[n];
            for (int i = 1; i < n; i++) along[i] = along[i - 1] + Vector2.Distance(new Vector2(pts[i].x, pts[i].z), new Vector2(pts[i - 1].x, pts[i - 1].z));
            int down = a, up = b;
            for (int i = a; i <= b; i++) { if (pts[i].x > PierFlat.x) down = i + 1; if (pts[i].x > PierFlat.y) up = i + 1; }
            for (int i = 0; i < n; i++)
            {
                float y; MainRoad(pts[i], out y);
                h[i] = i <= a || i >= b ? y : i < down ? Mathf.Lerp(ya, PierLevel, Ease(along[a], along[down], along[i])) : i <= up ? PierLevel : Mathf.Lerp(PierLevel, yb, Ease(along[up], along[b], along[i]));
                _main[i] = i <= a || i >= b ? 1f : i <= a + 3 ? 1f - (i - a) / 4f : i >= b - 3 ? 1f - (b - i) / 4f : 0f;
            }
            for (int i = 0; i < n; i++) pts[i] = new Vector3(pts[i].x, h[i], pts[i].z);
            Debug.Log("[Kaiju] píer: larga a pista no nó " + a + " (" + (along[down] - along[a]).ToString("0") + " m de descida de " + ya.ToString("0.0") + "), volta no nó " + b + " de " + n + " (" + (along[b] - along[up]).ToString("0") + " m de subida até " + yb.ToString("0.0") + ")");

            Transform root = ctx.trackRoot.Find("Detours/Detour_pier");
            foreach (MeshFilter f in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (f.name != "Surface" && f.name != "Walls") continue;
                Mesh m = f.sharedMesh; Vector3[] v = m.vertices;
                for (int i = 0; i < v.Length; i++) { float was; int s; float t; Along(_old, v[i], out s, out t, out was); v[i].y += PierY(v[i]) - was; }
                m.vertices = v; m.RecalculateBounds(); EditorUtility.SetDirty(m);
                MeshCollider c = f.GetComponent<MeshCollider>(); c.sharedMesh = null; c.sharedMesh = m;
            }
            Gasoline.Track.TrackBranch br = ctx.track.branches[0];
            for (int i = 0; i < br.nodes.Length; i++)
            {
                Vector3 f = (pts[Mathf.Min(i + 1, n - 1)] - pts[Mathf.Max(i - 1, 0)]).normalized;
                br.nodes[i] = new Gasoline.Track.TrackNode(pts[i], f, br.nodes[i].width);
            }
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("CP_") || t.name.StartsWith("GateBlock"))
                {
                    float was, k; int s; Along(_old, t.position, out s, out k, out was);
                    t.position += Vector3.up * (PierY(t.position) - was);
                }
        }

        private static float Ease(float a, float b, float x) { return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x)); }

        private float MainRoad(Vector3 p, out float y)
        {
            List<Vector3> loop = new List<Vector3>(ctx.points) { ctx.points[0] };
            for (int i = loop.Count - 1; i >= 0; i--) if (Mathf.Abs(loop[i].x - p.x) + Mathf.Abs(loop[i].z - p.z) > 90f) loop.RemoveAt(i);
            if (loop.Count < 2) { y = 0f; return 999f; }
            return MapBuildContext.DistanceToPolyline(loop, p, out y);
        }

        private static void Along(List<Vector3> line, Vector3 p, out int seg, out float t, out float y)
        {
            float best = 1e9f; seg = 0; t = 0f; y = 0f;
            for (int i = 0; i + 1 < line.Count; i++)
            {
                Vector2 a = new Vector2(line[i].x, line[i].z), d = new Vector2(line[i + 1].x, line[i + 1].z) - a, q = new Vector2(p.x, p.z) - a;
                float k = Mathf.Clamp01(Vector2.Dot(q, d) / d.sqrMagnitude), e = (q - d * k).sqrMagnitude;
                if (e < best) { best = e; seg = i; t = k; y = Mathf.Lerp(line[i].y, line[i + 1].y, k); }
            }
        }

        /// <summary>Altura do píer naquele ponto do plano, já emendada com a pista principal.</summary>
        private float PierY(Vector3 p)
        {
            int s; float t, own, main;
            Along(ctx.detourCorridors[0].points, p, out s, out t, out own);
            float w = Mathf.Lerp(_main[s], _main[s + 1], t);
            if (w <= 0f) return own;
            MainRoad(p, out main);
            return Mathf.Lerp(own, main, w);
        }

        private Vector3 OnPier(Vector3 p) { p.y = PierY(p); return p; }

        /// <summary>Rampinha de lado a lado, de perfil curvo e fechada atrás: impulsiona o carro por entre as pernas do Kaiju.</summary>
        private void PierRamp()
        {
            const int rows = 13;
            float half = ctx.detourCorridors[0].halfWidth;
            float z = 0f; { int s; float t, y; Along(ctx.detourCorridors[0].points, new Vector3((Ramp.x + Ramp.y) * 0.5f, 0f, 440f), out s, out t, out y); z = Mathf.Lerp(ctx.detourCorridors[0].points[s].z, ctx.detourCorridors[0].points[s + 1].z, t); }
            System.Func<float, float, Vector3> at = (u, side) => new Vector3(Mathf.Lerp(Ramp.x, Ramp.y, u), PierLevel - 0.02f + (RampRise + 0.02f) * Mathf.Pow(u, 1.55f), z + side * half);
            List<Vector3> v = new List<Vector3>(); List<int> tri = new List<int>();
            for (int i = 0; i <= rows; i++) { v.Add(at(i / (float)rows, -1f)); v.Add(at(i / (float)rows, 1f)); }
            // o carro anda para -x: a direita dele é +z
            for (int i = 0; i < rows; i++) { int k = i * 2; tri.AddRange(new[] { k, k + 3, k + 1, k, k + 2, k + 3 }); }
            int e = v.Count; Vector3 l = at(1f, -1f), r = at(1f, 1f), dn = Vector3.up * (RampRise + 1f);
            v.Add(l); v.Add(r); v.Add(r - dn); v.Add(l - dn);
            tri.AddRange(new[] { e, e + 2, e + 1, e, e + 3, e + 2, e, e + 1, e + 2, e, e + 2, e + 3 });
            Mesh m = new Mesh(); m.SetVertices(v); m.SetTriangles(tri, 0); m.RecalculateNormals(); m.RecalculateBounds();
            if (m.normals[2].y < 0f) { tri.Reverse(); m.SetTriangles(tri, 0); m.RecalculateNormals(); }
            m = MapAssets.SaveMesh(m, ctx.blueprint.trackId, "PierRamp");
            GameObject go = ctx.PlaceEmpty("PierRamp", Vector3.zero, Quaternion.identity, ctx.trackRoot);
            go.AddComponent<MeshCollider>().sharedMesh = m;

            // desenho: concreto escuro com setas de luz subindo e friso aceso na ponta
            Color dark = new Color(0.62f, 0.6f, 0.75f);
            for (int i = 0; i < rows; i++)
                kit.Quad(at(i / (float)rows, -1f), at((i + 1f) / rows, -1f), at((i + 1f) / rows, 1f), at(i / (float)rows, 1f), Conc, dark);
            kit.Quad(r, l, l - dn, r - dn, Conc, dark);
            Vector3 lift = Vector3.up * 0.05f;
            for (int c = 0; c < 3; c++)
                for (int s = -1; s <= 1; s += 2)
                {
                    // cada metade da seta segue a curva da rampa em 4 pedaços
                    for (int k = 0; k < 4; k++)
                    {
                        float s0 = k / 4f, s1 = (k + 1) / 4f, u0 = 0.26f + c * 0.24f - s0 * 0.2f, u1 = 0.26f + c * 0.24f - s1 * 0.2f;
                        Vector3 p0 = at(u0, s * s0 * 0.72f) + lift, p1 = at(u0 + 0.09f, s * s0 * 0.72f) + lift, p2 = at(u1 + 0.09f, s * s1 * 0.72f) + lift, p3 = at(u1, s * s1 * 0.72f) + lift;
                        if (s > 0) kit.Quad(p0, p1, p2, p3, Tk(5), Color.white); else kit.Quad(p3, p2, p1, p0, Tk(5), Color.white);
                    }
                }
            kit.Quad(at(0.965f, -1f) + lift, at(1f, -1f) + lift, at(1f, 1f) + lift, at(0.965f, 1f) + lift, Tk(0), Color.white);
            for (int s = -1; s <= 1; s++) { AddGlow(at(0.9f, s * 0.8f) + Vector3.up, Neon[0] * 0.8f, 11f); AddGlow(at(0.3f, s * 0.8f) + Vector3.up, Neon[5] * 0.6f, 10f); }
        }

        private void Pier()
        {
            List<Vector3> pts = ctx.detourCorridors[0].points;
            float half = ctx.detourCorridors[0].halfWidth;
            for (int i = 1; i < pts.Count - 2; i++)
            {
                Vector3 f0 = (pts[i + 1] - pts[i - 1]).normalized, f1 = (pts[i + 2] - pts[i]).normalized;
                Vector3 r0 = Vector3.Cross(Vector3.up, f0).normalized, r1 = Vector3.Cross(Vector3.up, f1).normalized;
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 a = OnPier(pts[i] + r0 * (s * half)), b = OnPier(pts[i + 1] + r1 * (s * half));
                    if (ctx.InsideMainRoad(a, 0.4f) || ctx.InsideMainRoad(b, 0.4f)) continue;
                    Vector3 up = Vector3.up * 0.9f, oa = r0 * (s * 0.4f), ob = r1 * (s * 0.4f);
                    Vector3 fa = new Vector3(a.x, -1f, a.z) + oa, fb = new Vector3(b.x, -1f, b.z) + ob;
                    Face(a + Vector3.down * 0.4f, b + Vector3.down * 0.4f, up + Vector3.up * 0.4f, Conc, Color.white, s > 0);
                    Face(a + Vector3.up * 0.55f - oa * 0.1f, b + Vector3.up * 0.55f - ob * 0.1f, Vector3.up * 0.16f, Tk(5), Color.white, s > 0);
                    Top(a + up, b + up, a + up + oa, b + up + ob, Conc, Color.white, s > 0);
                    if (s < 0) kit.Quad(fa, a + up + oa, b + up + ob, fb, Conc, new Color(0.5f, 0.5f, 0.62f));
                    else kit.Quad(fb, b + up + ob, a + up + oa, fa, Conc, new Color(0.5f, 0.5f, 0.62f));
                    if (i % 2 == 0) AddGlow(a + Vector3.up, Neon[5] * 0.5f, 9f);
                }
            }
            foreach (Vector3 at in new[] { new Vector3(148f, 2f, 440f), new Vector3(38f, 2f, 438f) })
            {
                int k = 1;
                for (int i = 1; i < pts.Count - 1; i++) if ((pts[i] - at).sqrMagnitude < (pts[k] - at).sqrMagnitude) k = i;
                kit.Add("TK_Lanterns", pts[k], Quaternion.LookRotation((pts[k + 1] - pts[k - 1]).normalized), new Vector3((half + 0.6f) / 14.8f, 1f, 1f), Color.white);
                AddGlow(pts[k] + Vector3.up * 4f, new Color(1f, 0.4f, 0.2f), 14f);
            }
        }

        // ---------- Água e margem ----------

        private void Shore()
        {
            // mureta do cais nas margens de terra (o norte é mar aberto)
            Edge(new Vector3(Bay.xMin, 0f, Bay.yMin), new Vector3(Bay.xMax, 0f, Bay.yMin));
            Edge(new Vector3(Bay.xMin, 0f, Bay.yMin), new Vector3(Bay.xMin, 0f, Bay.yMax));
            Edge(new Vector3(Bay.xMax, 0f, Bay.yMin), new Vector3(Bay.xMax, 0f, Bay.yMax));
            Vector3[] boats = { new Vector3(26f, 0f, 262f), new Vector3(178f, 0f, 246f), new Vector3(300f, 0f, 258f), new Vector3(60f, 0f, 540f), new Vector3(230f, 0f, 560f) };
            for (int i = 0; i < boats.Length; i++)
            {
                kit.Add("KJ_Boat", boats[i] + Vector3.up * (WaterY - 0.1f), Quaternion.Euler(0f, ctx.Range(0f, 360f), 0f), 1.4f, KJ);
                AddGlow(boats[i] + Vector3.up, Neon[3], 24f);
            }
        }

        private void Edge(Vector3 a, Vector3 b)
        {
            int n = Mathf.CeilToInt(Vector3.Distance(a, b) / 24f);
            for (int i = 0; i < n; i++)
            {
                Vector3 p = Vector3.Lerp(a, b, (i + 0.5f) / n);
                Quaternion q = Quaternion.LookRotation(b - a);
                float len = Vector3.Distance(a, b) / n;
                kit.Box(p + Vector3.down * 0.3f, new Vector3(1.4f, 1.4f, len), q, Conc, new Color(0.85f, 0.8f, 1f));
                kit.Box(p + Vector3.up * 0.42f, new Vector3(1.5f, 0.1f, len * 0.7f), q, Tk(i % 2), Color.white);
                AddGlow(p + Vector3.up, Neon[ctx.RangeInt(0, 8)], 38f);   // luz da cidade na água
            }
        }

        private void Water(Transform root)
        {
            const float step = 11f;
            int nx = Mathf.CeilToInt(Bay.width / step), nz = Mathf.CeilToInt(Bay.height / step);
            List<Vector3> v = new List<Vector3>(); List<Vector2> uv = new List<Vector2>(); List<Color> c = new List<Color>(); List<int> t = new List<int>();
            for (int z = 0; z <= nz; z++)
                for (int x = 0; x <= nx; x++)
                {
                    Vector3 p = new Vector3(Mathf.Lerp(Bay.xMin, Bay.xMax, x / (float)nx), WaterY, Mathf.Lerp(Bay.yMin, Bay.yMax, z / (float)nz));
                    v.Add(p); uv.Add(KaijuKit.Dark.center); c.Add(Light(p));
                    if (x == nx || z == nz) continue;
                    int i = z * (nx + 1) + x, j = i + nx + 1;
                    t.Add(i); t.Add(j); t.Add(j + 1); t.Add(i); t.Add(j + 1); t.Add(i + 1);
                }
            Mesh m = new Mesh();
            m.SetVertices(v); m.SetUVs(0, uv); m.SetColors(c); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            GameObject go = KaijuKit.Object("BayWater", MapAssets.SaveMesh(m, ctx.blueprint.trackId, "BayWater"), WetMaterial("KJ_Water", KaijuKit.Batched.mainTexture, 1.5f), root);
            go.isStatic = true;
        }

        // ---------- Rua ----------

        private void Street()
        {
            int n = ctx.NodeCount;
            int from = Nearest3D(new Vector3(-150f, 0f, 66f)) - n, to = Nearest3D(new Vector3(210f, 0f, 48f));

            for (int i = from; i < to; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 a = ctx.SidePoint(i, s * edge), b = ctx.SidePoint(i + 1, s * edge);
                    Vector3 a2 = ctx.SidePoint(i, s * (edge + 5.2f)), b2 = ctx.SidePoint(i + 1, s * (edge + 5.2f)), h = Vector3.up * 0.22f;
                    Face(a + Vector3.down * 0.4f, b + Vector3.down * 0.4f, Vector3.up * 0.62f, Metal, Color.white, s > 0);
                    Top(a + h, b + h, a2 + h, b2 + h, Tile, new Color(0.95f, 0.85f, 1.05f), s > 0);
                    Face(a2 + Vector3.down * 1.2f, b2 + Vector3.down * 1.2f, Vector3.up * 1.42f, Dark, Color.white, s < 0);
                }

            for (int s = -1; s <= 1; s += 2)
            {
                Row row = new Row();
                for (int i = from; i < to; i++)
                    for (int k = 0; k < 6; k++)
                        TryBuilding(row, Vector3.Lerp(ctx.NodePos(i), ctx.NodePos(i + 1), k / 6f),
                                    Vector3.Slerp(ctx.NodeRight(i), ctx.NodeRight(i + 1), k / 6f), s, edge + 5.2f, false);
            }

            Furniture(from + n, to);
            Blocks();

            int gantry = Nearest3D(new Vector3(60f, 0f, 0f));
            kit.Add("TK_Gantry", ctx.NodePos(gantry) + Vector3.down * 0.6f, Quaternion.LookRotation(-ctx.NodeFwd(gantry)), new Vector3(0.93f, 1.08f, 1f), Color.white);
            foreach (Vector3 g in new[] { new Vector3(270f, 14f, 216f), new Vector3(-95f, 4f, 305f) })
            {
                int i = Nearest3D(g);
                OnFloor(i);
                kit.Add("TK_Gantry", ctx.NodePos(i) + Vector3.down * 0.6f, Quaternion.LookRotation(-ctx.NodeFwd(i)), new Vector3(0.93f, 1.08f, 1f), Color.white);
            }
            OffFloor();
            Stripes(Nearest3D(new Vector3(158f, 0f, 0f)));
            Quaternion sr = ctx.NodeRot(0);
            for (int k = 0; k < 7; k++)
                Ground(ctx.NodePos(0) + ctx.NodeRight(0) * ((k - 3) * 3f), sr, 3f, 3f, TokyoBatcher.Px(1024 + 384, 1792, 128, 128));
        }

        private void Furniture(int streetFrom, int streetTo)
        {
            float walked = 0f;
            int lamp = 0;
            for (int i = 0; i < ctx.NodeCount; i++)
            {
                walked += Vector3.Distance(ctx.NodePos(i), ctx.NodePos(i + 1));
                bool street = i >= streetFrom || i < streetTo;
                float side, radius = TurnRadius(i, out side), gap;
                bool covered = InGarage(i) && HasAbove(i, out gap);
                OnFloor(i);

                if (radius < 70f && i % 2 == 0)
                {
                    int s = side > 0f ? -1 : 1;
                    Vector3 p = ctx.SidePoint(i, s * (edge + (covered ? 0.5f : 0.9f)), street ? 0.2f : 0.9f);
                    if (!ctx.InsideDetour(p, 1f) && !ctx.InsideWallGap(p) && !OnBridgeGap(i))
                    {
                        Quaternion look = Quaternion.LookRotation(-ctx.NodeFwd(i) * 0.8f - ctx.NodeRight(i) * s);
                        kit.Add("TK_Chevron", p, look, new Vector3(side > 0f ? 1f : -1f, 1f, 1f) * 1.25f, Color.white);
                        AddGlow(ctx.SidePoint(i, s * (edge - 1f), 1f), Neon[3] * 0.5f, 9f);
                    }
                }

                if (walked < 27f) continue;
                walked = 0f;
                lamp++;
                if (covered || OnBridgeGap(i) || (InGarage(i) && i > garageIn + 4 && ctx.NodePos(i).y < 13f)) continue;
                int ls = radius < 70f ? (side > 0f ? 1 : -1) : lamp % 2 == 0 ? 1 : -1;
                Vector3 lp = ctx.SidePoint(i, ls * (edge + (street ? 0.8f : 0.3f)), street ? 0.2f : 0.9f);
                if (ctx.InsideDetour(lp, 1f) || ctx.InsideWallGap(lp)) continue;
                kit.Add("TK_Lamp", lp, FacingRoad(i, ls));
                AddGlow(ctx.SidePoint(i, ls * (edge - 3f), 3f), new Color(1f, 0.85f, 0.75f) * 0.8f, 13f);
            }
            OffFloor();
        }

        public override void InstallFloors()
        {
            InstallFloors(garageIn - 4, garageOut, ctx.eventsRoot.Find("RoofJump"));
        }

        private void Blocks()
        {
            for (float x = -270f; x <= 440f; x += 27f)
                for (float z = -130f; z <= 470f; z += 27f)
                {
                    Vector3 p = new Vector3(x + ctx.Range(-3f, 3f), 0f, z + ctx.Range(-3f, 3f));
                    if (InBay(p, 14f) || ctx.Chance(0.14f) || RoadDistance(p) > 95f) continue;
                    string name = Wide[ctx.RangeInt(0, Wide.Length)];
                    float w = Footwidth(name);
                    Vector3 to = loop[ctx.NodeNear(p)] - p; to.y = 0f;
                    Quaternion q = Mathf.Abs(to.x) > Mathf.Abs(to.z) ? Quaternion.LookRotation(new Vector3(Mathf.Sign(to.x), 0f, 0f)) : Quaternion.LookRotation(new Vector3(0f, 0f, Mathf.Sign(to.z)));
                    if (!Free(p, q, w, 13f, 22f, 22f)) continue;
                    kit.Add(name, p + Vector3.down * 0.6f, q, new Vector3(1f, ctx.Range(0.85f, 1.2f), 1f), new Color(0.85f, 0.85f, 0.95f));
                    Occupy(p, q, w, 13f);
                }

            // cerejeiras nos esses da descida
            for (int i = Nearest3D(new Vector3(-150f, 2.7f, 262f)); i < Nearest3D(new Vector3(-150f, 0f, 76f)); i += 2)
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 p = ctx.SidePoint(i, s * (edge + ctx.Range(4.5f, 6.5f)));
                    if (RoadDistance(p) < edge + 3.6f) continue;
                    p.y = ctx.blueprint.groundY;
                    Tree("TK_Sakura", p, ctx.Range(1f, 1.35f));
                }
        }

        // ---------- Parque ----------

        private void Park()
        {
            Vector3 c = new Vector3(-75f, 37.5f, 245f);
            Quaternion q = Quaternion.Euler(0f, 60f, 0f);
            kit.Add("KJ_WheelBase", c, q, 1.2f, KJ);
            GameObject wheel = KaijuKit.Loose("KJ_Wheel", c, q, 1.2f, ctx.eventsRoot);
            wheel.name = "FerrisWheel";
            wheel.AddComponent<SlowSpin>();
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 p = new Vector3(c.x, ctx.blueprint.groundY, c.z) + d * 33f;
                if (RoadDistance(p) < edge + 5f) continue;
                kit.Add("TK_Yatai", p, Quaternion.LookRotation(d), 1.2f, "yatai");
            }
        }

        // ---------- Horizonte ----------

        private void Skyline()
        {
            for (int i = 0; i < 60; i++)
            {
                float a = i / 60f * Mathf.PI * 2f, rad = 1f + ctx.Range(0f, 0.3f);
                Vector3 p = new Vector3(80f + Mathf.Cos(a) * 420f * rad, -1f, 200f + Mathf.Sin(a) * 380f * rad);
                if (p.z > 470f || InBay(p, 25f) || !Free(p, Quaternion.identity, 30f, 30f, 60f, 60f)) continue;
                Far(p);
            }
            for (float x = -260f; x < 520f; x += 44f) Far(new Vector3(x + ctx.Range(-9f, 9f), -1f, ctx.Range(665f, 730f)));   // outra margem
        }

        private void Far(Vector3 p)
        {
            kit.Add("TK_Far_0" + (1 + ctx.RangeInt(0, 6)), p, Quaternion.Euler(0f, ctx.RangeInt(0, 4) * 90f, 0f));
            Reserve(p, 24f);
        }

        // ---------- Asfalto visual ----------

        /// <summary>Igual ao do Neon Touge, mas com o trecho da ponte numa malha à parte, que some na queda.</summary>
        private void Asphalt()
        {
            Material m = WetMaterial("KJ_Road", ctx.roadMaterial.mainTexture, 1.1f);
            Renderer[] old = ctx.trackRoot.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < old.Length; i++)
                if (System.Array.IndexOf(old[i].sharedMaterials, ctx.roadMaterial) >= 0 && !old[i].transform.IsChildOf(ctx.chunksRoot)) old[i].enabled = false;

            Strip("RoadVisual_Main", m, bridgeB, ctx.NodeCount, 0f, ctx.trackRoot, 0f);
            float metres = 0f;
            for (int i = bridgeB; i < ctx.NodeCount; i++) metres += Vector3.Distance(ctx.NodePos(i), ctx.NodePos(i + 1));
            List<int> cuts = FloorCuts(0, bridgeA);
            for (int c = 0; c + 1 < cuts.Count; c++)
            {
                Strip(FloorRoadName("RoadVisual_City", cuts[c]), m, cuts[c], cuts[c + 1], 0f, ctx.trackRoot, metres);
                for (int i = cuts[c]; i < cuts[c + 1]; i++) metres += Vector3.Distance(ctx.NodePos(i), ctx.NodePos(i + 1));
            }
            Strip("RoadVisual_Bridge", m, bridgeA, bridgeB, 0.04f, BridgeSection);

            for (int b = 0; b < ctx.track.branches.Count; b++)
            {
                List<Vector3> p = new List<Vector3>(), t = new List<Vector3>();
                foreach (Gasoline.Track.TrackNode node in ctx.track.branches[b].nodes) { p.Add(node.position); t.Add(node.forward); }
                Road("RoadVisual_Branch" + b, m, p, t, ctx.track.branches[b].nodes[0].width, -0.012f, ctx.trackRoot);
                if (b == 0) Seam(ctx.trackRoot.Find("RoadVisual_Branch0").GetComponent<MeshFilter>().sharedMesh);
            }
        }

        /// <summary>O asfalto do píer acompanha a altura da pista na emenda e não é desenhado por baixo dela (duas pinturas brigando).</summary>
        private void Seam(Mesh m)
        {
            Vector3[] v = m.vertices; float[] d = new float[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                int s; float t, own, y;
                Along(ctx.detourCorridors[0].points, v[i], out s, out t, out own);
                v[i].y += PierY(v[i]) - own;
                d[i] = MainRoad(v[i], out y); if (Mathf.Abs(y - v[i].y) > 1f) d[i] = 999f;
            }
            int[] tri = m.triangles; List<int> keep = new List<int>();
            for (int i = 0; i < tri.Length; i += 3)
                if (Mathf.Max(d[tri[i]], Mathf.Max(d[tri[i + 1]], d[tri[i + 2]])) > ctx.HalfWidth - 0.15f) { keep.Add(tri[i]); keep.Add(tri[i + 1]); keep.Add(tri[i + 2]); }
            m.vertices = v; m.SetTriangles(keep, 0); m.RecalculateNormals(); m.RecalculateBounds(); EditorUtility.SetDirty(m);
        }

        private void Strip(string name, Material m, int from, int to, float lift, Transform parent, float metres = 0f)
        {
            List<Vector3> p = new List<Vector3>(), t = new List<Vector3>();
            for (int i = from; i <= to; i++) { p.Add(ctx.NodePos(i)); t.Add(ctx.NodeFwd(i)); }
            Road(name, m, p, t, ctx.blueprint.roadWidth, lift, parent, metres);
        }

        private void Road(string name, Material m, List<Vector3> p, List<Vector3> t, float width, float lift, Transform parent, float metres = 0f)
        {
            Mesh mesh = MapAssets.SaveMesh(BuildVisual(p, t, width, ctx.blueprint.shoulderWidth, ctx.blueprint.shoulderDrop, lift, metres), ctx.blueprint.trackId, name);
            GameObject go = KaijuKit.Object(name, mesh, m, parent);
            go.GetComponent<MeshRenderer>().receiveShadows = true;
        }

        /// <summary>Material próprio: o TK_Road.mat e o reflexo do Neon Touge ficam como estão.</summary>
        private static Material WetMaterial(string name, Texture texture, float reflect)
        {
            string path = KaijuKit.Dir + name + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Gasoline/NeonRoad"));
                AssetDatabase.CreateAsset(m, path);
                m.SetFloat("_Reflect", reflect);
            }
            m.mainTexture = texture;
            m.SetTexture("_Noise", AssetDatabase.LoadAssetAtPath<Texture2D>(TokyoBatcher.ArtDir + "TK_Puddles.png"));
            EditorUtility.SetDirty(m);
            return m;
        }

        public static void BakeReflection(Vector3 eye)
        {
            string path = KaijuKit.Dir + "KJ_CityReflection.cubemap";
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
            foreach (string name in new[] { "KJ_Road", "KJ_Water" })
                AssetDatabase.LoadAssetAtPath<Material>(KaijuKit.Dir + name + ".mat").SetTexture("_Cube", cube);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = cube;
            RenderSettings.reflectionIntensity = 0.9f;
        }
    }
}
