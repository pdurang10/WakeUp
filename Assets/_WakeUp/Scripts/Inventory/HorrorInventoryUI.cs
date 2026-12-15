using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public class HorrorInventoryUI : MonoBehaviour
{
    [Header("Paneles")]
    [SerializeField] private GameObject inventoryRoot;
    [SerializeField] private HorrorInventoryInspector inspector;

    [Header("Tira de objetos")]
    [SerializeField] private Transform slotContainer;
    [SerializeField] private HorrorInventorySlot slotPrefab;
    [SerializeField] private ScrollRect slotScroll;
    [SerializeField] private TMP_Text pageTitle;
    [SerializeField] private TMP_Text itemCountText;

    [Header("Botones")]
    [Tooltip("Las 5 pestañas visibles, de izquierda a derecha")]
    [SerializeField] private Button[] categoryButtons;
    [SerializeField] private Image[] tabIcons;
    [SerializeField] private TMP_Text[] tabLabels;
    [Tooltip("Iconos en el orden de HorrorItemCategory")]
    [SerializeField] private Sprite[] categorySprites;
    private int firstTab;
    [SerializeField] private Button closeButton;

    [Header("Flechas y barra inferior")]
    [SerializeField] private Button prevTab;
    [SerializeField] private Button nextTab;
    [SerializeField] private Button prevItem;
    [SerializeField] private Button nextItem;
    [SerializeField] private Image barIcon;
    [SerializeField] private TMP_Text barName;
    [SerializeField] private TMP_Text barText;

    // Orden en pantalla de las pestañas.
    private static readonly int[] TabOrder = { 0, 5, 2, 6, 4, 3, 1 };
    private static readonly string[] TabNames =
        { "Todo", "Objetos", "Pistas", "Documentos", "Cintas", "Objetos Clave", "Coleccionables" };

    [Header("Pausa")]
    [Tooltip("Script del jugador (movimiento/cámara) que se desactiva con el inventario abierto.")]
    [SerializeField] private Behaviour playerController;
    [SerializeField] private bool pauseAudio = true;

    [Header("Sonidos (opcional)")]
    [SerializeField] private AudioSource uiAudio;
    [SerializeField] private AudioClip openSound;
    [SerializeField] private AudioClip closeSound;

    private HorrorItemCategory currentCategory = HorrorItemCategory.All;
    private readonly HashSet<string> newItems = new HashSet<string>();
    private HorrorInventory inventory;
    private HorrorItemData selected;
    private bool isOpen;
    private bool previousCursorVisible;
    private CursorLockMode previousCursorLock;
    private float previousTimeScale = 1f;
    private bool previousAudioPaused;
    private bool previousControllerEnabled;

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

        for (int i = 0; categoryButtons != null && i < categoryButtons.Length; i++)
        {
            int position = i;
            categoryButtons[i].onClick.AddListener(() =>
                SelectCategory((HorrorItemCategory)TabOrder[firstTab + position]));
        }
    }

    private void Start()
    {
        inventory = HorrorInventory.Instance;
        if (inventory == null)
        {
            Debug.LogError("Falta un objeto con HorrorInventory en la escena.", this);
            return;
        }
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

        if (keyboard.iKey.wasPressedThisFrame)
        {
            if (isOpen) CloseInventory();
            else OpenInventory();
        }
    }

    public void OpenInventory()
    {
        // Si otro menú ya ha pausado el juego, no abrimos encima.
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
        int index = (visible.IndexOf(selected) + step + visible.Count) % visible.Count;
        Inspect(visible[index]);
    }

    private void UpdateBar()
    {
        bool has = selected != null;
        if (barIcon != null)
        {
            barIcon.sprite = has ? selected.inventoryIcon : null;
            barIcon.enabled = has && selected.inventoryIcon != null;
        }
        if (barName != null) barName.text = has ? selected.displayName : "";
        if (barText != null) barText.text = has ? selected.shortDescription : "";
    }

    private void ShowSelection()
    {
        if (inventory == null) return;
        List<HorrorItemData> visible = inventory.GetItems(currentCategory);
        if (selected == null || !visible.Contains(selected))
            selected = visible.Count > 0 ? visible[0] : null;

        if (selected != null) Inspect(selected);
        else if (inspector != null) inspector.Close();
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

    // Mantiene a la vista la fila del objeto seleccionado.
    private void ScrollToSelected(List<HorrorItemData> visible, int total)
    {
        if (slotScroll == null || selected == null) return;
        GridLayoutGroup grid = slotScroll.content.GetComponent<GridLayoutGroup>();
        int index = visible.IndexOf(selected);
        if (grid == null || index < 0) return;

        int columns = Mathf.Max(1, grid.constraintCount);
        float pitch = grid.cellSize.y + grid.spacing.y;
        float height = grid.padding.vertical + (total + columns - 1) / columns * pitch - grid.spacing.y;
        float view = slotScroll.viewport.rect.height;
        float top = index / columns * pitch;
        float bottom = top + grid.cellSize.y + grid.padding.vertical;

        Vector2 position = slotScroll.content.anchoredPosition;
        if (top < position.y) position.y = top;
        else if (bottom > position.y + view) position.y = bottom - view;
        position.y = Mathf.Clamp(position.y, 0f, Mathf.Max(0f, height - view));
        slotScroll.content.anchoredPosition = position;
    }

    private void RefreshTabs()
    {
        int current = System.Array.IndexOf(TabOrder, (int)currentCategory);
        firstTab = Mathf.Clamp(firstTab, Mathf.Max(0, current - 4), Mathf.Min(current, TabOrder.Length - 5));
        for (int i = 0; i < categoryButtons.Length; i++)
        {
            int category = TabOrder[firstTab + i];
            tabIcons[i].sprite = categorySprites[category];
            tabIcons[i].enabled = categorySprites[category] != null;
            tabLabels[i].text = TabNames[category];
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
        // Veinte casillas como mínimo; después, filas completas de cinco.
        int total = Mathf.Max(20, (visible.Count + 4) / 5 * 5);
        for (int i = 0; i < total; i++)
        {
            HorrorItemData item = i < visible.Count ? visible[i] : null;
            Instantiate(slotPrefab, slotContainer)
                .Bind(item, this, item != null && newItems.Contains(item.itemId), item != null && item == selected);
        }
        ScrollToSelected(visible, total);
        UpdateBar();

        if (pageTitle != null) pageTitle.text = CategoryLabel(currentCategory);
        if (itemCountText != null)
            itemCountText.text = visible.Count.ToString("00") + " / " + inventory.Items.Count.ToString("00");
    }

    private static string CategoryLabel(HorrorItemCategory category)
    {
        switch (category)
        {
            case HorrorItemCategory.Objects: return "OBJETOS";
            case HorrorItemCategory.Clues: return "PISTAS";
            case HorrorItemCategory.Documents: return "DOCUMENTOS";
            case HorrorItemCategory.Tapes: return "CINTAS";
            case HorrorItemCategory.KeyItems: return "OBJETOS CLAVE";
            case HorrorItemCategory.Collectibles: return "COLECCIONABLES";
            default: return "ARCHIVO COMPLETO";
        }
    }

    private void Play(AudioClip clip)
    {
        if (uiAudio != null && clip != null) uiAudio.PlayOneShot(clip);
    }
}