using TMPro;
using UnityEngine;

namespace Gasoline.UI
{
    /// <summary>Saldo de moedas do jogador, sempre atual.</summary>
    public class CoinsLabel : MonoBehaviour
    {
        public TextMeshProUGUI label;

        private void OnEnable() { PlayerDatabase.CoinsChanged += Show; Show(PlayerDatabase.Coins); }
        private void OnDisable() { PlayerDatabase.CoinsChanged -= Show; }

        private void Show(int coins) { label.text = PlayerDatabase.Format(coins); }
    }
}
