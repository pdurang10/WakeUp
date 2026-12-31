using UnityEngine;

public class SalidaBunker : MonoBehaviour
{
    public Escotilla escotilla;

    void Update()
    {
        if (!Interaccion.Mira(transform, 2.5f)) return;
        if (!LlaveFinal.Conseguida)
        {
            Monedero.Yo.Aviso("Cerrada. Necesitas una llave.");
            return;
        }
        Monedero.Yo.Aviso("[E] Salir del bunker");
        if (Monedero.TeclaE()) escotilla.StartCoroutine(escotilla.Volver());
    }
}
