using System.Collections;
using UnityEngine;
using Gasoline.Core;
using Gasoline.Track;

namespace Gasoline.Events
{
    /// <summary>
    /// Abre ou fecha uma rota do traçado. Usada em par com o colapso: a ponte cai,
    /// o trecho principal fecha e o desvio abre — IA, checkpoints e posição na
    /// corrida se reorganizam sozinhos.
    /// </summary>
    public class ToggleRouteAction : TrackAction
    {
        [Header("Rota")]
        public TrackDefinition track;
        public string routeId = "detour";
        public bool open = true;

        [Header("Barreiras físicas")]
        [Tooltip("Objetos ativados quando a rota principal é fechada (cones, tapumes, escombros).")]
        public GameObject[] blockers = new GameObject[0];

        [Tooltip("Objetos desativados (grades que fechavam o atalho).")]
        public GameObject[] unblockers = new GameObject[0];

        private void Awake()
        {
            if (track == null) track = FindFirstObjectByType<TrackDefinition>();
        }

        protected override void Execute()
        {
            if (track != null) track.SetRouteOpen(routeId, open);

            for (int i = 0; i < blockers.Length; i++)
                if (blockers[i] != null) blockers[i].SetActive(open);

            for (int i = 0; i < unblockers.Length; i++)
                if (unblockers[i] != null) unblockers[i].SetActive(!open);
        }

        public override void Revert()
        {
            if (track != null) track.SetRouteOpen(routeId, !open);
        }
    }
}
