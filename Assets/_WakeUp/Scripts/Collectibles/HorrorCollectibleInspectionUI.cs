using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Panel independiente para inspeccionar y confirmar una figura antes de añadirla al inventario.
/// Asigna un HorrorModelViewer propio dentro de este panel (no reutilices el visor del inventario).
/// </summary>
public class HorrorCollectibleInspectionUI : MonoBehaviour
{
    [Header("Panel y visor")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private HorrorModelViewer modelViewer;

    [Header("Textos")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text descriptionText;

    [Header("Botones")]
    [SerializeField] private Button collectButton;
    [SerializeField] private Button cancelButton;
    [SerializeField] private TMP_Text collectButtonLabel;

    [Header("Control del juego")]
    [Tooltip("Arrastra el FpsController o el componente que mueve y gira al jugador.")]
    [SerializeField] private Behaviour playerController;
    [SerializeField] private bool pauseGame = true;
    [SerializeField] private bool pauseAudio = true;

    private HorrorItemData currentItem;
    private HorrorCollectiblePickup currentPickup;
    private bool isOpen;
    private float previousTimeScale = 1f;
    private bool previousAudioPaused;
    private bool previousCursorVisible;
    private CursorLockMode previousCursorLock;
    private bool previousControllerEnabled;

    public bool IsOpen => isOpen;

    private void Awake()
    {
        if (panelRoot != null) panelRoot.SetActive(false);
        if (collectButton != null) collectButton.onClick.AddListener(CollectCurrentItem);
        if (cancelButton != null) cancelButton.onClick.AddListener(CancelInspection);
    }

    /// <returns>True si se ha abierto correctamente.</returns>
    public bool Open(HorrorItemData item, HorrorCollectiblePickup pickup)
    {
        if (isOpen || item == null || panelRoot == null || modelViewer == null) return false;
        if (HorrorInventory.Instance == null) return false;
        if (HorrorInventory.Instance.HasItem(item.itemId))
        {
            if (pickup != null) pickup.MarkCollected();
            return false;
        }

        currentItem = item;
        currentPickup = pickup;

        previousTimeScale = Time.timeScale;
        previousAudioPaused = AudioListener.pause;
        previousCursorVisible = Cursor.visible;
        previousCursorLock = Cursor.lockState;
        previousControllerEnabled = playerController != null && playerController.enabled;

        isOpen = true;
        if (pauseGame) Time.timeScale = 0f;
        if (pauseAudio) AudioListener.pause = true;
        if (playerController != null) playerController.enabled = false;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        panelRoot.SetActive(true);
        if (titleText != null) titleText.text = item.displayName.ToUpperInvariant();
        if (descriptionText != null) descriptionText.text = string.IsNullOrWhiteSpace(item.inspectionText)
            ? item.shortDescription : item.inspectionText;
        if (collectButton != null) collectButton.interactable = true;
        if (collectButtonLabel != null) collectButtonLabel.text = "COLECCIONAR";

        modelViewer.Show(item);
        return true;
    }

    public void CollectCurrentItem()
    {
        if (!isOpen || currentItem == null || HorrorInventory.Instance == null) return;

        bool added = HorrorInventory.Instance.AddItem(currentItem);
        if (added || HorrorInventory.Instance.HasItem(currentItem.itemId))
        {
            if (currentPickup != null) currentPickup.MarkCollected();
            CloseInspection();
        }
        else
        {
            Debug.LogWarning("No se pudo añadir la figura al inventario. Comprueba que su itemId sea único.", this);
            if (collectButton != null) collectButton.interactable = false;
            if (collectButtonLabel != null) collectButtonLabel.text = "YA COLECCIONADO";
        }
    }

    public void CancelInspection()
    {
        CloseInspection();
    }

    private void CloseInspection()
    {
        if (!isOpen) return;

        if (modelViewer != null) modelViewer.Clear();
        if (panelRoot != null) panelRoot.SetActive(false);

        if (currentPickup != null) currentPickup.OnInspectionClosed();
        currentItem = null;
        currentPickup = null;
        isOpen = false;

        if (pauseGame) Time.timeScale = previousTimeScale;
        if (pauseAudio) AudioListener.pause = previousAudioPaused;
        Cursor.visible = previousCursorVisible;
        Cursor.lockState = previousCursorLock;
        if (playerController != null) playerController.enabled = previousControllerEnabled;
    }

    private void OnDisable()
    {
        if (isOpen) CloseInspection();
    }
}
