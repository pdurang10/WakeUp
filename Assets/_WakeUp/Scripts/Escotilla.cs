using System.Collections;
using UnityEngine;

// Escotilla del laberinto. También gestiona el fundido a negro y el viaje.
public class Escotilla : MonoBehaviour
{
    public Transform tapa;               // gira al abrirse
    public Transform entradaBunker;
    public AudioClip chirrido, portazo, ambiente;
    public float distancia = 2.5f;

    AudioSource audioAmbiente;
    Vector3 vueltaPos;
    Quaternion vueltaRot, tapaCerrada;
    float negro;
    bool viajando;

    void Start()
    {
        tapaCerrada = tapa.localRotation;
        audioAmbiente = gameObject.AddComponent<AudioSource>();
        audioAmbiente.clip = ambiente;
        audioAmbiente.loop = true;
        audioAmbiente.playOnAwake = false;
    }

    void Update()
    {
        if (viajando || !Camera.main) return;
        // basta con estar cerca: no depende de la mirada ni de los colliders
        Vector3 d = Camera.main.transform.position - transform.position;
        if (Mathf.Abs(d.y) > 3f) return;
        d.y = 0f;
        if (d.magnitude > distancia) return;
        Monedero.Yo.Aviso("[E] Abrir la escotilla y bajar");
        if (Monedero.TeclaE()) StartCoroutine(Bajar());
    }

    IEnumerator Bajar()
    {
        viajando = true;
        Interaccion.Sonar(chirrido);
        for (float t = 0f; t < 1.3f; t += Time.deltaTime)
        {
            tapa.localRotation = tapaCerrada * Quaternion.Euler(105f * Mathf.SmoothStep(0f, 1f, t / 1.3f), 0f, 0f);
            yield return null;
        }
        Transform jugador = Interaccion.Jugador;
        vueltaPos = jugador.position;
        vueltaRot = jugador.rotation;

        yield return Fundido(0f, 1f, 0.8f);
        // sube al jugador lo que haga falta para que los pies queden en el suelo
        var cuerpo = jugador.GetComponent<CharacterController>();
        float pies = cuerpo ? (cuerpo.height / 2f - cuerpo.center.y) * jugador.lossyScale.y + cuerpo.skinWidth : 0f;
        Interaccion.Mover(entradaBunker.position + Vector3.up * pies, entradaBunker.rotation);
        tapa.localRotation = tapaCerrada;
        yield return new WaitForSeconds(0.6f);
        Interaccion.Sonar(portazo);
        audioAmbiente.Play();
        yield return Fundido(1f, 0f, 1.5f);
        Monedero.Yo.Mensaje("La escotilla se ha cerrado detrás de ti.");
        viajando = false;
    }

    public IEnumerator Volver()
    {
        if (viajando) yield break;      // evita lanzar la salida dos veces
        viajando = true;
        Interaccion.Sonar(chirrido);
        yield return Fundido(0f, 1f, 1.2f);
        Interaccion.Mover(vueltaPos, vueltaRot);
        audioAmbiente.Stop();
        yield return Fundido(1f, 0f, 1.2f);
        viajando = false;
    }

    public IEnumerator Fundido(float desde, float hasta, float segundos)
    {
        for (float t = 0f; t < segundos; t += Time.deltaTime)
        {
            negro = Mathf.Lerp(desde, hasta, t / segundos);
            yield return null;
        }
        negro = hasta;
    }

    void OnGUI()
    {
        if (negro <= 0f) return;
        GUI.color = new Color(0f, 0f, 0f, negro);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}