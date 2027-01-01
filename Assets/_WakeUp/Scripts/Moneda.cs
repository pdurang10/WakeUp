using UnityEngine;

// Moneda del reguero: gira. Se puede coleccionar UNA.
public class Moneda : MonoBehaviour
{
    public AudioClip sonido;
    public HorrorItemData item;
    public float distancia = 2.5f;
    public float giro = 120f;

    bool inspeccionada;

    void Update()
    {
        if (Time.timeScale == 0f) return;
        transform.Rotate(0f, giro * Time.deltaTime, 0f, Space.World);

        var inventario = HorrorInventory.Instance;
        if (!item || !inventario) return;
        if (inventario.HasItem(item.itemId))
        {
            if (inspeccionada) Destroy(gameObject);    // esta es la que se ha cogido
            return;
        }
        inspeccionada = false;

        Camera cam = Camera.main;
        if (!cam || Vector3.Distance(cam.transform.position, transform.position) > distancia) return;
        var rayo = new Ray(cam.transform.position, cam.transform.forward);
        foreach (var r in GetComponentsInChildren<Renderer>())
        {
            Bounds b = r.bounds;
            b.Expand(0.25f);     // es pequeña: margen para apuntar
            if (!b.IntersectRay(rayo)) continue;
            Monedero.Yo.Aviso("[E] Examinar moneda");
            if (!Monedero.TeclaE()) return;
            var ui = FindFirstObjectByType<HorrorCollectibleInspectionUI>(FindObjectsInactive.Include);
            if (!ui) { Debug.LogError("No hay HorrorCollectibleInspectionUI en la escena."); return; }
            inspeccionada = ui.Open(item, null);
            if (inspeccionada && sonido) AudioSource.PlayClipAtPoint(sonido, cam.transform.position);
            return;
        }
    }
}