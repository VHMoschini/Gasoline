using System.Collections.Generic;
using UnityEngine;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Construção de cidade a partir do kit modular Synty.
    ///
    /// O ponto principal: as peças de prédio do PolygonCity são um kit de grade de
    /// 5 m (térreo de 3 m + blocos de 9 m + telhado), com a FACHADA no +Z local e o
    /// pivô no canto da célula. Espalhá-las soltas ao longo da pista dá caixas de 3 m
    /// perdidas num plano vazio. Montadas como este arquivo monta — fileiras retas,
    /// empilhadas, alinhadas a eixos — viram quarteirão.
    ///
    /// Duas camadas:
    ///   1. MURO DE RUA: fileira contínua colada na pista, que é o que o piloto vê.
    ///      Segue o traçado em trechos retos, cada trecho com uma rotação só.
    ///   2. QUARTEIRÕES: grade alinhada aos eixos do mundo atrás do muro, com torres
    ///      prontas, praças e estacionamentos. Dá profundidade e silhueta.
    /// </summary>
    public static class CityKit
    {
        // Altura das peças do kit (medidas nos prefabs do PolygonCity).
        private const float CellSize = 5f;
        private const float GroundFloorHeight = 3f;
        private const float StackHeight = 9f;
        private const float PivotLift = 0.5f;   // a origem da peça fica 0,5 m abaixo da base

        // ------------------------------------------------------------------
        // Famílias de prédio modular
        // ------------------------------------------------------------------

        private class Family
        {
            public string[] ground;
            public string[] stack;
            public string[] roof;
        }

        private static readonly Family Apartments = new Family
        {
            ground = new string[]
            {
                "Buildings/SM_Bld_Apartment_01", "Buildings/SM_Bld_Apartment_02",
                "Buildings/SM_Bld_Apartment_03", "Buildings/SM_Bld_Apartment_Door_01",
                "Buildings/SM_Bld_Apartment_Door_02"
            },
            stack = new string[]
            {
                "Buildings/SM_Bld_Apartment_Stack_01", "Buildings/SM_Bld_Apartment_Stack_02",
                "Buildings/SM_Bld_Apartment_Stack_03"
            },
            roof = new string[]
            {
                "Buildings/SM_Bld_Apartment_Roof_01", "Buildings/SM_Bld_Apartment_Roof_02",
                "Buildings/SM_Bld_Apartment_Roof_03"
            }
        };

        private static readonly Family Shops = new Family
        {
            ground = new string[]
            {
                "Buildings/SM_Bld_Shop_01", "Buildings/SM_Bld_Shop_02", "Buildings/SM_Bld_Shop_04",
                "Buildings/SM_Bld_Shop_05", "Buildings/SM_Bld_Shop_06"
            },
            stack = Apartments.stack,
            roof = Apartments.roof
        };

        /// <summary>
        /// Prédios inteiros, usados nos quarteirões (não precisam de empilhamento).
        /// Os OfficeRound_02/04 ficam de fora: são pódios abertos de um lado, feitos
        /// para receber andares por cima, e sozinhos leem como meia-cana vista de cima.
        /// </summary>
        private static readonly string[] MidRise = new string[]
        {
            "Buildings/SM_Bld_OfficeOld_Small_01", "Buildings/SM_Bld_OfficeOld_Small_02",
            "Buildings/SM_Bld_OfficeSquare_02", "Buildings/SM_Bld_OfficeSquare_04",
            "Buildings/SM_Bld_Station_01", "Buildings/SM_Bld_Station_02",
            "Buildings/SM_Bld_CityHall_01"
        };

        /// <summary>Prédios inteiros que ficam bem colados na rua, de frente para a pista.</summary>
        private static readonly string[] StreetLandmarks = new string[]
        {
            "Buildings/SM_Bld_OfficeOld_Small_01", "Buildings/SM_Bld_OfficeOld_Small_02",
            "Buildings/SM_Bld_OfficeSquare_02", "Buildings/SM_Bld_OfficeSquare_04",
            "Buildings/SM_Bld_Station_01", "Buildings/SM_Bld_Station_02"
        };

        private static readonly string[] HighRise = new string[]
        {
            "Buildings/SM_Bld_OfficeSquare_01", "Buildings/SM_Bld_OfficeSquare_03",
            "Buildings/SM_Bld_OfficeOld_Large_01", "Buildings/SM_Bld_OfficeOld_Large_02",
            "Buildings/SM_Bld_OfficeRound_01", "Buildings/SM_Bld_OfficeRound_03",
            "Buildings/SM_Bld_OfficeOctagon_01"
        };

        // ==================================================================
        // 1. MURO DE RUA
        // ==================================================================

        public static void BuildStreetWall(MapBuildContext ctx, StreetWallSpec spec)
        {
            Transform parent = NewChild(ctx.decorRoot, spec.name);
            List<int[]> runs = TrackRuns.Split(ctx, spec.maxTurnPerRun,
                                               delegate(int node) { return IsBuildable(ctx, spec, node); });

            int placed = 0;

            for (int r = 0; r < runs.Count; r++)
            {
                for (int s = 0; s < 2; s++)
                {
                    bool isLeft = s == 0;
                    if (isLeft && !spec.leftSide) continue;
                    if (!isLeft && !spec.rightSide) continue;

                    placed += BuildRun(ctx, spec, parent, runs[r], isLeft);
                }
            }

            Debug.Log("[MapGen] " + spec.name + ": " + runs.Count + " trechos, " + placed + " peças.");
        }

        private static bool IsBuildable(MapBuildContext ctx, StreetWallSpec spec, int node)
        {
            // nada ao lado de trecho elevado (viaduto): o prédio ficaria no ar
            if (ctx.NodePos(node).y - ctx.blueprint.groundY > spec.maxHeightAboveGround) return false;

            if (spec.skipRanges != null)
                for (int i = 0; i < spec.skipRanges.Count; i++)
                    if (TrackRuns.InRange(ctx, node, spec.skipRanges[i])) return false;

            return true;
        }

        private static int BuildRun(MapBuildContext ctx, StreetWallSpec spec,
                                    Transform parent, int[] run, bool isLeft)
        {
            float sign = isLeft ? -1f : 1f;
            float lateral = ctx.HalfWidth + ctx.blueprint.shoulderWidth
                          + spec.sidewalkWidth + spec.setback;

            Vector3 pa = ctx.SidePoint(run[0], lateral * sign);
            Vector3 pb = ctx.SidePoint(run[1], lateral * sign);

            Vector3 chord = pb - pa;
            chord.y = 0f;
            float length = chord.magnitude;
            if (length < CellSize * spec.minModules) return 0;

            Vector3 dir = chord / length;
            Vector3 away = Vector3.Cross(Vector3.up, dir) * sign;

            // Numa curva, a corda entre as pontas passa por dentro do arco e os
            // prédios invadiriam a pista. Empurra a fileira inteira para fora até o
            // nó mais crítico ficar do lado de fora.
            float minOffset = 0f;
            for (int i = run[0]; i <= run[1]; i++)
            {
                float d = Vector3.Dot(ctx.SidePoint(i, lateral * sign) - pa, away);
                if (d < minOffset) minOffset = d;
            }
            if (minOffset < 0f) pa -= away * minOffset;

            Vector3 facing = -away;                      // fachada olha para a pista
            Quaternion rot = Quaternion.LookRotation(facing, Vector3.up);

            // A peça ocupa, em local, x e z negativos a partir do pivô. Convertido
            // para o mundo isso é "para trás ao longo da fileira" na direita e "para
            // frente" na esquerda — daí o pivô do módulo m variar com o lado.
            int modules = Mathf.FloorToInt(length / CellSize);
            float slabTop = ctx.blueprint.groundY + spec.slabHeight;

            int placed = 0;
            int k = 0;

            while (k < modules)
            {
                int count = Mathf.Min(ctx.RangeInt(spec.minModules, spec.maxModules + 1), modules - k);
                if (count < spec.minModules) break;

                // o centro do trecho de fachada que este prédio vai ocupar
                Vector3 slotStart = pa + dir * (CellSize * k);
                Vector3 slotCenter = slotStart + dir * (CellSize * count * 0.5f);

                if (ctx.MinDistanceToRoads(slotCenter - facing * (CellSize * 0.5f)) < spec.roadClearance)
                {
                    k += count;
                    continue;
                }

                if (count >= 3 && ctx.Chance(spec.landmarkChance))
                {
                    if (PlaceFacade(ctx, MapBuilder.City(ctx.PickOne(StreetLandmarks)),
                                    slotCenter, facing, parent, slabTop, CellSize * count) != null)
                        placed++;
                }
                else
                {
                    Family family = ctx.Chance(spec.shopChance) ? Shops : Apartments;
                    int stacks = ctx.RangeInt(spec.minStacks, spec.maxStacks + 1);

                    for (int m = 0; m < count; m++)
                    {
                        Vector3 pivot = pa + dir * (CellSize * (k + m + (isLeft ? 0 : 1)));
                        placed += PlaceTower(ctx, parent, family, pivot, rot, slabTop, stacks);
                    }
                }

                k += count;

                // rua transversal de vez em quando
                if (ctx.Chance(spec.gapChance)) k += ctx.RangeInt(1, 3);
            }

            return placed;
        }

        private static int PlaceTower(MapBuildContext ctx, Transform parent, Family family,
                                      Vector3 pivot, Quaternion rot, float slabTop, int stacks)
        {
            int placed = 0;

            Vector3 basePos = new Vector3(pivot.x, slabTop + PivotLift, pivot.z);
            if (ctx.Place(MapBuilder.City(ctx.PickOne(family.ground)), basePos, rot, parent, 1f, null) != null)
                placed++;

            for (int i = 0; i < stacks; i++)
            {
                Vector3 p = new Vector3(pivot.x, slabTop + GroundFloorHeight + PivotLift + StackHeight * i, pivot.z);
                if (ctx.Place(MapBuilder.City(ctx.PickOne(family.stack)), p, rot, parent, 1f, null) != null)
                    placed++;
            }

            Vector3 roofPos = new Vector3(pivot.x, slabTop + GroundFloorHeight + StackHeight * stacks, pivot.z);
            if (ctx.Place(MapBuilder.City(ctx.PickOne(family.roof)), roofPos, rot, parent, 1f, null) != null)
                placed++;

            return placed;
        }

        /// <summary>
        /// Encosta um prédio inteiro na linha de fachada, de frente para a pista.
        ///
        /// Centrar o prédio no ponto da fachada jogaria metade dele na rua, porque
        /// cada prefab tem profundidade diferente. Aqui a peça é medida sem rotação
        /// (a fachada do kit é o +Z local), e só depois girada e encaixada: a frente
        /// encosta na linha, a base apoia na laje, e sobra o que tiver que sobrar
        /// para trás.
        /// </summary>
        private static GameObject PlaceFacade(MapBuildContext ctx, string prefabPath,
                                              Vector3 facadeCenter, Vector3 facing,
                                              Transform parent, float slabTop, float maxWidth)
        {
            GameObject go = ctx.Place(prefabPath, Vector3.zero, Quaternion.identity, parent, 1f, null);
            if (go == null) return null;

            Renderer[] rends = go.GetComponentsInChildren<Renderer>();
            if (rends.Length == 0) { Object.DestroyImmediate(go); return null; }

            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);

            if (b.size.x > maxWidth)
            {
                Object.DestroyImmediate(go);
                return null;
            }

            Quaternion rot = Quaternion.LookRotation(facing, Vector3.up);
            Vector3 target = new Vector3(facadeCenter.x, slabTop, facadeCenter.z);

            go.transform.rotation = rot;
            go.transform.position = target
                                  + rot * new Vector3(-b.center.x, 0f, -b.max.z)
                                  + Vector3.down * b.min.y;
            go.isStatic = true;
            return go;
        }

        // ==================================================================
        // 2. QUARTEIRÕES
        // ==================================================================

        public static void BuildDistrict(MapBuildContext ctx, CityDistrictSpec spec)
        {
            Transform parent = NewChild(ctx.decorRoot, spec.name);
            Transform blocksRoot = NewChild(parent, "Blocks");

            float pitch = spec.blockSize + spec.streetWidth;
            Vector2 min = spec.center - spec.size * 0.5f;   // .x = X do mundo, .y = Z do mundo

            int cols = Mathf.Max(1, Mathf.FloorToInt(spec.size.x / pitch));
            int rows = Mathf.Max(1, Mathf.FloorToInt(spec.size.y / pitch));

            List<Bounds> slabs = new List<Bounds>();
            int blocks = 0;

            for (int cx = 0; cx < cols; cx++)
            {
                for (int cz = 0; cz < rows; cz++)
                {
                    float x0 = min.x + cx * pitch + spec.streetWidth * 0.5f;
                    float z0 = min.y + cz * pitch + spec.streetWidth * 0.5f;

                    Bounds rect = new Bounds(
                        new Vector3(x0 + spec.blockSize * 0.5f, 0f, z0 + spec.blockSize * 0.5f),
                        new Vector3(spec.blockSize, 0f, spec.blockSize));

                    float distance = TrackRuns.RectDistanceToRoads(ctx, rect);
                    if (distance < spec.roadClearance) continue;

                    slabs.Add(new Bounds(
                        new Vector3(rect.center.x, ctx.blueprint.groundY + spec.slabHeight * 0.5f, rect.center.z),
                        new Vector3(spec.blockSize, spec.slabHeight, spec.blockSize)));

                    FillBlock(ctx, spec, blocksRoot, rect, distance);
                    blocks++;
                }
            }

            if (slabs.Count > 0)
            {
                Mesh mesh = MeshKit.BuildSlabField(slabs);
                mesh = MapAssets.SaveMesh(mesh, ctx.blueprint.trackId, spec.name + "_Slabs");

                GameObject go = new GameObject("BlockSlabs");
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial =
                    RoadArt.SidewalkMaterial(ctx.blueprint.trackId + "_Block", spec.slabColor);
                go.isStatic = true;
            }

            Debug.Log("[MapGen] " + spec.name + ": " + blocks + " quarteirões.");
        }

        private static void FillBlock(MapBuildContext ctx, CityDistrictSpec spec,
                                      Transform parent, Bounds rect, float distanceToTrack)
        {
            float slabTop = ctx.blueprint.groundY + spec.slabHeight;

            // praça: quebra a monotonia e abre vista para as torres do fundo
            if (ctx.Chance(spec.parkChance))
            {
                BuildPark(ctx, spec, parent, rect, slabTop);
                return;
            }

            // Quanto mais longe da pista, mais alto: a cidade cresce para o fundo e
            // fecha o horizonte sem tapar a pista. Ao longe também fica mais vazia,
            // para as torres aparecerem soltas em silhueta em vez de virarem um muro.
            bool tall = distanceToTrack > spec.highRiseDistance;
            string[] pool = tall ? HighRise : MidRise;
            float skip = tall ? spec.emptyLotChance + 0.2f : spec.emptyLotChance;

            int div = Mathf.Max(1, tall ? spec.farDivisions : spec.nearDivisions);
            float cell = spec.blockSize / div;

            for (int ix = 0; ix < div; ix++)
            {
                for (int iz = 0; iz < div; iz++)
                {
                    if (ctx.Chance(skip)) continue;

                    Vector3 spot = new Vector3(
                        rect.min.x + cell * (ix + 0.5f),
                        slabTop,
                        rect.min.z + cell * (iz + 0.5f));

                    // fachada vira para a borda mais próxima do quarteirão
                    float yaw = NearestEdgeYaw(rect, spot);
                    PlaceCentered(ctx, MapBuilder.City(ctx.PickOne(pool)), spot,
                                  Quaternion.Euler(0f, yaw, 0f), parent, cell * 1.05f);
                }
            }
        }

        private static void BuildPark(MapBuildContext ctx, CityDistrictSpec spec,
                                      Transform parent, Bounds rect, float slabTop)
        {
            string[] trees = new string[]
            {
                "Environments/SM_Env_Tree_01", "Environments/SM_Env_Tree_02",
                "Environments/SM_Env_Tree_03"
            };

            int count = Mathf.RoundToInt(spec.blockSize * spec.blockSize / 160f);
            for (int i = 0; i < count; i++)
            {
                Vector3 p = new Vector3(
                    ctx.Range(rect.min.x + 3f, rect.max.x - 3f),
                    slabTop,
                    ctx.Range(rect.min.z + 3f, rect.max.z - 3f));

                ctx.Place(MapBuilder.City(ctx.PickOne(trees)), p,
                          Quaternion.Euler(0f, ctx.Range(0f, 360f), 0f), parent,
                          ctx.Range(1.1f, 1.9f), null);
            }

            string[] furniture = new string[]
            {
                "Props/SM_Prop_ParkBench_01", "Props/SM_Prop_Trashbin_01",
                "Props/SM_Prop_PicnicTable_01", "Props/SM_Prop_Planter_01"
            };

            for (int i = 0; i < 4; i++)
            {
                Vector3 p = new Vector3(
                    ctx.Range(rect.min.x + 4f, rect.max.x - 4f),
                    slabTop,
                    ctx.Range(rect.min.z + 4f, rect.max.z - 4f));

                ctx.Place(MapBuilder.City(ctx.PickOne(furniture)), p,
                          Quaternion.Euler(0f, ctx.Range(0f, 360f), 0f), parent, 1f, null);
            }
        }

        /// <summary>Ângulo para o prédio dar a frente para a borda mais próxima do quarteirão.</summary>
        private static float NearestEdgeYaw(Bounds rect, Vector3 p)
        {
            float toMinX = p.x - rect.min.x;
            float toMaxX = rect.max.x - p.x;
            float toMinZ = p.z - rect.min.z;
            float toMaxZ = rect.max.z - p.z;

            float best = toMinX;
            float yaw = 270f;                                  // fachada para -X
            if (toMaxX < best) { best = toMaxX; yaw = 90f; }   // +X
            if (toMinZ < best) { best = toMinZ; yaw = 180f; }  // -Z
            if (toMaxZ < best) { yaw = 0f; }                   // +Z

            return yaw;
        }

        // ==================================================================
        // 3. HORIZONTE
        // ==================================================================

        public static void BuildSkyline(MapBuildContext ctx, SkylineSpec spec)
        {
            Transform parent = NewChild(ctx.decorRoot, "Skyline");

            GameObject ring = ctx.Place(MapBuilder.City("Environments/Custom/SM_Env_Skyline_01"),
                                        new Vector3(spec.center.x, ctx.blueprint.groundY, spec.center.y),
                                        Quaternion.identity, parent, 1f, "SkylineRing");

            if (ring != null)
                ring.transform.localScale = new Vector3(spec.scale, spec.heightScale, spec.scale);

            if (spec.clouds)
            {
                GameObject clouds = ctx.Place(MapBuilder.Racer("Generic/SM_Generic_CloudRing_02"),
                                              new Vector3(spec.center.x, spec.cloudHeight, spec.center.y),
                                              Quaternion.identity, parent, 1f, "CloudRing");
                if (clouds != null) StripColliders(clouds);
            }

            if (ring != null) StripColliders(ring);
        }

        private static void StripColliders(GameObject go)
        {
            Collider[] cols = go.GetComponentsInChildren<Collider>();
            for (int i = 0; i < cols.Length; i++) Object.DestroyImmediate(cols[i]);
        }

        // ==================================================================
        // Utilitários
        // ==================================================================

        /// <summary>
        /// Instancia medindo o prefab: o resultado fica centrado em XZ e apoiado em Y,
        /// independente de onde o pivô do Synty esteja (uns têm pivô no canto, outros
        /// no centro). Devolve null se não couber em maxFootprint.
        /// </summary>
        public static GameObject PlaceCentered(MapBuildContext ctx, string prefabPath,
                                               Vector3 groundCenter, Quaternion rotation,
                                               Transform parent, float maxFootprint)
        {
            GameObject go = ctx.Place(prefabPath, groundCenter, rotation, parent, 1f, null);
            if (go == null) return null;

            Renderer[] rends = go.GetComponentsInChildren<Renderer>();
            if (rends.Length == 0) return go;

            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);

            if (maxFootprint > 0f && (b.size.x > maxFootprint || b.size.z > maxFootprint))
            {
                Object.DestroyImmediate(go);
                return null;
            }

            Vector3 anchor = new Vector3(b.center.x, b.min.y, b.center.z);
            go.transform.position += groundCenter - anchor;
            go.isStatic = true;
            return go;
        }

        private static Transform NewChild(Transform parent, string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }
    }
}
