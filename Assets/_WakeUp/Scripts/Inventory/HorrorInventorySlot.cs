using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class HorrorInventorySlot : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private GameObject newMarker;
    [SerializeField] private GameObject selectionGlow;

    private HorrorItemData item;
    private HorrorInventoryUI owner;

    public void Bind(HorrorItemData data, HorrorInventoryUI inventoryUI, bool isNew, bool selected)
    {
        item = data;
        owner = inventoryUI;
        bool has = data != null;
        bool hasIcon = has && data.inventoryIcon != null;

        if (iconImage != null)
        {
            iconImage.sprite = has ? data.inventoryIcon : null;
            iconImage.enabled = hasIcon;
            iconImage.preserveAspect = true;
        }
        // Con icono no se pone el nombre encima; sin icono sirve de respaldo.
        if (nameText != null)
        {
            nameText.text = has && !hasIcon ? data.displayName : "";
            nameText.gameObject.SetActive(has && !hasIcon);
        }
        if (newMarker != null) newMarker.SetActive(has && isNew);
        if (selectionGlow != null) selectionGlow.SetActive(has && selected);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (item != null && owner != null) owner.Inspect(item);
    }
}