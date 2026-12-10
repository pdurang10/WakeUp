using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public class HorrorInventoryUI : MonoBehaviour
{
    [SerializeField] private GameObject inventoryRoot;
    [SerializeField] private HorrorInventoryInspector inspector;
    [SerializeField] private Transform slotContainer;
    [SerializeField] private HorrorInventorySlot slotPrefab;
    [SerializeField] private ScrollRect slotScroll;

    [Header("Pestañas visibles (5, de izquierda a derecha)")]
    [SerializeField] private Button[] categoryButtons;
    [SerializeField] private Image[] tabIcons;
    [SerializeField] private TMP_Text[] tabLabels;
    [Tooltip("Orden de HorrorItemCategory")]
    [SerializeField] private Sprite[] categorySprites;

    [SerializeField] private Button closeButton, prevTab, nextTab, prevItem, nextItem;
    [SerializeField] private Image barIcon;
    [SerializeField] private TMP_Text barName, barText;

    [Header("Teclas")]
    [SerializeField] private Key openKey = Key.I;
    [SerializeField] private Key closeKey = Key.Escape;

    [Header("Casillas")]
    [SerializeField, Min(10)] private int minSlots = 20;

    [Header("Pausa")]
    [SerializeField] private Behaviour playerController;
    [SerializeField] private bool pauseAudio = true;

    [Header("Sonidos (opcional)")]
    [SerializeField] private AudioSource uiAudio;
    [SerializeField] private AudioClip openSound, closeSound;

    // Todo primero, luego el resto (índices de HorrorItemCategory)
    private static readonly int[] TabOrder = { 0, 5, 2, 6, 4, 3, 1 };
    private static readonly string[] Names =
        { "Todo", "Objetos", "Pistas", "Documentos", "Cintas", "Objetos Clave", "Coleccionables" };

    private HorrorItemCategory currentCategory = HorrorItemCategory.All;
    private readonly HashSet<string> newItems = new HashSet<string>();
    private HorrorInventory inventory;
    private HorrorItemData selected;
    private int firstTab;
    private bool isOpen, previousCursorVisible, previousAudioPaused, previousControllerEnabled;
    private CursorLockMode previousCursorLock;
    private float previousTimeScale = 1f;

    public bool IsOpen => isOpen;

    private void Awake()
    {
        if (inventoryRoot != null) inventoryRoot.SetActive(false);
        if (uiAudio != null) uiAudio.ignoreListenerPause = true;
        if (closeButton != null) closeButton.onClick.AddListener(CloseInventory);
        if (prevTab != null) prevTab.onClick.AddListener(() => StepCategory(-1));
        if (nextTab != null) nextTab.onClick.AddListener(() => StepCategory(1));
        if (prevItem != null) prevItem.onClick.AddListener(() => StepItem(-1));
        if (nextItem != null) nextItem.onClick.AddListener(() => StepItem(1));
        for (int i = 0; i < categoryButtons.Length; i++)
        {
            int position = i;
            categoryButtons[i].onClick.AddListener(() =>
                SelectCategory((HorrorItemCategory)TabOrder[firstTab + position]));
        }
    }

    private void Start()
    {
        inventory = HorrorInventory.Instance;
        if (inventory == null) { Debug.LogError("Falta un HorrorInventory en la escena.", this); return; }
        inventory.OnItemAdded += MarkAsNew;
        inventory.OnInventoryChanged += OnChanged;
    }

    private void OnDestroy()
    {
        if (inventory != null)
        {
            inventory.OnItemAdded -= MarkAsNew;
            inventory.OnInventoryChanged -= OnChanged;
        }
        RestoreGameState();
    }

    private void OnDisable() => CloseInventory();

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;
        if (!isOpen && keyboard[openKey].wasPressedThisFrame) OpenInventory();
        else if (isOpen && keyboard[closeKey].wasPressedThisFrame) CloseInventory();
    }

    public void OpenInventory()
    {
        if (isOpen || inventoryRoot == null || Time.timeScale == 0f) return;
        isOpen = true;
        previousTimeScale = Time.timeScale;
        previousCursorVisible = Cursor.visible;
        previousCursorLock = Cursor.lockState;
        previousAudioPaused = AudioListener.pause;
        previousControllerEnabled = playerController != null && playerController.enabled;

        Time.timeScale = 0f;
        if (pauseAudio) AudioListener.pause = true;
        if (playerController != null) playerController.enabled = false;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        inventoryRoot.SetActive(true);
        Refresh();
        ShowSelection();
        Play(openSound);
    }

    public void CloseInventory()
    {
        if (!isOpen) return;
        if (inspector != null) inspector.Close();
        if (inventoryRoot != null) inventoryRoot.SetActive(false);
        RestoreGameState();
        Play(closeSound);
    }

    private void RestoreGameState()
    {
        if (!isOpen) return;
        isOpen = false;
        Time.timeScale = previousTimeScale;
        AudioListener.pause = previousAudioPaused;
        Cursor.visible = previousCursorVisible;
        Cursor.lockState = previousCursorLock;
        if (playerController != null) playerController.enabled = previousControllerEnabled;
    }

    public void SelectCategory(HorrorItemCategory category)
    {
        currentCategory = category;
        selected = null;
        Refresh();
        if (slotScroll != null) slotScroll.verticalNormalizedPosition = 1f;
        if (isOpen) ShowSelection();
    }

    public void Inspect(HorrorItemData item)
    {
        if (item == null) return;
        selected = item;
        newItems.Remove(item.itemId);
        Refresh();
        if (inspector != null) inspector.Show(item);
    }

    private void StepCategory(int step)
    {
        int position = System.Array.IndexOf(TabOrder, (int)currentCategory);
        position = (position + step + TabOrder.Length) % TabOrder.Length;
        SelectCategory((HorrorItemCategory)TabOrder[position]);
    }

    private void StepItem(int step)
    {
        if (inventory == null) return;
        List<HorrorItemData> visible = inventory.GetItems(currentCategory);
        if (visible.Count == 0) return;
        Inspect(visible[(visible.IndexOf(selected) + step + visible.Count) % visible.Count]);
    }

    private void ShowSelection()
    {
        if (inventory == null) return;
        List<HorrorItemData> visible = inventory.GetItems(currentCategory);
        if (selected == null || !visible.Contains(selected))
            selected = visible.Count > 0 ? visible[0] : null;
        if (selected != null) Inspect(selected);
        else
        {
            if (inspector != null) inspector.Close();
            Refresh();
        }
    }

    private void OnChanged()
    {
        Refresh();
        if (isOpen) ShowSelection();
    }

    private void MarkAsNew(HorrorItemData item)
    {
        if (item != null) newItems.Add(item.itemId);
    }

    private void RefreshTabs()
    {
        int current = System.Array.IndexOf(TabOrder, (int)currentCategory);
        firstTab = Mathf.Clamp(firstTab, Mathf.Max(0, current - 4), Mathf.Min(current, TabOrder.Length - 5));
        for (int i = 0; i < categoryButtons.Length; i++)
        {
            int category = TabOrder[firstTab + i];
            Sprite sprite = category < categorySprites.Length ? categorySprites[category] : null;
            tabIcons[i].sprite = sprite;
            tabIcons[i].enabled = sprite != null;
            tabLabels[i].text = Names[category];
            categoryButtons[i].image.color = category == (int)currentCategory ? Color.white : Color.clear;
        }
    }

    public void Refresh()
    {
        RefreshTabs();
        if (slotContainer == null || slotPrefab == null || inventory == null) return;

        for (int i = slotContainer.childCount - 1; i >= 0; i--)
        {
            GameObject old = slotContainer.GetChild(i).gameObject;
            old.SetActive(false);
            Destroy(old);
        }
        List<HorrorItemData> visible = inventory.GetItems(currentCategory);
        int total = Mathf.Max(minSlots, (visible.Count + 4) / 5 * 5);
        for (int i = 0; i < total; i++)
        {
            HorrorItemData item = i < visible.Count ? visible[i] : null;
            Instantiate(slotPrefab, slotContainer)
                .Bind(item, this, item != null && newItems.Contains(item.itemId), item != null && item == selected);
        }
        ScrollToSelected(visible, total);

        bool has = selected != null;
        barIcon.sprite = has ? selected.inventoryIcon : null;
        barIcon.enabled = has && selected.inventoryIcon != null;
        barName.text = has ? selected.displayName : "";
        barText.text = has ? selected.shortDescription : "";
    }

    // Mantiene a la vista la fila del objeto seleccionado.
    private void ScrollToSelected(List<HorrorItemData> visible, int total)
    {
        if (slotScroll == null || selected == null || slotScroll.content == null || slotScroll.viewport == null) return;
        GridLayoutGroup grid = slotScroll.content.GetComponent<GridLayoutGroup>();
        int index = visible.IndexOf(selected);
        if (grid == null || index < 0) return;

        int columns = Mathf.Max(1, grid.constraintCount);
        int rows = (total + columns - 1) / columns;
        float pitch = grid.cellSize.y + grid.spacing.y;
        float contentHeight = grid.padding.vertical + rows * pitch - grid.spacing.y;
        float viewHeight = slotScroll.viewport.rect.height;

        float top = grid.padding.top + index / columns * pitch;
        float bottom = top + grid.cellSize.y;
        float y = slotScroll.content.anchoredPosition.y;
        if (top - grid.padding.top < y) y = top - grid.padding.top;
        else if (bottom + grid.padding.bottom > y + viewHeight) y = bottom + grid.padding.bottom - viewHeight;
        y = Mathf.Clamp(y, 0f, Mathf.Max(0f, contentHeight - viewHeight));
        slotScroll.content.anchoredPosition = new Vector2(slotScroll.content.anchoredPosition.x, y);
    }

    private void Play(AudioClip clip)
    {
        if (uiAudio != null && clip != null) uiAudio.PlayOneShot(clip);
    }
}