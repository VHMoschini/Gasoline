using JetBrains.Annotations;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;

public class CarrouselComponent : MonoBehaviour
{
    #region [ VARIABLES ]

    enum direction
    {
        LEFT,
        RIGHT
    }

    [SerializeField] private List<CarrouselItem> carrouselItems;
    [SerializeField] private GameObject item;
    [SerializeField] private RectTransform[] points;
    [SerializeField] private PoolInstantiator instantiator;
    [SerializeField] private MeshRenderer renderer;
    [Tooltip("Carro da garagem: monta a peça escolhida.")]
    [SerializeField] private Gasoline.Cars.CarModel model;

    [Space(10)]
    [SerializeField] private GameObject signTag;
    [SerializeField] private GameObject buyButton;
    [SerializeField] internal List<Item> items;
    [SerializeField] internal bool isStore = false;
    private int selectedItemIndex;

    /// <summary>Item que ficou no meio do carrossel; o bool diz se é na loja.</summary>
    public static event Action<ItemData, bool> Selected;

    // lista inteira do carrossel e qual dela está no meio: cabem mais itens do que lugares na tela
    private List<Item> _all = new List<Item>();
    private int _center;



    #endregion

    #region [ UNITY METHODS ]

    private void OnEnable()
    {
        CreateItems();
    }


    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A))
        {
            RollItems(direction.LEFT);
        }
        if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D))
        {
            RollItems(direction.RIGHT);
        }

        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.End))
        {
            BuySelected();
        }
    }

    #endregion

    #region [ METHODS ]

    /// <summary>Compra o item do meio (Enter no teclado, botão COMPRAR no toque).</summary>
    public void BuySelected()
    {
        if (!isStore || carrouselItems == null || carrouselItems.Count == 0) return;

        ItemData data = GetSelectedItem().data;
        int i = items.FindIndex(x => x.data == data);
        if (i < 0 || items[i].acquired) return;

        items[i] = new Item { data = data, acquired = true };
        _all = items;
        PlayerDatabase.AddInventory(data);

        // marca todas as cópias do item no carrossel sem mudar o que está no meio
        foreach (var c in carrouselItems)
            if (c.itemConfig.data == data) c.itemConfig.acquired = true;

        ShowAcquired(true);
    }

    private void ShowAcquired(bool acquired)
    {
        signTag.SetActive(acquired);
        if (buyButton != null) buyButton.SetActive(!acquired);
    }

    private void CreateItems()
    {
        CleanItems();
        carrouselItems = new List<CarrouselItem>();

        _all = isStore || items[0].data.isColor ? items : Owned();
        if (_all.Count == 0) return;

        foreach (var i in points)
        {
            Transform parent = points[0].transform.parent;

            var _item = Instantiate(item, i.position, i.rotation, parent);
            _item.transform.localScale = i.localScale;

            carrouselItems.Add(_item.GetComponent<CarrouselItem>());

        }

        InitializeItems(items, carrouselItems);
        selectedItemIndex = points.Length / 2;

        if (isStore)
        {
            var i = GetSelectedItem();
            instantiator.instantiate(i.data.showcaseObj);

            ShowAcquired(i.acquired);
        }
        Announce();
    }

    /// <summary>O que o jogador pode usar: o que já vem liberado mais o que comprou.</summary>
    private List<Item> Owned()
    {
        var bought = PlayerDatabase.GetItemsByType(items[0].data.type);
        return items.Where(x => x.acquired || bought.Contains(x.data)).ToList();
    }

    public static ItemData LastItem { get; private set; }
    public static bool LastIsStore { get; private set; }

    private void Announce()
    {
        LastItem = GetSelectedItem().data;
        LastIsStore = isStore;
        if (Selected != null) Selected(LastItem, isStore);
    }

    private int Wrap(int i) { return (i % _all.Count + _all.Count) % _all.Count; }

    private void InitializeItems(List<Item> _items, List<CarrouselItem> _carrouselItems)
    {
        // abre com o que está em uso no meio
        ItemData used = isStore ? null : PlayerDatabase.GetEquipedItemsByType(_items[0].data.type);
        _center = Mathf.Max(0, _all.FindIndex(x => x.data == used));
        int half = _carrouselItems.Count / 2;
        for (int k = 0; k < _carrouselItems.Count; k++)
            _carrouselItems[k].initializeItem(_all[Wrap(_center + k - half)]);
    }

    public void RollItemsPublic(bool toLeft)
    {
        if (toLeft)
        {
            RollItems(direction.LEFT);
        }
        else
        {
            RollItems(direction.RIGHT);
        }
    }

    private void RollItems(direction _direction)
    {
        if (carrouselItems == null || carrouselItems.Count == 0) return;

        CarrouselItem itemToMove = null;
        int newIndex = 0;

        switch (_direction)
        {
            case direction.LEFT:

                itemToMove = carrouselItems.First();
                newIndex = carrouselItems.Count;

                break;
            case direction.RIGHT:

                itemToMove = carrouselItems.Last();
                newIndex = 0;

                break;
        }

        carrouselItems.Move(itemToMove, newIndex);

        int step = _direction == direction.LEFT ? 1 : -1;
        _center = Wrap(_center + step);
        itemToMove.initializeItem(_all[Wrap(_center + step * (carrouselItems.Count / 2))]);

        for (int i = 0; i < carrouselItems.Count; i++)
        {
            if (carrouselItems[i] == itemToMove)
            {
                carrouselItems[i].manipulateItem(points[i], false);
            }
            else
            {
                carrouselItems[i].manipulateItem(points[i]);
            }
        }

        if (GetSelectedItem().data.showcaseObj && isStore)
        {
            var i = GetSelectedItem();
            instantiator.instantiate(i.data.showcaseObj);

            ShowAcquired(i.acquired);

        }

        if (!isStore)
        {
            PlayerDatabase.EquipItem(GetSelectedItem().data);
            if (model != null) model.ApplyPlayer();
        }

        Announce();
    }

    internal Item GetSelectedItem()
    {
        var item = carrouselItems[selectedItemIndex];
        return item.itemConfig;
    }

    internal void CleanItems()
    {
        if (carrouselItems == null) return;

        foreach (var item in carrouselItems)
        {
            Destroy(item.gameObject);
        }

        carrouselItems.Clear();
    }

    #endregion


}

#region [ STRUCTS ]

[Serializable]
public struct Item
{
    [SerializeField] internal ItemData data;
    [SerializeField] internal bool acquired;
    [SerializeField] internal bool showPrice;

}

#endregion

public static class ListExtension
{
    public static void Move<T>(this List<T> list, T item, int newIndex)
    {
        if (item != null)
        {
            var oldIndex = list.IndexOf(item);
            if (oldIndex > -1)
            {
                list.RemoveAt(oldIndex);

                if (newIndex > oldIndex) newIndex--;

                list.Insert(newIndex, item);
            }
        }
    }
}



