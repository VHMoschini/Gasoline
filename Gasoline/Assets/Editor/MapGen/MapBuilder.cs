using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Gasoline.AI;
using Gasoline.Core;
using Gasoline.MapFlow;
using Gasoline.Spawn;
using Gasoline.Track;
using Gasoline.UI;
using Gasoline.Util;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Constrói uma cena de corrida inteira a partir de um <see cref="MapBlueprint"/>.
    ///
    /// Pista é uma fita procedural seguindo o traçado (curvas lisas, elevação,
    /// pontes); a decoração vem dos prefabs Synty do projeto. O TrackDefinition sai
    /// pronto do mesmo dado, então IA, voltas, posições e respawn funcionam de
    /// imediato em qualquer mapa novo.
    /// </summary>
    public static class MapBuilder
    {
        public const string ScenesFolder = "Assets/Scenes/";

        public static string Build(MapBlueprint bp, bool addToBuildSettings = true)
        {
            if (bp == null || bp.controlPoints.Length < 4)
            {
                Debug.LogError("[MapGen] Blueprint inválido (precisa de pelo menos 4 pontos de controle).");
                return null;
            }

            GasolineProjectSetup.EnsureLayers();
            GasolineProjectSetup.EnsureConfigAssets();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // recarregado DEPOIS do NewScene: abrir uma cena nova descarrega assets
            // sem referência, e uma referência obtida antes viraria null destruído
            GasolineConfigAssets assets = GasolineProjectSetup.EnsureConfigAssets();

            MapBuildContext ctx = new MapBuildContext();
            ctx.blueprint = bp;
            ctx.rng = new System.Random(bp.randomSeed);

            CreateHierarchy(ctx);
            CreateMaterials(ctx);
            CreateLighting(ctx);
            CreateGround(ctx);

            SampleTrack(ctx);
            PrepareDetourCorridors(ctx);
            BuildRoadSurface(ctx);
            BuildSidewalk(ctx);
            BuildTrackDefinition(ctx);
            BuildDetours(ctx);
            BuildCheckpoints(ctx);
            BuildStartGrid(ctx);
            BuildBoostPads(ctx);

            CreateSystems(ctx, assets);
            CreateCamera(ctx);
            CreateUI(ctx);

            BuildCity(ctx);
            PlaceDecor(ctx);

            if (bp.dressSet != null) bp.dressSet(ctx);
            ClearDetourCorridors(ctx);
            if (bp.buildEvents != null) bp.buildEvents(ctx);

            // tech art: sombra off em props pequenos, LOD de corte e Batching Static
            MapFX.OptimizeDecor(ctx.decorRoot, ctx.eventsRoot);

            ctx.track.RebuildActivePath();

            string path = ScenesFolder + bp.sceneName + ".unity";
            MapAssets.EnsureFolder("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, path);

            if (addToBuildSettings) AddSceneToBuildSettings(path);

            GasolineProjectSetup.RegisterTrackInCatalog(bp);

            AssetDatabase.SaveAssets();
            Debug.Log("[MapGen] Mapa gerado: " + path + "  (" + ctx.NodeCount + " nós, " +
                      Mathf.RoundToInt(Gasoline.Util.TrackSpline.Length(ctx.points)) + " m por volta)");

            return path;
        }

        // ------------------------------------------------------------------
        // Hierarquia, materiais, luz, chão
        // ------------------------------------------------------------------

        private static void CreateHierarchy(MapBuildContext ctx)
        {
            ctx.root = new GameObject("=== " + ctx.blueprint.displayName.ToUpperInvariant() + " ===").transform;
            ctx.trackRoot = NewChild(ctx.root, "TRACK");
            ctx.chunksRoot = NewChild(ctx.trackRoot, "DestructibleChunks");
            ctx.gridRoot = NewChild(ctx.trackRoot, "StartGrid");
            ctx.decorRoot = NewChild(ctx.root, "DECOR");
            ctx.eventsRoot = NewChild(ctx.root, "EVENTS");
            ctx.systemsRoot = NewChild(ctx.root, "SYSTEMS");
        }

        private static Transform NewChild(Transform parent, string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static void CreateMaterials(MapBuildContext ctx)
        {
            MapBlueprint bp = ctx.blueprint;

            // Não usar Assets/Materials/Asphalt.mat: ele é um placeholder do demo que
            // aponta para a textura xadrez embutida da Unity com tiling 30x30 — numa
            // pista inteira vira tabuleiro roxo. A pista ganha asfalto com faixas.
            ctx.roadMaterial = RoadArt.RoadMaterial(bp.trackId, bp.roadColor);
            ctx.sidewalkMaterial = RoadArt.SidewalkMaterial(bp.trackId, bp.sidewalkColor);

            ctx.shoulderMaterial = MapAssets.SolidMaterial("Shoulder_" + bp.trackId, bp.shoulderColor, 0.1f);
            ctx.groundMaterial = RoadArt.CityGroundMaterial(bp.trackId, bp.groundColor);
            ctx.wallMaterial = MapAssets.SolidMaterial("Wall_" + bp.trackId, bp.wallColor, 0.15f);
            ctx.concreteMaterial = MapAssets.SolidMaterial("Concrete_" + bp.trackId, new Color(0.62f, 0.62f, 0.60f), 0.1f);
        }

        private static void CreateLighting(MapBuildContext ctx)
        {
            MapBlueprint bp = ctx.blueprint;

            GameObject sunGo = new GameObject("Directional Light");
            sunGo.transform.SetParent(ctx.root, false);
            sunGo.transform.rotation = Quaternion.Euler(bp.sunEuler);

            Light light = sunGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = bp.sunColor;
            light.intensity = bp.sunIntensity;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.75f;
            ctx.sun = light;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = bp.ambientColor;
            RenderSettings.fog = bp.fog;
            RenderSettings.fogColor = bp.fogColor;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = bp.fogDensity;
        }

        private static void CreateGround(MapBuildContext ctx)
        {
            MapBlueprint bp = ctx.blueprint;

            float sizeX = bp.groundSizeXZ.x > 1f ? bp.groundSizeXZ.x : bp.groundSize;
            float sizeZ = bp.groundSizeXZ.y > 1f ? bp.groundSizeXZ.y : bp.groundSize;

            Mesh mesh = MeshKit.BuildGround(sizeX, sizeZ, 24, 0f);
            mesh = MapAssets.SaveMesh(mesh, bp.trackId, "Ground");

            GameObject go = new GameObject("Ground");
            go.transform.SetParent(ctx.root, false);
            go.transform.position = new Vector3(bp.groundCenter.x, bp.groundY, bp.groundCenter.y);

            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = ctx.groundMaterial;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            go.isStatic = true;
        }

        // ------------------------------------------------------------------
        // Traçado
        // ------------------------------------------------------------------

        private static void SampleTrack(MapBuildContext ctx)
        {
            MapBlueprint bp = ctx.blueprint;
            List<Vector3> pts;
            List<Vector3> tans;
            if (bp.pointToPoint) Gasoline.Util.TrackSpline.SampleOpen(bp.controlPoints, bp.nodeSpacing, out pts, out tans);
            else Gasoline.Util.TrackSpline.Sample(bp.controlPoints, bp.nodeSpacing, out pts, out tans);
            ctx.points = pts;
            ctx.tangents = tans;

            // a cidade consulta isto para não construir em cima do asfalto
            ctx.roadPolylines.Add(new List<Vector3>(pts));
        }

        /// <summary>
        /// Calçada com meio-fio dos dois lados. Além do visual, é o que dá um limite
        /// legível para a pista: o jogador vê onde o asfalto acaba.
        /// </summary>
        private static void BuildSidewalk(MapBuildContext ctx)
        {
            MapBlueprint bp = ctx.blueprint;
            if (bp.sidewalkWidth <= 0.01f) return;

            Mesh mesh = MeshKit.BuildSidewalkRibbon(
                ctx.points, ctx.tangents,
                bp.roadWidth * 0.5f + bp.shoulderWidth, bp.sidewalkWidth,
                bp.curbHeight, 1.5f, true, true, true);

            if (mesh == null) return;
            mesh = MapAssets.SaveMesh(mesh, bp.trackId, "Sidewalk");

            GameObject go = new GameObject("Sidewalk");
            go.transform.SetParent(ctx.trackRoot, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = ctx.sidewalkMaterial;

            // Sem colisor de propósito: o meio-fio nasce exatamente na linha da
            // parede invisível da pista, e dois colisores colados ali fariam o carro
            // tremer ao raspar no muro. Quem barra o carro é a parede.

            go.isStatic = true;
        }

        /// <summary>
        /// Cenário construído: cais, muros de rua, fileiras, pátios, bairros e fundo
        /// de horizonte — nessa ordem.
        ///
        /// A ordem importa: o cais primeiro porque ele define onde a terra acaba, e o
        /// horizonte por último porque ele só fecha o que sobrou de vista.
        /// </summary>
        private static void BuildCity(MapBuildContext ctx)
        {
            MapBlueprint bp = ctx.blueprint;

            IndustryKit.ClearCache();

            for (int i = 0; i < bp.quays.Count; i++)
                IndustryKit.BuildQuay(ctx, bp.quays[i]);

            for (int i = 0; i < bp.streetWalls.Count; i++)
                CityKit.BuildStreetWall(ctx, bp.streetWalls[i]);

            for (int i = 0; i < bp.propRows.Count; i++)
                IndustryKit.BuildPropRow(ctx, bp.propRows[i]);

            for (int i = 0; i < bp.yards.Count; i++)
                IndustryKit.BuildYard(ctx, bp.yards[i]);

            for (int i = 0; i < bp.districts.Count; i++)
                CityKit.BuildDistrict(ctx, bp.districts[i]);

            if (bp.skyline != null)
                CityKit.BuildSkyline(ctx, bp.skyline);
        }

        /// <summary>Índices de segmento (nó i -> i+1) que são destrutíveis.</summary>
        private static List<HashSet<int>> ResolveChunkSegments(MapBuildContext ctx)
        {
            List<HashSet<int>> groups = new List<HashSet<int>>();
            MapBlueprint bp = ctx.blueprint;

            for (int g = 0; g < bp.chunkedSegments.Count; g++)
            {
                SegmentRange range = bp.chunkedSegments[g];
                int from = ctx.NodeAt(range.fromT);
                int to = ctx.NodeAt(range.toT);

                HashSet<int> set = new HashSet<int>();
                int cursor = from;
                int guard = 0;
                while (cursor != to && guard++ < ctx.NodeCount)
                {
                    set.Add(cursor);
                    cursor = ctx.Wrap(cursor + 1);
                }
                groups.Add(set);
            }

            return groups;
        }

        private static void BuildRoadSurface(MapBuildContext ctx)
        {
            MapBlueprint bp = ctx.blueprint;
            List<HashSet<int>> chunkGroups = ResolveChunkSegments(ctx);

            HashSet<int> allChunkSegments = new HashSet<int>();
            for (int g = 0; g < chunkGroups.Count; g++)
                foreach (int s in chunkGroups[g]) allChunkSegments.Add(s);

            // --- pedaços destrutíveis, um objeto por segmento ---
            Material chunkMaterial = ctx.roadMaterial;
            for (int g = 0; g < chunkGroups.Count; g++)
            {
                Transform groupRoot = NewChild(ctx.chunksRoot, "ChunkGroup_" + g);
                List<Transform> list = new List<Transform>();

                List<int> ordered = new List<int>(chunkGroups[g]);
                ordered.Sort();

                for (int i = 0; i < ordered.Count; i++)
                {
                    int s = ordered[i];
                    int a = s;
                    int b = ctx.Wrap(s + 1);

                    Vector3 pivot;
                    Mesh mesh = MeshKit.BuildRoadChunk(ctx.NodePos(a), ctx.NodeFwd(a),
                                                       ctx.NodePos(b), ctx.NodeFwd(b),
                                                       bp.roadWidth, bp.chunkThickness, out pivot);
                    mesh = MapAssets.SaveMesh(mesh, bp.trackId, "Chunk_" + g + "_" + i);

                    GameObject go = new GameObject("Chunk_" + g + "_" + i);
                    go.transform.SetParent(groupRoot, true);
                    go.transform.position = pivot;

                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    go.AddComponent<MeshRenderer>().sharedMaterial = chunkMaterial;
                    MeshCollider mc = go.AddComponent<MeshCollider>();
                    mc.sharedMesh = mesh;
                    mc.convex = true;

                    list.Add(go.transform);
                }

                ctx.chunkGroups.Add(list);
            }

            // --- asfalto normal: um ribbon por trecho contínuo ---
            Transform surfaceRoot = NewChild(ctx.trackRoot, "Surface");

            if (allChunkSegments.Count == 0)
            {
                CreateRibbon(ctx, surfaceRoot, "Road", ctx.points, ctx.tangents, !bp.pointToPoint);
                return;
            }

            List<List<int>> runs = new List<List<int>>();
            List<int> current = null;

            for (int s = 0; s < ctx.NodeCount; s++)
            {
                if (allChunkSegments.Contains(s))
                {
                    current = null;
                    continue;
                }
                if (current == null)
                {
                    current = new List<int>();
                    runs.Add(current);
                }
                current.Add(s);
            }

            for (int r = 0; r < runs.Count; r++)
            {
                List<int> run = runs[r];
                List<Vector3> pts = new List<Vector3>(run.Count + 1);
                List<Vector3> tans = new List<Vector3>(run.Count + 1);

                for (int i = 0; i < run.Count; i++)
                {
                    pts.Add(ctx.NodePos(run[i]));
                    tans.Add(ctx.NodeFwd(run[i]));
                }
                int last = ctx.Wrap(run[run.Count - 1] + 1);
                pts.Add(ctx.NodePos(last));
                tans.Add(ctx.NodeFwd(last));

                CreateRibbon(ctx, surfaceRoot, "Road_Part_" + r, pts, tans, false);
            }
        }

        private static void CreateRibbon(MapBuildContext ctx, Transform parent, string name,
                                         List<Vector3> pts, List<Vector3> tans, bool closed)
        {
            MapBlueprint bp = ctx.blueprint;

            Mesh road = MeshKit.BuildRoad(pts, tans, bp.roadWidth, bp.shoulderWidth,
                                          bp.shoulderDrop, closed);
            if (road == null) return;
            road = MapAssets.SaveMesh(road, bp.trackId, name);

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = road;

            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = new Material[] { ctx.roadMaterial, ctx.shoulderMaterial };

            go.AddComponent<MeshCollider>().sharedMesh = road;
            go.isStatic = true;

            // paredes de borda: mantêm o clima de kart (bate e volta). Onde um desvio
            // sai do traçado a parede abre, senão a rota alternativa nasce murada.
            Mesh walls = MeshKit.BuildWalls(pts, tans, bp.roadWidth + bp.shoulderWidth * 2f,
                                            bp.wallHeight, closed,
                                            v => ctx.InsideDetour(v, 0.5f) || ctx.InsideWallGap(v));
            if (walls == null) return;
            walls = MapAssets.SaveMesh(walls, bp.trackId, name + "_Walls");

            GameObject wallGo = new GameObject(name + "_Walls");
            wallGo.transform.SetParent(parent, false);
            wallGo.AddComponent<MeshFilter>().sharedMesh = walls;

            MeshRenderer wallRenderer = wallGo.AddComponent<MeshRenderer>();
            wallRenderer.sharedMaterial = ctx.wallMaterial;
            wallRenderer.enabled = bp.visibleWalls;

            wallGo.AddComponent<MeshCollider>().sharedMesh = walls;
        }

        private static void BuildTrackDefinition(MapBuildContext ctx)
        {
            MapBlueprint bp = ctx.blueprint;

            GameObject go = new GameObject("TrackDefinition");
            go.transform.SetParent(ctx.trackRoot, false);

            TrackDefinition track = go.AddComponent<TrackDefinition>();
            track.trackId = bp.trackId;
            track.displayName = bp.displayName;
            track.killPlaneY = bp.groundY - 30f;
            track.raceLaps = bp.laps;
            track.pointToPoint = bp.pointToPoint;
            if (bp.pointToPoint)
            {
                float length = ctx.MetersAt(ctx.NodeCount - 1);
                track.startFraction = ctx.MetersAt(ctx.StartNode) / length;
                track.finishFraction = ctx.MetersAt(ctx.FinishNode) / length;
            }

            for (int i = 0; i < ctx.NodeCount; i++)
                track.nodes.Add(new TrackNode(ctx.NodePos(i), ctx.NodeFwd(i), bp.roadWidth));

            ctx.track = track;
        }

        // ------------------------------------------------------------------
        // Desvios
        // ------------------------------------------------------------------

        /// <summary>
        /// Amostra os desvios antes do asfalto principal: a parede principal precisa
        /// saber onde abrir passagem.
        /// </summary>
        private static void PrepareDetourCorridors(MapBuildContext ctx)
        {
            MapBlueprint bp = ctx.blueprint;
            for (int d = 0; d < bp.detours.Count; d++)
            {
                DetourSpec spec = bp.detours[d];
                List<Vector3> controls = new List<Vector3>();
                controls.Add(ctx.NodePos(ctx.NodeAt(spec.entryT)));
                controls.AddRange(spec.controlPoints);
                controls.Add(ctx.NodePos(ctx.NodeAt(spec.exitT)));

                List<Vector3> pts;
                List<Vector3> tans;
                Gasoline.Util.TrackSpline.SampleOpen(controls, bp.nodeSpacing, out pts, out tans);
                if (pts.Count < 3) continue;

                MapBuildContext.Corridor corridor = new MapBuildContext.Corridor();
                corridor.points = pts;
                corridor.halfWidth = spec.width * 0.5f + bp.shoulderWidth;
                ctx.detourCorridors.Add(corridor);
            }
        }

        /// <summary>
        /// Tira do asfalto dos desvios a decoração que nasceu ao longo do traçado
        /// principal (barreiras, postes, árvores, público): na junção ela ficava
        /// exatamente na boca do desvio e travava os carros.
        /// </summary>
        private static void ClearDetourCorridors(MapBuildContext ctx)
        {
            if (ctx.detourCorridors.Count == 0 || ctx.decorRoot == null) return;

            List<GameObject> doomed = new List<GameObject>();
            Collider[] colliders = ctx.decorRoot.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                Collider c = colliders[i];
                if (c == null || c.isTrigger) continue;

                // Collider.bounds ainda é vazio em edit mode logo depois de instanciar
                // (a física não sincronizou), então testa o pivô da peça e o centro
                // do renderer, que valem na hora.
                GameObject top = PrefabUtility.GetOutermostPrefabInstanceRoot(c.gameObject);
                if (top == null) top = c.gameObject;
                if (doomed.Contains(top)) continue;

                bool inside = ctx.InsideDetour(top.transform.position, 0.5f, 3f) ||
                              ctx.InsideDetour(c.transform.position, 0.5f, 3f);
                if (!inside)
                {
                    Renderer r = c.GetComponentInParent<Renderer>();
                    if (r == null) r = c.GetComponentInChildren<Renderer>();
                    if (r != null)
                    {
                        Bounds b = r.bounds;
                        inside = ctx.InsideDetour(new Vector3(b.center.x, b.min.y, b.center.z), 0.5f, 3f);
                    }
                }
                if (inside) doomed.Add(top);
            }

            for (int i = 0; i < doomed.Count; i++)
                if (doomed[i] != null) Object.DestroyImmediate(doomed[i]);

            if (doomed.Count > 0)
                Debug.Log("[MapGen] " + doomed.Count + " peça(s) de decoração removida(s) de cima dos desvios.");
        }

        private static void BuildDetours(MapBuildContext ctx)
        {
            MapBlueprint bp = ctx.blueprint;
            if (bp.detours.Count == 0) return;

            Transform detourRoot = NewChild(ctx.trackRoot, "Detours");

            for (int d = 0; d < bp.detours.Count; d++)
            {
                DetourSpec spec = bp.detours[d];
                int entry = ctx.NodeAt(spec.entryT);
                int exit = ctx.NodeAt(spec.exitT);

                List<Vector3> controls = new List<Vector3>();
                controls.Add(ctx.NodePos(entry));
                controls.AddRange(spec.controlPoints);
                controls.Add(ctx.NodePos(exit));

                List<Vector3> pts;
                List<Vector3> tans;
                Gasoline.Util.TrackSpline.SampleOpen(controls, bp.nodeSpacing, out pts, out tans);
                if (pts.Count < 3) continue;

                // a rota alternativa também é asfalto: a cidade precisa desviar dela
                // mesmo ela só abrindo no meio da corrida
                ctx.roadPolylines.Add(new List<Vector3>(pts));

                Transform branchRoot = NewChild(detourRoot, "Detour_" + spec.routeId);

                Mesh road = MeshKit.BuildRoad(pts, tans, spec.width, bp.shoulderWidth,
                                              bp.shoulderDrop, false);
                road = MapAssets.SaveMesh(road, bp.trackId, "Detour_" + spec.routeId);

                GameObject surface = new GameObject("Surface");
                surface.transform.SetParent(branchRoot, false);
                surface.AddComponent<MeshFilter>().sharedMesh = road;
                MeshRenderer mr = surface.AddComponent<MeshRenderer>();
                mr.sharedMaterials = new Material[] { ctx.roadMaterial, ctx.shoulderMaterial };
                surface.AddComponent<MeshCollider>().sharedMesh = road;
                surface.isStatic = true;

                // a parede do desvio não pode atravessar o asfalto principal nas
                // junções (era o que fechava a pista principal na entrada do desvio)
                Mesh walls = MeshKit.BuildWalls(pts, tans, spec.width + bp.shoulderWidth * 2f,
                                                bp.wallHeight, false,
                                                v => ctx.InsideMainRoad(v, 0.5f));
                if (walls != null)
                {
                    walls = MapAssets.SaveMesh(walls, bp.trackId, "Detour_" + spec.routeId + "_Walls");

                    GameObject wallGo = new GameObject("Walls");
                    wallGo.transform.SetParent(branchRoot, false);
                    wallGo.AddComponent<MeshFilter>().sharedMesh = walls;
                    MeshRenderer wmr = wallGo.AddComponent<MeshRenderer>();
                    wmr.sharedMaterial = ctx.wallMaterial;
                    wmr.enabled = bp.visibleWalls;
                    wallGo.AddComponent<MeshCollider>().sharedMesh = walls;
                }

                // nós da rota alternativa
                TrackBranch branch = new TrackBranch();
                branch.routeId = spec.routeId;
                branch.entryNode = entry;
                branch.exitNode = exit;
                branch.openAtStart = spec.openAtStart;
                branch.alternate = spec.alternate;

                TrackNode[] nodes = new TrackNode[pts.Count];
                for (int i = 0; i < pts.Count; i++)
                    nodes[i] = new TrackNode(pts[i], tans[i], spec.width);
                branch.nodes = nodes;

                ctx.track.branches.Add(branch);

                // checkpoints da rota alternativa, com as mesmas ordens do trecho
                // original que eles substituem
                int firstOrder = Mathf.Max(1, Mathf.RoundToInt((float)entry / ctx.NodeCount * bp.checkpointCount) + 1);

                for (int c = 0; c < spec.checkpoints; c++)
                {
                    float t = (c + 1f) / (spec.checkpoints + 1f);
                    int idx = Mathf.Clamp(Mathf.RoundToInt(t * (pts.Count - 1)), 1, pts.Count - 2);
                    Checkpoint cp = CreateCheckpoint(ctx, branchRoot, "CP_" + spec.routeId + "_" + c,
                                                     pts[idx], tans[idx], spec.width,
                                                     firstOrder + c, false);
                    cp.routeId = spec.routeId;
                    ctx.track.checkpoints.Add(cp);
                }

                // portão que fecha o desvio até o evento abrir
                if (spec.gateAtEntry)
                {
                    Transform gateRoot = NewChild(branchRoot, "Gate");

                    // o portão fica onde o desvio já saiu do asfalto principal; no
                    // nó 2 ele ficava em cima da pista principal e fechava a corrida
                    int gateIndex = Mathf.Min(2, pts.Count - 1);
                    for (int g = 1; g < pts.Count - 1; g++)
                    {
                        if (!ctx.InsideMainRoad(pts[g], spec.width * 0.5f + 1f))
                        {
                            gateIndex = g;
                            break;
                        }
                    }
                    Vector3 gatePos = pts[gateIndex];
                    Vector3 gateFwd = tans[gateIndex];
                    Vector3 right = Vector3.Cross(Vector3.up, gateFwd).normalized;

                    // fecha de parede a parede (com acostamento); 3 blocos deixavam
                    // frestas de ~5 m dos lados
                    int half = Mathf.CeilToInt((spec.width * 0.5f + bp.shoulderWidth) / 4.2f);
                    for (int i = -half; i <= half; i++)
                    {
                        ctx.Place(Racer("Props/SM_Prop_Barrier_Concrete_01"),
                                  gatePos + right * (i * 4.2f),
                                  Quaternion.LookRotation(gateFwd, Vector3.up),
                                  gateRoot, 1f, "GateBlock_" + (i + half));
                    }

                    gateRoot.gameObject.name = "Gate";
                }
            }
        }

        private static int SpanLength(MapBuildContext ctx, int from, int to)
        {
            int length = 0;
            int cursor = from;
            while (cursor != to && length < ctx.NodeCount) { cursor = ctx.Wrap(cursor + 1); length++; }
            return length;
        }

        // ------------------------------------------------------------------
        // Checkpoints e grid
        // ------------------------------------------------------------------

        private static Checkpoint CreateCheckpoint(MapBuildContext ctx, Transform parent, string name,
                                                   Vector3 position, Vector3 forward, float width,
                                                   int order, bool isStartLine)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, true);
            go.transform.SetPositionAndRotation(position + Vector3.up * 3f,
                                                Quaternion.LookRotation(forward, Vector3.up));

            BoxCollider box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(width + 8f, 10f, 3f);

            Checkpoint cp = go.AddComponent<Checkpoint>();
            cp.order = order;
            cp.isStartLine = isStartLine;
            cp.respawnOffset = new Vector3(0f, -2f, 4f);

            return cp;
        }

        private static void BuildCheckpoints(MapBuildContext ctx)
        {
            MapBlueprint bp = ctx.blueprint;
            Transform cpRoot = NewChild(ctx.trackRoot, "Checkpoints");

            // linha de largada/chegada no nó 0 (ou a largada, em pista de ponto a ponto)
            int first = ctx.StartNode;
            Checkpoint start = CreateCheckpoint(ctx, cpRoot, "CP_00_StartLine",
                                                ctx.NodePos(first), ctx.NodeFwd(first), bp.roadWidth, 0, true);
            ctx.track.checkpoints.Add(start);
            if (bp.pointToPoint)
                ctx.track.checkpoints.Add(CreateCheckpoint(ctx, cpRoot, "CP_99_Finish", ctx.NodePos(ctx.FinishNode),
                                                           ctx.NodeFwd(ctx.FinishNode), bp.roadWidth, 9999, true));

            int count = Mathf.Max(2, bp.checkpointCount);
            for (int i = 1; i < count; i++)
            {
                float t = (float)i / count;
                int node = bp.pointToPoint ? Mathf.RoundToInt(Mathf.Lerp(first, ctx.FinishNode, t)) : ctx.NodeAt(t);
                if (bp.checkpointSkips.Exists(r => InRange(ctx, node, r))) continue;

                Checkpoint cp = CreateCheckpoint(ctx, cpRoot, "CP_" + i.ToString("00"),
                                                 ctx.NodePos(node), ctx.NodeFwd(node),
                                                 bp.roadWidth, i, false);

                // se o checkpoint cai num trecho que um desvio substitui, ele passa a
                // pertencer à rota original (desliga quando o desvio abre)
                string owner = FindDetourCoveringNode(ctx, node);
                if (owner != null) cp.routeId = owner + "_main";

                ctx.track.checkpoints.Add(cp);
            }

            // pórtico de largada
            Transform gantry = NewChild(ctx.trackRoot, "StartGantry");
            Vector3 right = ctx.NodeRight(first);
            Quaternion rot = ctx.NodeRot(first);

            ctx.Place(Racer("Props/SM_Prop_Sign_Start_01"),
                      ctx.NodePos(first) + right * (ctx.HalfWidth + 2.5f), rot, gantry, 1f, "Sign_Start_L");
            ctx.Place(Racer("Props/SM_Prop_Sign_Start_01"),
                      ctx.NodePos(first) - right * (ctx.HalfWidth + 2.5f), rot, gantry, 1f, "Sign_Start_R");
            ctx.Place(Racer("Props/SM_Prop_Gantry_01"),
                      ctx.NodePos(first), rot, gantry, 1f, "Gantry");
        }

        private static string FindDetourCoveringNode(MapBuildContext ctx, int node)
        {
            MapBlueprint bp = ctx.blueprint;
            for (int d = 0; d < bp.detours.Count; d++)
            {
                int entry = ctx.NodeAt(bp.detours[d].entryT);
                int exit = ctx.NodeAt(bp.detours[d].exitT);

                int cursor = entry;
                int guard = 0;
                while (cursor != exit && guard++ < ctx.NodeCount)
                {
                    if (cursor == node) return bp.detours[d].routeId;
                    cursor = ctx.Wrap(cursor + 1);
                }
            }
            return null;
        }

        private static void BuildStartGrid(MapBuildContext ctx)
        {
            MapBlueprint bp = ctx.blueprint;
            int slots = Mathf.Max(bp.gridSize, 8);

            for (int i = 0; i < slots; i++)
            {
                int row = i / 2;
                int col = i % 2 == 0 ? -1 : 1;

                // recua ao longo do traçado para o grid acompanhar a curva
                int node = ctx.Wrap(ctx.StartNode - (int)(row * 7f / bp.nodeSpacing) - 2);
                Vector3 pos = ctx.NodePos(node) + ctx.NodeRight(node) * (col * 4f) + Vector3.up * 0.8f;

                GameObject slot = ctx.PlaceEmpty("GridSlot_" + i.ToString("00"), pos, ctx.NodeRot(node), ctx.gridRoot);
                ctx.track.gridSlots.Add(slot.transform);
            }
        }

        private static void BuildBoostPads(MapBuildContext ctx)
        {
            MapBlueprint bp = ctx.blueprint;
            if (bp.boostPads.Count == 0) return;

            Transform padRoot = NewChild(ctx.trackRoot, "BoostPads");
            Material padMaterial = MapAssets.SolidMaterial("BoostPad", new Color(0.1f, 0.9f, 1f), 0.8f);

            for (int i = 0; i < bp.boostPads.Count; i++)
            {
                int node = ctx.NodeAt(bp.boostPads[i]);
                Vector3 pos = ctx.NodePos(node) + Vector3.up * 0.08f;
                Quaternion rot = ctx.NodeRot(node);

                GameObject visual = MeshKit.BuildBox("BoostPad_" + i, pos, new Vector3(bp.roadWidth * 0.5f, 0.12f, 7f),
                                                     rot, padMaterial, padRoot, false);

                BoxCollider box = visual.AddComponent<BoxCollider>();
                box.isTrigger = true;
                // em espaço local: a escala do objeto é (largura/2, 0.12, 7),
                // então 60 em Y dá ~7 m de altura de gatilho
                box.size = new Vector3(1f, 60f, 1f);

                BoostPad pad = visual.AddComponent<BoostPad>();
                pad.speedMultiplier = 1.55f;
                pad.duration = 1.8f;
                pad.instantPush = 14f;

                // tech art: setas animadas e flash ao pisar (BoostPad.vfx)
                MapFX.DecorateBoostPad(pad, pos, rot);
            }
        }

        // ------------------------------------------------------------------
        // Sistemas, câmera e UI
        // ------------------------------------------------------------------

        private static void CreateSystems(MapBuildContext ctx, GasolineConfigAssets assets)
        {
            MapBlueprint bp = ctx.blueprint;

            GameObject directorGo = new GameObject("RaceDirector");
            directorGo.transform.SetParent(ctx.systemsRoot, false);

            RaceDirector director = directorGo.AddComponent<RaceDirector>();
            director.track = ctx.track;
            director.config = assets.raceConfig;
            director.autoStart = true;
            ctx.director = director;

            RaceSpawner spawner = directorGo.AddComponent<RaceSpawner>();
            spawner.track = ctx.track;
            spawner.config = assets.raceConfig;
            spawner.playerGridSlot = -1;
            spawner.spawnRoot = NewChild(ctx.systemsRoot, "Vehicles");

            GameObject mapGo = new GameObject("MapStateMachine");
            mapGo.transform.SetParent(ctx.systemsRoot, false);
            ctx.mapStates = mapGo.AddComponent<MapStateMachine>();

            // fase inicial padrão: todo mapa começa limpo. Os blueprints acrescentam
            // as fases de caos e pós-destruição.
            MapPhaseDefinition clean = new MapPhaseDefinition();
            clean.id = "Clean";
            clean.displayName = "Pista limpa";
            clean.designerNotes = "Estado inicial. Nada quebrado, pista seca.";
            clean.gripMultiplier = 1f;
            ctx.mapStates.phases.Add(clean);
            ctx.mapStates.initialPhase = "Clean";

            // reaproveita o fade de cena que o projeto já usa
            GameObject sceneManagerPrefab = MapAssets.Prefab("Assets/Prefabs/UI Structure/SceneManager.prefab");
            if (sceneManagerPrefab != null)
            {
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(sceneManagerPrefab);
                instance.transform.SetParent(ctx.systemsRoot, false);
            }
        }

        private static void CreateCamera(MapBuildContext ctx)
        {
            GameObject go = new GameObject("Main Camera");
            go.transform.SetParent(ctx.root, false);
            go.tag = "MainCamera";
            int first = ctx.StartNode;
            go.transform.position = ctx.NodePos(first) + Vector3.up * 8f - ctx.NodeFwd(first) * 16f;
            go.transform.rotation = Quaternion.LookRotation(ctx.NodeFwd(first), Vector3.up);

            Camera cam = go.AddComponent<Camera>();
            cam.farClipPlane = 1200f;
            cam.nearClipPlane = 0.3f;
            ctx.mainCamera = cam;

            go.AddComponent<AudioListener>();
            go.AddComponent<CameraShaker>();

            // tech art: pós por perfil de qualidade (Race_Mobile / Race_High) e
            // linhas de velocidade presas à câmera
            MapFX.SetupCamera(cam, ctx.root);

            // CinemachineBrain por reflexão: os carros trazem a vcam no próprio prefab,
            // e assim não criamos dependência de compilação com o pacote.
            System.Type brainType = FindType("Cinemachine.CinemachineBrain");
            if (brainType == null) brainType = FindType("Unity.Cinemachine.CinemachineBrain");

            if (brainType != null) go.AddComponent(brainType);
            else Debug.LogWarning("[MapGen] CinemachineBrain não encontrado. Adicione na Main Camera se a câmera não seguir o carro.");
        }

        private static System.Type FindType(string fullName)
        {
            System.Reflection.Assembly[] assemblies = System.AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                System.Type t = assemblies[i].GetType(fullName, false);
                if (t != null) return t;
            }
            return null;
        }

        private static void CreateUI(MapBuildContext ctx)
        {
            // EventSystem (toque no joystick virtual e cliques nos botões)
            GameObject eventSystem = new GameObject("EventSystem");
            eventSystem.transform.SetParent(ctx.systemsRoot, false);
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<StandaloneInputModule>();

            // Canvas do HUD
            GameObject canvasGo = new GameObject("HUD Canvas");
            canvasGo.transform.SetParent(ctx.root, false);

            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            GameObject racePanel = NewUIChild(canvasGo.transform, "RacePanel", Vector2.zero, Vector2.one);

            RaceHUD hud = canvasGo.AddComponent<RaceHUD>();
            hud.racePanel = racePanel;

            hud.positionText = CreateText(racePanel.transform, "PositionText", "1/6", 86f,
                                          new Vector2(0f, 1f), new Vector2(40f, -40f), TextAlignmentOptions.TopLeft,
                                          new Vector2(360f, 110f));
            hud.lapText = CreateText(racePanel.transform, "LapText", "VOLTA 1/3", 40f,
                                     new Vector2(0f, 1f), new Vector2(40f, -150f), TextAlignmentOptions.TopLeft,
                                     new Vector2(420f, 60f));
            hud.timeText = CreateText(racePanel.transform, "TimeText", "00:00.00", 44f,
                                      new Vector2(1f, 1f), new Vector2(-40f, -40f), TextAlignmentOptions.TopRight,
                                      new Vector2(420f, 70f));
            hud.speedText = CreateText(racePanel.transform, "SpeedText", "0 km/h", 52f,
                                       new Vector2(1f, 0f), new Vector2(-40f, 150f), TextAlignmentOptions.BottomRight,
                                       new Vector2(420f, 80f));
            hud.countdownText = CreateText(racePanel.transform, "CountdownText", "", 220f,
                                           new Vector2(0.5f, 0.5f), Vector2.zero, TextAlignmentOptions.Center,
                                           new Vector2(600f, 300f));
            hud.bannerText = CreateText(racePanel.transform, "BannerText", "", 70f,
                                        new Vector2(0.5f, 1f), new Vector2(0f, -220f), TextAlignmentOptions.Center,
                                        new Vector2(1500f, 180f));
            hud.bannerText.color = new Color(1f, 0.82f, 0.2f);

            // painel de resultados
            GameObject resultsPanel = NewUIChild(canvasGo.transform, "ResultsPanel", Vector2.zero, Vector2.one);
            Image bg = resultsPanel.AddComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0.72f);
            hud.resultsPanel = resultsPanel;
            hud.resultsText = CreateText(resultsPanel.transform, "ResultsText", "", 46f,
                                         new Vector2(0.5f, 0.5f), Vector2.zero, TextAlignmentOptions.Top,
                                         new Vector2(1100f, 700f));
            resultsPanel.SetActive(false);

            RaceMenuActions actions = canvasGo.AddComponent<RaceMenuActions>();
            actions.menuScene = "Menu";
            actions.garageScene = "Garage";

            // controles mobile: reaproveita os prefabs do projeto
            GameObject joystickPrefab = MapAssets.Prefab("Assets/Prefabs/UI Gameplay/Joystick.prefab");
            VirtualJoystick joystick = null;
            if (joystickPrefab != null)
            {
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(joystickPrefab);
                instance.transform.SetParent(canvasGo.transform, false);
                joystick = instance.GetComponentInChildren<VirtualJoystick>();
            }

            GameObject inputPrefab = MapAssets.Prefab("Assets/Prefabs/UI Gameplay/InputManager.prefab");
            if (inputPrefab != null)
            {
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(inputPrefab);
                instance.transform.SetParent(ctx.systemsRoot, false);

                InputManager manager = instance.GetComponent<InputManager>();
                if (manager != null && joystick != null) manager.virtualJoystick = joystick;
            }
            else
            {
                GameObject fallback = new GameObject("InputManager");
                fallback.transform.SetParent(ctx.systemsRoot, false);
                InputManager manager = fallback.AddComponent<InputManager>();
                manager.virtualJoystick = joystick;
                manager.showDebugLogs = false;
            }

            // depois do joystick, que cobre a tela inteira
            MobileFlowSetup.InstallRaceMenus(hud);
        }

        private static GameObject NewUIChild(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);

            RectTransform rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return go;
        }

        private static TextMeshProUGUI CreateText(Transform parent, string name, string text, float size,
                                                  Vector2 anchor, Vector2 offset,
                                                  TextAlignmentOptions alignment, Vector2 sizeDelta)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);

            RectTransform rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = offset;
            rect.sizeDelta = sizeDelta;

            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.alignment = alignment;
            tmp.color = Color.white;
            tmp.raycastTarget = false;

            if (tmp.font == null)
            {
                TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                    "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
                if (font != null) tmp.font = font;
            }

            // contorno escuro: texto branco sem contorno sumia contra o céu e o asfalto claro
            Material outline = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Outline.mat");
            if (outline != null && tmp.font != null && tmp.font.name == "LiberationSans SDF")
                tmp.fontSharedMaterial = outline;

            return tmp;
        }

        // ------------------------------------------------------------------
        // Decoração
        // ------------------------------------------------------------------

        private static void PlaceDecor(MapBuildContext ctx)
        {
            MapBlueprint bp = ctx.blueprint;

            for (int d = 0; d < bp.decor.Count; d++)
            {
                DecorSpec spec = bp.decor[d];
                if (spec.prefabs == null || spec.prefabs.Length == 0) continue;

                Transform parent = NewChild(ctx.decorRoot, spec.name);
                int step = Mathf.Max(1, Mathf.RoundToInt(spec.spacing / bp.nodeSpacing));

                for (int node = 0; node < ctx.NodeCount; node += step)
                {
                    if (spec.onlyBetween != null && !InRange(ctx, node, spec.onlyBetween)) continue;

                    for (int side = 0; side < 2; side++)
                    {
                        bool isLeft = side == 0;
                        if (isLeft && !spec.leftSide) continue;
                        if (!isLeft && !spec.rightSide) continue;
                        if (ctx.Chance(spec.skipChance)) continue;

                        string prefabPath = ctx.PickOne(spec.prefabs);
                        if (prefabPath == null) continue;

                        float lateral = ctx.HalfWidth + bp.shoulderWidth + spec.offsetFromEdge;
                        if (spec.lateralJitter > 0f) lateral += ctx.Range(0f, spec.lateralJitter);
                        if (isLeft) lateral = -lateral;

                        Vector3 pos = ctx.SidePoint(node, lateral, spec.yOffset);

                        Quaternion rot;
                        if (spec.faceTrack)
                        {
                            Vector3 toTrack = (ctx.NodePos(node) - pos);
                            toTrack.y = 0f;
                            rot = Quaternion.LookRotation(toTrack.normalized, Vector3.up);
                            if (spec.flip) rot *= Quaternion.Euler(0f, 180f, 0f);
                        }
                        else
                        {
                            rot = ctx.NodeRot(node);
                        }

                        if (spec.randomYaw > 0f)
                            rot *= Quaternion.Euler(0f, ctx.Range(-spec.randomYaw, spec.randomYaw), 0f);

                        float scale = ctx.Range(spec.scaleRange.x, spec.scaleRange.y);
                        GameObject instance = ctx.Place(prefabPath, pos, rot, parent, scale);
                        if (instance != null) instance.isStatic = true;
                    }
                }
            }
        }

        private static bool InRange(MapBuildContext ctx, int node, SegmentRange range)
        {
            int from = ctx.NodeAt(range.fromT);
            int to = ctx.NodeAt(range.toT);

            int cursor = from;
            int guard = 0;
            while (cursor != to && guard++ < ctx.NodeCount)
            {
                if (cursor == node) return true;
                cursor = ctx.Wrap(cursor + 1);
            }
            return false;
        }

        // ------------------------------------------------------------------
        // Utilitários
        // ------------------------------------------------------------------

        public static string Racer(string relative) { return MapAssets.Racer + relative + ".prefab"; }
        public static string City(string relative) { return MapAssets.City + relative + ".prefab"; }

        private static void AddSceneToBuildSettings(string scenePath)
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);

            for (int i = 0; i < scenes.Count; i++)
                if (scenes[i].path == scenePath) return;

            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
