using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using TMPro;

public class HorrorInventorySlot : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private GameObject newMarker;
    [SerializeField] private GameObject selectionGlow;

    private HorrorItemData item;
    private HorrorInventoryUI owner;
    private bool hovered;

    // Con data = null la casilla queda vacía.
    public void Bind(HorrorItemData data, HorrorInventoryUI inventoryUI, bool isNew, bool selected)
    {
        item = data;
        owner = inventoryUI;
        bool hasIcon = data != null && data.inventoryIcon != null;

        iconImage.sprite = hasIcon ? data.inventoryIcon : null;
        iconImage.enabled = hasIcon;
        nameText.text = data != null && !hasIcon ? data.displayName : "";
        newMarker.SetActive(data != null && isNew);
        selectionGlow.SetActive(data != null && selected);
    }

    public void OnPointerEnter(PointerEventData eventData) => hovered = true;
    public void OnPointerExit(PointerEventData eventData) => hovered = false;

    private void OnDisable() => hovered = false;

    // Clic izquierdo: examinar.
    public void OnPointerClick(PointerEventData eventData)
    {
        if (item != null && owner != null && eventData.button == PointerEventData.InputButton.Left)
            owner.Inspect(item);
    }

    // Clic derecho: menú de opciones. Se lee directamente del ratón para que
    // funcione aunque el Input System de la interfaz no tenga el botón asignado.
    private void Update()
    {
        if (!hovered || item == null || owner == null) return;

        // Pistas, documentos y coleccionables solo se examinan: no tienen menú.
        if (item.category != HorrorItemCategory.Objects && item.category != HorrorItemCategory.KeyItems &&
            item.category != HorrorItemCategory.Tapes) return;
        Mouse mouse = Mouse.current;
        if (mouse == null || !mouse.rightButton.wasPressedThisFrame) return;

        HorrorItemData chosen = item;
        HorrorInventoryUI ui = owner;
        Transform root = transform;
        while (root.parent != null && root.parent != ui.transform) root = root.parent;

        ui.Inspect(chosen);
        HorrorUseMenu.Show(chosen, ui, root, mouse.position.ReadValue());
    }
}