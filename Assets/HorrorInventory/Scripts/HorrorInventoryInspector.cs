using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class HorrorInventoryInspector : MonoBehaviour, IDragHandler, IScrollHandler, IPointerDownHandler
{
    [Header("UI")]
    [SerializeField] private Transform modelRoot;
    [SerializeField] private TMP_Text itemName;
    [SerializeField] private TMP_Text itemDescription;
    [SerializeField] private TMP_Text itemLore;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button playTapeButton;
    [SerializeField] private TMP_Text playTapeButtonLabel;

    [Header("Inspection controls")]
    [SerializeField] private float rotationSpeed = 0.35f;
    [SerializeField] private float zoomSpeed = 0.15f;
    [SerializeField] private float minZoom = 0.55f;
    [SerializeField] private float maxZoom = 1.8f;

    [Header("Horror theme")]
    [SerializeField] private Color headingColor = new Color(0.62f, 0.055f, 0.075f, 1f);
    [SerializeField] private Color bodyColor = new Color(0.78f, 0.75f, 0.71f, 1f);

    private GameObject currentModel;
    private HorrorItemData currentItem;
    private float zoom = 1f;
    private AudioSource audioSource;

    private void Awake()
    {
        if (closeButton != null) closeButton.onClick.AddListener(Close);
        if (playTapeButton != null) playTapeButton.onClick.AddListener(PlayTape);

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.ignoreListenerPause = true;

        if (itemName != null) itemName.color = headingColor;
        if (itemDescription != null) itemDescription.color = bodyColor;
        if (itemLore != null) itemLore.color = bodyColor;
    }

    public void Show(HorrorItemData item)
    {
        if (item == null) return;
        currentItem = item;
        gameObject.SetActive(true);
        zoom = 1f;

        if (itemName != null) itemName.text = item.displayName;
        if (itemDescription != null) itemDescription.text = item.inspectionText;
        if (itemLore != null) itemLore.text = item.loreText;

        if (currentModel != null) Destroy(currentModel);
        if (item.inspectionPrefab != null && modelRoot != null)
        {
            currentModel = Instantiate(item.inspectionPrefab, modelRoot);
            currentModel.transform.localPosition = Vector3.zero;
            currentModel.transform.localRotation = Quaternion.Euler(item.inspectionRotationOffset);
            currentModel.transform.localScale = Vector3.one * item.inspectionScale;
        }

        bool hasTape = item.tapeAudio != null;
        if (playTapeButton != null) playTapeButton.gameObject.SetActive(hasTape);
        if (playTapeButtonLabel != null) playTapeButtonLabel.text = "REPRODUCIR CINTA";
    }

    public void Close()
    {
        if (audioSource != null && audioSource.isPlaying) audioSource.Stop();
        if (currentModel != null) Destroy(currentModel);
        currentItem = null;
        gameObject.SetActive(false);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (currentModel == null) return;
        currentModel.transform.Rotate(Vector3.up, -eventData.delta.x * rotationSpeed, Space.World);
        currentModel.transform.Rotate(Vector3.right, eventData.delta.y * rotationSpeed, Space.World);
    }

    public void OnScroll(PointerEventData eventData)
    {
        if (currentModel == null || currentItem == null) return;
        zoom = Mathf.Clamp(zoom + eventData.scrollDelta.y * zoomSpeed, minZoom, maxZoom);
        currentModel.transform.localScale = Vector3.one * (currentItem.inspectionScale * zoom);
    }

    public void OnPointerDown(PointerEventData eventData) { }

    private void PlayTape()
    {
        if (currentItem == null || currentItem.tapeAudio == null) return;
        if (audioSource.isPlaying)
        {
            audioSource.Stop();
            if (playTapeButtonLabel != null) playTapeButtonLabel.text = "REPRODUCIR CINTA";
        }
        else
        {
            audioSource.clip = currentItem.tapeAudio;
            audioSource.Play();
            if (playTapeButtonLabel != null) playTapeButtonLabel.text = "DETENER CINTA";
        }
    }
}
