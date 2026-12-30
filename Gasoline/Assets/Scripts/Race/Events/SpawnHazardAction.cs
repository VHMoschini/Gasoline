using System.Collections;
using UnityEngine;
using Gasoline.Core;

namespace Gasoline.Events
{
    /// <summary>
    /// Despeja obstáculos na pista: contêineres caindo do guindaste, barris,
    /// escombros. Cada um vira um corpo rígido que atrapalha de verdade.
    /// </summary>
    public class SpawnHazardAction : TrackAction
    {
        [Header("O que cai")]
        public GameObject[] hazardPrefabs = new GameObject[0];

        [Header("De onde cai")]
        public Transform[] spawnPoints = new Transform[0];

        [Tooltip("Dispersão aleatória horizontal em volta de cada ponto.")]
        public float scatterRadius = 3f;

        [Tooltip("Altura extra acima do ponto.")]
        public float spawnHeight = 18f;

        [Header("Quantidade e ritmo")]
        [Min(1)] public int count = 5;
        [Tooltip("Segundos entre cada queda.")]
        public float interval = 0.45f;

        [Header("Física")]
        [Min(1f)] public float mass = 300f;
        public float downwardImpulse = 300f;
        public bool addRigidbodyIfMissing = true;
        [Tooltip("Entulho leve: voa quando um carro bate, em vez de parar o carro.")] public bool loose = false;

        [Header("Apresentação")]
        public float shakePerImpact = 0.5f;
        public float despawnAfter = 0f;

        protected override void Execute()
        {
            if (hazardPrefabs.Length == 0 || spawnPoints.Length == 0)
            {
                Debug.LogWarning("[SpawnHazardAction] Configure prefabs e pontos de spawn.");
                return;
            }

            StartCoroutine(Drop());
        }

        private IEnumerator Drop()
        {
            for (int i = 0; i < count; i++)
            {
                GameObject prefab = hazardPrefabs[Random.Range(0, hazardPrefabs.Length)];
                Transform point = spawnPoints[i % spawnPoints.Length];
                if (prefab == null || point == null) continue;

                Vector2 offset = Random.insideUnitCircle * scatterRadius;
                Vector3 pos = point.position + new Vector3(offset.x, spawnHeight, offset.y);

                GameObject instance = Instantiate(prefab, pos, Random.rotation);

                if (instance.GetComponent<Collider>() == null)
                {
                    MeshFilter mf = instance.GetComponentInChildren<MeshFilter>();
                    BoxCollider box = instance.AddComponent<BoxCollider>();
                    if (mf != null && mf.sharedMesh != null)
                    {
                        box.center = mf.sharedMesh.bounds.center;
                        box.size = mf.sharedMesh.bounds.size;
                    }
                }

                Rigidbody rb = instance.GetComponent<Rigidbody>();
                if (rb == null && addRigidbodyIfMissing) rb = instance.AddComponent<Rigidbody>();

                // Rigidbody dinâmico não aceita MeshCollider côncavo (o Unity loga erro e
                // ignora o collider). Os prefabs de contêiner do pack vêm com malha côncava.
                if (rb != null)
                {
                    MeshCollider[] meshColliders = instance.GetComponentsInChildren<MeshCollider>();
                    for (int m = 0; m < meshColliders.Length; m++) meshColliders[m].convex = true;
                }
                if (rb != null)
                {
                    rb.mass = mass;
                    rb.AddForce(Vector3.down * downwardImpulse, ForceMode.Impulse);
                    rb.AddTorque(Random.insideUnitSphere * 50f, ForceMode.Impulse);
                }

                if (loose && rb != null) instance.AddComponent<LooseDebris>();

                if (shakePerImpact > 0f)
                    RaceSignals.RaiseCameraShake(shakePerImpact, 0.4f);

                if (despawnAfter > 0f) Destroy(instance, despawnAfter);

                yield return new WaitForSeconds(interval);
            }
        }
    }
}
