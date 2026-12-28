using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gasoline.Spawn
{
    [Serializable]
    public class VehicleEntry
    {
        public string vehicleId = "hatchback";
        public string displayName = "Hatchback";
        public GameObject prefab;
        [Tooltip("Carro montado no prefab pelo CarModel. Vazio = o prefab como está.")]
        public Gasoline.Cars.CarModelData model;
        [Tooltip("Adesivo dos rivais (vazio = de série).")]
        public ItemData[] aiLiveryItems = new ItemData[0];
        public Color livery = Color.white;

        [Tooltip("Multiplicador aplicado na velocidade máxima do prefab (balanceamento rápido).")]
        [Range(0.5f, 1.5f)] public float speedTuning = 1f;

        public bool availableToAI = true;
        public bool availableToPlayer = true;
    }

    /// <summary>
    /// Catálogo de carros jogáveis e de IA. Adicionar um carro novo ao jogo
    /// é adicionar uma linha aqui — o spawner e a grid se ajustam sozinhos.
    /// Criar com: Assets > Create > Gasoline > Vehicle Catalog.
    /// </summary>
    [CreateAssetMenu(menuName = "Gasoline/Vehicle Catalog", fileName = "VehicleCatalog")]
    public class VehicleCatalog : ScriptableObject
    {
        public List<VehicleEntry> vehicles = new List<VehicleEntry>();

        [Header("Cores de livery sorteadas para a IA")]
        public Color[] aiLiveries = new Color[]
        {
            new Color(0.9f, 0.2f, 0.2f),
            new Color(0.2f, 0.5f, 0.95f),
            new Color(0.95f, 0.75f, 0.1f),
            new Color(0.25f, 0.8f, 0.4f),
            new Color(0.7f, 0.3f, 0.9f),
            new Color(0.95f, 0.45f, 0.1f)
        };

        [Header("Nomes sorteados para a IA")]
        public string[] aiNames = new string[]
        {
            "Vitor", "Kenji", "Lia", "Mack", "Rosa", "Dex", "Nina", "Caio",
            "Yuri", "Bia", "Zeca", "Tati", "Rico", "Juno", "Sol"
        };

        public VehicleEntry Get(string vehicleId)
        {
            for (int i = 0; i < vehicles.Count; i++)
                if (vehicles[i] != null && vehicles[i].vehicleId == vehicleId) return vehicles[i];
            return null;
        }

        public VehicleEntry GetPlayerDefault()
        {
            for (int i = 0; i < vehicles.Count; i++)
                if (vehicles[i] != null && vehicles[i].prefab != null && vehicles[i].availableToPlayer)
                    return vehicles[i];
            return null;
        }

        public VehicleEntry GetForAI(int index)
        {
            List<VehicleEntry> pool = new List<VehicleEntry>();
            for (int i = 0; i < vehicles.Count; i++)
                if (vehicles[i] != null && vehicles[i].prefab != null && vehicles[i].availableToAI)
                    pool.Add(vehicles[i]);

            if (pool.Count == 0) return null;
            return pool[index % pool.Count];
        }

        public Color LiveryForIndex(int index)
        {
            if (aiLiveries == null || aiLiveries.Length == 0) return Color.white;
            return aiLiveries[index % aiLiveries.Length];
        }

        public string NameForIndex(int index)
        {
            if (aiNames == null || aiNames.Length == 0) return "CPU " + (index + 1);
            return aiNames[index % aiNames.Length];
        }
    }
}
