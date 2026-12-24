using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Gasoline.UI;
using Gasoline.Util;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Monta a cena de demonstração <c>GS_Demo</c> a partir do Circuito Centro.
    ///
    /// A demo é uma CÓPIA da cena gerada mais os extras de apresentação (piloto
    /// automático no F1 e a legenda de controles). Regerar o Circuito Centro não
    /// mexe na demo; rode este menu de novo para atualizar.
    /// </summary>
    public static class DemoSceneBuilder
    {
        public const string DemoScenePath = "Assets/Scenes/GS_Demo.unity";
        private const string SourceScenePath = "Assets/Scenes/GS_Map_01_Downtown.unity";

        [MenuItem("Gasoline/Mapas/Montar cena de demo (GS_Demo)", false, 40)]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string path = Build(true);
            if (path != null)
                EditorUtility.DisplayDialog("Gasoline", "Demo pronta em " + path +
                    "\n\nAbra a cena e dê Play. F1 liga o piloto automático.", "Beleza");
        }

        /// <summary>Regenera o Circuito Centro (opcional), copia para GS_Demo e acrescenta os extras.</summary>
        public static string Build(bool regenerateSource)
        {
            if (regenerateSource)
            {
                MapAssets.ClearCache();
                if (MapBuilder.Build(BlueprintDowntown.Create()) == null) return null;
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SourceScenePath) == null)
            {
                Debug.LogError("[Demo] Cena de origem não encontrada: " + SourceScenePath);
                return null;
            }

            AssetDatabase.DeleteAsset(DemoScenePath);
            if (!AssetDatabase.CopyAsset(SourceScenePath, DemoScenePath))
            {
                Debug.LogError("[Demo] Não consegui copiar " + SourceScenePath + " para " + DemoScenePath);
                return null;
            }

            Scene scene = EditorSceneManager.OpenScene(DemoScenePath, OpenSceneMode.Single);
            GameObject root = scene.GetRootGameObjects()[0];
            root.name = "=== DEMO - CIRCUITO CENTRO ===";

            // piloto automático (F1)
            Transform systems = root.transform.Find("SYSTEMS");
            GameObject autopilotGo = new GameObject("DemoAutopilot");
            autopilotGo.transform.SetParent(systems != null ? systems : root.transform, false);
            DemoAutopilot autopilot = autopilotGo.AddComponent<DemoAutopilot>();
            autopilot.autopilotOnStart = false;
            autopilot.toggleKey = KeyCode.F1;

            // Eventos: na demo só existe um humano e ele larga em 6º. Com o alvo padrão (líder)
            // o Colosso derrubaria o viaduto para a IA da frente, longe da câmera. Aqui os
            // gatilhos por distância passam a seguir o JOGADOR LOCAL. Nos mapas gerados o
            // padrão continua sendo o líder (multiplayer). Ver EVENTOS_DE_PISTA.md.
            int retargeted = 0;
            foreach (Gasoline.Events.TrackEventTrigger trigger in
                     Object.FindObjectsByType<Gasoline.Events.TrackEventTrigger>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (trigger.mode != Gasoline.Events.TrackTriggerMode.OnTrackDistance) continue;
                trigger.target = Gasoline.Events.TrackTriggerTarget.LocalPlayer;
                EditorUtility.SetDirty(trigger);
                retargeted++;
            }
            Debug.Log("[Demo] Gatilhos de evento por distância apontados para o jogador local: " + retargeted);

            // legenda de controles no HUD
            RaceHUD hud = Object.FindFirstObjectByType<RaceHUD>(FindObjectsInactive.Include);
            if (hud != null && hud.racePanel != null)
                AddControlsHint(hud.racePanel.transform, hud.lapText);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, DemoScenePath);
            AddToBuildSettings(DemoScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log("[Demo] Cena de demo montada: " + DemoScenePath);
            return DemoScenePath;
        }

        private static void AddControlsHint(Transform parent, TextMeshProUGUI styleFrom)
        {
            GameObject go = new GameObject("ControlsHint");
            go.transform.SetParent(parent, false);

            RectTransform rect = go.AddComponent<RectTransform>();
            // embaixo no centro: o canto esquerdo é do joystick virtual
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 24f);
            rect.sizeDelta = new Vector2(900f, 60f);

            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = "WASD/setas: dirigir   Espaço: freio de mão   F1: piloto automático";
            tmp.fontSize = 26f;
            tmp.alignment = TextAlignmentOptions.Bottom;
            tmp.color = new Color(1f, 1f, 1f, 0.85f);
            tmp.raycastTarget = false;
            if (styleFrom != null)
            {
                tmp.font = styleFrom.font;
                tmp.fontSharedMaterial = styleFrom.fontSharedMaterial;
            }
        }

        private static void AddToBuildSettings(string scenePath)
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int i = 0; i < scenes.Count; i++)
                if (scenes[i].path == scenePath) return;

            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
