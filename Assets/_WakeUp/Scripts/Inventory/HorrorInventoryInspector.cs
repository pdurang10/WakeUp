using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HorrorInventoryInspector : MonoBehaviour
{
    [SerializeField] private HorrorModelViewer viewer;
    [SerializeField] private TMP_Text itemName;
    [SerializeField] private TMP_Text itemDescription;
    [SerializeField] private TMP_Text itemLore;
    [SerializeField] private ScrollRect loreScroll;
    [SerializeField] private Button playTapeButton;
    [SerializeField] private TMP_Text playTapeButtonLabel;

    private HorrorItemData currentItem;
    private AudioSource audioSource;
    private bool playing;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.ignoreListenerPause = true;
        if (playTapeButton != null) playTapeButton.onClick.AddListener(PlayTape);
    }

    public void Show(HorrorItemData item)
    {
        if (item == null) { Close(); return; }
        StopTape();
        currentItem = item;

        if (itemName != null) itemName.text = item.displayName.ToUpperInvariant();
        if (itemDescription != null) itemDescription.text = item.inspectionText;
        if (itemLore != null) itemLore.text = item.loreText;
        if (loreScroll != null) loreScroll.verticalNormalizedPosition = 1f;
        if (playTapeButton != null) playTapeButton.gameObject.SetActive(item.tapeAudio != null);
        if (viewer != null) viewer.Show(item);
    }

    public void Close()
    {
        StopTape();
        currentItem = null;
        if (itemName != null) itemName.text = "SIN EVIDENCIAS";
        if (itemDescription != null) itemDescription.text = "No hay nada en este apartado... todavía.";
        if (itemLore != null) itemLore.text = "";
        if (playTapeButton != null) playTapeButton.gameObject.SetActive(false);
        if (viewer != null) viewer.Clear();
    }

    private void Update()
    {
        if (playing && audioSource != null && !audioSource.isPlaying) StopTape();
    }

    private void PlayTape()
    {
        if (currentItem == null || currentItem.tapeAudio == null) return;
        if (playing) { StopTape(); return; }

        audioSource.clip = currentItem.tapeAudio;
        audioSource.Play();
        playing = true;
        if (playTapeButtonLabel != null) playTapeButtonLabel.text = "DETENER CINTA";
    }

    private void StopTape()
    {
        playing = false;
        if (audioSource != null) audioSource.Stop();
        if (playTapeButtonLabel != null) playTapeButtonLabel.text = "REPRODUCIR CINTA";
    }

    private void OnDisable() => StopTape();
}
