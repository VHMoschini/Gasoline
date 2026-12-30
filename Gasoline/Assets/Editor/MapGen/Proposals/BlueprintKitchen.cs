using System.Collections.Generic;
using UnityEngine;
using Gasoline.Proposals;
using Gasoline.Track;
using K = Gasoline.EditorTools.ProposalKit;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// COZINHA GIGANTE. Carrinhos de brinquedo: chão, rampa, bancada, mesa e escorregador de volta.
    /// Três desvios sempre abertos e apertados: por dentro da pia, embaixo da cadeira e a torradeira, que joga o carro na
    /// prateleira. Traçado: ArtSource/NovosMapas/tracks.py. Aqui fica o que é jogo (colisão, rotas, salto);
    /// o visual é do <see cref="KitchenDresser"/> e as peças vêm de ArtSource/Cozinha.
    /// </summary>
    public static class BlueprintKitchen
    {
        private const float Counter = 14f, Table = 11f;
        public static readonly Vector3 SinkExit = new Vector3(-9.8f, 12.2f, 97.5f), SinkExitSize = new Vector3(9.7f, 1f, 12f);
        public static readonly Quaternion SinkExitTilt = Quaternion.Euler(0f, 0f, -13.2f);
        private const float ShelfEnd = 53.5f;
        private static readonly Vector3 ShelfDrop = new Vector3(-178f, Table, 38f), ToasterFork = new Vector3(-50f, Counter, 92f);

        public static MapBlueprint Create()
        {
            MapBlueprint bp = new MapBlueprint();
            bp.trackId = "cozinha";
            bp.displayName = "Cozinha Gigante";
            bp.sceneName = "GS_Map_09_Cozinha";
            bp.signatureEvent = "A torradeira arremessa o carro para a prateleira";
            bp.description = "Você é um carrinho de brinquedo: cuidado com a pata do gato e acerte a mira para entrar nos atalhos.";
            bp.controlPoints = ProposalTrackData.Kitchen;
            bp.laps = 3;
            bp.gridSize = 6;
            bp.roadWidth = 18f;
            bp.nodeSpacing = 6f;
            bp.shoulderWidth = 2f;
            bp.shoulderDrop = 0.05f;
            bp.wallHeight = 2.6f;       // mais baixo que o fim da prateleira, que cai por cima do muro
            bp.visibleWalls = true;
            bp.checkpointCount = 16;
            bp.randomSeed = 9009;

            bp.shoulderColor = new Color(0.95f, 0.93f, 0.86f);
            bp.wallColor = new Color(0.98f, 0.62f, 0.36f);
            bp.groundColor = new Color(0.80f, 0.86f, 0.84f);
            bp.groundSizeXZ = new Vector2(480f, 380f);
            bp.groundCenter = new Vector2(-10f, -10f);
            bp.groundY = -0.15f;
            bp.sunEuler = new Vector3(24f, 165f, 0f);     // fim de tarde entrando pelo janelão
            bp.sunColor = new Color(1f, 0.68f, 0.36f);
            bp.sunIntensity = 1.2f;
            bp.ambientColor = new Color(0.82f, 0.72f, 0.80f);
            bp.fogColor = new Color(1f, 0.74f, 0.50f);
            bp.fogDensity = 0.0015f;

            Detour(bp, "pia", ProposalTrackData.KitchenSink);
            Detour(bp, "cadeira", ProposalTrackData.KitchenChair);
            bp.wallGaps.Add(new Bounds(new Vector3(-57f, Counter, 95f), new Vector3(26f, 5f, 18f)));
            // sem checkpoint onde existe desvio: quem usa todos os atalhos também fecha a volta
            foreach (DetourSpec d in bp.detours) bp.checkpointSkips.Add(new SegmentRange(d.entryT, d.exitT));
            bp.checkpointSkips.Add(new SegmentRange(K.TNear(bp, ToasterFork), K.TNear(bp, ShelfDrop)));

            bp.boostPads.Add(K.TNear(bp, new Vector3(95f, 0f, -95f)));
            bp.dressSet = DressSet;
            bp.buildEvents = BuildEvents;
            return bp;
        }

        private static void Detour(MapBlueprint bp, string id, Vector3[] pts)
        {
            DetourSpec d = new DetourSpec();
            d.routeId = id; d.width = 9f; d.checkpoints = 0; d.gateAtEntry = false; d.alternate = true;
            d.entryT = K.TNear(bp, pts[0]); d.exitT = K.TNear(bp, pts[pts.Length - 1]);
            // as pontas já são os nós do traçado: tira os pontos colados nelas
            List<Vector3> mid = new List<Vector3>(pts);
            mid.RemoveAt(mid.Count - 1); mid.RemoveAt(0);
            d.controlPoints = mid.ToArray();
            bp.detours.Add(d);
        }

        private static void DressSet(MapBuildContext ctx)
        {
            K.HideGantry(ctx); _gates.Clear();
            float top = Counter - 0.25f;

            // colisão da bancada (com o buraco da pia), da cuba e da mesa: o desenho vem do kit
            Solid(ctx, "Counter_W", new Vector3(-55f, top - 0.6f, 97f), new Vector3(82f, 1.2f, 66f));
            Solid(ctx, "Counter_E", new Vector3(147f, top - 0.6f, 95f), new Vector3(86f, 1.2f, 70f));
            Solid(ctx, "Counter_F", new Vector3(45f, top - 0.6f, 71.25f), new Vector3(118f, 1.2f, 26.5f));
            Solid(ctx, "Counter_B", new Vector3(45f, top - 0.6f, 119f), new Vector3(118f, 1.2f, 22f));
            Solid(ctx, "Sink", new Vector3(45f, Table - 0.9f, 96.2f), new Vector3(118f, 1f, 23.6f));
            Solid(ctx, "Table", new Vector3(-91f, Table - 1f, -4f), new Vector3(104f, 1.5f, 92f));

            // saída da pia: sem esta cunha o carro que sobe pela direita bate no degrau da bancada
            GameObject wedge = MeshKit.BuildBox("Solid_SinkExit", SinkExit, SinkExitSize, SinkExitTilt, ctx.wallMaterial, ctx.trackRoot);
            wedge.GetComponent<Renderer>().enabled = false;

            Toaster(ctx);

            // pia molhada e gordura embaixo da cadeira
            Slip(ctx, "SinkWater", new Vector3(47.5f, Table, 96.5f), Vector3.left, new Vector2(8f, 35f));
            List<Vector3> under = ctx.detourCorridors[1].points;
            int mid = under.Count / 2;
            Slip(ctx, "ChairGrease", under[mid], K.Flat(under[mid + 1] - under[mid - 1]), new Vector2(7f, 16f));

            foreach (TrackBranch b in ctx.track.branches) K.Chooser(ctx, b.routeId, b.entryNode, b.routeId == "cadeira" ? 0f : b.routeId == "pia" ? 0.12f : 0.25f);
            Gate(ctx, 0, "pia"); Gate(ctx, 1, "cadeira");
            _swings.Clear(); foreach (TrackBranch b in ctx.track.branches) if (b.routeId == "cadeira") Swing(ctx, b);

            _dresser = new KitchenDresser(ctx, under[mid], K.Flat(under[mid + 1] - under[mid - 1])); _dresser.gates = _gates; _dresser.swings = _swings; _dresser.Dress();
        }

        private static KitchenDresser _dresser;
        private static readonly Dictionary<string, Pose> _swings = new Dictionary<string, Pose>();

        /// <summary>Colher pendurada que varre a boca do atalho: o primeiro ponto em que ela nunca alcança a pista principal.</summary>
        private static void Swing(MapBuildContext ctx, TrackBranch b)
        {
            float clear = ctx.HalfWidth + ctx.blueprint.shoulderWidth + 1f;
            for (int i = 1; i < b.nodes.Length - 2; i++)
            {
                Vector3 p = b.nodes[i].position, f = K.Flat(b.nodes[i].forward), r = Vector3.Cross(Vector3.up, f); bool ok = true;
                for (int s = -1; s <= 1; s++) { Vector3 q = p + r * s * 6.5f, n = ctx.NodePos(ctx.NodeNear(q)); if (Mathf.Abs(n.y - q.y) < 9f && new Vector2(n.x - q.x, n.z - q.z).magnitude < clear) ok = false; }
                foreach (Vector3 g in _gates) if (Mathf.Abs(Vector3.Dot(g - p, f)) < 6f && (g - p).magnitude < 14f) ok = false;      // longe das latas, para não atravessar
                if (b.routeId == "prateleira" && p.x < -72f) break;
                if (!ok) continue;
                _swings[b.routeId] = new Pose(p, Quaternion.LookRotation(f));
                Debug.Log("[Cozinha] pêndulo do atalho " + b.routeId + " no nó " + i + " " + p);
                return;
            }
            Debug.Log("[Cozinha] sem pêndulo no atalho " + b.routeId);
        }
        private static readonly List<Vector3> _gates = new List<Vector3>();
        /// <summary>Vão livre na boca dos atalhos: um carro (4 m) com folga, dois não passam lado a lado.</summary>
        private const float GateGap = 6.8f, CanRadius = 4f;

        /// <summary>Duas latas na boca do desvio, no primeiro ponto em que elas não invadem a pista principal.</summary>
        private static void Gate(MapBuildContext ctx, int corridor, string name)
        {
            List<Vector3> p = ctx.detourCorridors[corridor].points; float off = GateGap * 0.5f + CanRadius, clear = ctx.HalfWidth + ctx.blueprint.shoulderWidth + CanRadius;
            for (int i = 3; i < p.Count - 3; i++)
            {
                Vector3 f = K.Flat(p[i + 1] - p[i - 1]), r = Vector3.Cross(Vector3.up, f); bool ok = true;
                for (int s = -1; s <= 1; s += 2) { Vector3 q = p[i] + r * s * off; if ((ctx.NodePos(ctx.NodeNear(q)) - q).magnitude < clear + 0.3f) ok = false; }
                if (!ok) continue;
                for (int s = -1; s <= 1; s += 2) Post(ctx, "Gate_" + name + s, p[i] + r * s * off);
                Debug.Log("[Cozinha] porta do atalho " + name + " no ponto " + i + " " + p[i]);
                return;
            }
            Debug.LogError("[Cozinha] sem lugar para a porta do atalho " + name);
        }

        /// <summary>Lata redonda: quem erra escorrega para o lado, não trava de frente.</summary>
        private static void Post(MapBuildContext ctx, string name, Vector3 p)
        {
            _gates.Add(p);
            for (int k = 0; k < 4; k++) MeshKit.BuildBox("Solid_" + name + "_" + k, p + Vector3.up * 5f, new Vector3(CanRadius * 0.796f, 10f, CanRadius * 1.92f), Quaternion.Euler(0f, k * 45f, 0f), ctx.wallMaterial, ctx.trackRoot).GetComponent<Renderer>().enabled = false;
        }

        private static void Solid(MapBuildContext ctx, string name, Vector3 center, Vector3 size)
        {
            MeshKit.BuildBox("Solid_" + name, center, size, Quaternion.identity, ctx.wallMaterial, ctx.trackRoot).GetComponent<Renderer>().enabled = false;
        }

        /// <summary>Trecho escorregadio; a mancha é desenhada pelo KitchenDresser.</summary>
        private static void Slip(MapBuildContext ctx, string name, Vector3 pos, Vector3 fwd, Vector2 size)
        {
            K.Slippery(ctx, name, pos, fwd, size, 0.5f, ctx.wallMaterial);
            Object.DestroyImmediate(ctx.trackRoot.Find(name).gameObject);
        }

        // ---------- torradeira e prateleira ----------

        private static void Toaster(MapBuildContext ctx)
        {
            MapBlueprint bp = ctx.blueprint;
            Transform root = ctx.PlaceEmpty("TOASTER", Vector3.zero, Quaternion.identity, ctx.trackRoot).transform;
            float edge = ctx.HalfWidth + bp.shoulderWidth, half = 8.5f, y = Counter;

            // piso da entrada, rente ao asfalto da curva
            GameObject deck = MeshKit.BuildBox("Deck", new Vector3(-74f, y - 0.32f, 95f), new Vector3(56f, 0.6f, half * 2f), Quaternion.identity, ctx.wallMaterial, root);
            deck.GetComponent<Renderer>().enabled = false;

            // a parede de fora da curva abre em segmentos de um nó: liga as duas pontas que sobraram à entrada
            int from = -1, to = -1;
            for (int i = 0; i < ctx.NodeCount; i++)
                if (ctx.InsideWallGap(ctx.SidePoint(i, edge))) { if (from < 0) from = i; to = i; }
            if (from < 0) Debug.LogError("[Cozinha] A abertura da torradeira não encontrou a parede da curva.");
            Vector3 north = ctx.SidePoint(from - 1, edge), south = ctx.SidePoint(to + 1, edge);
            Vector3 n0 = new Vector3(Mathf.Min(north.x - 4f, -48f), y, 95f + half), s0 = new Vector3(Mathf.Min(south.x - 1f, -66f), y, 95f - half);
            K.Wall(ctx, "JoinN", north, n0, bp.wallHeight, ctx.wallMaterial, root);
            K.Wall(ctx, "JoinS", south, s0, bp.wallHeight, ctx.wallMaterial, root);
            K.Wall(ctx, "SideN", n0, new Vector3(-97f, y, 95f + half), 6f, ctx.wallMaterial, root);
            K.Wall(ctx, "SideS", s0, new Vector3(-97f, y, 95f - half), 6f, ctx.wallMaterial, root);

            // boca apertada: só entra quem abre a curva e aponta reto
            for (int s = -1; s <= 1; s += 2) Post(ctx, "Gate_torradeira" + s, new Vector3(-73f, y, 95f + s * (GateGap * 0.5f + 0.5f + CanRadius)));

            // prateleira: pista própria, fora do traçado principal
            List<Vector3> pts, tans;
            // termina antes da pista de baixo: por cima dela a câmera de quem passa embaixo atravessava a tábua
            List<Vector3> raw = new List<Vector3>();
            foreach (Vector3 p in ProposalTrackData.KitchenShelf) if (p.z > ShelfEnd + 2f) raw.Add(p);
            raw.Add(new Vector3(-178f, 15.45f, ShelfEnd));
            Gasoline.Util.TrackSpline.SampleOpen(raw, bp.nodeSpacing, out pts, out tans);
            const float width = 13f;
            Mesh road = MapAssets.SaveMesh(MeshKit.BuildRoad(pts, tans, width, 1.5f, 0.05f, false), bp.trackId, "Shelf");
            GameObject shelf = new GameObject("Shelf");
            shelf.transform.SetParent(root, false);
            shelf.AddComponent<MeshFilter>().sharedMesh = road;
            shelf.AddComponent<MeshRenderer>().sharedMaterials = new[] { ctx.roadMaterial, ctx.shoulderMaterial };
            shelf.AddComponent<MeshCollider>().sharedMesh = road;
            Mesh sides = MapAssets.SaveMesh(MeshKit.BuildWalls(pts, tans, width + 3f, 3.5f, false), bp.trackId, "ShelfWalls");
            GameObject sw = new GameObject("ShelfWalls");
            sw.transform.SetParent(root, false);
            sw.AddComponent<MeshFilter>().sharedMesh = sides;
            sw.AddComponent<MeshRenderer>().sharedMaterial = ctx.wallMaterial;
            sw.AddComponent<MeshCollider>().sharedMesh = sides;

            GameObject lip = ctx.PlaceEmpty("ToasterJump", new Vector3(-95f, y + 3f, 95f), Quaternion.LookRotation(Vector3.left), root);
            lip.AddComponent<BoxCollider>().size = new Vector3(half * 2f, 6f, 8f); lip.GetComponent<BoxCollider>().center = Vector3.forward * 2f;
            ToasterLaunch jump = lip.AddComponent<ToasterLaunch>();
            jump.track = ctx.track;
            int land = Mathf.Min(2, pts.Count - 2);
            jump.landing = ctx.PlaceEmpty("Landing", pts[land], Quaternion.LookRotation(K.Flat(tans[land])), root).transform;

            // a rota entra no traçado como alternativa: conta posição e não é "fora da pista"
            TrackBranch branch = new TrackBranch();
            branch.routeId = "prateleira";
            branch.alternate = true;
            branch.entryNode = K.Nearest(ctx.points, ToasterFork);
            branch.exitNode = K.Nearest(ctx.points, ShelfDrop);
            List<TrackNode> nodes = new List<TrackNode>();
            foreach (float x in new[] { -62f, -70f, -78f, -86f }) nodes.Add(new TrackNode(new Vector3(x, y, 95f), Vector3.left, width));
            for (int i = 1; i <= 4; i++)
                nodes.Add(new TrackNode(Vector3.Lerp(new Vector3(-86f, y, 95f), pts[0], i / 5f), Vector3.left, width));
            for (int i = 0; i < pts.Count; i++) nodes.Add(new TrackNode(pts[i], tans[i], width));
            branch.nodes = nodes.ToArray();
            ctx.track.branches.Add(branch);
        }

        private static void BuildEvents(MapBuildContext ctx)
        {
            BoostCombatSetup.InstallCombat(ctx.root);
            _dresser.Glow();
        }

        public static string Generate() { MapAssets.ClearCache(); return MapBuilder.Build(Create()); }
    }
}
