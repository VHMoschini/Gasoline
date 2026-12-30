using System.Collections.Generic;
using UnityEngine;
using Gasoline.Core;

namespace Gasoline.Proposals
{
    /// <summary>
    /// Gravidade baixa de um mapa (Lua). Vive na cena: muda só os carros que estão nela e nada global
    /// (nem Physics.gravity, nem o prefab), então as outras fases não percebem.
    /// </summary>
    public class WorldGravity : MonoBehaviour
    {
        private static WorldGravity _here;
        [Tooltip("Gravidade do CarPhysics no ar neste mapa (o normal dos carros é 5 a 7).")]
        public float carGravity = 3.3f;
        [Tooltip("Pulo neste mapa: altura e tempo no ar em relação ao normal.")]
        public float jumpHeight = 1.55f, jumpTime = 1.6f;

        private readonly HashSet<RaceParticipant> _done = new HashSet<RaceParticipant>();

        public static float JumpHeight { get { return _here != null ? _here.jumpHeight : 1f; } }
        public static float JumpTime { get { return _here != null ? _here.jumpTime : 1f; } }

        private void OnEnable() { _here = this; }
        private void OnDisable() { if (_here == this) _here = null; }

        private void FixedUpdate()
        {
            RaceDirector d = RaceDirector.Instance;
            if (d == null) return;
            for (int i = 0; i < d.Participants.Count; i++)
            {
                RaceParticipant p = d.Participants[i];
                if (p == null || p.car == null || p.car.gravity < 0.01f || !_done.Add(p)) continue;
                p.car.gravity = carGravity;
            }
        }
    }
}
