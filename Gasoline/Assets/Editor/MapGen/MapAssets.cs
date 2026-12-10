using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Resolve prefabs e materiais por caminho, com fallback por nome de arquivo.
    /// Se um asset for renomeado ou movido, o gerador avisa em vez de quebrar.
    /// </summary>
    public static class MapAssets
    {
        public const string City = "Assets/External Assets/PolygonCity/Prefabs/";
        public const string Racer = "Assets/External Assets/PolygonStreetRacer/Prefabs/";
        public const string GeneratedRoot = "Assets/Generated/Maps/";

        private static readonly Dictionary<string, GameObject> _cache = new Dictionary<string, GameObject>();
        private static readonly HashSet<string> _missingReported = new HashSet<string>();

        public static GameObject Prefab(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath)) return null;

            GameObject cached;
            if (_cache.TryGetValue(assetPath, out cached) && cached != null) return cached;

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);

            if (prefab == null)
            {
                string fileName = System.IO.Path.GetFileNameWithoutExtension(assetPath);
                string[] guids = AssetDatabase.FindAssets("\"" + fileName + "\" t:GameObject");
                for (int i = 0; i < guids.Length; i++)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                    if (System.IO.Path.GetFileNameWithoutExtension(path) == fileName)
                    {
                        prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                        break;
                    }
                }
            }

            if (prefab == null && !_missingReported.Contains(assetPath))
            {
                _missingReported.Add(assetPath);
                Debug.LogWarning("[MapGen] Prefab não encontrado: " + assetPath + " (o mapa é gerado sem ele)");
            }

            _cache[assetPath] = prefab;
            return prefab;
        }

        public static GameObject[] Prefabs(params string[] paths)
        {
            List<GameObject> list = new List<GameObject>(paths.Length);
            for (int i = 0; i < paths.Length; i++)
            {
                GameObject p = Prefab(paths[i]);
                if (p != null) list.Add(p);
            }
            return list.ToArray();
        }

        /// <summary>Material criado uma vez e reaproveitado em Assets/Generated/Maps/Materials.</summary>
        public static Material SolidMaterial(string name, Color color, float smoothness = 0.1f, float metallic = 0f)
        {
            string dir = GeneratedRoot + "Materials";
            EnsureFolder(dir);
            string path = dir + "/" + name + ".mat";

            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                existing.color = color;
                return existing;
            }

            Material mat = new Material(Shader.Find("Standard"));
            mat.color = color;
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);

            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        public static Material ProjectMaterial(string assetPath)
        {
            return AssetDatabase.LoadAssetAtPath<Material>(assetPath);
        }

        public static Mesh SaveMesh(Mesh mesh, string mapId, string name)
        {
            string dir = GeneratedRoot + mapId;
            EnsureFolder(dir);
            string path = dir + "/" + name + ".asset";

            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) AssetDatabase.DeleteAsset(path);

            AssetDatabase.CreateAsset(mesh, path);
            return AssetDatabase.LoadAssetAtPath<Mesh>(path);
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;

            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        public static void ClearCache()
        {
            _cache.Clear();
            _missingReported.Clear();
        }
    }
}
