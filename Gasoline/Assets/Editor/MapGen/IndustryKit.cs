using System.Collections.Generic;
using UnityEngine;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Montagem de porto e zona industrial. É o irmão do <see cref="CityKit"/> para os
    /// kits que NÃO são modulares de 5 m: contêiner, galpão, silo, cerca, mastro.
    ///
    /// O problema que este arquivo resolve é o mesmo do muro de rua, com outra cara:
    /// espalhar peça solta a cada 70 m num plano vazio não faz porto nem distrito
    /// industrial. Porto é fileira: pilha encostada em pilha, lote encostado em lote,
    /// tudo no mesmo ângulo. O alinhamento é o assunto, não a quantidade.
    ///
    /// Três camadas:
    ///   1. FILEIRAS (<see cref="BuildPropRow"/>): peças inteiras ao longo da pista,
    ///      MEDIDAS na hora e encaixadas uma na outra. Em trecho reto para coisa
    ///      grande, em fita colada na curva para coisa fina.
    ///   2. PÁTIOS (<see cref="BuildYard"/>): grade de lotes com laje, cada lote
    ///      preenchido com fileiras internas alinhadas.
    ///   3. CAIS (<see cref="BuildQuay"/>): a terra termina numa parede de concreto e
    ///      depois é água.
    /// </summary>
    public static class IndustryKit
    {
        // ==================================================================
        // 1. FILEIRAS AO LONGO DA PISTA
        // ==================================================================

        public static void BuildPropRow(MapBuildContext ctx, PropRowSpec spec)
        {
            if (spec.prefabs == null || spec.prefabs.Length == 0) return;

            Transform parent = NewChild(ctx.decorRoot, spec.name);
            int placed = 0;

            for (int s = 0; s < 2; s++)
            {
                bool isLeft = s == 0;
                if (isLeft && !spec.leftSide) continue;
                if (!isLeft && !spec.rightSide) continue;

                float lateral = (ctx.HalfWidth + ctx.blueprint.shoulderWidth + spec.offsetFromEdge)
                              * (isLeft ? -1f : 1f);

                placed += spec.follow == RowFollow.Ribbon
                        ? BuildRibbon(ctx, spec, parent, lateral, isLeft)
                        : BuildStraightRuns(ctx, spec, parent, lateral, isLeft);
            }

            Debug.Log("[MapGen] " + spec.name + ": " + placed + " peças ("
                      + (spec.follow == RowFollow.Ribbon ? "fita" : "trechos") + ").");
        }

        /// <summary>
        /// Fita colada na borda: cada peça na tangente local. Peça fina e comprida
        /// (guarda-corpo, cerca) tem que acompanhar a curva, senão a reta corta o
        /// asfalto por dentro ou abre leque por fora.
        /// </summary>
        private static int BuildRibbon(MapBuildContext ctx, PropRowSpec spec,
                                       Transform parent, float lateral, bool isLeft)
        {
            int count = 0;
            float sideYaw = (isLeft && spec.mirrorSides) ? 180f : 0f;
            float groundY = ctx.blueprint.groundY;

            TrackRuns.Walk(ctx, lateral,
                delegate(int node) { return Allowed(ctx, spec, node); },
                delegate(TrackRuns.Slot slot)
                {
                    string path = ctx.PickOne(spec.prefabs);
                    float scale = ctx.Range(spec.scaleRange.x, spec.scaleRange.y);

                    float along, across, extraYaw;
                    Axes(path, spec.alignLongAxis, out along, out across, out extraYaw);
                    along *= scale;
                    if (along < 0.2f) along = 1f;

                    float step = spec.pitch > 0f ? spec.pitch : along + spec.gap;

                    if (ctx.Chance(spec.gapChance)) return step + spec.gapLength;
                    if (ctx.Chance(spec.skipChance)) return step;

                    Vector3 pos = slot.position;
                    // em passo medido a peça preenche o slot à frente; em passo fixo
                    // ela fica centrada no próprio slot
                    if (spec.pitch <= 0f) pos += slot.direction * (along * 0.5f);

                    if (spec.snapToGround) pos.y = groundY;
                    pos.y += spec.yOffset;

                    if (spec.roadClearance > 0f && ctx.MinDistanceToRoads(pos) < spec.roadClearance)
                        return step;

                    Quaternion rot = Quaternion.LookRotation(slot.direction, Vector3.up)
                                   * Quaternion.Euler(0f, extraYaw + spec.yawOffset + sideYaw, 0f);

                    GameObject go = PlaceMeasured(ctx, path, pos, rot, parent, scale);
                    if (go != null)
                    {
                        count++;
                        PlaceTop(ctx, spec, go, rot, parent);
                    }
                    return step;
                });

            return count;
        }

        /// <summary>
        /// Trechos retos, uma rotação por trecho. Contêiner e galpão têm que estar
        /// alinhados com o vizinho; girar cada um para a tangente dá o leque de caixas
        /// que fazia o cenário parecer entulho.
        /// </summary>
        private static int BuildStraightRuns(MapBuildContext ctx, PropRowSpec spec,
                                             Transform parent, float lateral, bool isLeft)
        {
            List<int[]> runs = TrackRuns.Split(ctx, spec.maxTurnPerRun,
                                               delegate(int node) { return Allowed(ctx, spec, node); });

            int count = 0;
            float sign = isLeft ? -1f : 1f;
            float sideYaw = (isLeft && spec.mirrorSides) ? 180f : 0f;
            float groundY = ctx.blueprint.groundY;

            for (int r = 0; r < runs.Count; r++)
            {
                int[] run = runs[r];

                Vector3 pa = ctx.SidePoint(run[0], lateral);
                Vector3 pb = ctx.SidePoint(run[1], lateral);

                Vector3 chord = pb - pa;
                chord.y = 0f;
                float length = chord.magnitude;
                if (length < spec.minRunLength) continue;

                Vector3 dir = chord / length;
                Vector3 away = Vector3.Cross(Vector3.up, dir) * sign;

                // Numa curva a corda entre as pontas passa por dentro do arco e as
                // peças invadiriam a pista. Empurra a fileira inteira para fora até o
                // nó mais crítico ficar do lado de fora.
                float minOffset = 0f;
                for (int i = run[0]; i <= run[1]; i++)
                {
                    float d = Vector3.Dot(ctx.SidePoint(i, lateral) - pa, away);
                    if (d < minOffset) minOffset = d;
                }
                if (minOffset < 0f) pa -= away * minOffset;

                Quaternion rot = Quaternion.LookRotation(dir, Vector3.up);

                float s = 0f;
                int guard = 0;

                while (s < length && guard++ < 500)
                {
                    float scale = ctx.Range(spec.scaleRange.x, spec.scaleRange.y);

                    float along, extraYaw;
                    string path = PickFitting(ctx, spec, length - s, scale, out along, out extraYaw);
                    if (path == null) break;

                    float step = spec.pitch > 0f ? spec.pitch : along + spec.gap;

                    if (ctx.Chance(spec.gapChance)) { s += step + spec.gapLength; continue; }
                    if (ctx.Chance(spec.skipChance)) { s += step; continue; }

                    Vector3 pos = pa + dir * (s + along * 0.5f);
                    if (spec.snapToGround) pos.y = groundY;
                    pos.y += spec.yOffset;

                    if (spec.roadClearance > 0f && ctx.MinDistanceToRoads(pos) < spec.roadClearance)
                    {
                        s += step;
                        continue;
                    }

                    Quaternion itemRot = rot * Quaternion.Euler(0f, extraYaw + spec.yawOffset + sideYaw, 0f);
                    GameObject go = PlaceMeasured(ctx, path, pos, itemRot, parent, scale);
                    if (go != null)
                    {
                        count++;
                        PlaceTop(ctx, spec, go, itemRot, parent);
                    }

                    s += step;
                }
            }

            return count;
        }

        /// <summary>
        /// Sorteia uma peça que CAIBA no que resta do trecho.
        ///
        /// Sortear às cegas e desistir quando não cabe era o que deixava as fileiras
        /// ralas: uma pilha de contêiner tem 30 m e um trecho curto tem 26, então o
        /// primeiro sorteio ruim encerrava o trecho inteiro. Aqui se tenta de novo, e
        /// no fim se oferece a peça mais curta do conjunto, para a ponta do trecho não
        /// ficar vazia por azar de sorteio.
        /// </summary>
        private static string PickFitting(MapBuildContext ctx, PropRowSpec spec, float remaining,
                                          float scale, out float along, out float extraYaw)
        {
            along = 0f;
            extraYaw = 0f;
            if (remaining <= 0f) return null;

            for (int attempt = 0; attempt < 6; attempt++)
            {
                string candidate = ctx.PickOne(spec.prefabs);
                float a, across, yaw;
                Axes(candidate, spec.alignLongAxis, out a, out across, out yaw);
                a *= scale;
                if (a > 0.2f && a <= remaining) { along = a; extraYaw = yaw; return candidate; }
            }

            string shortest = null;
            float best = float.MaxValue;
            float bestYaw = 0f;

            for (int i = 0; i < spec.prefabs.Length; i++)
            {
                float a, across, yaw;
                Axes(spec.prefabs[i], spec.alignLongAxis, out a, out across, out yaw);
                a *= scale;
                if (a > 0.2f && a < best) { best = a; bestYaw = yaw; shortest = spec.prefabs[i]; }
            }

            if (shortest == null || best > remaining) return null;

            along = best;
            extraYaw = bestYaw;
            return shortest;
        }

        private static void PlaceTop(MapBuildContext ctx, PropRowSpec spec,
                                     GameObject host, Quaternion rot, Transform parent)
        {
            if (spec.topPrefabs == null || spec.topPrefabs.Length == 0) return;

            Bounds b = WorldBounds(host);
            if (b.size == Vector3.zero) return;

            Vector3 p = new Vector3(b.center.x, b.max.y - spec.topDrop, b.center.z);
            ctx.Place(ctx.PickOne(spec.topPrefabs), p,
                      rot * Quaternion.Euler(0f, spec.topYawOffset, 0f), parent, 1f, null);
        }

        private static bool Allowed(MapBuildContext ctx, PropRowSpec spec, int node)
        {
            // nada em trecho elevado (viaduto, rampa de salto): ficaria no ar
            if (ctx.NodePos(node).y - ctx.blueprint.groundY > spec.maxHeightAboveGround) return false;

            if (spec.onlyBetween != null && !TrackRuns.InRange(ctx, node, spec.onlyBetween)) return false;
            if (TrackRuns.InAnyRange(ctx, node, spec.skipRanges)) return false;

            return true;
        }

        // ==================================================================
        // 2. PÁTIOS EM GRADE
        // ==================================================================

        public static void BuildYard(MapBuildContext ctx, YardSpec spec)
        {
            Transform parent = NewChild(ctx.decorRoot, spec.name);
            Transform lotsRoot = NewChild(parent, "Lots");

            float pitch = spec.lotSize + spec.aisleWidth;
            Vector2 min = spec.center - spec.size * 0.5f;   // .x = X do mundo, .y = Z do mundo

            int cols = Mathf.Max(1, Mathf.FloorToInt(spec.size.x / pitch));
            int rows = Mathf.Max(1, Mathf.FloorToInt(spec.size.y / pitch));

            List<Bounds> slabs = new List<Bounds>();
            int lots = 0;
            int pieces = 0;

            for (int cx = 0; cx < cols; cx++)
            {
                for (int cz = 0; cz < rows; cz++)
                {
                    float x0 = min.x + cx * pitch + spec.aisleWidth * 0.5f;
                    float z0 = min.y + cz * pitch + spec.aisleWidth * 0.5f;

                    Bounds rect = new Bounds(
                        new Vector3(x0 + spec.lotSize * 0.5f, 0f, z0 + spec.lotSize * 0.5f),
                        new Vector3(spec.lotSize, 0f, spec.lotSize));

                    float distance = TrackRuns.RectDistanceToRoads(ctx, rect);
                    if (distance < spec.roadClearance) continue;

                    bool far = distance > spec.farDistance;
                    bool empty = ctx.Chance(spec.emptyLotChance + (far ? spec.farEmptyBonus : 0f));

                    // Laje só onde ela faz sentido: lote cheio e perto. Lajear lote
                    // vazio e lote distante desenhava um tabuleiro de quadrados claros
                    // na planície inteira, visível de longe e de cima.
                    bool hasSlab = !far && !empty;
                    float top = ctx.blueprint.groundY + (hasSlab ? spec.slabHeight : 0f);

                    if (hasSlab)
                        slabs.Add(new Bounds(
                            new Vector3(rect.center.x, ctx.blueprint.groundY + spec.slabHeight * 0.5f, rect.center.z),
                            new Vector3(spec.lotSize, spec.slabHeight, spec.lotSize)));

                    pieces += FillLot(ctx, spec, lotsRoot, rect, far, empty, top);
                    lots++;
                }
            }

            if (slabs.Count > 0)
            {
                Mesh mesh = MeshKit.BuildSlabField(slabs);
                mesh = MapAssets.SaveMesh(mesh, ctx.blueprint.trackId, spec.name + "_Slabs");

                GameObject go = new GameObject("LotSlabs");
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial =
                    RoadArt.SidewalkMaterial(ctx.blueprint.trackId + "_" + spec.name, spec.slabColor);
                go.isStatic = true;
            }

            Debug.Log("[MapGen] " + spec.name + ": " + lots + " lotes, " + pieces + " peças.");
        }

        /// <summary>
        /// Enche um lote. Longe da pista o pátio rareia e troca para silhuetas altas:
        /// é o que fecha o horizonte sem virar um muro de caixas na frente do piloto.
        /// </summary>
        private static int FillLot(MapBuildContext ctx, YardSpec spec, Transform parent,
                                   Bounds rect, bool far, bool empty, float slabTop)
        {
            if (empty)
                return Clutter(ctx, spec, parent, rect, slabTop, 3);

            bool alongZ = ctx.Chance(0.5f);

            // Lote distante não é preenchido: recebe um agrupamento curto no meio. De
            // longe o que importa é a silhueta solta, e encher o lote custaria cem
            // peças por quadra que ninguém chega perto de ver.
            if (far && spec.farPrefabs != null && spec.farPrefabs.Length > 0)
                return FillCluster(ctx, spec, parent, rect, slabTop, spec.farPrefabs, alongZ);

            string[] pool = spec.bigPrefabs != null && spec.bigPrefabs.Length > 0
                         && ctx.Chance(spec.bigLotChance)
                          ? spec.bigPrefabs
                          : spec.rowPrefabs;

            if (pool == null || pool.Length == 0) return 0;

            int placed = FillLotRows(ctx, spec, parent, rect, slabTop, pool, alongZ);
            placed += Clutter(ctx, spec, parent, rect, slabTop, 2);
            return placed;
        }

        /// <summary>
        /// Preenche o lote com fileiras paralelas, peça encostada em peça. A largura de
        /// cada fileira sai da primeira peça sorteada para ela; peça mais larga que a
        /// fileira é trocada pela peça de referência, para a fileira não entortar.
        /// </summary>
        private static int FillLotRows(MapBuildContext ctx, YardSpec spec, Transform parent,
                                       Bounds rect, float slabTop, string[] pool, bool alongZ)
        {
            Vector3 dir = alongZ ? Vector3.forward : Vector3.right;
            Vector3 side = alongZ ? Vector3.right : Vector3.forward;

            float lotAlong = alongZ ? rect.size.z : rect.size.x;
            float lotAcross = alongZ ? rect.size.x : rect.size.z;

            Quaternion baseRot = Quaternion.LookRotation(dir, Vector3.up);
            Vector3 corner = new Vector3(rect.min.x, slabTop, rect.min.z);

            int placed = 0;
            float lane = 0f;
            int guard = 0;
            int cap = Mathf.Max(1, spec.maxPiecesPerLot);

            while (lane < lotAcross && placed < cap && guard++ < 40)
            {
                string laneRef = ctx.PickOne(pool);
                float laneAlong, laneAcross, laneYaw;
                Axes(laneRef, true, out laneAlong, out laneAcross, out laneYaw);
                if (laneAcross < 0.2f) break;
                if (lane + laneAcross > lotAcross) break;

                float laneCenter = lane + laneAcross * 0.5f;
                float s = 0f;
                int g2 = 0;

                while (s < lotAlong && placed < cap && g2++ < 80)
                {
                    string path = ctx.PickOne(pool);
                    float along, across, extraYaw;
                    Axes(path, true, out along, out across, out extraYaw);

                    if (across > laneAcross + 0.5f || along < 0.2f)
                    {
                        path = laneRef;
                        along = laneAlong;
                        extraYaw = laneYaw;
                    }

                    if (s + along > lotAlong) break;

                    Vector3 pos = corner + dir * (s + along * 0.5f) + side * laneCenter;
                    if (PlaceMeasured(ctx, path, pos, baseRot * Quaternion.Euler(0f, extraYaw, 0f),
                                      parent, 1f) != null) placed++;

                    s += along + spec.rowGap;
                }

                lane += laneAcross + spec.laneGap;
            }

            return placed;
        }

        /// <summary>
        /// Fileira curta no meio do lote, para a silhueta de longe. Alinhada igual às
        /// de perto: um silo torto no horizonte aparece do mesmo jeito que um prédio
        /// torto na rua.
        /// </summary>
        private static int FillCluster(MapBuildContext ctx, YardSpec spec, Transform parent,
                                       Bounds rect, float slabTop, string[] pool, bool alongZ)
        {
            Vector3 dir = alongZ ? Vector3.forward : Vector3.right;
            Quaternion baseRot = Quaternion.LookRotation(dir, Vector3.up);

            int count = ctx.RangeInt(spec.farClusterMin, spec.farClusterMax + 1);
            if (count < 1) return 0;

            // mede antes para centrar a fileira no lote
            string[] picks = new string[count];
            float[] lengths = new float[count];
            float[] yaws = new float[count];
            float total = 0f;

            for (int i = 0; i < count; i++)
            {
                picks[i] = ctx.PickOne(pool);
                float along, across, yaw;
                Axes(picks[i], true, out along, out across, out yaw);
                lengths[i] = Mathf.Max(along, 0.5f);
                yaws[i] = yaw;
                total += lengths[i] + (i > 0 ? spec.rowGap : 0f);
            }

            float lotAlong = alongZ ? rect.size.z : rect.size.x;
            if (total > lotAlong) return 0;

            Vector3 start = rect.center - dir * (total * 0.5f);
            start.y = slabTop;

            int placed = 0;
            float s = 0f;

            for (int i = 0; i < count; i++)
            {
                Vector3 pos = start + dir * (s + lengths[i] * 0.5f);
                if (PlaceMeasured(ctx, picks[i], pos, baseRot * Quaternion.Euler(0f, yaws[i], 0f),
                                  parent, 1f) != null) placed++;
                s += lengths[i] + spec.rowGap;
            }

            return placed;
        }

        private static int Clutter(MapBuildContext ctx, YardSpec spec, Transform parent,
                                   Bounds rect, float slabTop, int count)
        {
            if (spec.clutterPrefabs == null || spec.clutterPrefabs.Length == 0) return 0;

            int placed = 0;
            for (int i = 0; i < count; i++)
            {
                Vector3 p = new Vector3(
                    ctx.Range(rect.min.x + 3f, rect.max.x - 3f),
                    slabTop,
                    ctx.Range(rect.min.z + 3f, rect.max.z - 3f));

                // giro em passos de 90°: miudeza de pátio fica encostada na pilha, não
                // torta no meio do corredor
                float yaw = 90f * ctx.RangeInt(0, 4);
                if (PlaceMeasured(ctx, ctx.PickOne(spec.clutterPrefabs), p,
                                  Quaternion.Euler(0f, yaw, 0f), parent, 1f) != null) placed++;
            }
            return placed;
        }

        // ==================================================================
        // 3. CAIS
        // ==================================================================

        public static void BuildQuay(MapBuildContext ctx, QuaySpec spec)
        {
            Transform parent = NewChild(ctx.decorRoot, spec.name);

            Vector3 a = new Vector3(spec.from.x, 0f, spec.from.y);
            Vector3 b = new Vector3(spec.to.x, 0f, spec.to.y);

            Vector3 chord = b - a;
            float length = chord.magnitude;
            if (length < 2f) return;

            Vector3 dir = chord / length;
            Quaternion rot = Quaternion.LookRotation(dir, Vector3.up);

            Vector3 land = new Vector3(spec.landDirection.x, 0f, spec.landDirection.y).normalized;
            if (land.sqrMagnitude < 0.5f) land = Vector3.forward;

            float groundY = ctx.blueprint.groundY;
            Vector3 mid = (a + b) * 0.5f;

            Material concrete = MapAssets.SolidMaterial("Quay_" + ctx.blueprint.trackId, spec.concrete, 0.08f);

            // Parede: a face da água fica EXATAMENTE na linha do cais e o corpo cresce
            // para o lado da terra, cobrindo a borda do plano de chão.
            float wallHeight = spec.wallDepth + spec.lipHeight;
            Vector3 wallCenter = mid
                               + land * (spec.wallThickness * 0.5f)
                               + Vector3.up * (groundY + spec.lipHeight - wallHeight * 0.5f);

            MeshKit.BuildBox(spec.name + "_Wall", wallCenter,
                             new Vector3(spec.wallThickness, wallHeight, length),
                             rot, concrete, parent);

            // Água depois da borda
            if (!string.IsNullOrEmpty(spec.waterPrefab))
            {
                Vector3 center = mid - land * (spec.waterSize * 0.5f) + Vector3.up * spec.waterY;
                GameObject water = ctx.Place(spec.waterPrefab, center, Quaternion.identity, parent, 1f, "Water");

                if (water != null)
                {
                    Bounds wb = WorldBounds(water);
                    float span = Mathf.Max(wb.size.x, wb.size.z);
                    if (span > 1f)
                    {
                        float k = spec.waterSize / span;
                        water.transform.localScale = new Vector3(k, 1f, k);
                    }
                    StripColliders(water);
                }
                else
                {
                    Material sea = MapAssets.SolidMaterial("Sea_" + ctx.blueprint.trackId, spec.waterColor, 0.85f);
                    MeshKit.BuildBox(spec.name + "_Water", center + Vector3.down * 0.5f,
                                     new Vector3(spec.waterSize, 1f, spec.waterSize),
                                     Quaternion.identity, sea, parent, false);
                }
            }

            // Cabeços e defensas na borda
            if (spec.bollardPrefabs != null && spec.bollardPrefabs.Length > 0 && spec.bollardSpacing > 1f)
            {
                Transform bollards = NewChild(parent, "Bollards");
                int steps = Mathf.FloorToInt(length / spec.bollardSpacing);

                for (int i = 0; i <= steps; i++)
                {
                    Vector3 p = a + dir * (i * spec.bollardSpacing)
                              + land * (spec.wallThickness + 0.8f);
                    p.y = groundY + spec.lipHeight;

                    PlaceMeasured(ctx, ctx.PickOne(spec.bollardPrefabs), p, rot, bollards, 1f);
                }
            }

            Debug.Log("[MapGen] " + spec.name + ": " + Mathf.RoundToInt(length) + " m de cais.");
        }

        // ==================================================================
        // Medição de prefab
        // ==================================================================

        private static readonly Dictionary<string, Bounds> SizeCache = new Dictionary<string, Bounds>();

        /// <summary>Limpa o cache de medidas. Chamado entre mapas.</summary>
        public static void ClearCache() { SizeCache.Clear(); }

        /// <summary>
        /// Caixa do prefab no espaço LOCAL dele, medida direto no asset (sem
        /// instanciar). Os pivôs do Synty são inconsistentes — uns no canto da célula,
        /// uns no centro, uns abaixo da base — então encostar peça em peça só funciona
        /// medindo; chutar tamanho é o que abre fenda e sobreposição.
        /// </summary>
        public static Bounds Measure(string prefabPath)
        {
            Bounds cached;
            if (SizeCache.TryGetValue(prefabPath, out cached)) return cached;

            Bounds b = new Bounds(Vector3.zero, Vector3.zero);
            GameObject asset = MapAssets.Prefab(prefabPath);

            if (asset != null)
            {
                MeshFilter[] filters = asset.GetComponentsInChildren<MeshFilter>(true);
                bool first = true;

                for (int i = 0; i < filters.Length; i++)
                {
                    if (filters[i].sharedMesh == null) continue;

                    Renderer r = filters[i].GetComponent<Renderer>();
                    if (r == null || !r.enabled) continue;

                    Bounds local = filters[i].sharedMesh.bounds;

                    // A raiz do asset não tem pai, então localToWorldMatrix já é o
                    // espaço do prefab — o mesmo que sai ao instanciar na identidade,
                    // escala autorada da raiz incluída.
                    Matrix4x4 m = filters[i].transform.localToWorldMatrix;

                    for (int c = 0; c < 8; c++)
                    {
                        Vector3 corner = new Vector3(
                            (c & 1) == 0 ? local.min.x : local.max.x,
                            (c & 2) == 0 ? local.min.y : local.max.y,
                            (c & 4) == 0 ? local.min.z : local.max.z);

                        Vector3 p = m.MultiplyPoint3x4(corner);
                        if (first) { b = new Bounds(p, Vector3.zero); first = false; }
                        else b.Encapsulate(p);
                    }
                }
            }

            SizeCache[prefabPath] = b;
            return b;
        }

        /// <summary>
        /// Quanto a peça ocupa ao longo da fileira e de través, e o giro extra para
        /// ficar assim. Com rotação <c>LookRotation(dir)</c> o +Z local aponta ao longo
        /// da fileira, então girar 90° troca os dois eixos.
        /// </summary>
        private static void Axes(string prefabPath, bool longAxisAlongRow,
                                 out float along, out float across, out float extraYaw)
        {
            Bounds b = Measure(prefabPath);
            float sx = b.size.x;
            float sz = b.size.z;

            bool swap = longAxisAlongRow ? sx > sz : sx < sz;

            if (swap) { along = sx; across = sz; extraYaw = 90f; }
            else { along = sz; across = sx; extraYaw = 0f; }
        }

        /// <summary>
        /// Instancia centrado em XZ e apoiado em Y no ponto pedido, qualquer que seja o
        /// pivô do prefab. A medição é feita DEPOIS de girar e escalar, porque é a caixa
        /// girada que tem que encostar na vizinha.
        /// </summary>
        public static GameObject PlaceMeasured(MapBuildContext ctx, string prefabPath,
                                               Vector3 groundCenter, Quaternion rotation,
                                               Transform parent, float scale)
        {
            GameObject go = ctx.Place(prefabPath, groundCenter, rotation, parent, scale, null);
            if (go == null) return null;

            Bounds b = WorldBounds(go);
            if (b.size == Vector3.zero) return go;

            Vector3 anchor = new Vector3(b.center.x, b.min.y, b.center.z);
            go.transform.position += groundCenter - anchor;
            go.isStatic = true;
            return go;
        }

        private static Bounds WorldBounds(GameObject go)
        {
            Renderer[] rends = go.GetComponentsInChildren<Renderer>();
            if (rends.Length == 0) return new Bounds(Vector3.zero, Vector3.zero);

            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            return b;
        }

        private static void StripColliders(GameObject go)
        {
            Collider[] cols = go.GetComponentsInChildren<Collider>();
            for (int i = 0; i < cols.Length; i++) Object.DestroyImmediate(cols[i]);
        }

        private static Transform NewChild(Transform parent, string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }
    }
}
