using UnityEngine;
using Gasoline.Core;
using Gasoline.Track;

namespace Gasoline.Proposals
{
    /// <summary>
    /// Fugitivos da avalanche: descem pelo canto da pista, fora do muro, sempre um pouco à frente do jogador.
    /// Também gira as cadeiras do teleférico. Só visual, sem colisão.
    /// </summary>
    public class AvalancheLife : MonoBehaviour
    {
        public TrackDefinition track;
        public Snowball ball;
        public Transform[] runners = new Transform[0];
        [Tooltip("Distância do centro da pista, com o lado no sinal.")]
        public float[] side = new float[0];
        [Tooltip("Metros à frente do jogador.")]
        public float[] ahead = new float[0];
        [Tooltip("Quanto o chão deles fica abaixo do asfalto (negativo = em cima do barranco).")]
        public float ground = 0.7f, finishMargin = 150f;

        public Transform[] chairs = new Transform[0];
        public Vector3 liftFrom, liftTo;
        public float liftWidth = 4f, liftSpeed = 5f;

        [Tooltip("Até onde a câmera desenha (m). A névoa esconde o corte.")]
        public float viewDistance = 560f;

        private float[] _s;
        private bool _started, _lens;

        private void Update()
        {
            float t = Time.time, dt = Time.deltaTime;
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
            if (track != null && who != null && track.ActiveNodeCount > 1)
            {
                float me = (who.Progress - who.lap) * track.ActiveLength, end = track.ActiveLength - finishMargin;
                if (_s == null) _s = new float[runners.Length];
                for (int i = 0; i < runners.Length; i++)
                {
                    float want = me + ahead[i] + Mathf.Sin(t * 0.5f + i * 2f) * 9f;
                    if (!_started) _s[i] = want;
                    // não volta para trás: quando o jogador para, eles só esperam
                    _s[i] = Mathf.Max(_s[i], Mathf.Lerp(_s[i], want, 1f - Mathf.Exp(-2.5f * dt)));
                    bool show = _s[i] < end;
                    if (runners[i].gameObject.activeSelf != show) runners[i].gameObject.SetActive(show);
                    if (!show) continue;
                    Vector3 p, f; At(_s[i], out p, out f);
                    Vector3 flat = new Vector3(f.x, 0f, f.z).normalized, r = Vector3.Cross(Vector3.up, flat);
                    float weave = Mathf.Sin(t * 3.1f + i * 1.7f);
                    p += r * (side[i] + weave * 0.5f) + Vector3.down * ground + Vector3.up * Mathf.Abs(Mathf.Sin(t * 7f + i)) * 0.5f;
                    runners[i].SetPositionAndRotation(p, Quaternion.LookRotation(f) * Quaternion.Euler(0f, Mathf.Cos(t * 3.1f + i * 1.7f) * 16f, Mathf.Sin(t * 9f + i) * 9f));
                }
                _started = true;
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

        private void At(float s, out Vector3 position, out Vector3 forward)
        {
            int lo = 0, hi = track.ActiveNodeCount - 1;
            while (hi - lo > 1) { int mid = (lo + hi) / 2; if (track.GetActiveNode(mid).distance <= s) lo = mid; else hi = mid; }
            TrackNode a = track.GetActiveNode(lo), b = track.GetActiveNode(hi);
            float t = Mathf.InverseLerp(a.distance, b.distance, s);
            position = Vector3.Lerp(a.position, b.position, t); forward = Vector3.Slerp(a.forward, b.forward, t);
        }
    }
}
