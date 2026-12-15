using System;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(-100)]
public class HorrorInventory : MonoBehaviour
{
    public static HorrorInventory Instance { get; private set; }

    [SerializeField] private List<HorrorItemData> startingItems = new List<HorrorItemData>();
    private readonly List<HorrorItemData> items = new List<HorrorItemData>();

    public IReadOnlyList<HorrorItemData> Items => items;
    public event Action OnInventoryChanged;
    public event Action<HorrorItemData> OnItemAdded;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        HorrorEquippedHUD.Ensure();
        items.Clear();

        foreach (HorrorItemData item in startingItems)
            AddItem(item);
    }

    public bool AddItem(HorrorItemData item)
    {
        if (item == null || string.IsNullOrWhiteSpace(item.itemId))
            return false;

        if (items.Exists(x => x != null && x.itemId == item.itemId))
            return false;

        items.Add(item);
        OnItemAdded?.Invoke(item);
        OnInventoryChanged?.Invoke();
        return true;
    }

    public bool HasItem(string itemId)
    {
        return items.Exists(x => x != null && x.itemId == itemId);
    }

    public bool RemoveItem(string itemId)
    {
        int index = items.FindIndex(x => x != null && x.itemId == itemId);
        if (index < 0) return false;

        items.RemoveAt(index);
        OnInventoryChanged?.Invoke();
        return true;
    }

    public List<HorrorItemData> GetItems(HorrorItemCategory category)
    {
        if (category == HorrorItemCategory.All)
            return new List<HorrorItemData>(items);

        return items.FindAll(x => x != null && x.category == category);
    }
}