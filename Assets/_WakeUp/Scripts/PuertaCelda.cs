using UnityEngine;

public class PuertaCelda : MonoBehaviour
{
    public float anguloAbierta = 100f;
    public bool abierta;
    public AudioClip chirrido, portazo;
    public float distancia = 2.2f;

    Quaternion cerrada;
    float velocidad = 90f;

    void Start()
    {
        cerrada = transform.localRotation;
        transform.localRotation = Objetivo();
    }

    Quaternion Objetivo() => cerrada * Quaternion.Euler(0f, abierta ? anguloAbierta : 0f, 0f);

    void Update()
    {
        transform.localRotation = Quaternion.RotateTowards(transform.localRotation, Objetivo(), velocidad * Time.deltaTime);
        if (!Interaccion.Mira(transform, distancia)) return;
        Monedero.Yo.Aviso(abierta ? "[E] Cerrar la celda" : "[E] Abrir la celda");
        if (!Monedero.TeclaE()) return;
        abierta = !abierta;
        velocidad = 90f;
        if (chirrido) AudioSource.PlayClipAtPoint(chirrido, transform.position);
    }

    public void Portazo()
    {
        if (!abierta) return;
        abierta = false;
        velocidad = 500f;
        if (portazo) AudioSource.PlayClipAtPoint(portazo, transform.position);
    }
}
