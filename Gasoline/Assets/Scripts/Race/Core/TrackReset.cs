using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Gasoline.Track;

namespace Gasoline.Core
{
    /// <summary>
    /// Devolve um carro à pista perto de onde ele estava, já rolando, e o deixa "fantasma" (pisca e
    /// atravessa os outros carros) por um instante, para o reset não virar outra batida.
    /// Usado pelo reset automático, pelo botão do jogador e pelas zonas de queda.
    /// </summary>
    public class TrackReset : MonoBehaviour
    {
        /// <summary>Velocidade (m/s) com que volta: os rivais e, mais embalado, o jogador.</summary>
        public const float RollSpeed = 14f, PlayerRollSpeed = 22f;
        private const float GhostSeconds = 1.6f, GhostMax = 5f;
        /// <summary>Reta livre (m) que o jogador precisa ter adiante ao voltar.</summary>
        public const float ClearRun = 36f;
        private static readonly Collider[] Hits = new Collider[24];

        private RaceParticipant _self;
        private Coroutine _ghost;
        private readonly List<Renderer> _blink = new List<Renderer>();
        private readonly List<Collider> _others = new List<Collider>();
        private Collider[] _mine;
        private float _lastTime = -100f;
        private int _repeats;

        public float LastTime { get { return _lastTime; } }

        public static TrackReset Of(RaceParticipant p)
        {
            TrackReset r = p.GetComponent<TrackReset>();
            if (r == null) { r = p.gameObject.AddComponent<TrackReset>(); r._self = p; }
            return r;
        }

        /// <summary>Recoloca o carro. Devolve false se não havia traçado para onde voltar.</summary>
        public bool Go(TrackDefinition track, IReadOnlyList<RaceParticipant> cars)
        {
            if (track == null || track.ActiveNodeCount == 0) return false;
            _repeats = Time.time - _lastTime < 12f ? _repeats + 1 : 0;
            _lastTime = Time.time;

            int start = NodeNear(track, _self, _self.lastTrackPosition);
            // bot que trava de novo no mesmo lugar: algo ali prende, então volta um pouco adiante
            if (_repeats >= 2 && !_self.IsLocalPlayer) start += Mathf.Min(_repeats, 5) * 2;
            Vector3 pos;
            Quaternion rot;
            FindSpot(track, cars, _self, start, out pos, out rot);
            _self.PlaceAt(pos, rot);
            if (_self.car != null) _self.car.DrySlick();

            Vector3 roll = rot * Vector3.forward * (_self.IsLocalPlayer ? PlayerRollSpeed : RollSpeed);
            if (_self.bodyRigidbody != null) _self.bodyRigidbody.linearVelocity = roll;
            if (_self.sphereRigidbody != null) _self.sphereRigidbody.linearVelocity = roll;
            TrailRenderer[] trails = GetComponentsInChildren<TrailRenderer>(true);
            for (int i = 0; i < trails.Length; i++) trails[i].Clear();

            EndGhost();
            if (isActiveAndEnabled) _ghost = StartCoroutine(Ghost(cars));
            return true;
        }

        /// <summary>
        /// Nó do traçado em que o carro estava. Onde a pista passa por cima ou ao lado dela mesma
        /// (hélice, viaduto), o mais próximo pode ser um trecho bem adiante: aí vale o nó que o carro
        /// vinha seguindo, senão cair do lugar certo viraria atalho.
        /// </summary>
        public static int NodeNear(TrackDefinition track, RaceParticipant who, Vector3 where)
        {
            int near = track.ClosestActiveNodeFull(where);
            float gain = track.DistanceAhead(Mathf.Repeat(who.Progress, 1f), track.ActiveNodeFraction(near));
            return gain > 30f && gain < track.ActiveLength * 0.6f ? track.ClosestActiveNode(where, who.NodeHint) : near;
        }

        /// <summary>
        /// Lugar livre no traçado ativo, a partir do nó e andando para trás: voltar nunca rende posição.
        /// </summary>
        public static void FindSpot(TrackDefinition track, IReadOnlyList<RaceParticipant> cars, RaceParticipant who,
            int start, out Vector3 position, out Quaternion rotation)
        {
            if (who.IsLocalPlayer && MiddleSpot(track, start, out position, out rotation)) return;

            position = track.GetActiveNode(start).position;
            int bestIndex = start;
            float bestRoom = -1f;
            for (int back = 0; back <= 6 && bestRoom < 9f; back++)
            {
                TrackNode n = track.GetActiveNode(start - back);
                for (int lane = 0; lane < 3; lane++)
                {
                    Vector3 p = n.PointAt(lane == 0 ? 0f : (lane == 1 ? -0.45f : 0.45f));
                    float room = Blocked(p) ? 0f : Room(cars, who, p);
                    if (room > bestRoom + 0.01f) { bestRoom = room; position = p; bestIndex = start - back; }
                }
            }
            Vector3 ahead = track.GetActiveNode(bestIndex + 1).position - track.GetActiveNode(bestIndex).position;
            rotation = ahead.sqrMagnitude > 0.01f ? Quaternion.LookRotation(ahead) : who.transform.rotation;
        }

        /// <summary>
        /// Lugar do jogador: sempre no meio da pista, de frente para ela e com reta livre adiante, para o carro
        /// (que já larga rolando e pode acelerar sozinho) não bater de novo. Carro perto não importa: ele volta
        /// fantasma. Devolve false se o meio está todo bloqueado.
        /// </summary>
        private static bool MiddleSpot(TrackDefinition track, int start, out Vector3 position, out Quaternion rotation)
        {
            float best = 0f;
            position = Vector3.zero;
            rotation = Quaternion.identity;
            for (int back = 0; back <= 8 && best < ClearRun; back++)
            {
                int at = start - back;
                TrackNode n = track.GetActiveNode(at);
                if (Blocked(n.position)) continue;
                Vector3 aim = track.GetActiveNode(at + 2).position - n.position;
                if (aim.sqrMagnitude < 0.01f) aim = n.forward;   // fim de uma pista ponto a ponto
                float run = StraightRun(track, at, aim);
                if (run <= best + 1f) continue;
                best = run;
                position = n.position;
                rotation = Quaternion.LookRotation(aim);
            }
            return best > 0f;
        }

        /// <summary>Metros em linha reta, saindo do meio do nó, até a beirada ou até algo caído na pista.</summary>
        private static float StraightRun(TrackDefinition track, int at, Vector3 aim)
        {
            Vector3 from = track.GetActiveNode(at).position;
            aim.y = 0f;
            aim.Normalize();
            float run = 0f;
            for (int i = 1; i <= 12 && run < ClearRun; i++)
            {
                TrackNode n = track.GetActiveNode(at + i);
                Vector3 to = n.position - from;
                to.y = 0f;
                float ahead = Vector3.Dot(to, aim);
                if (ahead <= run) return Mathf.Max(run, 1f);
                if (Vector3.Distance(from + aim * ahead, from + to) > n.width * 0.5f - 2f || Blocked(n.position)) return Mathf.Max(run, 1f);
                run = ahead;
            }
            return run;
        }

        private static float Room(IReadOnlyList<RaceParticipant> cars, RaceParticipant who, Vector3 point)
        {
            float best = 100f;
            for (int i = 0; i < cars.Count; i++)
                if (cars[i] != null && cars[i] != who)
                    best = Mathf.Min(best, Vector3.Distance(cars[i].transform.position, point));
            return best;
        }

        /// <summary>Cenário no caminho (placa caída, carga, muro). Carros ficam por conta do Room.</summary>
        private static bool Blocked(Vector3 p)
        {
            int n = Physics.OverlapSphereNonAlloc(p + Vector3.up * 2.2f, 1.5f, Hits, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (Hits[i].GetComponentInParent<RaceParticipant>() == null) return true;
            return false;
        }

        // ------------------------------------------------------------------
        // Fantasma
        // ------------------------------------------------------------------

        private IEnumerator Ghost(IReadOnlyList<RaceParticipant> cars)
        {
            _mine = _self.GetComponentsInChildren<Collider>();
            for (int i = 0; i < cars.Count; i++)
                if (cars[i] != null && cars[i] != _self) _others.AddRange(cars[i].GetComponentsInChildren<Collider>());
            Ignore(true);
            foreach (MeshRenderer r in _self.GetComponentsInChildren<MeshRenderer>())
                if (r.enabled) _blink.Add(r);

            float t = 0f;
            bool on = true;
            // só volta a ser sólido longe dos outros, senão os carros se empurram para fora
            while (t < GhostSeconds || (t < GhostMax && Room(cars, _self, transform.position) < 5f))
            {
                on = !on;
                Show(on);
                float step = on ? 0.13f : 0.06f;
                t += step;
                yield return new WaitForSeconds(step);
            }
            _ghost = null;
            EndGhost();
        }

        private void EndGhost()
        {
            if (_ghost != null) StopCoroutine(_ghost);
            _ghost = null;
            Show(true);
            Ignore(false);
            _blink.Clear();
            _others.Clear();
        }

        private void OnDisable() { EndGhost(); }

        /// <summary>Explodiu durante o pisca: quem manda na visibilidade agora é a explosão.</summary>
        private void OnEnable() { RaceSignals.ParticipantExploded += OnExploded; }
        private void OnDestroy() { RaceSignals.ParticipantExploded -= OnExploded; }

        private void OnExploded(RaceParticipant who, RaceParticipant by, string cause)
        {
            if (who != _self || _ghost == null) return;
            _blink.Clear();
            EndGhost();
        }

        private void Show(bool visible)
        {
            for (int i = 0; i < _blink.Count; i++)
                if (_blink[i] != null) _blink[i].enabled = visible;
        }

        private void Ignore(bool ignore)
        {
            if (_mine == null) return;
            for (int i = 0; i < _mine.Length; i++)
                for (int k = 0; k < _others.Count; k++)
                    if (_mine[i] != null && _others[k] != null) Physics.IgnoreCollision(_mine[i], _others[k], ignore);
        }
    }
}
