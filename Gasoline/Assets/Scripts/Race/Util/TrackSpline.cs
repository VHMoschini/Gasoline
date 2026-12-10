using System.Collections.Generic;
using UnityEngine;

namespace Gasoline.Util
{
    /// <summary>
    /// Matemática de traçado: transforma uma lista curta de pontos de controle
    /// numa curva fechada suave (Catmull-Rom) e amostra pontos a cada N metros.
    ///
    /// Usada pelo construtor de mapas no Editor e disponível em runtime para
    /// qualquer ferramenta futura (gerador procedural, replays, minimapa).
    /// </summary>
    public static class TrackSpline
    {
        /// <summary>Ponto da curva fechada Catmull-Rom. t percorre todos os pontos de controle.</summary>
        public static Vector3 Evaluate(IList<Vector3> controls, float t)
        {
            int count = controls.Count;
            if (count == 0) return Vector3.zero;
            if (count < 4) return controls[Mathf.Clamp(Mathf.FloorToInt(t), 0, count - 1)];

            float scaled = t * count;
            int i = Mathf.FloorToInt(scaled);
            float local = scaled - i;

            Vector3 p0 = controls[Wrap(i - 1, count)];
            Vector3 p1 = controls[Wrap(i, count)];
            Vector3 p2 = controls[Wrap(i + 1, count)];
            Vector3 p3 = controls[Wrap(i + 2, count)];

            return CatmullRom(p0, p1, p2, p3, local);
        }

        public static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;

            return 0.5f * ((2f * p1) +
                           (-p0 + p2) * t +
                           (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                           (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        private static int Wrap(int i, int count)
        {
            return ((i % count) + count) % count;
        }

        /// <summary>
        /// Amostra a curva fechada em pontos espaçados por aproximadamente
        /// <paramref name="spacing"/> metros. Devolve também as tangentes.
        /// </summary>
        public static void Sample(IList<Vector3> controls, float spacing,
                                  out List<Vector3> points, out List<Vector3> tangents)
        {
            points = new List<Vector3>();
            tangents = new List<Vector3>();

            if (controls == null || controls.Count < 2) return;

            // 1) densifica a curva
            const int subdivisions = 64;
            int total = controls.Count * subdivisions;
            List<Vector3> dense = new List<Vector3>(total);
            for (int i = 0; i < total; i++)
                dense.Add(Evaluate(controls, (float)i / total));

            // 2) caminha por distância constante
            float accumulated = 0f;
            points.Add(dense[0]);

            for (int i = 1; i <= dense.Count; i++)
            {
                Vector3 a = dense[(i - 1) % dense.Count];
                Vector3 b = dense[i % dense.Count];
                float segment = Vector3.Distance(a, b);
                if (segment < 0.0001f) continue;

                accumulated += segment;
                while (accumulated >= spacing)
                {
                    accumulated -= spacing;
                    float f = 1f - (accumulated / segment);
                    points.Add(Vector3.Lerp(a, b, Mathf.Clamp01(f)));
                }
            }

            // 3) remove o último se ficou colado no primeiro (loop fechado)
            if (points.Count > 2 && Vector3.Distance(points[points.Count - 1], points[0]) < spacing * 0.5f)
                points.RemoveAt(points.Count - 1);

            // 4) tangentes
            for (int i = 0; i < points.Count; i++)
            {
                Vector3 next = points[(i + 1) % points.Count];
                Vector3 prev = points[(i - 1 + points.Count) % points.Count];
                tangents.Add((next - prev).normalized);
            }
        }

        /// <summary>
        /// Igual ao <see cref="Sample"/>, mas para um caminho ABERTO (começa no
        /// primeiro ponto e termina no último). Usado nos desvios, que saem de um nó
        /// do traçado principal e voltam em outro.
        /// </summary>
        public static void SampleOpen(IList<Vector3> controls, float spacing,
                                      out List<Vector3> points, out List<Vector3> tangents)
        {
            points = new List<Vector3>();
            tangents = new List<Vector3>();

            if (controls == null || controls.Count < 2) return;

            // duplica as pontas para a Catmull-Rom passar exatamente pelos extremos
            List<Vector3> padded = new List<Vector3>(controls.Count + 2);
            padded.Add(controls[0] + (controls[0] - controls[1]));
            for (int i = 0; i < controls.Count; i++) padded.Add(controls[i]);
            padded.Add(controls[controls.Count - 1] + (controls[controls.Count - 1] - controls[controls.Count - 2]));

            const int subdivisions = 48;
            int segments = padded.Count - 3;
            List<Vector3> dense = new List<Vector3>(segments * subdivisions + 1);

            for (int s = 0; s < segments; s++)
            {
                for (int k = 0; k < subdivisions; k++)
                {
                    float t = (float)k / subdivisions;
                    dense.Add(CatmullRom(padded[s], padded[s + 1], padded[s + 2], padded[s + 3], t));
                }
            }
            dense.Add(padded[padded.Count - 2]);

            float accumulated = 0f;
            points.Add(dense[0]);

            for (int i = 1; i < dense.Count; i++)
            {
                Vector3 a = dense[i - 1];
                Vector3 b = dense[i];
                float segment = Vector3.Distance(a, b);
                if (segment < 0.0001f) continue;

                accumulated += segment;
                while (accumulated >= spacing)
                {
                    accumulated -= spacing;
                    float f = 1f - (accumulated / segment);
                    points.Add(Vector3.Lerp(a, b, Mathf.Clamp01(f)));
                }
            }

            Vector3 last = dense[dense.Count - 1];
            if (Vector3.Distance(points[points.Count - 1], last) > spacing * 0.35f)
                points.Add(last);
            else
                points[points.Count - 1] = last;

            for (int i = 0; i < points.Count; i++)
            {
                Vector3 next = points[Mathf.Min(i + 1, points.Count - 1)];
                Vector3 prev = points[Mathf.Max(i - 1, 0)];
                Vector3 dir = next - prev;
                tangents.Add(dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.forward);
            }
        }

        /// <summary>Comprimento aproximado do loop.</summary>
        public static float Length(IList<Vector3> points)
        {
            float length = 0f;
            for (int i = 0; i < points.Count; i++)
                length += Vector3.Distance(points[i], points[(i + 1) % points.Count]);
            return length;
        }
    }
}
