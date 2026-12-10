using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Añade un objeto al inventario. Llama a Collect() desde tu sistema de
/// interacción, o deja activado "Usar Tecla E".
/// </summary>
public class HorrorInventoryPickup : MonoBehaviour
{
    [SerializeField] private HorrorItemData item;
    [SerializeField] private bool destroyOnCollect = true;
    [SerializeField] private bool usarTeclaE = true;
    [SerializeField] private float distancia = 2.5f;

    public void Collect()
    {
        if (item == null || HorrorInventory.Instance == null) return;
        if (!HorrorInventory.Instance.AddItem(item)) return;

        if (destroyOnCollect) Destroy(gameObject);
        else gameObject.SetActive(false);
    }

    private void Update()
    {
        if (!usarTeclaE || Time.timeScale == 0f) return;
        if (Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame) return;

        Camera cam = Camera.main;
        if (cam == null) return;

        if (Physics.Raycast(cam.transform.position, cam.transform.forward, out RaycastHit hit, distancia) &&
            hit.transform.IsChildOf(transform))
            Collect();
    }
}
