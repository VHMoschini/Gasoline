using System.Collections.Generic;
using UnityEngine;
using Gasoline.Core;

namespace Gasoline.Track
{
    /// <summary>
    /// Definição de um mapa: traçado ideal, desvios, checkpoints e grid de largada.
    /// É o único componente que a IA, o HUD, o respawn e os eventos precisam conhecer
    /// para funcionar em qualquer mapa novo.
    ///
    /// Gerado automaticamente pelo construtor de mapas (menu Gasoline > Mapas),
    /// mas totalmente editável à mão depois.
    /// </summary>
    public class TrackDefinition : MonoBehaviour
    {
        [Header("Identidade")]
        public string trackId = "track";
        public string displayName = "Pista";

        [Header("Traçado principal (loop fechado)")]
        public List<TrackNode> nodes = new List<TrackNode>();

        [Tooltip("Corrida de ponto a ponto: o traçado começa no primeiro nó e acaba no último, sem voltas.")]
        public bool pointToPoint;
        [Tooltip("Frações do traçado em que ficam a largada e a chegada (só ponto a ponto).")]
        public float startFraction = 0f, finishFraction = 1f;
        [Tooltip("Voltas quando a corrida não vem do menu. 0 = usa o RaceConfig.")]
        public int raceLaps = 0;

        [Header("Rotas alternativas / desvios")]
        public List<TrackBranch> branches = new List<TrackBranch>();

        [Header("Validação de volta")]
        public List<Checkpoint> checkpoints = new List<Checkpoint>();

        [Header("Grid de largada")]
        public List<Transform> gridSlots = new List<Transform>();

        [Header("Limites")]
        [Tooltip("Abaixo desse Y o carro é considerado fora da pista e volta ao último checkpoint.")]
        public float killPlaneY = -25f;

        private readonly List<TrackNode> _active = new List<TrackNode>();
        private float _activeLength;

        public int ActiveNodeCount { get { return _active.Count; } }
        public float ActiveLength { get { return _activeLength; } }
        public IReadOnlyList<TrackNode> ActiveNodes { get { return _active; } }

        private void Awake()
        {
            for (int i = 0; i < branches.Count; i++)
                branches[i].isOpen = branches[i].openAtStart;

            RebuildActivePath();
            ApplyRouteStateToCheckpoints();
            SortCheckpoints();
        }

        private void SortCheckpoints()
        {
            checkpoints.RemoveAll(c => c == null);
            checkpoints.Sort((a, b) => a.order.CompareTo(b.order));
        }

        public int EnabledCheckpointCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < checkpoints.Count; i++)
                    if (checkpoints[i] != null && checkpoints[i].IsEnabled && !checkpoints[i].isStartLine) n++;
                return n;
            }
        }

        // ------------------------------------------------------------------
        // Rotas
        // ------------------------------------------------------------------

        /// <summary>
        /// Abre ou fecha uma rota alternativa. Quando uma rota abre, o trecho
        /// correspondente do traçado principal sai do caminho ativo — é assim que o
        /// evento da ponte destruída manda todo mundo pelo desvio.
        /// </summary>
        public void SetRouteOpen(string routeId, bool open)
        {
            if (string.IsNullOrEmpty(routeId)) return;

            bool changed = false;
            for (int i = 0; i < branches.Count; i++)
            {
                if (branches[i].routeId != routeId) continue;
                if (branches[i].isOpen == open) continue;
                branches[i].isOpen = open;
                changed = true;
            }

            ApplyRouteStateToCheckpoints();

            if (changed)
            {
                RebuildActivePath();
                RaceSignals.RaiseRouteStateChanged(routeId, open);
            }
        }

        public bool IsRouteOpen(string routeId)
        {
            for (int i = 0; i < branches.Count; i++)
                if (branches[i].routeId == routeId) return branches[i].isOpen;
            return false;
        }

        private void ApplyRouteStateToCheckpoints()
        {
            for (int i = 0; i < checkpoints.Count; i++)
            {
                Checkpoint cp = checkpoints[i];
                if (cp == null || string.IsNullOrEmpty(cp.routeId)) continue;

                // "<rota>"        -> ativo quando a rota está aberta
                // "<rota>_main"   -> ativo quando a rota está fechada (trecho original)
                if (cp.routeId.EndsWith("_main"))
                {
                    string baseId = cp.routeId.Substring(0, cp.routeId.Length - 5);
                    cp.SetEnabled(!IsRouteOpen(baseId));
                }
                else
                {
                    cp.SetEnabled(IsRouteOpen(cp.routeId));
                }
            }
        }

        /// <summary>Recalcula o caminho ativo (principal + desvios abertos) e as distâncias.</summary>
        public void RebuildActivePath()
        {
            _active.Clear();
            if (nodes.Count == 0) return;

            int i = 0;
            int guard = 0;
            while (i < nodes.Count && guard++ < nodes.Count * 4)
            {
                TrackBranch branch = FindOpenBranchAt(i);
                if (branch != null && branch.nodes != null && branch.nodes.Length > 0)
                {
                    for (int b = 0; b < branch.nodes.Length; b++)
                        _active.Add(branch.nodes[b]);

                    i = branch.exitNode > branch.entryNode ? branch.exitNode : i + 1;
                    continue;
                }

                _active.Add(nodes[i]);
                i++;
            }

            RecalculateDistances();
        }

        private TrackBranch FindOpenBranchAt(int nodeIndex)
        {
            for (int i = 0; i < branches.Count; i++)
                if (branches[i].isOpen && branches[i].entryNode == nodeIndex)
                    return branches[i];
            return null;
        }

        private void RecalculateDistances()
        {
            _activeLength = 0f;
            for (int i = 0; i < _active.Count; i++)
            {
                TrackNode n = _active[i];
                n.distance = _activeLength;

                int next = WrapIndex(i + 1);
                _activeLength += Vector3.Distance(_active[i].position, _active[next].position);

                // curvatura aproximada a partir do ângulo com o nó seguinte
                Vector3 a = _active[i].forward;
                Vector3 b = _active[next].forward;
                n.curvature = Mathf.Clamp01(Vector3.Angle(a, b) / 35f);
                n.forward = a.sqrMagnitude > 0.0001f ? a : (_active[next].position - _active[i].position).normalized;

                _active[i] = n;
            }

            if (_activeLength < 0.001f) _activeLength = 1f;
        }

        // ------------------------------------------------------------------
        // Consultas
        // ------------------------------------------------------------------

        public TrackNode GetActiveNode(int index)
        {
            if (_active.Count == 0) return new TrackNode(transform.position, Vector3.forward, 12f);
            return _active[WrapIndex(index)];
        }

        public int WrapIndex(int index)
        {
            if (_active.Count == 0) return 0;
            if (pointToPoint) return Mathf.Clamp(index, 0, _active.Count - 1);
            return ((index % _active.Count) + _active.Count) % _active.Count;
        }

        /// <summary>Nó ativo mais próximo. Usa uma janela em volta de "hint" quando possível.</summary>
        public int ClosestActiveNode(Vector3 position, int hint)
        {
            if (_active.Count == 0) return 0;

            int best = WrapIndex(hint);
            float bestDist = float.MaxValue;

            // janela local (rápido e estável durante a corrida)
            const int window = 24;
            for (int offset = -6; offset <= window; offset++)
            {
                int idx = WrapIndex(hint + offset);
                // altura pesa mais: na espiral do Neon Touge o andar de cima cabe na janela e
                // o carro perto da mureta "pulava" de andar
                Vector3 delta = _active[idx].position - position;
                delta.y *= 3f;
                float d = delta.sqrMagnitude;
                if (d < bestDist) { bestDist = d; best = idx; }
            }
            bestDist = (_active[best].position - position).sqrMagnitude;

            // se ficou muito longe, varre tudo (respawn, teleporte, início da corrida)
            if (bestDist > 2500f)
            {
                for (int idx = 0; idx < _active.Count; idx++)
                {
                    float d = (_active[idx].position - position).sqrMagnitude;
                    if (d < bestDist) { bestDist = d; best = idx; }
                }
            }

            return best;
        }

        /// <summary>Fração 0..1 do traçado já percorrida. Atualiza o hint do chamador.</summary>
        public float EvaluateProgress(Vector3 position, ref int hint)
        {
            if (_active.Count == 0) return 0f;

            int idx = ClosestActiveNode(position, hint);
            hint = idx;

            TrackNode a = _active[idx];
            TrackNode b = _active[WrapIndex(idx + 1)];

            Vector3 seg = b.position - a.position;
            float segLen = seg.magnitude;
            float t = segLen > 0.001f ? Mathf.Clamp01(Vector3.Dot(position - a.position, seg / segLen) / segLen) : 0f;

            float alternate;
            if (OnAlternate(position, (a.position - position).magnitude, ref hint, out alternate)) return alternate;

            return Mathf.Clamp01((a.distance + t * segLen) / _activeLength);
        }

        /// <summary>O ponto está numa rota alternativa sempre aberta (e não no traçado principal)?</summary>
        public bool IsOnAlternate(Vector3 position)
        {
            if (branches.Count == 0) return false;
            int hint = 0;
            float fraction;
            return OnAlternate(position, float.MaxValue, ref hint, out fraction);
        }

        /// <summary>
        /// Progresso de quem está numa rota alternativa: interpola entre a entrada e a saída dela, para o
        /// atalho não congelar nem saltar a posição do carro.
        /// </summary>
        private bool OnAlternate(Vector3 position, float mainDistance, ref int hint, out float fraction)
        {
            fraction = 0f;
            TrackBranch br;
            int best;
            if (!NearestAlternate(position, mainDistance, out br, out best)) return false;
            float t = (float)best / (br.nodes.Length - 1);
            hint = WrapIndex(Mathf.RoundToInt(Mathf.Lerp(br.entryNode, br.exitNode, t)));
            fraction = Mathf.Lerp(ActiveNodeFraction(br.entryNode), ActiveNodeFraction(br.exitNode), t);
            return true;
        }

        private bool NearestAlternate(Vector3 position, float mainDistance, out TrackBranch branch, out int node)
        {
            branch = null;
            node = 0;
            for (int i = 0; i < branches.Count; i++)
            {
                TrackBranch br = branches[i];
                if (!br.alternate || br.isOpen || br.nodes.Length < 2 || br.exitNode <= br.entryNode) continue;
                int best = 0;
                float bestDist = float.MaxValue;
                for (int n = 0; n < br.nodes.Length; n++)
                {
                    float d = (br.nodes[n].position - position).sqrMagnitude;
                    if (d < bestDist) { bestDist = d; best = n; }
                }
                bestDist = Mathf.Sqrt(bestDist);
                if (bestDist > br.nodes[best].width * 0.5f + 6f || bestDist >= mainDistance) continue;
                branch = br;
                node = best;
                return true;
            }
            return false;
        }

        /// <summary>Sentido da corrida onde o carro está, inclusive numa rota alternativa.</summary>
        public Vector3 ForwardAt(Vector3 position, int hint)
        {
            TrackNode main = GetActiveNode(ClosestActiveNode(position, hint));
            TrackBranch br;
            int n;
            return NearestAlternate(position, (main.position - position).magnitude, out br, out n) ? br.nodes[n].forward : main.forward;
        }

        /// <summary>
        /// 0 no asfalto, subindo até 1 no acostamento. Fora do corredor da pista (saída secreta, rota alternativa,
        /// outro andar) é 0.
        /// </summary>
        public float EdgeAmount(Vector3 position, int hint)
        {
            if (_active.Count == 0) return 0f;
            TrackNode n = GetActiveNode(ClosestActiveNode(position, hint));
            Vector3 delta = position - n.position;
            float beyond = Mathf.Abs(Vector3.Dot(delta, n.Right)) - n.width * 0.5f;
            if (beyond < -1f || beyond > 4f || Mathf.Abs(delta.y) > 4f || IsOnAlternate(position)) return 0f;
            return Mathf.Clamp01((beyond + 1f) / 1.5f);
        }

        /// <summary>
        /// Nó ativo mais próximo de um ponto, varrendo o caminho inteiro (sem dica).
        /// Use para pontos fixos do cenário (o nó de um evento), não por quadro para carros.
        /// </summary>
        public int ClosestActiveNodeFull(Vector3 position)
        {
            int best = 0;
            float bestDist = float.MaxValue;
            for (int idx = 0; idx < _active.Count; idx++)
            {
                float d = (_active[idx].position - position).sqrMagnitude;
                if (d < bestDist) { bestDist = d; best = idx; }
            }
            return best;
        }

        /// <summary>Fração 0..1 do caminho ativo em que fica o nó ativo de índice <paramref name="index"/>.</summary>
        public float ActiveNodeFraction(int index)
        {
            if (_active.Count == 0) return 0f;
            return Mathf.Clamp01(GetActiveNode(index).distance / _activeLength);
        }

        /// <summary>
        /// Metros, ao longo do caminho ativo, de <paramref name="fromFraction"/> até
        /// <paramref name="toFraction"/> andando para a frente (dá a volta na linha de chegada).
        /// </summary>
        public float DistanceAhead(float fromFraction, float toFraction)
        {
            return Mathf.Repeat(toFraction - fromFraction, 1f) * _activeLength;
        }

        /// <summary>Pose do slot de grid. Cai para o nó inicial quando não há slots.</summary>
        public bool GetGridPose(int slot, out Vector3 position, out Quaternion rotation)
        {
            gridSlots.RemoveAll(t => t == null);

            if (gridSlots.Count > 0)
            {
                Transform t = gridSlots[Mathf.Clamp(slot, 0, gridSlots.Count - 1)];
                position = t.position;
                rotation = t.rotation;
                return true;
            }

            if (_active.Count > 0)
            {
                TrackNode n = GetActiveNode(0);
                int row = slot / 2;
                int col = slot % 2 == 0 ? -1 : 1;
                position = n.position + n.Right * (col * 3f) - n.forward * (row * 6f) + Vector3.up * 0.6f;
                rotation = Quaternion.LookRotation(n.forward, Vector3.up);
                return true;
            }

            position = transform.position;
            rotation = Quaternion.identity;
            return false;
        }

        private void OnDrawGizmos()
        {
            if (nodes.Count < 2) return;

            Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.9f);
            for (int i = 0; i < nodes.Count - (pointToPoint ? 1 : 0); i++)
            {
                Vector3 a = nodes[i].position;
                Vector3 b = nodes[(i + 1) % nodes.Count].position;
                Gizmos.DrawLine(a + Vector3.up * 0.3f, b + Vector3.up * 0.3f);
            }

            Gizmos.color = new Color(1f, 0.5f, 0f, 0.9f);
            for (int i = 0; i < branches.Count; i++)
            {
                TrackBranch br = branches[i];
                if (br.nodes == null || br.nodes.Length < 2) continue;
                for (int n = 0; n < br.nodes.Length - 1; n++)
                    Gizmos.DrawLine(br.nodes[n].position + Vector3.up * 0.6f,
                                    br.nodes[n + 1].position + Vector3.up * 0.6f);
            }
        }
    }
}
