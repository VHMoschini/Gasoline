using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Menu do Editor para gerar os mapas. Cada item reconstrói a cena inteira a
    /// partir do blueprint, então você pode ajustar o traçado no código e regerar
    /// sem perder nada — ajustes feitos à mão na cena são sobrescritos de propósito.
    /// </summary>
    public static class GasolineMapMenu
    {
        private const string Menu = "Gasoline/Mapas/";

        public static MapBlueprint[] AllBlueprints()
        {
            return new MapBlueprint[]
            {
                BlueprintDowntown.Create(),
                BlueprintHarbor.Create(),
                BlueprintOverpass.Create()
            };
        }

        [MenuItem(Menu + "Gerar os 3 mapas", false, 0)]
        public static void GenerateAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (!EditorUtility.DisplayDialog(
                    "Gerar os 3 mapas",
                    "Isto cria/sobrescreve:\n\n" +
                    "  • GS_Map_01_Downtown\n" +
                    "  • GS_Map_02_Harbor\n" +
                    "  • GS_Map_03_Overpass\n\n" +
                    "As cenas são reconstruídas do zero a partir dos blueprints.\n" +
                    "Continuar?",
                    "Gerar", "Cancelar"))
                return;

            MapAssets.ClearCache();
            MapBlueprint[] blueprints = AllBlueprints();
            List<string> built = new List<string>();

            try
            {
                for (int i = 0; i < blueprints.Length; i++)
                {
                    EditorUtility.DisplayProgressBar("Gasoline",
                        "Gerando " + blueprints[i].displayName + "...",
                        (float)i / blueprints.Length);

                    string path = MapBuilder.Build(blueprints[i]);
                    if (path != null) built.Add(path);
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            AssetDatabase.Refresh();

            Debug.Log("[MapGen] Concluído. " + built.Count + " mapa(s) gerado(s). " +
                      "Catálogo e configs em " + GasolineProjectSetup.ConfigFolder);

            EditorUtility.DisplayDialog("Gasoline",
                built.Count + " mapa(s) gerado(s) e adicionado(s) ao Build Settings.\n\n" +
                "Abra uma das cenas e dê Play.", "Beleza");
        }

        /// <summary>
        /// Versão sem diálogos, para rodar fora do Editor:
        /// Unity.exe -batchmode -quit -projectPath . -executeMethod Gasoline.EditorTools.GasolineMapMenu.GenerateAllBatch
        /// </summary>
        public static void GenerateAllBatch()
        {
            MapAssets.ClearCache();
            MapBlueprint[] blueprints = AllBlueprints();
            int ok = 0;

            for (int i = 0; i < blueprints.Length; i++)
            {
                Debug.Log("[MapGen] >>> Gerando " + blueprints[i].displayName);
                string path = MapBuilder.Build(blueprints[i]);
                if (path != null) ok++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MapGen] BATCH OK: " + ok + "/" + blueprints.Length + " mapas gerados.");
        }

        [MenuItem(Menu + "Gerar só o Mapa 1 - Circuito Centro", false, 20)]
        public static void GenerateDowntown() { BuildOne(BlueprintDowntown.Create()); }

        [MenuItem(Menu + "Gerar só o Mapa 2 - Doca Sul", false, 21)]
        public static void GenerateHarbor() { BuildOne(BlueprintHarbor.Create()); }

        [MenuItem(Menu + "Gerar só o Mapa 3 - Rodovia Industrial", false, 22)]
        public static void GenerateOverpass() { BuildOne(BlueprintOverpass.Create()); }

        private static void BuildOne(MapBlueprint bp)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            MapAssets.ClearCache();
            string path = MapBuilder.Build(bp);

            if (path != null)
            {
                AssetDatabase.Refresh();
                Debug.Log("[MapGen] " + bp.displayName + " pronto: " + path);
            }
        }

        [MenuItem(Menu + "Preparar projeto (layers + configs + build settings)", false, 60)]
        public static void SetupOnly()
        {
            GasolineProjectSetup.EnsureLayers();
            GasolineProjectSetup.EnsureConfigAssets();

            int registered = RegisterExistingMapScenes();

            AssetDatabase.SaveAssets();

            Debug.Log("[MapGen] Projeto preparado. Assets em " + GasolineProjectSetup.ConfigFolder +
                      " | cenas no Build Settings: " + registered);

            EditorUtility.DisplayDialog("Gasoline",
                "Layers criadas, assets de configuração prontos em:\n" +
                GasolineProjectSetup.ConfigFolder + "\n\n" +
                registered + " cena(s) de mapa registrada(s) no Build Settings.", "OK");
        }

        /// <summary>
        /// Garante que as cenas de mapa já existentes no disco estejam no Build
        /// Settings. Útil quando as cenas chegaram de fora (merge, outra máquina).
        /// </summary>
        private static int RegisterExistingMapScenes()
        {
            MapBlueprint[] blueprints = AllBlueprints();
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            int added = 0;

            for (int i = 0; i < blueprints.Length; i++)
            {
                string path = MapBuilder.ScenesFolder + blueprints[i].sceneName + ".unity";
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null) continue;

                bool present = false;
                for (int s = 0; s < scenes.Count; s++)
                    if (scenes[s].path == path) { present = true; break; }

                if (present) continue;

                scenes.Add(new EditorBuildSettingsScene(path, true));
                added++;
            }

            if (added > 0) EditorBuildSettings.scenes = scenes.ToArray();
            return added;
        }

        [MenuItem(Menu + "Selecionar o catálogo de pistas", false, 61)]
        public static void SelectCatalog()
        {
            Object catalog = AssetDatabase.LoadAssetAtPath<Object>(
                GasolineProjectSetup.ConfigFolder + "/TrackCatalog.asset");

            if (catalog == null)
            {
                SetupOnly();
                catalog = AssetDatabase.LoadAssetAtPath<Object>(
                    GasolineProjectSetup.ConfigFolder + "/TrackCatalog.asset");
            }

            Selection.activeObject = catalog;
            EditorGUIUtility.PingObject(catalog);
        }
    }
}
