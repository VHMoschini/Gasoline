using System.Collections;
using UnityEngine;
using Gasoline.Core;
using Gasoline.Track;

namespace Gasoline.Events
{
    /// <summary>
    /// Destrói uma estrutura: solta os pedaços como corpos rígidos, mata o colisor
    /// original (o chão desaparece de verdade) e levanta poeira.
    /// É a ação que faz a ponte cair no meio da corrida.
    /// </summary>
    public class CollapseStructureAction : TrackAction
    {
        [Header("Pedaços que caem")]
        public Transform[] chunks = new Transform[0];
        [Min(1f)] public float chunkMass = 400f;
        [Min(0f)] public float explosionForce = 900f;
        [Min(0.1f)] public float explosionRadius = 30f;
        public float upwardsModifier = 0.4f;

        [Tooltip("Vazio = usa a posição deste objeto como epicentro.")]
        public Transform epicenter;

        [Header("O que sai do caminho")]
        [Tooltip("Colisores da pista que deixam de existir (o buraco aparece).")]
        public Collider[] removeColliders = new Collider[0];
        [Tooltip("Objetos escondidos no colapso (a malha intacta da ponte).")]
        public GameObject[] hideObjects = new GameObject[0];
        [Tooltip("Objetos revelados (escombros, estrutura torta, buraco).")]
        public GameObject[] revealObjects = new GameObject[0];

        [Header("Apresentação")]
        public ParticleSystem[] dust = new ParticleSystem[0];
        public AudioSource sound;
        public float cameraShakeStrength = 1.4f;
        public float cameraShakeDuration = 2.2f;

        [Header("Limpeza")]
        [Tooltip("Segundos até os escombros congelarem (economiza física).")]
        public float freezeChunksAfter = 6f;

        protected override void Execute()
        {
            Vector3 origin = epicenter != null ? epicenter.position : transform.position;

            for (int i = 0; i < removeColliders.Length; i++)
                if (removeColliders[i] != null) removeColliders[i].enabled = false;

            for (int i = 0; i < hideObjects.Length; i++)
                if (hideObjects[i] != null) hideObjects[i].SetActive(false);

            for (int i = 0; i < revealObjects.Length; i++)
                if (revealObjects[i] != null) revealObjects[i].SetActive(true);

            for (int i = 0; i < chunks.Length; i++)
            {
                Transform chunk = chunks[i];
                if (chunk == null) continue;

                chunk.gameObject.SetActive(true);

                if (chunk.GetComponent<Collider>() == null)
                {
                    MeshFilter mf = chunk.GetComponent<MeshFilter>();
                    if (mf != null)
                    {
                        BoxCollider box = chunk.gameObject.AddComponent<BoxCollider>();
                        box.center = mf.sharedMesh != null ? mf.sharedMesh.bounds.center : Vector3.zero;
                        box.size = mf.sharedMesh != null ? mf.sharedMesh.bounds.size : Vector3.one;
                    }
                }

                Rigidbody rb = chunk.GetComponent<Rigidbody>();
                if (rb == null) rb = chunk.gameObject.AddComponent<Rigidbody>();
                rb.mass = chunkMass;
                rb.linearDamping = 0.05f;
                rb.angularDamping = 0.2f;
                rb.AddExplosionForce(explosionForce, origin, explosionRadius, upwardsModifier);
                rb.AddTorque(Random.insideUnitSphere * explosionForce * 0.2f);
            }

            for (int i = 0; i < dust.Length; i++)
                if (dust[i] != null) dust[i].Play();

            if (sound != null) sound.Play();

            RaceSignals.RaiseCameraShake(cameraShakeStrength, cameraShakeDuration);

            if (freezeChunksAfter > 0f) StartCoroutine(FreezeLater());
        }

        private IEnumerator FreezeLater()
        {
            yield return new WaitForSeconds(freezeChunksAfter);
            for (int i = 0; i < chunks.Length; i++)
            {
                if (chunks[i] == null) continue;
                Rigidbody rb = chunks[i].GetComponent<Rigidbody>();
                if (rb != null) rb.isKinematic = true;
            }
        }
    }
}
