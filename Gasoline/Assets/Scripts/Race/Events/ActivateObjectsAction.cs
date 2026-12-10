using System.Collections;
using UnityEngine;
using Gasoline.Core;
using Gasoline.Track;

namespace Gasoline.Events
{
    /// <summary>Liga e desliga objetos. A ação mais simples e a mais usada.</summary>
    public class ActivateObjectsAction : TrackAction
    {
        public GameObject[] activate = new GameObject[0];
        public GameObject[] deactivate = new GameObject[0];

        protected override void Execute()
        {
            for (int i = 0; i < activate.Length; i++)
                if (activate[i] != null) activate[i].SetActive(true);

            for (int i = 0; i < deactivate.Length; i++)
                if (deactivate[i] != null) deactivate[i].SetActive(false);
        }

        public override void Revert()
        {
            for (int i = 0; i < activate.Length; i++)
                if (activate[i] != null) activate[i].SetActive(false);

            for (int i = 0; i < deactivate.Length; i++)
                if (deactivate[i] != null) deactivate[i].SetActive(true);
        }
    }
}
