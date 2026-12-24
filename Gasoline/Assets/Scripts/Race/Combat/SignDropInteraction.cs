using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Gasoline.AI;
using Gasoline.Combat;
using Gasoline.Core;
using Gasoline.Track;

namespace Gasoline.Events
{
    /// <summary>
    /// A queda do letreiro nas mãos do jogador: ele atropela o transformador na beira da pista, a
    /// torre pisca por alguns segundos e cai no cruzamento. Quem estiver embaixo explode.
    ///
    /// Reaproveita os gatilhos do evento automático em modo Manual (aviso, telégrafo, queda) e as
    /// fases do mapa. O que este script acrescenta é cuidar de quem está no trecho que vai fechar:
    /// quem já não consegue evitar a esquina segue pelo caminho antigo, e a barreira só fecha
    /// depois que esses carros passam.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class SignDropInteraction : MonoBehaviour
    {
        [Header("Evento existente (gatilhos em modo Manual)")]
        public TrackDefinition track;
        public TrackEventTrigger warning;
        public TrackEventTrigger telegraph;
        public TrackEventTrigger strike;
        [Tooltip("Barreira que fecha a avenida. Ligada por este script, não pela ToggleRouteAction.")]
        public GameObject blockade;

        [Header("Lugares")]
        public Transform fork;
        public Transform corner;
        public Transform merge;

        [Header("Queda")]
        [Tooltip("Segundos entre atropelar o transformador e a torre tocar o chão.")]
        [Min(2f)] public float impactSeconds = 4f;
        [Tooltip("Quanto antes do chão a torre começa a tombar (delay do impacto nas ações).")]
        public float fallLead = 1.15f;
        public Transform towerBase;
        [Tooltip("Direção (no chão) e comprimento da torre caída.")]
        public Vector3 fallDirection = Vector3.forward;
        public float fallLength = 34f;
        [Tooltip("Meia largura (m) da área atingida na queda, e depois, com a torre no chão.")]
        public float crushRadius = 8f, wreckRadius = 4.5f;
        [Tooltip("Medidor que o jogador ganha por rival atingido.")]
        public float hitReward = 0.3f;

        [Header("Transformador")]
        public Transform box;
        [Tooltip("Marca no chão, ligada só quando dá para usar.")]
        public Renderer marker;
        public Color markerColor = new Color(1f, 0.75f, 0.1f, 0.9f);
        public ParticleSystem sparks;
        [Tooltip("Aviso no HUD quando o transformador fica disponível e o jogador se aproxima.")]
        public string hint = "ATROPELE O TRANSFORMADOR E DERRUBE O LETREIRO!";
        public float hintDistance = 260f;

        public bool Used { get; private set; }
        public bool Down { get; private set; }

        /// <summary>Rivais que a queda pegou, só para teste e HUD.</summary>
        public int Hits { get; private set; }

        private RaceParticipant _user;
        private int _hintLap = -1;
        private static readonly int TintId = Shader.PropertyToID("_TintColor");
        private MaterialPropertyBlock _mpb;

        private void Awake()
        {
            GetComponent<BoxCollider>().isTrigger = true;
            if (track == null) track = FindFirstObjectByType<TrackDefinition>();
            _mpb = new MaterialPropertyBlock();
        }

        /// <summary>
        /// Só do meio da volta em diante (na largada o grid está em cima dele) e nunca na última:
        /// ninguém mais passaria pelo cruzamento.
        /// </summary>
        public bool Ready
        {
            get
            {
                RaceDirector d = RaceDirector.Instance;
                if (Used || d == null || !d.IsRacing || d.LocalPlayer == null) return false;
                RaceParticipant p = d.LocalPlayer;
                return p.lap >= 1 && p.lap < d.TotalLaps && p.checkpointsThisLap >= track.EnabledCheckpointCount / 2;
            }
        }

        private void Update()
        {
            bool ready = Ready;
            if (marker != null)
            {
                if (marker.enabled != ready) marker.enabled = ready;
                if (ready)
                {
                    Color c = markerColor;
                    c.a *= 0.55f + 0.45f * Mathf.Sin(Time.time * 9f);
                    marker.GetPropertyBlock(_mpb);
                    _mpb.SetColor(TintId, c);
                    marker.SetPropertyBlock(_mpb);
                }
            }

            if (ready)
            {
                RaceParticipant p = RaceDirector.Instance.LocalPlayer;
                float ahead = track.DistanceAhead(Mathf.Repeat(p.Progress, 1f),
                                                  track.ActiveNodeFraction(track.ClosestActiveNodeFull(transform.position)));
                if (_hintLap != p.lap && ahead < hintDistance)
                {
                    _hintLap = p.lap;
                    RaceSignals.RaiseTrackEventFired("sign_hint", hint);
                }
            }

            if (Down) Crush(wreckRadius);
        }

        private void OnTriggerEnter(Collider other)
        {
            RaceParticipant p = other.GetComponentInParent<RaceParticipant>();
            if (p != null && p.IsLocalPlayer && Ready) Trigger(p);
        }

        public void Trigger(RaceParticipant by)
        {
            if (Used) return;
            Used = true;
            _user = by;
            StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            float start = Time.time;
            if (sparks != null) sparks.Play(true);
            RaceSignals.RaiseCameraShake(0.6f, 0.35f);
            if (box != null) StartCoroutine(KnockBox());

            List<RaceParticipant> late = CommitLateCars();

            warning.Fire();      // fase Warning: banner, abre o beco e troca o traçado
            telegraph.Fire();    // torre pisca, anel no cruzamento, câmera olha

            bool struck = false;
            while (!Down)
            {
                float t = Time.time - start;
                if (!struck && t >= impactSeconds - fallLead) { struck = true; strike.Fire(); }
                if (t >= impactSeconds) { Down = true; Crush(crushRadius); }
                TryCloseAvenue(late);
                yield return null;
            }

            while (blockade != null && !blockade.activeSelf)
            {
                TryCloseAvenue(late);
                yield return null;
            }
        }

        // ------------------------------------------------------------------
        // Quem está no trecho que vai fechar
        // ------------------------------------------------------------------

        private List<RaceParticipant> CommitLateCars()
        {
            List<RaceParticipant> late = new List<RaceParticipant>();
            RaceDirector director = RaceDirector.Instance;
            if (director == null || track.ActiveNodeCount == 0) return late;

            List<TrackNode> path = new List<TrackNode>(track.ActiveNodes);
            float length = track.ActiveLength;
            float forkAt = track.GetActiveNode(track.ClosestActiveNodeFull(fork.position)).distance;
            float cornerAt = track.GetActiveNode(track.ClosestActiveNodeFull(corner.position)).distance;
            int mergeIndex = track.ClosestActiveNodeFull(merge.position);
            float mergeAt = track.GetActiveNode(mergeIndex).distance;

            for (int i = 0; i < director.Participants.Count; i++)
            {
                RaceParticipant p = director.Participants[i];
                if (p == null || p.finished) continue;
                float at = track.GetActiveNode(p.NodeHint).distance;
                float speed = Mathf.Max(30f, p.SpeedKmh / 3.6f);
                float toMerge = Mathf.Repeat(mergeAt - at, length);
                float toCorner = Mathf.Repeat(cornerAt - at, length);

                bool inside = toMerge < mergeAt - forkAt;
                // chega à esquina antes da torre (ou junto com ela): não dá tempo de pedir desvio
                bool cannotAvoid = toCorner / speed <= impactSeconds + 0.4f;
                if (!inside && !cannotAvoid) continue;

                AIDriver ai = p.GetComponent<AIDriver>();
                bool driven = ai != null && ai.enabled;
                if (!inside && !driven) continue;   // humano antes da bifurcação decide sozinho

                late.Add(p);
                p.safetyGraceUntil = Time.time + impactSeconds + 4f;
                if (driven) ai.CommitToPath(path, mergeIndex);
            }
            return late;
        }

        private void TryCloseAvenue(List<RaceParticipant> late)
        {
            if (blockade == null || blockade.activeSelf) return;
            RaceDirector director = RaceDirector.Instance;
            if (director == null) return;

            // carros comprometidos ainda antes do fim da barreira
            Vector3 axis = corner.position - fork.position;
            axis.y = 0f;
            float reach = 0f;
            Transform walls = blockade.transform;
            for (int i = 0; i < walls.childCount; i++)
                reach = Mathf.Max(reach, Vector3.Dot(walls.GetChild(i).position - fork.position, axis.normalized));

            for (int i = 0; i < late.Count; i++)
            {
                AIDriver ai = late[i] != null ? late[i].GetComponent<AIDriver>() : null;
                if (ai == null || !ai.enabled || !ai.IsCommitted) continue;
                float along = Vector3.Dot(late[i].transform.position - fork.position, axis.normalized);
                if (along < reach + 6f) return;
            }

            // ninguém em cima das paredes, nem chegando nelas neste instante
            for (int i = 0; i < director.Participants.Count; i++)
            {
                RaceParticipant p = director.Participants[i];
                if (p == null || p.bodyRigidbody == null) continue;
                Vector3 pos = p.bodyRigidbody.position;
                Vector3 soon = pos + p.bodyRigidbody.linearVelocity * 0.2f;
                for (int k = 0; k < walls.childCount; k++)
                {
                    BoxCollider wall = walls.GetChild(k).GetComponent<BoxCollider>();
                    if (wall != null && (Touches(wall, pos) || Touches(wall, soon))) return;
                }
            }
            blockade.SetActive(true);
        }

        private static bool Touches(BoxCollider wall, Vector3 point)
        {
            Vector3 l = wall.transform.InverseTransformPoint(point);
            return Mathf.Abs(l.x) < wall.size.x * 0.5f + 1.6f && Mathf.Abs(l.z) < wall.size.z * 0.5f + 2.2f;
        }

        // ------------------------------------------------------------------
        // Torre no chão
        // ------------------------------------------------------------------

        private void Crush(float radius)
        {
            BoostCombat combat = BoostCombat.Instance;
            if (combat == null) return;
            Vector3 a = towerBase.position;
            Vector3 dir = fallDirection.normalized;
            for (int i = 0; i < combat.Cars.Count; i++)
            {
                CarBoost car = combat.Cars[i];
                if (car == null || !car.CanBeHit) continue;
                Vector3 d = car.Position - a;
                if (Mathf.Abs(d.y) > 6f) continue;
                d.y = 0f;
                float along = Mathf.Clamp(Vector3.Dot(d, dir), 0f, fallLength);
                if ((d - dir * along).sqrMagnitude > radius * radius) continue;

                bool self = car.Participant == _user;
                if (!car.Explode(self ? null : _user, "letreiro") || self) continue;
                Hits++;
                CarBoost user = combat.Of(_user);
                if (user != null) user.Gain(hitReward, CarBoost.Source.Takedown);
            }
        }

        private IEnumerator KnockBox()
        {
            Vector3 v = (_user.bodyRigidbody != null ? _user.bodyRigidbody.linearVelocity : transform.forward * 40f) * 0.6f + Vector3.up * 11f;
            Vector3 spin = new Vector3(520f, 160f, 340f);
            float t = 0f;
            while (t < 1.6f)
            {
                float dt = Time.deltaTime;
                t += dt;
                v += Physics.gravity * 1.6f * dt;
                box.position += v * dt;
                box.Rotate(spin * dt, Space.Self);
                yield return null;
            }
            box.gameObject.SetActive(false);
        }

        private void OnDrawGizmosSelected()
        {
            if (towerBase == null) return;
            Gizmos.color = Color.red;
            Vector3 end = towerBase.position + fallDirection.normalized * fallLength;
            Gizmos.DrawLine(towerBase.position, end);
            Gizmos.DrawWireSphere(towerBase.position, crushRadius);
            Gizmos.DrawWireSphere(end, crushRadius);
        }
    }
}
