using TMPro;
using UnityEngine;

namespace Gasoline.UI
{
    /// <summary>Saldo de moedas do jogador, sempre atual.</summary>
    public class CoinsLabel : MonoBehaviour
    {
        public TextMeshProUGUI label;

        private int _shown;

        private void OnEnable()
        {
            PlayerDatabase.CoinsChanged += Show;
            _shown = PlayerDatabase.Coins;
            label.text = PlayerDatabase.Format(_shown);
        }

        private void OnDisable() { PlayerDatabase.CoinsChanged -= Show; }

        /// <summary>O número corre até o saldo novo, para se ver quanto saiu ou entrou.</summary>
        private void Show(int coins)
        {
            UIMotion.Count(label, _shown, coins, PlayerDatabase.Format, 0.6f);
            UIMotion.Punch(transform, 0.12f);
            _shown = coins;
        }
    }
}
