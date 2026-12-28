using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Gasoline.AI;
using Gasoline.Core;
using Gasoline.Spawn;

namespace Gasoline.EditorTools
{
    /// <summary>Assets de configuração que os mapas gerados compartilham.</summary>
    public class GasolineConfigAssets
    {
        public RaceConfig raceConfig;
        public VehicleCatalog vehicleCatalog;
        public TrackCatalog trackCatalog;
        public AIDriverProfile easy;
        public AIDriverProfile normal;
        public AIDriverProfile hard;
        public AIDriverProfile insane;
    }

    /// <summary>
    /// Preparação do projeto para o sistema de corrida. Tudo idempotente: rodar de
    /// novo não duplica nem sobrescreve ajustes manuais nos assets existentes.
    /// </summary>
    public static class GasolineProjectSetup
    {
        public const string ConfigFolder = "Assets/Generated/Config";

        private static readonly string[] RequiredLayers = new string[] { "Drivable", "Vehicle" };

        // ------------------------------------------------------------------
        // Layers
        // ------------------------------------------------------------------

        public static void EnsureLayers()
        {
            SerializedObject tagManager = new SerializedObject(
                AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);

            SerializedProperty layers = tagManager.FindProperty("layers");
            if (layers == null) return;

            for (int r = 0; r < RequiredLayers.Length; r++)
            {
                string wanted = RequiredLayers[r];
                bool exists = false;

                for (int i = 0; i < layers.arraySize; i++)
                    if (layers.GetArrayElementAtIndex(i).stringValue == wanted) { exists = true; break; }

                if (exists) continue;

                // slots 0-7 são reservados pela Unity
                for (int i = 8; i < layers.arraySize; i++)
                {
                    SerializedProperty slot = layers.GetArrayElementAtIndex(i);
                    if (string.IsNullOrEmpty(slot.stringValue))
                    {
                        slot.stringValue = wanted;
                        Debug.Log("[MapGen] Layer criada: " + wanted + " (índice " + i + ")");
                        break;
                    }
                }
            }

            tagManager.ApplyModifiedProperties();
        }

        // ------------------------------------------------------------------
        // Assets de configuração
        // ------------------------------------------------------------------

        public static GasolineConfigAssets EnsureConfigAssets()
        {
            MapAssets.EnsureFolder(ConfigFolder);

            GasolineConfigAssets result = new GasolineConfigAssets();

            result.easy = EnsureAIProfile("AI_Easy", "Tranquilo", 0.78f, 0.65f, 0.18f, 18f, 0.2f, 0.04f);
            result.normal = EnsureAIProfile("AI_Normal", "Normal", 0.92f, 0.85f, 0.08f, 14f, 0.15f, 0.1f);
            result.hard = EnsureAIProfile("AI_Hard", "Difícil", 1f, 1.05f, 0.04f, 12f, 0.1f, 0.06f);
            result.insane = EnsureAIProfile("AI_Insane", "Insano", 1.08f, 1.3f, 0.01f, 10f, 0.05f, 0.03f);

            result.vehicleCatalog = EnsureVehicleCatalog();
            result.trackCatalog = EnsureTrackCatalog();
            result.raceConfig = EnsureRaceConfig(result);

            AssetDatabase.SaveAssets();
            return result;
        }

        private static T Load<T>(string name) where T : ScriptableObject
        {
            return AssetDatabase.LoadAssetAtPath<T>(ConfigFolder + "/" + name + ".asset");
        }

        private static T Create<T>(string name) where T : ScriptableObject
        {
            T asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, ConfigFolder + "/" + name + ".asset");
            return asset;
        }

        private static AIDriverProfile EnsureAIProfile(string assetName, string label,
                                                       float speed, float confidence, float mistake,
                                                       float lookAhead, float catchUp, float handicap)
        {
            AIDriverProfile profile = Load<AIDriverProfile>(assetName);
            if (profile != null) return profile;

            profile = Create<AIDriverProfile>(assetName);
            profile.profileName = label;
            profile.speedMultiplier = speed;
            profile.cornerConfidence = confidence;
            profile.mistakeChance = mistake;
            profile.lookAhead = lookAhead;
            profile.catchUpBoost = catchUp;
            profile.leadHandicap = handicap;
            profile.rubberBanding = true;
            profile.avoidDistance = 12f;
            profile.avoidStrength = 0.6f;
            profile.driftAngle = 45f;
            profile.steerNoise = 0.05f;

            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static VehicleCatalog EnsureVehicleCatalog()
        {
            VehicleCatalog catalog = Load<VehicleCatalog>("VehicleCatalog");
            if (catalog != null) return catalog;

            catalog = Create<VehicleCatalog>("VehicleCatalog");

            AddVehicle(catalog, "hatchback", "Hatchback", "Assets/Prefabs/Car/Hatchback car.prefab");
            AddVehicle(catalog, "sedan", "Sedan", "Assets/Prefabs/Car/Sedan car.prefab");

            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        private static void AddVehicle(VehicleCatalog catalog, string id, string label, string prefabPath)
        {
            GameObject prefab = MapAssets.Prefab(prefabPath);
            if (prefab == null) return;

            VehicleEntry entry = new VehicleEntry();
            entry.vehicleId = id;
            entry.displayName = label;
            entry.prefab = prefab;
            catalog.vehicles.Add(entry);
        }

        private static TrackCatalog EnsureTrackCatalog()
        {
            TrackCatalog catalog = Load<TrackCatalog>("TrackCatalog");
            if (catalog != null) return catalog;

            catalog = Create<TrackCatalog>("TrackCatalog");
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        private static RaceConfig EnsureRaceConfig(GasolineConfigAssets assets)
        {
            RaceConfig config = Load<RaceConfig>("RaceConfig_Default");
            if (config != null)
            {
                // só completa referências vazias, sem mexer no que foi ajustado à mão
                if (config.vehicleCatalog == null) config.vehicleCatalog = assets.vehicleCatalog;
                if (config.normalProfile == null) config.normalProfile = assets.normal;
                if (config.easyProfile == null) config.easyProfile = assets.easy;
                if (config.hardProfile == null) config.hardProfile = assets.hard;
                if (config.insaneProfile == null) config.insaneProfile = assets.insane;
                EditorUtility.SetDirty(config);
                return config;
            }

            config = Create<RaceConfig>("RaceConfig_Default");
            config.laps = 3;
            config.countdownSeconds = 3f;
            config.gridSize = 6;
            config.humanSlots = 1;
            config.difficulty = AIDifficulty.Normal;
            config.vehicleCatalog = assets.vehicleCatalog;
            config.easyProfile = assets.easy;
            config.normalProfile = assets.normal;
            config.hardProfile = assets.hard;
            config.insaneProfile = assets.insane;
            config.autoRespawn = true;
            config.stuckSeconds = 4f;

            EditorUtility.SetDirty(config);
            return config;
        }

        // ------------------------------------------------------------------
        // Catálogo de pistas
        // ------------------------------------------------------------------

        /// <summary>
        /// Registra a pista recarregando o catálogo do disco.
        ///
        /// Importante: o TrackCatalog não é referenciado por nenhum objeto de cena,
        /// então o Unity descarrega a instância quando uma cena nova é aberta. Uma
        /// referência guardada de antes do NewScene vira "null destruído" e o
        /// registro se perderia em silêncio — por isso sempre recarregamos aqui.
        /// </summary>
        public static void RegisterTrackInCatalog(MapBlueprint bp)
        {
            TrackCatalog catalog = Load<TrackCatalog>("TrackCatalog");
            if (catalog == null) catalog = EnsureTrackCatalog();
            RegisterTrackInCatalog(catalog, bp);
        }

        public static void RegisterTrackInCatalog(TrackCatalog catalog, MapBlueprint bp)
        {
            if (catalog == null || bp == null) return;

            TrackCatalogEntry entry = catalog.Find(bp.trackId);
            if (entry == null)
            {
                entry = new TrackCatalogEntry();
                catalog.tracks.Add(entry);
            }

            entry.trackId = bp.trackId;
            entry.displayName = bp.displayName;
            entry.sceneName = bp.sceneName;
            entry.description = bp.description;
            entry.signatureEvent = bp.signatureEvent;
            entry.recommendedLaps = bp.laps;
            entry.pointToPoint = bp.pointToPoint;
            entry.unlocked = true;

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssetIfDirty(catalog);
        }
    }
}
