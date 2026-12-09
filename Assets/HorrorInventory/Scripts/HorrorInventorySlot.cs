using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class HorrorInventorySlot : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private GameObject newMarker;
    [SerializeField] private Image backgroundImage;

    [Header("Horror appearance")]
    [SerializeField] private Color normalColor = new Color(0.10f, 0.085f, 0.085f, 0.96f);
    [SerializeField] private Color importantColor = new Color(0.24f, 0.045f, 0.055f, 0.98f);

    private HorrorItemData item;
    private HorrorInventoryUI owner;

    public void Bind(HorrorItemData data, HorrorInventoryUI inventoryUI, bool isNew)
    {
        item = data;
        owner = inventoryUI;

        if (iconImage != null)
        {
            iconImage.sprite = data.inventoryIcon;
            iconImage.enabled = data.inventoryIcon != null;
            iconImage.preserveAspect = true;
        }

        if (nameText != null)
        {
            nameText.text = data.displayName;
            nameText.color = new Color(0.82f, 0.78f, 0.73f, 1f);
        }

        if (newMarker != null) newMarker.SetActive(isNew);
        if (backgroundImage != null)
            backgroundImage.color = data.isImportant ? importantColor : normalColor;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (item != null && owner != null) owner.Inspect(item);
    }
}