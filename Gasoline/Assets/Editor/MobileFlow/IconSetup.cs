using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Ícone do app: carro clássico atravessando a parede. As imagens saem de ArtSource/Icone/icone.py (Blender) e monta.ps1.
    /// No Android moderno são duas camadas (parede e carro); nos outros tamanhos, a imagem inteira.
    /// </summary>
    public static class IconSetup
    {
        private const string Dir = "Assets/Textures/Icone/";

        [MenuItem("Gasoline/Fluxo mobile/Aplicar o ícone do app", false, 85)]
        public static void Apply()
        {
            Texture2D full = Import("icone", false), back = Import("icone_fundo", false), front = Import("icone_frente", true);
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { full }, IconKind.Any);
            foreach (PlatformIconKind kind in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android))
            {
                PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
                foreach (PlatformIcon i in icons)
                    if (i.minLayerCount >= 2) i.SetTextures(back, front);
                    else i.SetTextures(full);
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
                Debug.Log("[Icone] " + kind + ": " + icons.Length + " tamanhos");
            }
            AssetDatabase.SaveAssets();
        }

        private static Texture2D Import(string name, bool alpha)
        {
            string path = Dir + name + ".png";
            AssetDatabase.ImportAsset(path);
            TextureImporter imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Default;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = alpha;
            imp.maxTextureSize = 2048;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
