using UnityEditor;
using UnityEngine;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Texturas geradas por código para as superfícies do mapa.
    ///
    /// Por que gerar em vez de usar um material do projeto: o Assets/Materials/Asphalt.mat
    /// do demo aponta para a textura xadrez embutida da Unity com tiling 30x30 — numa
    /// pista longa isso vira um tabuleiro roxo. Aqui a pista sai com asfalto, faixas
    /// de bordo, divisórias de faixa e eixo amarelo duplo, tudo alinhado ao UV que o
    /// MeshKit já produz (u = 0..1 na largura, v = distância / uvTileLength).
    /// </summary>
    public static class RoadArt
    {
        private const string Dir = MapAssets.GeneratedRoot + "Materials";

        // ------------------------------------------------------------------
        // Materiais
        // ------------------------------------------------------------------

        /// <summary>Asfalto com sinalização horizontal. uvTileLength do MeshKit = 12 m.</summary>
        public static Material RoadMaterial(string id, Color asphalt)
        {
            Texture2D tex = EnsureTexture("Tex_Road_" + id, 512, 256,
                                          (u, v, rng) => RoadPixel(u, v, rng, asphalt));
            return EnsureMaterial("Road_" + id, tex, Color.white, 0.32f);
        }

        /// <summary>Concreto de calçada com juntas a cada metro.</summary>
        public static Material SidewalkMaterial(string id, Color concrete)
        {
            Texture2D tex = EnsureTexture("Tex_Sidewalk_" + id, 256, 256,
                                          (u, v, rng) => SidewalkPixel(u, v, rng, concrete));
            return EnsureMaterial("Sidewalk_" + id, tex, Color.white, 0.12f);
        }

        /// <summary>Chão da cidade: asfalto de rua comum com juntas largas.</summary>
        public static Material CityGroundMaterial(string id, Color street)
        {
            Texture2D tex = EnsureTexture("Tex_CityGround_" + id, 256, 256,
                                          (u, v, rng) => CityGroundPixel(u, v, rng, street));
            return EnsureMaterial("CityGround_" + id, tex, Color.white, 0.18f);
        }

        // ------------------------------------------------------------------
        // Desenho dos pixels
        // ------------------------------------------------------------------

        private static Color RoadPixel(float u, float v, System.Random rng, Color asphalt)
        {
            // grão do asfalto
            float grain = 0.94f + (float)rng.NextDouble() * 0.12f;
            Color c = asphalt * grain;
            c.a = 1f;

            Color paintWhite = new Color(0.88f, 0.88f, 0.86f);
            Color paintYellow = new Color(0.85f, 0.70f, 0.18f);

            // desgaste: a tinta não é perfeita
            float wear = 0.80f + (float)rng.NextDouble() * 0.20f;

            // faixas de bordo (contínuas)
            if (Band(u, 0.028f, 0.009f) || Band(u, 0.972f, 0.009f))
                return Mix(c, paintWhite, wear);

            // eixo central: amarelo duplo
            if (Band(u, 0.488f, 0.006f) || Band(u, 0.512f, 0.006f))
                return Mix(c, paintYellow, wear);

            // divisórias de faixa, tracejadas (ciclo = 1 tile = 12 m)
            if (Band(u, 0.26f, 0.006f) || Band(u, 0.74f, 0.006f))
            {
                if (v < 0.45f) return Mix(c, paintWhite, wear);
            }

            return c;
        }

        private static Color SidewalkPixel(float u, float v, System.Random rng, Color concrete)
        {
            float grain = 0.95f + (float)rng.NextDouble() * 0.10f;
            Color c = concrete * grain;
            c.a = 1f;

            // juntas da calçada (a textura cobre 4 m, logo 4 placas por eixo)
            float ju = Mathf.Repeat(u * 4f, 1f);
            float jv = Mathf.Repeat(v * 4f, 1f);
            if (ju < 0.025f || jv < 0.025f) return c * 0.82f;

            return c;
        }

        private static Color CityGroundPixel(float u, float v, System.Random rng, Color street)
        {
            float grain = 0.93f + (float)rng.NextDouble() * 0.14f;
            Color c = street * grain;
            c.a = 1f;

            // junta de dilatação: quebra a leitura de "plano infinito"
            if (Mathf.Repeat(u, 1f) < 0.012f || Mathf.Repeat(v, 1f) < 0.012f)
                return c * 0.88f;

            return c;
        }

        private static bool Band(float x, float center, float halfWidth)
        {
            return Mathf.Abs(x - center) < halfWidth;
        }

        private static Color Mix(Color a, Color b, float t)
        {
            return Color.Lerp(a, b, Mathf.Clamp01(t));
        }

        // ------------------------------------------------------------------
        // Infraestrutura
        // ------------------------------------------------------------------

        private delegate Color PixelFunc(float u, float v, System.Random rng);

        private static Texture2D EnsureTexture(string name, int width, int height, PixelFunc fn)
        {
            MapAssets.EnsureFolder(Dir);
            string path = Dir + "/" + name + ".asset";

            Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null) AssetDatabase.DeleteAsset(path);

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, true);
            tex.name = name;
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            tex.anisoLevel = 8;

            // semente fixa: a mesma textura sai igual a cada geração
            System.Random rng = new System.Random(name.GetHashCode());
            Color[] pixels = new Color[width * height];

            for (int y = 0; y < height; y++)
            {
                float v = (y + 0.5f) / height;
                for (int x = 0; x < width; x++)
                {
                    float u = (x + 0.5f) / width;
                    pixels[y * width + x] = fn(u, v, rng);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(true);

            AssetDatabase.CreateAsset(tex, path);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Material EnsureMaterial(string name, Texture2D tex, Color tint, float smoothness)
        {
            MapAssets.EnsureFolder(Dir);
            string path = Dir + "/" + name + ".mat";

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.shader = Shader.Find("Standard");
            mat.color = tint;
            mat.mainTexture = tex;
            mat.mainTextureScale = Vector2.one;
            mat.mainTextureOffset = Vector2.zero;
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);

            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
