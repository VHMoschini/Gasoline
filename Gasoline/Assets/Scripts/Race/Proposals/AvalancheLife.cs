using UnityEngine;
using Gasoline.Core;

namespace Gasoline.Proposals
{
    /// <summary>
    /// Cadeiras do teleférico e alcance da câmera na serra. Só visual, sem colisão. Os snowboarders são do <see cref="SnowPark"/>.
    /// </summary>
    public class AvalancheLife : MonoBehaviour
    {
        public Transform[] chairs = new Transform[0];
        public Vector3 liftFrom, liftTo;
        public float liftWidth = 4f, liftSpeed = 5f;

        [Tooltip("Até onde a câmera desenha (m). A névoa esconde o corte.")]
        public float viewDistance = 560f;

        private bool _lens;

        private void Update()
        {
            float t = Time.time;
            RaceDirector d = RaceDirector.Instance;
            RaceParticipant who = d == null ? null : d.LocalPlayer != null ? d.LocalPlayer : d.Leader;
            if (!_lens && who != null)
            {
                // a câmera vem no carro, com alcance próprio: sem isto a serra inteira é desenhada
                foreach (Cinemachine.CinemachineVirtualCamera v in FindObjectsByType<Cinemachine.CinemachineVirtualCamera>(FindObjectsSortMode.None))
                {
                    _lens = true; Cinemachine.LensSettings l = v.m_Lens; l.FarClipPlane = viewDistance; v.m_Lens = l;
                }
            }
            float len = (liftTo - liftFrom).magnitude;
            if (chairs.Length == 0 || len < 1f) return;
            Vector3 along = (liftTo - liftFrom) / len, across = Vector3.Cross(Vector3.up, along).normalized * liftWidth;
            for (int i = 0; i < chairs.Length; i++)
            {
                float s = Mathf.Repeat(t * liftSpeed + i * 2f * len / chairs.Length, 2f * len); bool back = s > len;
                Vector3 p = liftFrom + along * (back ? 2f * len - s : s) + across * (back ? -1f : 1f);
                chairs[i].SetPositionAndRotation(p, Quaternion.LookRotation(new Vector3(along.x, 0f, along.z) * (back ? -1f : 1f)) * Quaternion.Euler(Mathf.Sin(t * 1.3f + i) * 5f, 0f, Mathf.Sin(t * 0.9f + i * 2f) * 3f));
            }
        }
    }
}
