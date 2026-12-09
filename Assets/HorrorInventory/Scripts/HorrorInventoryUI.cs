using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public class HorrorInventoryUI : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject inventoryRoot;
    [SerializeField] private GameObject inventoryPanel;
    [SerializeField] private HorrorInventoryInspector inspector;

    [Header("Inventory grid")]
    [SerializeField] private Transform slotContainer;
    [SerializeField] private HorrorInventorySlot slotPrefab;
    [SerializeField] private TMP_Text pageTitle;
    [SerializeField] private TMP_Text itemCountText;

    [Header("Category buttons")]
    [SerializeField] private Button allButton;
    [SerializeField] private Button objectsButton;
    [SerializeField] private Button cluesButton;
    [SerializeField] private Button documentsButton;
    [SerializeField] private Button tapesButton;
    [SerializeField] private Button keyItemsButton;
    [SerializeField] private Button collectiblesButton;

    [Header("Pause integration")]
    [Tooltip("Arrastra aquí el componente FpsController del jugador. Se desactiva mientras el inventario está abierto.")]
    [SerializeField] private Behaviour playerController;
    [SerializeField] private bool pauseAudio = true;

    [Header("Horror theme")]
    [SerializeField] private Color backgroundColor = new Color(0.025f, 0.022f, 0.025f, 0.97f);
    [SerializeField] private Color panelColor = new Color(0.075f, 0.065f, 0.07f, 0.98f);
    [SerializeField] private Color bloodRed = new Color(0.48f, 0.035f, 0.055f, 1f);
    [SerializeField] private Color textColor = new Color(0.78f, 0.75f, 0.71f, 1f);

    [Header("Optional audio")]
    [SerializeField] private AudioSource uiAudio;
    [SerializeField] private AudioClip openSound;
    [SerializeField] private AudioClip closeSound;

    private HorrorItemCategory currentCategory = HorrorItemCategory.All;
    private readonly HashSet<string> newItems = new HashSet<string>();
    private bool isOpen;
    private bool wasCursorVisible;
    private CursorLockMode previousCursorLock;
    private float previousTimeScale = 1f;
    private bool previousAudioPaused;
    private bool previousControllerEnabled;

    private void Awake()
    {
        if (inventoryRoot != null) inventoryRoot.SetActive(false);

        HookButton(allButton, HorrorItemCategory.All);
        HookButton(objectsButton, HorrorItemCategory.Objects);
        HookButton(cluesButton, HorrorItemCategory.Clues);
        HookButton(documentsButton, HorrorItemCategory.Documents);
        HookButton(tapesButton, HorrorItemCategory.Tapes);
        HookButton(keyItemsButton, HorrorItemCategory.KeyItems);
        HookButton(collectiblesButton, HorrorItemCategory.Collectibles);

        ApplyHorrorTheme();
    }

    private void OnEnable()
    {
        if (HorrorInventory.Instance != null)
        {
            HorrorInventory.Instance.OnInventoryChanged += Refresh;
            HorrorInventory.Instance.OnItemAdded += MarkAsNew;
        }
    }

    private void OnDisable()
    {
        if (HorrorInventory.Instance != null)
        {
            HorrorInventory.Instance.OnInventoryChanged -= Refresh;
            HorrorInventory.Instance.OnItemAdded -= MarkAsNew;
        }
        RestoreGameState();
    }

    private void Start() => Refresh();

    private void Update()
    {
        if (Keyboard.current == null)
            return;

        if (Keyboard.current.iKey.wasPressedThisFrame)
        {
            if (isOpen)
                CloseInventory();
            else
                OpenInventory();
        }

        if (isOpen && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (inspector != null && inspector.gameObject.activeSelf)
                inspector.Close();
            else
                CloseInventory();
        }
    }

    private void HookButton(Button button, HorrorItemCategory category)
    {
        if (button != null) button.onClick.AddListener(() => SelectCategory(category));
    }

    public void OpenInventory()
    {
        if (isOpen || inventoryRoot == null) return;

        isOpen = true;
        previousTimeScale = Time.timeScale;
        wasCursorVisible = Cursor.visible;
        previousCursorLock = Cursor.lockState;
        previousAudioPaused = AudioListener.pause;
        previousControllerEnabled = playerController != null && playerController.enabled;

        Time.timeScale = 0f;
        if (pauseAudio) AudioListener.pause = true;
        if (playerController != null) playerController.enabled = false;

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        inventoryRoot.SetActive(true);
        if (inventoryPanel != null) inventoryPanel.SetActive(true);
        if (inspector != null) inspector.gameObject.SetActive(false);

        Refresh();
        PlayUI(openSound);
    }

    public void CloseInventory()
    {
        if (!isOpen) return;

        if (inspector != null && inspector.gameObject.activeSelf)
            inspector.Close();

        if (inventoryRoot != null)
            inventoryRoot.SetActive(false);

        RestoreGameState();
        PlayUI(closeSound);
    }

    private void RestoreGameState()
    {
        if (!isOpen) return;

        Time.timeScale = previousTimeScale;
        AudioListener.pause = previousAudioPaused;
        Cursor.visible = wasCursorVisible;
        Cursor.lockState = previousCursorLock;
        if (playerController != null) playerController.enabled = previousControllerEnabled;
        isOpen = false;
    }

    public void SelectCategory(HorrorItemCategory category)
    {
        currentCategory = category;
        if (inspector != null && inspector.gameObject.activeSelf) inspector.Close();
        Refresh();
    }

    public void Inspect(HorrorItemData item)
    {
        if (inspector == null || item == null) return;
        newItems.Remove(item.itemId);
        Refresh();
        inspector.Show(item);
    }

    public void Refresh()
    {
        if (slotContainer == null || slotPrefab == null || HorrorInventory.Instance == null) return;

        for (int i = slotContainer.childCount - 1; i >= 0; i--)
            Destroy(slotContainer.GetChild(i).gameObject);

        List<HorrorItemData> visibleItems = HorrorInventory.Instance.GetItems(currentCategory);
        foreach (HorrorItemData item in visibleItems)
        {
            HorrorInventorySlot slot = Instantiate(slotPrefab, slotContainer);
            slot.Bind(item, this, newItems.Contains(item.itemId));
        }

        if (pageTitle != null) pageTitle.text = CategoryLabel(currentCategory).ToUpperInvariant();
        if (itemCountText != null)
            itemCountText.text = visibleItems.Count.ToString("00") + " / " +
                HorrorInventory.Instance.Items.Count.ToString("00");
    }

    public void MarkAsNew(HorrorItemData item)
    {
        if (item == null) return;
        newItems.Add(item.itemId);
        Refresh();
    }

    private string CategoryLabel(HorrorItemCategory category)
    {
        switch (category)
        {
            case HorrorItemCategory.Objects: return "Objetos";
            case HorrorItemCategory.Clues: return "Pistas";
            case HorrorItemCategory.Documents: return "Documentos";
            case HorrorItemCategory.Tapes: return "Cintas";
            case HorrorItemCategory.KeyItems: return "Objetos clave";
            case HorrorItemCategory.Collectibles: return "Coleccionables";
            default: return "Archivo completo";
        }
    }

    private void ApplyHorrorTheme()
    {
        // Colorea los paneles existentes sin cambiar sus referencias ni su jerarquía.
        if (inventoryPanel != null)
        {
            Image panelImage = inventoryPanel.GetComponent<Image>();
            if (panelImage != null) panelImage.color = panelColor;
        }

        if (inventoryRoot != null)
        {
            Image rootImage = inventoryRoot.GetComponent<Image>();
            if (rootImage != null) rootImage.color = backgroundColor;
        }

        Button[] buttons = GetComponentsInChildren<Button>(true);
        foreach (Button button in buttons)
        {
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.11f, 0.085f, 0.09f, 1f);
            colors.highlightedColor = new Color(0.30f, 0.045f, 0.06f, 1f);
            colors.pressedColor = bloodRed;
            colors.selectedColor = bloodRed;
            colors.disabledColor = new Color(0.12f, 0.10f, 0.10f, 0.5f);
            button.colors = colors;

            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.color = textColor;
        }

        TMP_Text[] labels = GetComponentsInChildren<TMP_Text>(true);
        foreach (TMP_Text label in labels)
            if (label.color != Color.white) label.color = textColor;
    }

    private void PlayUI(AudioClip clip)
    {
        if (uiAudio != null && clip != null) uiAudio.PlayOneShot(clip);
    }

    private void OnDestroy() => RestoreGameState();
}
