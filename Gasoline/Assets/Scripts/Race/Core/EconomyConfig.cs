using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gasoline.Core
{
    /// <summary>
    /// Prêmios e preços, todos num asset só: Assets/Resources/Economia.asset. É também a lista que
    /// transforma o id salvo no aparelho de volta em item. Item fora da lista, ou com preço 0, é grátis.
    /// </summary>
    public class EconomyConfig : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public ItemData item;
            [Min(0)] public int price;
        }

        [Tooltip("Moedas por colocação: o primeiro número é o 1º lugar. Depois do fim da lista vale o último.")]
        public int[] rewardByPlace = { 500, 350, 250, 180, 130, 100 };
        public List<Entry> items = new List<Entry>();

        [Header("Torneio")]
        [Min(1)] public int tournamentRaces = 4;
        [Tooltip("Pontos por colocação em cada corrida. Depois do fim da lista vale 0.")]
        public int[] tournamentPoints = { 10, 7, 5, 3, 2, 1 };
        [Tooltip("Moedas extras no fim do torneio, por colocação final. Depois do fim da lista vale 0.")]
        public int[] tournamentBonus = { 1500, 700, 300 };

        private static EconomyConfig _instance;
        public static EconomyConfig Instance
        {
            get
            {
                if (_instance == null) _instance = Resources.Load<EconomyConfig>("Economia");
                return _instance;
            }
        }

        public static int RewardFor(int place)
        {
            int[] r = Instance != null ? Instance.rewardByPlace : null;
            return r == null || r.Length == 0 || place < 1 ? 0 : r[Mathf.Min(place, r.Length) - 1];
        }

        public static int PointsFor(int place) { return At(Instance != null ? Instance.tournamentPoints : null, place); }
        public static int TournamentBonusFor(int place) { return At(Instance != null ? Instance.tournamentBonus : null, place); }
        private static int At(int[] list, int place) { return list == null || place < 1 || place > list.Length ? 0 : list[place - 1]; }

        public static int PriceOf(ItemData item)
        {
            if (item == null || Instance == null) return 0;
            foreach (Entry e in Instance.items) if (e.item == item) return e.price;
            return 0;
        }

        /// <summary>Item pelo id salvo (o nome do arquivo).</summary>
        public static ItemData Find(string id)
        {
            if (Instance == null) return null;
            foreach (Entry e in Instance.items) if (e.item != null && e.item.name == id) return e.item;
            return null;
        }
    }
}
