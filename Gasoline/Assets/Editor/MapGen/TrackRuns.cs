using System.Collections.Generic;
using UnityEngine;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// As duas maneiras de acompanhar o traçado ao montar cenário. Escolher a errada
    /// é o que transforma um cenário em leque de peças giradas uma a uma.
    ///
    /// TRECHOS (<see cref="Split"/>): a volta é quebrada em pedaços quase retos e cada
    /// pedaço vira uma reta só, com UMA rotação para todas as peças dele. É o que
    /// prédio, contêiner e galpão precisam: coisa grande e quadrada tem que ficar
    /// alinhada com a vizinha, não com a tangente da curva.
    ///
    /// FITA (<see cref="Walk"/>): caminha pela borda da pista metro a metro, cada peça
    /// girada para a tangente local. É o que guarda-corpo, cerca e grade precisam:
    /// peça fina e comprida tem que colar na curva, e um grau de erro por painel de
    /// 10 m não aparece.
    /// </summary>
    public static class TrackRuns
    {
        // ==================================================================
        // Trechos quase retos
        // ==================================================================

        /// <summary>
        /// Quebra a volta em trechos quase retos. Cada trecho é um par de índices de
        /// nó [de, até]. <paramref name="buildable"/> descarta nós (viaduto, largada,
        /// o que o blueprint pedir) e corta o trecho ali.
        /// </summary>
        public static List<int[]> Split(MapBuildContext ctx, float maxTurnPerRun,
                                        System.Func<int, bool> buildable)
        {
            List<int[]> runs = new List<int[]>();
            int n = ctx.NodeCount;
            if (n < 4) return runs;

            int start = -1;
            float turn = 0f;

            for (int i = 0; i < n; i++)
            {
                if (buildable != null && !buildable(i))
                {
                    if (start >= 0 && i - 1 > start) runs.Add(new int[] { start, i - 1 });
                    start = -1;
                    turn = 0f;
                    continue;
                }

                if (start < 0)
                {
                    start = i;
                    turn = 0f;
                    continue;
                }

                turn += Vector3.Angle(ctx.NodeFwd(i - 1), ctx.NodeFwd(i));

                if (turn >= maxTurnPerRun)
                {
                    runs.Add(new int[] { start, i });
                    start = i + 1;   // deixa um nó de folga: é a esquina
                    turn = 0f;
                    i++;
                }
            }

            if (start >= 0 && n - 1 > start) runs.Add(new int[] { start, n - 1 });
            return runs;
        }

        // ==================================================================
        // Fita contínua ao longo da borda
        // ==================================================================

        /// <summary>Uma posição na fita: onde a peça vai e para onde ela aponta.</summary>
        public struct Slot
        {
            /// <summary>Centro da peça, no chão.</summary>
            public Vector3 position;

            /// <summary>Sentido de avanço da fita (já normalizado).</summary>
            public Vector3 direction;

            /// <summary>Nó mais próximo, para consultar altura e frações da volta.</summary>
            public int node;
        }

        /// <summary>
        /// Polilinha fechada paralela ao traçado, a <paramref name="lateral"/> metros
        /// do eixo (positivo = direita). O último ponto repete o primeiro, para a fita
        /// fechar a volta sem emenda aberta.
        /// </summary>
        public static List<Vector3> OffsetLoop(MapBuildContext ctx, float lateral)
        {
            int n = ctx.NodeCount;
            List<Vector3> poly = new List<Vector3>(n + 1);
            for (int i = 0; i < n; i++) poly.Add(ctx.SidePoint(i, lateral));
            poly.Add(poly[0]);
            return poly;
        }

        /// <summary>
        /// Caminha a fita colocando peças de comprimento variável. O chamador diz, a
        /// cada passo, quanto a próxima peça ocupa; devolver 0 ou menos encerra.
        ///
        /// O comprimento vem do chamador em vez de ser fixo porque as peças do kit não
        /// têm todas o mesmo tamanho, e um passo fixo deixaria fenda entre uma peça de
        /// 5 m e uma de 10 m — fenda em fila de guarda-corpo salta aos olhos.
        /// </summary>
        /// <param name="nextLength">Recebe o slot candidato, devolve o comprimento
        /// ocupado pela peça que acabou de ser colocada (0 = parar).</param>
        public static void Walk(MapBuildContext ctx, float lateral,
                                System.Func<int, bool> buildable,
                                System.Func<Slot, float> nextLength)
        {
            List<Vector3> poly = OffsetLoop(ctx, lateral);
            if (poly.Count < 3) return;

            float[] cum = new float[poly.Count];
            for (int i = 1; i < poly.Count; i++)
            {
                Vector3 d = poly[i] - poly[i - 1];
                d.y = 0f;
                cum[i] = cum[i - 1] + d.magnitude;
            }

            float total = cum[cum.Length - 1];
            if (total < 1f) return;

            int cursor = 0;
            float s = 0f;
            int guard = 0;

            while (s < total && guard++ < 20000)
            {
                while (cursor < poly.Count - 2 && cum[cursor + 1] < s) cursor++;

                float segLength = cum[cursor + 1] - cum[cursor];
                float t = segLength > 0.0001f ? (s - cum[cursor]) / segLength : 0f;

                Vector3 dir = poly[cursor + 1] - poly[cursor];
                dir.y = 0f;
                if (dir.sqrMagnitude < 0.0001f) { s += 1f; continue; }

                Slot slot;
                slot.position = Vector3.Lerp(poly[cursor], poly[cursor + 1], t);
                slot.direction = dir.normalized;
                slot.node = ctx.Wrap(cursor);

                if (buildable != null && !buildable(slot.node))
                {
                    s += ctx.blueprint.nodeSpacing;
                    continue;
                }

                float step = nextLength(slot);
                if (step <= 0f) return;

                s += step;
            }
        }

        // ==================================================================
        // Filtros comuns
        // ==================================================================

        /// <summary>
        /// Distância do retângulo (plano XZ) à pista mais próxima, contando TODAS as
        /// rotas em <c>ctx.roadPolylines</c>. Conta o desvio também: a rota alternativa
        /// do viaduto só abre na volta 2, e cenário nascido em cima dela só apareceria
        /// quebrado no meio da corrida.
        /// </summary>
        public static float RectDistanceToRoads(MapBuildContext ctx, Bounds rect)
        {
            float best = float.MaxValue;

            for (int p = 0; p < ctx.roadPolylines.Count; p++)
            {
                List<Vector3> line = ctx.roadPolylines[p];
                for (int i = 0; i < line.Count; i++)
                {
                    Vector3 v = line[i];
                    float dx = Mathf.Max(rect.min.x - v.x, 0f, v.x - rect.max.x);
                    float dz = Mathf.Max(rect.min.z - v.z, 0f, v.z - rect.max.z);
                    float d = Mathf.Sqrt(dx * dx + dz * dz);
                    if (d < best) best = d;
                }
            }

            return best == float.MaxValue ? 9999f : best;
        }

        /// <summary>Nó dentro de um trecho da volta expresso em frações (0..1).</summary>
        public static bool InRange(MapBuildContext ctx, int node, SegmentRange range)
        {
            int from = ctx.NodeAt(range.fromT);
            int to = ctx.NodeAt(range.toT);

            int walker = from;
            int guard = 0;
            while (walker != to && guard++ < ctx.NodeCount)
            {
                if (walker == node) return true;
                walker = ctx.Wrap(walker + 1);
            }
            return false;
        }

        public static bool InAnyRange(MapBuildContext ctx, int node, List<SegmentRange> ranges)
        {
            if (ranges == null) return false;
            for (int i = 0; i < ranges.Count; i++)
                if (InRange(ctx, node, ranges[i])) return true;
            return false;
        }
    }
}
