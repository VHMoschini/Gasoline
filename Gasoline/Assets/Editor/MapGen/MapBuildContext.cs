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

        public System.Random rng;

        public int NodeCount { get { return points.Count; } }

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
            return ((i % points.Count) + points.Count) % points.Count;
        }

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
