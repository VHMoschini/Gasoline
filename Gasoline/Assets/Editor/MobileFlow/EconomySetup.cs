using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Gasoline.Core;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Lista de preços. Só acrescenta o que falta: preço mudado à mão no Economia.asset continua valendo.
    /// Item sem preço na lista seria grátis, então rode depois de criar carro ou peça.
    /// </summary>
    public static class EconomySetup
    {
        private const string AssetPath = "Assets/Resources/Economia.asset";

        // todos os carros são equilibrados: o preço é só a ordem em que aparecem
        private static readonly Dictionary<string, int> Cars = new Dictionary<string, int>
        {
            { "Carro_antigo", 0 }, { "Carro_tijolo", 800 }, { "Carro_marmita", 1000 }, { "Carro_cacamba", 1200 }, { "Carro_fumaca", 1500 },
            { "Carro_serra", 1800 }, { "Carro_trovao", 2200 }, { "Carro_cunha", 2600 }, { "Carro_brutal", 3000 }, { "Carro_turbina", 3500 }
        };

        [MenuItem("Gasoline/Economia/Acrescentar itens novos à lista de preços", false, 65)]
        public static EconomyConfig Build()
        {
            EconomyConfig c = AssetDatabase.LoadAssetAtPath<EconomyConfig>(AssetPath);
            if (c == null)
            {
                Directory.CreateDirectory("Assets/Resources");
                c = ScriptableObject.CreateInstance<EconomyConfig>();
                AssetDatabase.CreateAsset(c, AssetPath);
            }
            c.items.RemoveAll(e => e.item == null);
            foreach (string guid in AssetDatabase.FindAssets("t:ItemData"))
            {
                ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(AssetDatabase.GUIDToAssetPath(guid));
                if (item == null || c.items.Exists(e => e.item == item)) continue;
                if (c.items.Exists(e => e.item.name == item.name)) Debug.LogError("[Economia] Dois itens com o nome " + item.name + ": o nome é o id salvo.");
                c.items.Add(new EconomyConfig.Entry { item = item, price = DefaultPrice(item) });
            }
            EditorUtility.SetDirty(c);
            AssetDatabase.SaveAssets();
            return c;
        }

        private static int DefaultPrice(ItemData item)
        {
            if (item.type == SaveItem.ItemType.Carro)
            {
                int price;
                return Cars.TryGetValue(item.name, out price) ? price : 2000;
            }
            // cor e adesivo são só visuais; "De série" e "Sem ..." não têm peça na vitrine
            if (item.type == SaveItem.ItemType.Color || item.type == SaveItem.ItemType.Adesivo || item.showcaseObj == null) return 0;
            float points = 0f;
            for (int i = 0; i < 4; i++) points += Mathf.Abs(item.stats[i]);
            return 250 + 50 * Mathf.RoundToInt(points);
        }
    }
}
