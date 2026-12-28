using System.Collections.Generic;
using UnityEngine;
using Gasoline.AI;
using Gasoline.Core;
using Gasoline.Track;

namespace Gasoline.Proposals
{
    /// <summary>
    /// Entrada de uma rota alternativa: sorteia quais bots entram por ela. O jogador escolhe no volante.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class RouteChooser : MonoBehaviour
    {
        public TrackDefinition track;
        public string routeId;
        [Range(0f, 1f)] public float botChance = 0.35f;

        private readonly Dictionary<RaceParticipant, float> _last = new Dictionary<RaceParticipant, float>();

        private void Awake() { GetComponent<BoxCollider>().isTrigger = true; }

        private void OnTriggerEnter(Collider other)
        {
            RaceParticipant p = other.GetComponentInParent<RaceParticipant>();
            float last;
            if (p == null || track == null || (_last.TryGetValue(p, out last) && Time.time - last < 5f)) return;
            _last[p] = Time.time;
            AIDriver ai = p.GetComponent<AIDriver>();
            if (ai == null || !ai.enabled || ai.IsCommitted || Random.value > botChance) return;

            TrackBranch branch = track.branches.Find(b => b.routeId == routeId);
            if (branch == null || branch.isOpen || branch.exitNode <= branch.entryNode) return;
            List<TrackNode> path = new List<TrackNode>(track.nodes.Count + branch.nodes.Length);
            for (int i = 0; i < branch.entryNode; i++) path.Add(track.nodes[i]);
            path.AddRange(branch.nodes);
            int end = path.Count + 1;
            for (int i = branch.exitNode; i < track.nodes.Count; i++) path.Add(track.nodes[i]);
            ai.CommitToPath(path, end);
        }
    }
}
