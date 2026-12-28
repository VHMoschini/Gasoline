using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gasoline.Core
{
    [Serializable]
    public class TrackCatalogEntry
    {
        public string trackId = "track";
        public string displayName = "Pista";
        public string sceneName = "GS_Map_01_Downtown";
        [TextArea(2, 4)] public string description;
        public Sprite preview;

        [Tooltip("Texto curto do evento grandioso, para a tela de seleção.")]
        public string signatureEvent;

        [Min(1)] public int recommendedLaps = 3;
        [Tooltip("Pista sem voltas, da largada até a chegada.")]
        public bool pointToPoint;
        public bool unlocked = true;
    }

    /// <summary>
    /// Lista de mapas do jogo. Adicionar um mapa novo = adicionar uma linha aqui.
    /// Criar com: Assets > Create > Gasoline > Track Catalog.
    /// </summary>
    [CreateAssetMenu(menuName = "Gasoline/Track Catalog", fileName = "TrackCatalog")]
    public class TrackCatalog : ScriptableObject
    {
        public List<TrackCatalogEntry> tracks = new List<TrackCatalogEntry>();

        public TrackCatalogEntry Find(string trackId)
        {
            for (int i = 0; i < tracks.Count; i++)
                if (tracks[i] != null && tracks[i].trackId == trackId) return tracks[i];
            return null;
        }

        public TrackCatalogEntry GetAt(int index)
        {
            if (tracks.Count == 0) return null;
            return tracks[Mathf.Clamp(index, 0, tracks.Count - 1)];
        }
    }
}
