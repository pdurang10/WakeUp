using UnityEngine;

// Moneda del reguero: gira y se recoge al pasar por encima.
// La crea RegueroMonedas: no hay que ponerla en ningún objeto.
public class Moneda : MonoBehaviour
{
    public AudioClip sonido;
    public float radio = 0.8f;       // distancia en el suelo para recogerla
    public float giro = 120f;        // grados por segundo

    void Update()
    {
        transform.Rotate(0f, giro * Time.deltaTime, 0f, Space.World);

        Camera cam = Camera.main;
        if (!cam) return;
        Vector3 d = cam.transform.position - transform.position;
        if (Mathf.Abs(d.y) > 2f) return;
        d.y = 0f;
        if (d.magnitude > radio) return;

        Monedero.Yo.monedas++;
        if (sonido) AudioSource.PlayClipAtPoint(sonido, cam.transform.position);
        Destroy(gameObject);
    }
}
