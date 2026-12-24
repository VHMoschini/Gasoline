using System.Collections.Generic;
using UnityEngine;

namespace Gasoline.FX
{
    /// <summary>
    /// Pool de efeitos de partícula pré-instanciados (sem Instantiate em jogo).
    /// Um anel por prefab, criado na primeira chamada ou por Prewarm no início da
    /// cena. Spawn reaproveita a instância mais antiga (round-robin).
    /// </summary>
    public static class FXPool
    {
        private class Ring
        {
            public ParticleSystem[] items;
            public int next;
        }

        private static readonly Dictionary<GameObject, Ring> Rings = new Dictionary<GameObject, Ring>();
        private static Transform _root;

        public static void Prewarm(GameObject prefab, int count)
        {
            GetRing(prefab, count);
        }

        /// <summary>Toca o efeito em pos/rot. maxParticles &lt;= 0 mantém o do prefab.</summary>
        public static ParticleSystem Spawn(GameObject prefab, Vector3 pos, Quaternion rot, int count = 4, int maxParticles = 0)
        {
            if (prefab == null) return null;
            Ring ring = GetRing(prefab, count);
            if (ring == null) return null;

            ParticleSystem ps = ring.items[ring.next];
            ring.next = (ring.next + 1) % ring.items.Length;
            if (ps == null) return null;

            Transform t = ps.transform;
            t.SetPositionAndRotation(pos, rot);
            if (maxParticles > 0)
            {
                ParticleSystem.MainModule main = ps.main;
                main.maxParticles = maxParticles;
            }
            ps.Clear(true);
            ps.Play(true);
            return ps;
        }

        private static Ring GetRing(GameObject prefab, int count)
        {
            if (_root == null)
            {
                // cena nova: as instâncias antigas morreram com a cena anterior
                Rings.Clear();
                GameObject go = new GameObject("[FXPool]");
                _root = go.transform;
            }

            Ring ring;
            if (Rings.TryGetValue(prefab, out ring)) return ring;

            ring = new Ring();
            ring.items = new ParticleSystem[Mathf.Max(1, count)];
            for (int i = 0; i < ring.items.Length; i++)
            {
                GameObject inst = Object.Instantiate(prefab, _root);
                inst.name = prefab.name + "_" + i;
                ParticleSystem ps = inst.GetComponent<ParticleSystem>();
                if (ps == null) ps = inst.GetComponentInChildren<ParticleSystem>();
                if (ps != null)
                {
                    ParticleSystem.MainModule main = ps.main;
                    main.playOnAwake = false;
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
                ring.items[i] = ps;
            }
            Rings[prefab] = ring;
            return ring;
        }
    }
}
