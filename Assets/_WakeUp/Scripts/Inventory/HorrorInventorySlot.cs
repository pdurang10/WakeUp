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
    [SerializeField] private Outline selectionOutline;

    [Header("Apariencia")]
    [SerializeField] private Color normalColor = new Color(0.12f, 0.10f, 0.10f, 1f);
    [SerializeField] private Color importantColor = new Color(0.26f, 0.05f, 0.06f, 1f);

    private HorrorItemData item;
    private HorrorInventoryUI owner;

    public void Bind(HorrorItemData data, HorrorInventoryUI inventoryUI, bool isNew, bool selected)
    {
        item = data;
        owner = inventoryUI;

        if (iconImage != null)
        {
            iconImage.sprite = data.inventoryIcon;
            iconImage.enabled = data.inventoryIcon != null;
            iconImage.preserveAspect = true;
        }

        if (nameText != null) nameText.text = data.displayName;
        if (newMarker != null) newMarker.SetActive(isNew);
        if (backgroundImage != null) backgroundImage.color = data.isImportant ? importantColor : normalColor;
        if (selectionOutline != null) selectionOutline.enabled = selected;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (item != null && owner != null) owner.Inspect(item);
    }
}
