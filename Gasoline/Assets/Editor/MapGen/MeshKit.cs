using System.Collections.Generic;
using UnityEngine;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Geração de malhas da pista. A pista é uma fita (ribbon) seguindo o traçado,
    /// o que garante curvas lisas e dirigíveis — algo que tiles retos de cidade
    /// não entregam.
    /// </summary>
    public static class MeshKit
    {
        /// <summary>
        /// Fita de asfalto com acostamento. Submesh 0 = asfalto, submesh 1 = acostamento.
        /// </summary>
        public static Mesh BuildRoad(IList<Vector3> points, IList<Vector3> tangents,
                                     float width, float shoulderWidth, float shoulderDrop,
                                     bool closed, float uvTileLength = 12f)
        {
            int n = points.Count;
            if (n < 2) return null;

            int rings = closed ? n : n - 1;
            float half = width * 0.5f;

            List<Vector3> verts = new List<Vector3>(n * 4);
            List<Vector3> normals = new List<Vector3>(n * 4);
            List<Vector2> uvs = new List<Vector2>(n * 4);
            List<int> roadTris = new List<int>(rings * 6);
            List<int> shoulderTris = new List<int>(rings * 12);

            float distance = 0f;

            for (int i = 0; i < n; i++)
            {
                Vector3 p = points[i];
                Vector3 t = tangents[i];
                Vector3 r = Vector3.Cross(Vector3.up, t).normalized;

                if (i > 0) distance += Vector3.Distance(points[i - 1], p);
                float v = distance / uvTileLength;

                // 0: borda externa esquerda (acostamento), 1: asfalto esquerda,
                // 2: asfalto direita, 3: borda externa direita
                verts.Add(p - r * (half + shoulderWidth) + Vector3.down * shoulderDrop);
                verts.Add(p - r * half);
                verts.Add(p + r * half);
                verts.Add(p + r * (half + shoulderWidth) + Vector3.down * shoulderDrop);

                for (int k = 0; k < 4; k++) normals.Add(Vector3.up);

                uvs.Add(new Vector2(-0.2f, v));
                uvs.Add(new Vector2(0f, v));
                uvs.Add(new Vector2(1f, v));
                uvs.Add(new Vector2(1.2f, v));
            }

            for (int i = 0; i < rings; i++)
            {
                int a = i * 4;
                int b = ((i + 1) % n) * 4;

                // asfalto (1-2)
                roadTris.Add(a + 1); roadTris.Add(b + 1); roadTris.Add(b + 2);
                roadTris.Add(a + 1); roadTris.Add(b + 2); roadTris.Add(a + 2);

                // acostamento esquerdo (0-1)
                shoulderTris.Add(a + 0); shoulderTris.Add(b + 0); shoulderTris.Add(b + 1);
                shoulderTris.Add(a + 0); shoulderTris.Add(b + 1); shoulderTris.Add(a + 1);

                // acostamento direito (2-3)
                shoulderTris.Add(a + 2); shoulderTris.Add(b + 2); shoulderTris.Add(b + 3);
                shoulderTris.Add(a + 2); shoulderTris.Add(b + 3); shoulderTris.Add(a + 3);
            }

            Mesh mesh = new Mesh();
            mesh.indexFormat = verts.Count > 65000
                ? UnityEngine.Rendering.IndexFormat.UInt32
                : UnityEngine.Rendering.IndexFormat.UInt16;

            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(roadTris, 0);
            mesh.SetTriangles(shoulderTris, 1);
            mesh.RecalculateBounds();
            mesh.RecalculateNormals();
            return mesh;
        }

        /// <summary>
        /// Um único trecho de pista entre dois nós, como objeto separado.
        /// Usado nos trechos destrutíveis (a ponte que cai em pedaços).
        /// Vértices em espaço local, centrados no pivô devolvido.
        /// </summary>
        public static Mesh BuildRoadChunk(Vector3 a, Vector3 ta, Vector3 b, Vector3 tb,
                                          float width, float thickness, out Vector3 pivot)
        {
            float half = width * 0.5f;
            Vector3 ra = Vector3.Cross(Vector3.up, ta).normalized;
            Vector3 rb = Vector3.Cross(Vector3.up, tb).normalized;

            Vector3 center = (a + b) * 0.5f;
            pivot = center;

            Vector3[] top = new Vector3[]
            {
                a - ra * half, a + ra * half,
                b - rb * half, b + rb * half
            };

            Vector3[] bottom = new Vector3[4];
            for (int i = 0; i < 4; i++) bottom[i] = top[i] + Vector3.down * thickness;

            List<Vector3> verts = new List<Vector3>(24);
            List<int> tris = new List<int>(36);
            List<Vector2> uvs = new List<Vector2>(24);

            // helper local
            System.Action<Vector3, Vector3, Vector3, Vector3> quad = (p0, p1, p2, p3) =>
            {
                int baseIndex = verts.Count;
                verts.Add(p0 - center); verts.Add(p1 - center); verts.Add(p2 - center); verts.Add(p3 - center);
                uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(1, 0));
                uvs.Add(new Vector2(1, 1)); uvs.Add(new Vector2(0, 1));
                tris.Add(baseIndex); tris.Add(baseIndex + 2); tris.Add(baseIndex + 1);
                tris.Add(baseIndex); tris.Add(baseIndex + 3); tris.Add(baseIndex + 2);
            };

            quad(top[0], top[1], top[3], top[2]);              // topo
            quad(bottom[2], bottom[3], bottom[1], bottom[0]);  // base
            quad(top[0], top[2], bottom[2], bottom[0]);        // lateral esquerda
            quad(top[3], top[1], bottom[1], bottom[3]);        // lateral direita
            quad(top[1], top[0], bottom[0], bottom[1]);        // ponta A
            quad(top[2], top[3], bottom[3], bottom[2]);        // ponta B

            Mesh mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Paredes invisíveis (ou visíveis) nas bordas da pista. Mantém o clima
        /// de kart: você bate e volta, não cai do mapa a cada curva.
        /// </summary>
        public static Mesh BuildWalls(IList<Vector3> points, IList<Vector3> tangents,
                                      float width, float height, bool closed)
        {
            return BuildWalls(points, tangents, width, height, closed, null);
        }

        /// <summary>
        /// Paredes de borda com buracos: <paramref name="skipBase"/> recebe a base de
        /// cada vértice de parede e devolve true onde a parede NÃO deve existir (por
        /// exemplo, onde um desvio sai do traçado e a parede fecharia a passagem).
        /// </summary>
        public static Mesh BuildWalls(IList<Vector3> points, IList<Vector3> tangents,
                                      float width, float height, bool closed,
                                      System.Func<Vector3, bool> skipBase)
        {
            int n = points.Count;
            if (n < 2) return null;

            int rings = closed ? n : n - 1;
            float half = width * 0.5f;

            List<Vector3> verts = new List<Vector3>(n * 4);
            List<int> tris = new List<int>(rings * 12);

            for (int i = 0; i < n; i++)
            {
                Vector3 p = points[i];
                Vector3 r = Vector3.Cross(Vector3.up, tangents[i]).normalized;

                verts.Add(p - r * half);                      // 0 base esquerda
                verts.Add(p - r * half + Vector3.up * height);// 1 topo esquerda
                verts.Add(p + r * half);                      // 2 base direita
                verts.Add(p + r * half + Vector3.up * height);// 3 topo direita
            }

            bool[] skip = new bool[verts.Count];
            if (skipBase != null)
                for (int v = 0; v < verts.Count; v += 2)
                    skip[v] = skipBase(verts[v]);

            for (int i = 0; i < rings; i++)
            {
                int a = i * 4;
                int b = ((i + 1) % n) * 4;

                // parede esquerda (normal para dentro)
                if (!skip[a + 0] && !skip[b + 0])
                {
                    tris.Add(a + 0); tris.Add(a + 1); tris.Add(b + 1);
                    tris.Add(a + 0); tris.Add(b + 1); tris.Add(b + 0);
                }

                // parede direita (normal para dentro)
                if (!skip[a + 2] && !skip[b + 2])
                {
                    tris.Add(a + 2); tris.Add(b + 2); tris.Add(b + 3);
                    tris.Add(a + 2); tris.Add(b + 3); tris.Add(a + 3);
                }
            }

            if (tris.Count == 0) return null;

            Mesh mesh = new Mesh();
            mesh.indexFormat = verts.Count > 65000
                ? UnityEngine.Rendering.IndexFormat.UInt32
                : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Chão simples: um quadrado grande subdividido (aceita iluminação decente).</summary>
        public static Mesh BuildGround(float size, int divisions, float y)
        {
            return BuildGround(size, size, divisions, y);
        }

        /// <summary>
        /// Chão retangular. Serve para o chão TERMINAR de propósito em algum lugar —
        /// no porto a terra acaba no cais e depois é água, e um quadrado gigante
        /// cobriria o mar inteiro.
        /// </summary>
        public static Mesh BuildGround(float sizeX, float sizeZ, int divisions, float y)
        {
            divisions = Mathf.Max(1, divisions);
            int v = divisions + 1;

            List<Vector3> verts = new List<Vector3>(v * v);
            List<Vector2> uvs = new List<Vector2>(v * v);
            List<int> tris = new List<int>(divisions * divisions * 6);

            float stepX = sizeX / divisions;
            float stepZ = sizeZ / divisions;
            float offsetX = sizeX * 0.5f;
            float offsetZ = sizeZ * 0.5f;

            // 40 repetições no lado maior, as duas direções na MESMA escala. Normalizar
            // cada eixo por conta própria esticaria a textura num chão retangular.
            float uvScale = 40f / Mathf.Max(sizeX, sizeZ);

            for (int z = 0; z < v; z++)
            {
                for (int x = 0; x < v; x++)
                {
                    verts.Add(new Vector3(x * stepX - offsetX, y, z * stepZ - offsetZ));
                    uvs.Add(new Vector2(x * stepX * uvScale, z * stepZ * uvScale));
                }
            }

            for (int z = 0; z < divisions; z++)
            {
                for (int x = 0; x < divisions; x++)
                {
                    int i = z * v + x;
                    tris.Add(i); tris.Add(i + v); tris.Add(i + v + 1);
                    tris.Add(i); tris.Add(i + v + 1); tris.Add(i + 1);
                }
            }

            Mesh mesh = new Mesh();
            mesh.indexFormat = verts.Count > 65000
                ? UnityEngine.Rendering.IndexFormat.UInt32
                : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Calçada com meio-fio dos dois lados da pista, acompanhando a curva.
        ///
        /// É o que faz o asfalto "terminar" em algum lugar: sem isso a fita de pista
        /// morre direto no chão e a rua não lê como rua. Perfil, de dentro para fora:
        /// face do meio-fio (vertical), topo da calçada (horizontal) e uma saia que
        /// desce para o chão, para a laje não parecer flutuando.
        /// </summary>
        public static Mesh BuildSidewalkRibbon(IList<Vector3> points, IList<Vector3> tangents,
                                               float innerOffset, float width,
                                               float curbHeight, float skirtDepth,
                                               bool closed, bool leftSide, bool rightSide)
        {
            int n = points.Count;
            if (n < 2 || (!leftSide && !rightSide)) return null;

            int rings = closed ? n : n - 1;

            List<Vector3> verts = new List<Vector3>(n * 8);
            List<Vector2> uvs = new List<Vector2>(n * 8);
            List<int> tris = new List<int>(rings * 36);

            // quantos lados realmente entram na malha (define o passo entre anéis)
            int sides = (leftSide ? 1 : 0) + (rightSide ? 1 : 0);
            int stride = sides * 4;

            float distance = 0f;

            for (int i = 0; i < n; i++)
            {
                Vector3 p = points[i];
                Vector3 r = Vector3.Cross(Vector3.up, tangents[i]).normalized;

                if (i > 0) distance += Vector3.Distance(points[i - 1], p);
                float v = distance / 4f;

                for (int s = 0; s < 2; s++)
                {
                    bool isLeft = s == 0;
                    if (isLeft && !leftSide) continue;
                    if (!isLeft && !rightSide) continue;

                    float sign = isLeft ? -1f : 1f;
                    Vector3 dir = r * sign;

                    verts.Add(p + dir * innerOffset);                                        // 0 pé do meio-fio
                    verts.Add(p + dir * innerOffset + Vector3.up * curbHeight);              // 1 topo do meio-fio
                    verts.Add(p + dir * (innerOffset + width) + Vector3.up * curbHeight);    // 2 borda externa
                    verts.Add(p + dir * (innerOffset + width) + Vector3.down * skirtDepth);  // 3 saia

                    uvs.Add(new Vector2(0f, v));
                    uvs.Add(new Vector2(curbHeight / 4f, v));
                    uvs.Add(new Vector2((curbHeight + width) / 4f, v));
                    uvs.Add(new Vector2((curbHeight + width + skirtDepth) / 4f, v));
                }
            }

            for (int i = 0; i < rings; i++)
            {
                int a = i * stride;
                int b = ((i + 1) % n) * stride;

                for (int s = 0; s < sides; s++)
                {
                    int ao = a + s * 4;
                    int bo = b + s * 4;

                    // a ordem dos triângulos espelha entre esquerda e direita para
                    // que as normais apontem sempre para fora
                    bool flip = leftSide && s == 0;

                    Strip(tris, ao + 0, ao + 1, bo + 0, bo + 1, flip); // face do meio-fio
                    Strip(tris, ao + 1, ao + 2, bo + 1, bo + 2, flip); // topo
                    Strip(tris, ao + 2, ao + 3, bo + 2, bo + 3, flip); // saia
                }
            }

            Mesh mesh = new Mesh();
            mesh.indexFormat = verts.Count > 65000
                ? UnityEngine.Rendering.IndexFormat.UInt32
                : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void Strip(List<int> tris, int a0, int a1, int b0, int b1, bool flip)
        {
            if (flip)
            {
                tris.Add(a0); tris.Add(b1); tris.Add(a1);
                tris.Add(a0); tris.Add(b0); tris.Add(b1);
            }
            else
            {
                tris.Add(a0); tris.Add(a1); tris.Add(b1);
                tris.Add(a0); tris.Add(b1); tris.Add(b0);
            }
        }

        /// <summary>
        /// Uma única malha com várias lajes retangulares (topo + laterais). Usada nos
        /// quarteirões: 200 quadras viram um objeto só em vez de 200.
        /// </summary>
        public static Mesh BuildSlabField(IList<Bounds> slabs, float uvScale = 0.25f)
        {
            if (slabs == null || slabs.Count == 0) return null;

            List<Vector3> verts = new List<Vector3>(slabs.Count * 20);
            List<Vector2> uvs = new List<Vector2>(slabs.Count * 20);
            List<int> tris = new List<int>(slabs.Count * 30);

            for (int i = 0; i < slabs.Count; i++)
            {
                Bounds b = slabs[i];
                Vector3 mn = b.min;
                Vector3 mx = b.max;

                // topo
                AddQuad(verts, uvs, tris,
                    new Vector3(mn.x, mx.y, mn.z), new Vector3(mn.x, mx.y, mx.z),
                    new Vector3(mx.x, mx.y, mx.z), new Vector3(mx.x, mx.y, mn.z), uvScale);

                // laterais
                AddQuad(verts, uvs, tris,
                    new Vector3(mn.x, mn.y, mn.z), new Vector3(mn.x, mx.y, mn.z),
                    new Vector3(mx.x, mx.y, mn.z), new Vector3(mx.x, mn.y, mn.z), uvScale);
                AddQuad(verts, uvs, tris,
                    new Vector3(mx.x, mn.y, mx.z), new Vector3(mx.x, mx.y, mx.z),
                    new Vector3(mn.x, mx.y, mx.z), new Vector3(mn.x, mn.y, mx.z), uvScale);
                AddQuad(verts, uvs, tris,
                    new Vector3(mn.x, mn.y, mx.z), new Vector3(mn.x, mx.y, mx.z),
                    new Vector3(mn.x, mx.y, mn.z), new Vector3(mn.x, mn.y, mn.z), uvScale);
                AddQuad(verts, uvs, tris,
                    new Vector3(mx.x, mn.y, mn.z), new Vector3(mx.x, mx.y, mn.z),
                    new Vector3(mx.x, mx.y, mx.z), new Vector3(mx.x, mn.y, mx.z), uvScale);
            }

            Mesh mesh = new Mesh();
            mesh.indexFormat = verts.Count > 65000
                ? UnityEngine.Rendering.IndexFormat.UInt32
                : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddQuad(List<Vector3> verts, List<Vector2> uvs, List<int> tris,
                                    Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float uvScale)
        {
            int i = verts.Count;
            verts.Add(p0); verts.Add(p1); verts.Add(p2); verts.Add(p3);

            // UV no plano do mundo: as juntas continuam de laje para laje
            uvs.Add(new Vector2(p0.x, p0.z) * uvScale);
            uvs.Add(new Vector2(p1.x, p1.z) * uvScale);
            uvs.Add(new Vector2(p2.x, p2.z) * uvScale);
            uvs.Add(new Vector2(p3.x, p3.z) * uvScale);

            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
            tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
        }

        /// <summary>Caixa simples usada em pilares, blocos e tapumes improvisados.</summary>
        public static GameObject BuildBox(string name, Vector3 center, Vector3 size,
                                          Quaternion rotation, Material material, Transform parent,
                                          bool collider = true)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, true);
            go.transform.SetPositionAndRotation(center, rotation);
            go.transform.localScale = size;

            if (material != null)
                go.GetComponent<MeshRenderer>().sharedMaterial = material;

            if (!collider)
            {
                Collider c = go.GetComponent<Collider>();
                if (c != null) Object.DestroyImmediate(c);
            }

            return go;
        }
    }
}
