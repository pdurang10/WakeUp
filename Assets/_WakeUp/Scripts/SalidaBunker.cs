using UnityEngine;

// Compuerta de salida. La llave se usa con F desde tu inventario (HorrorItemReceiver).
public class SalidaBunker : MonoBehaviour
{
    public Escotilla escotilla;
    public HorrorItemData llaveItem;

    public void Salir() => escotilla.StartCoroutine(escotilla.Volver());

    void Update()
    {
        if (Time.timeScale == 0f || !Interaccion.Mira(transform, 2.5f)) return;
        if (!LlaveFinal.Conseguida) Monedero.Yo.Aviso("Cerrada. Necesitas una llave.");
        else if (HorrorEquippedHUD.Selected != llaveItem) Monedero.Yo.Aviso("Selecciona la llave en el inventario [I].");
    }
}