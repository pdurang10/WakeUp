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
    [Tooltip("Mismo orden que HorrorItemCategory: Todo, Objetos, Pistas, Documentos, Cintas, Clave, Coleccionables")]
    [SerializeField] private Button[] categoryButtons;
    [SerializeField] private Button closeButton;

    [Header("Pausa")]
    [Tooltip("Script del jugador (movimiento/cámara) que se desactiva con el inventario abierto.")]
    [SerializeField] private Behaviour playerController;
    [SerializeField] private bool pauseAudio = true;

    [Header("Sonidos (opcional)")]
    [SerializeField] private AudioSource uiAudio;
    [SerializeField] private AudioClip openSound;
    [SerializeField] private AudioClip closeSound;

    private static readonly Color TabNormal = new Color(0.10f, 0.08f, 0.09f, 1f);
    private static readonly Color TabActive = new Color(0.48f, 0.035f, 0.055f, 1f);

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

        for (int i = 0; categoryButtons != null && i < categoryButtons.Length; i++)
        {
            HorrorItemCategory category = (HorrorItemCategory)i;
            categoryButtons[i].onClick.AddListener(() => SelectCategory(category));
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
        else if (isOpen && keyboard.escapeKey.wasPressedThisFrame)
        {
            CloseInventory();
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
        if (slotScroll != null) slotScroll.horizontalNormalizedPosition = 0f;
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

    public void Refresh()
    {
        if (slotContainer == null || slotPrefab == null || inventory == null) return;

        for (int i = slotContainer.childCount - 1; i >= 0; i--)
        {
            GameObject old = slotContainer.GetChild(i).gameObject;
            old.SetActive(false);
            Destroy(old);
        }

        List<HorrorItemData> visible = inventory.GetItems(currentCategory);
        foreach (HorrorItemData item in visible)
            Instantiate(slotPrefab, slotContainer)
                .Bind(item, this, newItems.Contains(item.itemId), item == selected);

        for (int i = 0; categoryButtons != null && i < categoryButtons.Length; i++)
            categoryButtons[i].image.color = i == (int)currentCategory ? TabActive : TabNormal;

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
