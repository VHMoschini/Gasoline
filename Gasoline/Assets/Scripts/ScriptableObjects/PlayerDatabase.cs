using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using Gasoline.Core;
using static SaveItem;

/// <summary>
/// Moedas, o que o jogador comprou e o que está usando. Tudo salvo no aparelho a cada mudança.
/// Preços e prêmios ficam no <see cref="EconomyConfig"/>.
/// </summary>
[CreateAssetMenu(fileName = "PlayerDatabase", menuName = "ScriptableObjects/PlayerDatabase", order = 2)]
public class PlayerDatabase : ScriptableObject
{
    private const string Key = "gasoline.player";

    [Serializable]
    private class Save
    {
        public int coins;
        // ids, não referências: um item que sair do jogo não apaga o resto
        public List<string> owned = new List<string>(), equipped = new List<string>();
    }

    private static Save _save;
    private static readonly Dictionary<ItemType, ItemData> Equipped = new Dictionary<ItemType, ItemData>();

    /// <summary>Saldo novo.</summary>
    public static event Action<int> CoinsChanged;

    public static int Coins { get { Load(); return _save.coins; } }

    /// <summary>1.250</summary>
    public static string Format(int coins) { return coins.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', '.'); }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Forget() { _save = null; CoinsChanged = null; }

    private static void Load()
    {
        if (_save != null) return;
        Equipped.Clear();
        try { _save = JsonUtility.FromJson<Save>(PlayerPrefs.GetString(Key, "")); }
        catch (ArgumentException) { Debug.LogError("[PlayerDatabase] Dados salvos ilegíveis: começando do zero."); }
        if (_save == null) _save = new Save();
        foreach (string id in _save.equipped)
        {
            ItemData item = EconomyConfig.Find(id);
            if (item != null && Owns(item)) Equipped[item.type] = item;
        }
    }

    private static void Store()
    {
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(_save));
        PlayerPrefs.Save();
    }

    public static void AddCoins(int amount)
    {
        if (amount <= 0) return;
        Load();
        _save.coins += amount;
        Store();
        if (CoinsChanged != null) CoinsChanged(_save.coins);
    }

    public static bool Owns(ItemData item)
    {
        Load();
        return item != null && (EconomyConfig.PriceOf(item) <= 0 || _save.owned.Contains(item.name));
    }

    /// <summary>Paga e guarda. Devolve false se já é do jogador ou se faltam moedas.</summary>
    public static bool Buy(ItemData item)
    {
        if (item == null || Owns(item)) return false;
        int price = EconomyConfig.PriceOf(item);
        if (_save.coins < price) return false;
        _save.coins -= price;
        _save.owned.Add(item.name);
        Store();
        if (CoinsChanged != null) CoinsChanged(_save.coins);
        return true;
    }

    public static void EquipItem(ItemData item)
    {
        if (!Owns(item)) return;
        ItemData before = GetEquipedItemsByType(item.type);
        if (before == item) return;
        if (before != null) _save.equipped.Remove(before.name);
        Equipped[item.type] = item;
        _save.equipped.Add(item.name);
        Store();
    }

    public static ItemData GetEquipedItemsByType(ItemType type)
    {
        Load();
        ItemData item;
        return Equipped.TryGetValue(type, out item) ? item : null;
    }
}


[Serializable]
public struct SaveItem
{
    public enum ItemType
    {
        Wheel,
        Bumper,
        Spoiler,
        Color,
        // os números são gravados nos assets: item novo entra no fim
        Carro,
        Acessorio,
        Adesivo
    }

    [SerializeField] internal ItemType itemType;
    [SerializeField] internal ItemData data;
}
