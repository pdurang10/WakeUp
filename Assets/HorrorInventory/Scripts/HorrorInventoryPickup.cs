using UnityEngine;

/// <summary>
/// Añade un objeto al inventario al interactuar. Llama a Collect() desde
/// tu sistema de interacción si ya tienes uno.
/// </summary>
public class HorrorInventoryPickup : MonoBehaviour
{
    [SerializeField] private HorrorItemData item;
    [SerializeField] private bool destroyOnCollect = true;

    public void Collect()
    {
        if (item == null || HorrorInventory.Instance == null) return;

        if (HorrorInventory.Instance.AddItem(item))
        {
            if (destroyOnCollect)
                Destroy(gameObject);
            else
                gameObject.SetActive(false);
        }
    }

    // Ejemplo opcional: recoger al pulsar E mirando al objeto.
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.E))
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            Ray ray = new Ray(cam.transform.position, cam.transform.forward);
            if (Physics.Raycast(ray, out RaycastHit hit, 2.5f) &&
                hit.transform == transform)
            {
                Collect();
            }
        }
    }
}
