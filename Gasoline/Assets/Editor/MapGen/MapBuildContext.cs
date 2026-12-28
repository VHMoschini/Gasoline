using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Gasoline.Core;
using Gasoline.Events;
using Gasoline.MapFlow;
using Gasoline.Track;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Estado vivo de uma geração de mapa, com os atalhos que os blueprints usam
    /// para posicionar coisas e montar eventos. Todo blueprint recebe isso.
    /// </summary>
    public class MapBuildContext
    {
        public MapBlueprint blueprint;

        // Hierarquia da cena
        public Transform root;
        public Transform trackRoot;
        public Transform chunksRoot;
        public Transform decorRoot;
        public Transform eventsRoot;
        public Transform systemsRoot;
        public Transform gridRoot;

        // Componentes principais
        public TrackDefinition track;
        public MapStateMachine mapStates;
        public RaceDirector director;
        public Light sun;
        public Camera mainCamera;

        // Traçado amostrado
        public List<Vector3> points = new List<Vector3>();
        public List<Vector3> tangents = new List<Vector3>();

        // Pedaços destrutíveis, na ordem de blueprint.chunkedSegments
        public List<List<Transform>> chunkGroups = new List<List<Transform>>();

        // Materiais gerados
        public Material roadMaterial;
        public Material shoulderMaterial;
        public Material groundMaterial;
        public Material wallMaterial;
        public Material concreteMaterial;
        public Material sidewalkMaterial;

        /// <summary>
        /// Todo asfalto do mapa (traçado principal + desvios), em polilinhas.
        /// É contra isto que a cidade testa antes de construir: assim nenhum prédio
        /// nasce em cima da pista, inclusive das rotas que só abrem no meio da corrida.
        /// </summary>
        public List<List<Vector3>> roadPolylines = new List<List<Vector3>>();

        /// <summary>
        /// Faixa ocupada por cada desvio (polilinha + meia largura com acostamento).
        /// Usada para abrir a parede do traçado principal na junção, tirar a parede do
        /// desvio de cima do asfalto principal e limpar a decoração do caminho.
        /// </summary>
        public class Corridor
        {
            public List<Vector3> points;
            public float halfWidth;
        }

        public List<Corridor> detourCorridors = new List<Corridor>();

        public System.Random rng;

        public int NodeCount { get { return points.Count; } }

        /// <summary>Nó do traçado principal mais próximo de um ponto (plano XZ).</summary>
        public int NodeNear(Vector3 p)
        {
            int best = 0;
            float bestD = float.MaxValue;
            for (int i = 0; i < points.Count; i++)
            {
                float dx = points[i].x - p.x, dz = points[i].z - p.z;
                float d = dx * dx + dz * dz;
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        /// <summary>Distância XZ de um ponto a uma polilinha (segmentos).</summary>
        public static float DistanceToPolyline(List<Vector3> line, Vector3 p, out float lineY)
        {
            float best = float.MaxValue;
            lineY = 0f;
            Vector2 q = new Vector2(p.x, p.z);
            for (int i = 0; i < line.Count - 1; i++)
            {
                Vector2 a = new Vector2(line[i].x, line[i].z);
                Vector2 b = new Vector2(line[i + 1].x, line[i + 1].z);
                Vector2 ab = b - a;
                float t = ab.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector2.Dot(q - a, ab) / ab.sqrMagnitude) : 0f;
                float d = (a + ab * t - q).sqrMagnitude;
                if (d < best)
                {
                    best = d;
                    lineY = Mathf.Lerp(line[i].y, line[i + 1].y, t);
                }
            }
            return best == float.MaxValue ? 9999f : Mathf.Sqrt(best);
        }

        /// <summary>
        /// O ponto está em cima do asfalto de algum desvio? Considera a altura: o que
        /// está vários metros acima ou abaixo (viaduto cruzando) não conta.
        /// </summary>
        public bool InsideDetour(Vector3 p, float margin, float heightTolerance = 4f)
        {
            for (int i = 0; i < detourCorridors.Count; i++)
            {
                float y;
                float d = DistanceToPolyline(detourCorridors[i].points, p, out y);
                if (d < detourCorridors[i].halfWidth + margin && Mathf.Abs(p.y - y) < heightTolerance)
                    return true;
            }
            return false;
        }

        /// <summary>O ponto está numa abertura de parede pedida pelo blueprint?</summary>
        public bool InsideWallGap(Vector3 p)
        {
            for (int i = 0; i < blueprint.wallGaps.Count; i++)
                if (blueprint.wallGaps[i].Contains(p)) return true;
            return false;
        }

        /// <summary>O ponto está em cima do asfalto do traçado principal?</summary>
        public bool InsideMainRoad(Vector3 p, float margin, float heightTolerance = 4f)
        {
            if (points.Count < 2) return false;
            List<Vector3> loop = new List<Vector3>(points);
            if (!blueprint.pointToPoint) loop.Add(points[0]);
            float y;
            float d = DistanceToPolyline(loop, p, out y);
            return d < HalfWidth + blueprint.shoulderWidth + margin && Mathf.Abs(p.y - y) < heightTolerance;
        }

        /// <summary>Distância de um ponto ao asfalto mais próximo (plano XZ).</summary>
        public float MinDistanceToRoads(Vector3 p)
        {
            float best = float.MaxValue;

            for (int i = 0; i < roadPolylines.Count; i++)
            {
                List<Vector3> line = roadPolylines[i];
                for (int j = 0; j < line.Count; j++)
                {
                    float dx = line[j].x - p.x;
                    float dz = line[j].z - p.z;
                    float d = dx * dx + dz * dz;
                    if (d < best) best = d;
                }
            }

            return best == float.MaxValue ? 9999f : Mathf.Sqrt(best);
        }

        // ------------------------------------------------------------------
        // Consultas do traçado
        // ------------------------------------------------------------------

        public int NodeAt(float t)
        {
            if (points.Count == 0) return 0;
            int i = Mathf.RoundToInt(Mathf.Repeat(t, 1f) * points.Count);
            return ((i % points.Count) + points.Count) % points.Count;
        }

        public int Wrap(int i)
        {
            if (points.Count == 0) return 0;
            if (blueprint.pointToPoint) return Mathf.Clamp(i, 0, points.Count - 1);
            return ((i % points.Count) + points.Count) % points.Count;
        }

        /// <summary>Metros do primeiro nó até o nó i.</summary>
        public float MetersAt(int i)
        {
            float m = 0f;
            for (int k = 1; k <= Mathf.Min(i, points.Count - 1); k++) m += Vector3.Distance(points[k], points[k - 1]);
            return m;
        }

        public int NodeAtMeters(float meters)
        {
            float m = 0f;
            for (int k = 1; k < points.Count; k++)
            {
                m += Vector3.Distance(points[k], points[k - 1]);
                if (m >= meters) return k;
            }
            return points.Count - 1;
        }

        /// <summary>Nó da linha de largada (0 em circuito).</summary>
        public int StartNode { get { return blueprint.pointToPoint ? NodeAtMeters(blueprint.startMeters) : 0; } }
        /// <summary>Nó da linha de chegada.</summary>
        public int FinishNode { get { return blueprint.pointToPoint ? points.Count - 1 - NodeAtMeters(blueprint.finishMeters) : 0; } }

        public Vector3 NodePos(int i) { return points[Wrap(i)]; }
        public Vector3 NodeFwd(int i) { return tangents[Wrap(i)]; }
        public Vector3 NodeRight(int i) { return Vector3.Cross(Vector3.up, tangents[Wrap(i)]).normalized; }
        public Quaternion NodeRot(int i) { return Quaternion.LookRotation(NodeFwd(i), Vector3.up); }

        /// <summary>Posição ao lado da pista. lateral em metros (negativo = esquerda).</summary>
        public Vector3 SidePoint(int node, float lateral, float y = 0f)
        {
            return NodePos(node) + NodeRight(node) * lateral + Vector3.up * y;
        }

        public Vector3 SidePointT(float t, float lateral, float y = 0f)
        {
            return SidePoint(NodeAt(t), lateral, y);
        }

        public float HalfWidth { get { return blueprint.roadWidth * 0.5f; } }

        // ------------------------------------------------------------------
        // Instanciação
        // ------------------------------------------------------------------

        public GameObject Place(string prefabPath, Vector3 position, Quaternion rotation,
                                Transform parent, float scale = 1f, string name = null)
        {
            GameObject prefab = MapAssets.Prefab(prefabPath);
            if (prefab == null) return null;

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            if (instance == null) return null;

            instance.transform.SetParent(parent != null ? parent : decorRoot, true);
            instance.transform.SetPositionAndRotation(position, rotation);
            if (!Mathf.Approximately(scale, 1f))
                instance.transform.localScale = instance.transform.localScale * scale;
            if (!string.IsNullOrEmpty(name)) instance.name = name;

            return instance;
        }

        public GameObject PlaceEmpty(string name, Vector3 position, Quaternion rotation, Transform parent)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : root, true);
            go.transform.SetPositionAndRotation(position, rotation);
            return go;
        }

        /// <summary>Cria um componente de ação num objeto próprio dentro de EVENTS.</summary>
        public T NewAction<T>(string name) where T : TrackAction
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(eventsRoot, false);
            return go.AddComponent<T>();
        }

        public TrackEventTrigger NewTrigger(string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(eventsRoot, false);
            return go.AddComponent<TrackEventTrigger>();
        }

        /// <summary>
        /// Gatilho por distância no traçado (<see cref="TrackTriggerMode.OnTrackDistance"/>):
        /// dispara quando o LÍDER está a <paramref name="metersBefore"/> metros (ou
        /// <paramref name="secondsBefore"/> segundos pela velocidade atual, o que vier antes)
        /// do nó do traçado mais próximo de <paramref name="eventPoint"/>, na volta <paramref name="lap"/>.
        /// O objeto do gatilho fica em cima do ponto do evento (gizmo no Scene View).
        /// Ver Assets/Docs/EVENTOS_DE_PISTA.md.
        /// </summary>
        public TrackEventTrigger NewDistanceTrigger(string name, string eventId, int lap, Transform eventPoint,
                                                    float metersBefore, float secondsBefore)
        {
            TrackEventTrigger trigger = NewTrigger(name);
            trigger.eventId = eventId;
            trigger.hudMessage = "";
            trigger.mode = TrackTriggerMode.OnTrackDistance;
            trigger.target = TrackTriggerTarget.Leader;
            trigger.lap = lap;
            trigger.eventPoint = eventPoint;
            trigger.distanceBeforeEvent = metersBefore;
            trigger.secondsBeforeEvent = secondsBefore;
            trigger.oneShot = true;
            if (eventPoint != null) trigger.transform.position = eventPoint.position + Vector3.up * 4f;
            return trigger;
        }

        /// <summary>
        /// Ponto (vazio, em EVENTS) no traçado de um desvio, o mais perto de <paramref name="hazard"/>.
        /// Serve de "nó do evento" quando o líder já estará no desvio na hora do impacto:
        /// o gatilho mede a distância até o ponto em que o carro passa ao lado do perigo.
        /// Sem desvio, cai para o nó mais próximo do traçado principal.
        /// </summary>
        public Transform EventPointOnDetour(string name, int detourIndex, Vector3 hazard)
        {
            Vector3 best = points.Count > 0 ? NodePos(NodeNear(hazard)) : hazard;
            if (detourIndex >= 0 && detourIndex < detourCorridors.Count)
            {
                List<Vector3> pts = detourCorridors[detourIndex].points;
                float bestD = float.MaxValue;
                for (int i = 0; i < pts.Count; i++)
                {
                    Vector3 d = pts[i] - hazard; d.y = 0f;
                    if (d.sqrMagnitude < bestD) { bestD = d.sqrMagnitude; best = pts[i]; }
                }
            }
            return PlaceEmpty(name, best, Quaternion.identity, eventsRoot).transform;
        }

        /// <summary>Ponto (vazio, em EVENTS) em cima do nó <paramref name="node"/> do traçado principal.</summary>
        public Transform EventPointOnNode(string name, int node)
        {
            return PlaceEmpty(name, NodePos(node), NodeRot(node), eventsRoot).transform;
        }

        // ------------------------------------------------------------------
        // Pedaços destrutíveis
        // ------------------------------------------------------------------

        public Transform[] ChunkTransforms(int groupIndex)
        {
            if (groupIndex < 0 || groupIndex >= chunkGroups.Count) return new Transform[0];
            return chunkGroups[groupIndex].ToArray();
        }

        public Collider[] ChunkColliders(int groupIndex)
        {
            Transform[] chunks = ChunkTransforms(groupIndex);
            List<Collider> list = new List<Collider>(chunks.Length);
            for (int i = 0; i < chunks.Length; i++)
            {
                Collider c = chunks[i].GetComponent<Collider>();
                if (c != null) list.Add(c);
            }
            return list.ToArray();
        }

        // ------------------------------------------------------------------
        // Aleatório determinístico
        // ------------------------------------------------------------------

        public float Range(float min, float max)
        {
            return min + (float)rng.NextDouble() * (max - min);
        }

        public int RangeInt(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive) return minInclusive;
            return minInclusive + rng.Next(maxExclusive - minInclusive);
        }

        public bool Chance(float probability)
        {
            return rng.NextDouble() < probability;
        }

        public string PickOne(string[] options)
        {
            if (options == null || options.Length == 0) return null;
            return options[rng.Next(options.Length)];
        }
    }
}
