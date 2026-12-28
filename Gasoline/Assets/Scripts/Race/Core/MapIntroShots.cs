using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gasoline.Core
{
    /// <summary>
    /// Cortes de câmera da abertura, por mapa. Fica num asset, fora da cena, para sobreviver quando o
    /// mapa é gerado de novo. O corte final (no carro) é calculado pelo MapIntro e não entra aqui.
    /// </summary>
    [CreateAssetMenu(menuName = "Gasoline/Map Intro Shots", fileName = "MapIntros")]
    public class MapIntroShots : ScriptableObject
    {
        [Serializable]
        public class Shot
        {
            public string caption = "";
            [Min(0.3f)] public float seconds = 1.9f;
            public float fov = 55f;
            public Vector3 from, lookFrom;
            public Vector3 to, lookTo;
        }

        [Serializable]
        public class Track
        {
            public string trackId;
            public List<Shot> shots = new List<Shot>();
        }

        [Tooltip("Duração do corte final, no carro. É também a versão curta, para quem já correu no mapa.")]
        [Min(0.3f)] public float carSeconds = 1.7f;
        public List<Track> tracks = new List<Track>();

        public Track Find(string trackId)
        {
            for (int i = 0; i < tracks.Count; i++)
                if (tracks[i].trackId == trackId) return tracks[i];
            return null;
        }
    }
}
