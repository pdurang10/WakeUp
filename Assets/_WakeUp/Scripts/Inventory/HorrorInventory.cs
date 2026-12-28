using System;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(-100)]
public class HorrorInventory : MonoBehaviour
{
    public static HorrorInventory Instance { get; private set; }

    public const string CollectiblesSaveKey = "HorrorInventory_Collectibles_v1";

    [Header("Inventario inicial")]
    [SerializeField] private List<HorrorItemData> startingItems = new List<HorrorItemData>();

    [Header("Catálogo para restaurar coleccionables")]
    [Tooltip("Añade aquí los HorrorItemData de las figuras. También se buscan automáticamente dentro de carpetas Resources.")]
    [SerializeField] private List<HorrorItemData> itemCatalog = new List<HorrorItemData>();

    private readonly List<HorrorItemData> items = new List<HorrorItemData>();
    private readonly Dictionary<string, HorrorItemData> itemLookup = new Dictionary<string, HorrorItemData>();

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
        BuildItemLookup();

        // Los objetos iniciales no deben sobrescribir el guardado mientras se inicializa.
        foreach (HorrorItemData item in startingItems)
            AddItemInternal(item, false);

        LoadPersistentCollectibles();
    }

    private void BuildItemLookup()
    {
        itemLookup.Clear();
        RegisterItems(startingItems);
        RegisterItems(itemCatalog);

        // Alternativa cómoda: guardar los assets de figuras bajo cualquier carpeta llamada Resources.
        HorrorItemData[] resourcesItems = Resources.LoadAll<HorrorItemData>(string.Empty);
        RegisterItems(resourcesItems);
    }

    private void RegisterItems(IEnumerable<HorrorItemData> source)
    {
        if (source == null) return;
        foreach (HorrorItemData data in source)
        {
            if (data == null || string.IsNullOrWhiteSpace(data.itemId)) continue;
            itemLookup[data.itemId] = data;
        }
    }

    public bool AddItem(HorrorItemData item)
    {
        bool added = AddItemInternal(item, true);
        return added;
    }

    private bool AddItemInternal(HorrorItemData item, bool saveCollectibles)
    {
        if (item == null || string.IsNullOrWhiteSpace(item.itemId))
            return false;

        if (items.Exists(x => x != null && x.itemId == item.itemId))
            return false;

        items.Add(item);
        itemLookup[item.itemId] = item;
        OnItemAdded?.Invoke(item);
        OnInventoryChanged?.Invoke();

        if (saveCollectibles && item.category == HorrorItemCategory.Collectibles)
            SavePersistentCollectibles();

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

        bool wasCollectible = items[index].category == HorrorItemCategory.Collectibles;
        items.RemoveAt(index);
        OnInventoryChanged?.Invoke();
        if (wasCollectible) SavePersistentCollectibles();
        return true;
    }

    public List<HorrorItemData> GetItems(HorrorItemCategory category)
    {
        if (category == HorrorItemCategory.All)
            return new List<HorrorItemData>(items);

        return items.FindAll(x => x != null && x.category == category);
    }

    /// <summary>Guarda los identificadores de las figuras recogidas en PlayerPrefs.</summary>
    public void SavePersistentCollectibles()
    {
        SavedCollectibles data = new SavedCollectibles();
        foreach (HorrorItemData item in items)
        {
            if (item != null && item.category == HorrorItemCategory.Collectibles && !data.ids.Contains(item.itemId))
                data.ids.Add(item.itemId);
        }

        PlayerPrefs.SetString(CollectiblesSaveKey, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }

    private void LoadPersistentCollectibles()
    {
        if (!PlayerPrefs.HasKey(CollectiblesSaveKey)) return;

        string json = PlayerPrefs.GetString(CollectiblesSaveKey, string.Empty);
        if (string.IsNullOrEmpty(json)) return;

        SavedCollectibles data;
        try
        {
            data = JsonUtility.FromJson<SavedCollectibles>(json);
        }
        catch (Exception exception)
        {
            Debug.LogWarning("HorrorInventory: no se pudo leer el guardado de coleccionables. " + exception.Message, this);
            return;
        }

        if (data == null || data.ids == null) return;

        foreach (string id in data.ids)
        {
            if (string.IsNullOrWhiteSpace(id) || HasItem(id)) continue;

            if (itemLookup.TryGetValue(id, out HorrorItemData item) && item != null && item.category == HorrorItemCategory.Collectibles)
            {
                AddItemInternal(item, false);
            }
            else
            {
                Debug.LogWarning("HorrorInventory: no se encontró el asset HorrorItemData del coleccionable '" + id + "'. Añádelo al catálogo del inventario o a una carpeta Resources.", this);
            }
        }
    }

    /// <summary>Elimina únicamente el guardado persistente de coleccionables.</summary>
    public static void ClearPersistentCollectibles()
    {
        PlayerPrefs.DeleteKey(CollectiblesSaveKey);
        PlayerPrefs.Save();
    }

    [Serializable]
    private class SavedCollectibles
    {
        public List<string> ids = new List<string>();
    }
}
