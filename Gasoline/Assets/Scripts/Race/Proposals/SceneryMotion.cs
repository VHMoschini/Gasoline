using System;
using UnityEngine;
using Gasoline.Core;

namespace Gasoline.Proposals
{
    /// <summary>Movimento de fundo, um componente por mapa: boiar, girar, dar voltas e olhar para o líder. Só visual.</summary>
    public class SceneryMotion : MonoBehaviour
    {
        public enum Kind { Bob, Spin, Orbit, Watch, Wag }

        [Serializable]
        public class Item
        {
            public Transform what;
            public Kind kind;
            [Tooltip("Bob: altura (m). Spin e Orbit: graus por segundo. Watch: giro máximo. Wag: amplitude em graus.")]
            public float amount = 1f;
            public float speed = 1f, phase;
            [Tooltip("Orbit: centro da volta, e quanto sobe e desce.")]
            public Vector3 center;
            public float rise;
            [NonSerialized] public Vector3 pos;
            [NonSerialized] public Quaternion rot;
        }

        public Item[] items = new Item[0];

        private void Awake()
        {
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i].what == null) continue;
                items[i].pos = items[i].what.position;
                items[i].rot = items[i].kind == Kind.Wag ? items[i].what.localRotation : items[i].what.rotation;
            }
        }

        private void Update()
        {
            float t = Time.time;
            for (int i = 0; i < items.Length; i++)
            {
                Item m = items[i];
                if (m.what == null) continue;
                float w = t * m.speed + m.phase;
                switch (m.kind)
                {
                    case Kind.Bob:
                        m.what.SetPositionAndRotation(m.pos + Vector3.up * Mathf.Sin(w) * m.amount, m.rot * Quaternion.Euler(Mathf.Sin(w * 0.8f) * 2f, 0f, Mathf.Sin(w * 0.6f + 1f) * 2.5f));
                        break;
                    case Kind.Spin:
                        m.what.rotation = m.rot * Quaternion.Euler(0f, t * m.amount, 0f);
                        break;
                    case Kind.Orbit:
                        Quaternion q = Quaternion.Euler(0f, t * m.amount, 0f);
                        m.what.SetPositionAndRotation(m.center + q * (m.pos - m.center) + Vector3.up * Mathf.Sin(w) * m.rise, q * m.rot);
                        break;
                    case Kind.Wag:
                        m.what.localRotation = m.rot * Quaternion.Euler(0f, 0f, Mathf.Sin(w) * m.amount);
                        break;
                    case Kind.Watch:
                        RaceDirector d = RaceDirector.Instance;
                        RaceParticipant who = d == null ? null : d.LocalPlayer != null ? d.LocalPlayer : d.Leader;
                        if (who == null) break;
                        Vector3 to = Quaternion.Inverse(m.rot) * (who.transform.position - m.what.position);
                        float yaw = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -m.amount, m.amount);
                        float pitch = Mathf.Clamp(Mathf.Atan2(-to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -10f, 35f);
                        m.what.rotation = Quaternion.Slerp(m.what.rotation, m.rot * Quaternion.Euler(pitch, yaw, Mathf.Sin(t * 0.9f) * 6f), 1f - Mathf.Exp(-m.speed * Time.deltaTime));
                        break;
                }
            }
        }
    }
}
