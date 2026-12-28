using UnityEngine;

/// <summary>
/// Coloca este componente en la figura del mundo. PlayerInteractor debe llamar a Interact()
/// cuando el raycast del jugador detecte este componente.
/// </summary>
public class HorrorCollectiblePickup : MonoBehaviour
{
    [Header("Datos de la figura")]
    [SerializeField] private HorrorItemData itemData;
    [SerializeField] private HorrorCollectibleInspectionUI inspectionUI;

    [Header("Al recoger")]
    [SerializeField] private bool destroyObjectAfterCollection = true;

    private bool inspectionInProgress;
    private bool collected;

    public HorrorItemData ItemData => itemData;

    public void Interact()
    {
        if (collected || inspectionInProgress || itemData == null) return;

        if (itemData.category != HorrorItemCategory.Collectibles)
        {
            Debug.LogError("La figura '" + itemData.name + "' debe tener la categoría Collectibles en su HorrorItemData.", this);
            return;
        }

        if (HorrorInventory.Instance == null)
        {
            Debug.LogError("No se encuentra HorrorInventory en la escena.", this);
            return;
        }

        if (HorrorInventory.Instance.HasItem(itemData.itemId))
        {
            MarkCollected();
            return;
        }

        if (inspectionUI == null)
        {
            Debug.LogError("Asigna HorrorCollectibleInspectionUI en el pickup de la figura.", this);
            return;
        }

        inspectionInProgress = inspectionUI.Open(itemData, this);
    }

    public void OnInspectionClosed()
    {
        inspectionInProgress = false;
    }

    public void MarkCollected()
    {
        collected = true;
        inspectionInProgress = false;

        if (destroyObjectAfterCollection)
        {
            Destroy(gameObject);
        }
        else
        {
            foreach (Collider col in GetComponentsInChildren<Collider>(true)) col.enabled = false;
            foreach (Renderer rend in GetComponentsInChildren<Renderer>(true)) rend.enabled = false;
            enabled = false;
        }
    }
}
