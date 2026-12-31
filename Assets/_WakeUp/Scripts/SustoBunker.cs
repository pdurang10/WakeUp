using UnityEngine;

public class SustoBunker : MonoBehaviour
{
    public enum Tipo { Pelota, CajaMusica, Portazo }
    public Tipo tipo;
    public AudioClip sonido;
    public float radio = 3f;
    public Transform objeto;          // pelota
    public Vector3 destino;           // desplazamiento local de la pelota
    public PuertaCelda puerta;

    AudioSource fuente;
    Vector3 origen;
    float inicio = -1f;
    bool hecho;

    void Start()
    {
        if (objeto) origen = objeto.localPosition;
        if (tipo != Tipo.CajaMusica) return;
        fuente = gameObject.AddComponent<AudioSource>();
        fuente.clip = sonido;
        fuente.loop = true;
        fuente.spatialBlend = 1f;
        fuente.rolloffMode = AudioRolloffMode.Linear;
        fuente.maxDistance = 12f;
    }

    void Update()
    {
        float d = Interaccion.Distancia(transform.position);

        if (tipo == Tipo.CajaMusica)
        {
            if (hecho) return;
            if (!fuente.isPlaying && d < 10f) fuente.Play();
            if (d < 2.3f)
            {
                hecho = true;
                fuente.Stop();
                Monedero.Yo.Mensaje("La música se ha parado...");
            }
            return;
        }

        if (!hecho && d < radio)
        {
            hecho = true;
            inicio = Time.time;
            if (tipo == Tipo.Portazo && puerta) puerta.Portazo();
            else if (sonido) AudioSource.PlayClipAtPoint(sonido, transform.position);
        }

        if (tipo == Tipo.Pelota && inicio >= 0f && objeto)
        {
            float t = Mathf.Clamp01((Time.time - inicio) / 3f);
            float s = 1f - (1f - t) * (1f - t);
            objeto.localPosition = origen + destino * s;
            objeto.localRotation = Quaternion.AngleAxis(s * destino.magnitude * 380f, Vector3.Cross(Vector3.up, destino));
        }
    }
}
