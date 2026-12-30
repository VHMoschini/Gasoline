using System.Collections.Generic;
using UnityEngine;
using Gasoline.Core;

namespace Gasoline.Proposals
{
    /// <summary>
    /// Encontrão de um elemento do cenário (capivara, limão, tentáculo, rebatedor) com um carro. É só um empurrão:
    /// nada disso tem colisor sólido, então não prende o carro nem atrapalha o reposicionamento ou os bots.
    /// </summary>
    public class SceneryHit
    {
        private readonly Dictionary<RaceParticipant, float> _free = new Dictionary<RaceParticipant, float>();
        /// <summary>Quantos encontrões já deu (para os testes).</summary>
        public int Count { get; private set; }

        public static IReadOnlyList<RaceParticipant> Cars
        {
            get { RaceDirector d = RaceDirector.Instance; return d != null && d.IsRacing ? d.Participants : None; }
        }
        private static readonly List<RaceParticipant> None = new List<RaceParticipant>();

        public bool Ready(RaceParticipant p)
        {
            float t;
            return CarGrab.CanGrab(p) && p.car.gravity > 0.01f && (!_free.TryGetValue(p, out t) || Time.time >= t);
        }

        /// <summary>Soma uma velocidade ao carro (m/s). keep = quanto da velocidade atual sobra.</summary>
        public void Push(RaceParticipant p, Vector3 add, float keep, float wait, float shake)
        {
            Count++;
            _free[p] = Time.time + wait;
            Vector3 v = p.sphereRigidbody.linearVelocity;
            v.x *= keep; v.z *= keep;
            v += add;
            p.sphereRigidbody.linearVelocity = v;
            p.bodyRigidbody.linearVelocity = v;
            if (p.IsLocalPlayer && shake > 0f) RaceSignals.RaiseCameraShake(shake, 0.35f);
        }
    }
}
