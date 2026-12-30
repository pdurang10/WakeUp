using System.Collections;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Añade este script al cofre del laberinto.
public class CofreJumpscare : MonoBehaviour
{
    [Header("Jugador")]
    public Transform jugador;
    public float distancia = 2.5f;
    public float anguloMirada = 35f;
    public MonoBehaviour[] desactivarDuranteSusto;

    [Tooltip("Márcalo si el aviso sale por detrás del cofre")]
    public bool invertirFrente;

    [Header("Modelos (hijos de este objeto)")]
    public GameObject cofreNormal;
    public GameObject mimico;
    [Tooltip("Colócalo en el suelo, donde quieres que caiga")]
    public GameObject coleccionable;

    [Header("Susto")]
    public float distanciaCara = 1f;
    public AudioClip sonidoSusto;
    [Range(0f, 1f)] public float volumen = 0.8f;

    Text aviso;
    Transform canvas;
    bool abierto;

    void Start()
    {
        if (coleccionable == null)
            Debug.LogWarning("EventoCofre: el campo Coleccionable está vacío.", this);
        else
        {
            // Si se ha arrastrado el prefab de la carpeta, se crea una copia delante del cofre
            if (!coleccionable.scene.IsValid())
                coleccionable = Instantiate(coleccionable, Centro() + Frente() * 0.9f - Vector3.up * AlturaCentro(),
                                            coleccionable.transform.rotation);
            coleccionable.SetActive(false);
        }
        if (mimico) mimico.SetActive(false);

        var go = new GameObject("CanvasCofre", typeof(Canvas), typeof(CanvasScaler));
        var c = go.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 90;
        var escala = go.GetComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1280, 720);
        canvas = go.transform;
        aviso = UIFactory.Texto(canvas, "Pulsa E para abrir el cofre", new Vector2(0, -250), new Vector2(600, 40));
        aviso.enabled = false;
    }

    void Update()
    {
        if (abierto || jugador == null) return;

        bool disponible = Time.timeScale > 0f &&
                          Vector3.Distance(jugador.position, Centro()) <= distancia && Delante() && Mirando();
        aviso.enabled = disponible;

#if ENABLE_INPUT_SYSTEM
        bool pulsada = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
        bool pulsada = Input.GetKeyDown(KeyCode.E);
#endif
        if (disponible && pulsada) StartCoroutine(Abrir());
    }

    Bounds Limites()
    {
        var r = cofreNormal ? cofreNormal.GetComponentInChildren<Renderer>() : null;
        return r ? r.bounds : new Bounds(transform.position, Vector3.zero);
    }

    Vector3 Centro() { return Limites().center; }
    float AlturaCentro() { return Limites().extents.y; }

    Vector3 Frente()
    {
        var t = cofreNormal ? cofreNormal.transform : transform;
        return invertirFrente ? -t.forward : t.forward;
    }

    bool Delante()
    {
        Vector3 lado = Vector3.ProjectOnPlane(jugador.position - Centro(), Vector3.up);
        return Vector3.Angle(Frente(), lado) <= 70f;
    }

    bool Mirando()
    {
        var cam = Camera.main;
        if (cam == null) return true;
        return Vector3.Angle(cam.transform.forward, Centro() - cam.transform.position) <= anguloMirada;
    }

    // Flecha verde en la escena: indica por dónde se abre
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawRay(Centro(), Frente() * 1.5f);
        Gizmos.DrawWireSphere(Centro() + Frente() * 1.5f, 0.1f);
    }

    IEnumerator Abrir()
    {
        abierto = true;
        aviso.enabled = false;
        foreach (var s in desactivarDuranteSusto) if (s) s.enabled = false;
        var audio = gameObject.AddComponent<AudioSource>();

        // 1. El cofre tiembla y cruje, cada vez más fuerte
        var cofre = cofreNormal.transform;
        Vector3 sitio = cofre.localPosition;
        audio.PlayOneShot(Crujido(), volumen);
        for (float t = 0; t < 1.4f; t += Time.deltaTime)
        {
            cofre.localPosition = sitio + Random.insideUnitSphere * 0.03f * (t / 1.4f);
            yield return null;
        }
        cofre.localPosition = sitio;

        // 2. Destello y cambio por el mímico
        var flash = UIFactory.Panel(canvas, Vector2.zero, new Vector2(4000, 4000), Color.black);
        var grupo = flash.AddComponent<CanvasGroup>();
        yield return new WaitForSeconds(0.12f);
        cofreNormal.SetActive(false);
        mimico.SetActive(true);
        grupo.alpha = 0;

        // 3. Se lanza a tu cara
        var m = mimico.transform;
        Vector3 posInicial = m.position;
        Quaternion rotInicial = m.rotation;
        Vector3 escala = m.localScale;
        var cam = Camera.main.transform;

        var rends = mimico.GetComponentsInChildren<Renderer>();
        var limites = rends[0].bounds;
        foreach (var r in rends) limites.Encapsulate(r.bounds);
        Vector3 haciaCentro = limites.center - posInicial;

        // Gira para mirarte (el frente del mímico es su eje Z)
        Vector3 haciaTi = Vector3.ProjectOnPlane(cam.position - limites.center, Vector3.up);
        float giro = Vector3.SignedAngle(m.forward, haciaTi, Vector3.up);
        Quaternion vuelta = Quaternion.AngleAxis(giro, Vector3.up);
        Quaternion rotFinal = vuelta * rotInicial;
        Vector3 posFinal = cam.position + cam.forward * distanciaCara - vuelta * haciaCentro;

        var luz = new GameObject("LuzSusto").AddComponent<Light>();
        luz.transform.position = cam.position + cam.up * 0.3f;
        luz.color = new Color(1f, 0.6f, 0.5f);
        luz.range = 4f;
        luz.intensity = 3f;

        audio.PlayOneShot(sonidoSusto ? sonidoSusto : Grito(), volumen);
        for (float t = 0; t < 1.3f; t += Time.deltaTime)
        {
            float k = Mathf.Clamp01(t / 0.18f);
            m.position = Vector3.Lerp(posInicial, posFinal, k) + Random.insideUnitSphere * 0.04f;
            m.rotation = Quaternion.Slerp(rotInicial, rotFinal, k) * Quaternion.Euler(0, 0, Mathf.Sin(t * 40f) * 5f);
            // "Muerde": se estira y se encoge
            float mordisco = Mathf.Sin(t * 22f) * 0.08f;
            m.localScale = Vector3.Scale(escala, new Vector3(1 - mordisco * 0.5f, 1 + mordisco, 1 - mordisco * 0.5f));
            yield return null;
        }

        // 4. Fundido a negro y desaparece
        for (float t = 0; t < 0.15f; t += Time.deltaTime)
        {
            grupo.alpha = t / 0.15f;
            yield return null;
        }
        grupo.alpha = 1;
        mimico.SetActive(false);
        m.position = posInicial;
        m.rotation = rotInicial;
        m.localScale = escala;
        Destroy(luz.gameObject);
        cofreNormal.SetActive(true);
        yield return new WaitForSeconds(0.3f);
        for (float t = 0; t < 0.5f; t += Time.deltaTime)
        {
            grupo.alpha = 1 - t / 0.5f;
            yield return null;
        }
        Destroy(flash);
        foreach (var s in desactivarDuranteSusto) if (s) s.enabled = true;

        // 5. Suelta el coleccionable: sale volando y cae
        if (coleccionable)
        {
            var c = coleccionable.transform;
            Vector3 destino = c.position;
            Quaternion rotDestino = c.rotation;
            Vector3 origen = cofreNormal.transform.position + Vector3.up * 0.7f;
            coleccionable.SetActive(true);
            for (float t = 0; t < 1f; )
            {
                t = Mathf.Min(1f, t + Time.deltaTime / 0.9f);
                c.position = Vector3.Lerp(origen, destino, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.8f;
                c.rotation = rotDestino * Quaternion.Euler(0, (1 - t) * 720f, 0);
                yield return null;
            }
        }
    }

    static AudioClip Crujido()
    {
        const int hz = 44100;
        var datos = new float[(int)(hz * 1.4f)];
        for (int i = 0; i < datos.Length; i++)
        {
            float t = (float)i / hz;
            float golpe = Mathf.Pow(1f - (t * 7f % 1f), 6f);
            datos[i] = (Random.Range(-0.5f, 0.5f) + Mathf.Sin(t * 500f) * 0.3f) * golpe * (0.3f + t * 0.5f);
        }
        var clip = AudioClip.Create("crujido", datos.Length, 1, hz, false);
        clip.SetData(datos, 0);
        return clip;
    }

    // Grito sintético por si no pones ningún sonido
    static AudioClip Grito()
    {
        const int hz = 44100;
        var datos = new float[hz];
        float fase = 0;
        for (int i = 0; i < datos.Length; i++)
        {
            float t = (float)i / hz;
            fase += (900f - 400f * t + Mathf.Sin(t * 90f) * 200f) / hz;
            datos[i] = ((fase % 1f) * 2f - 1f) * 0.5f + Random.Range(-0.4f, 0.4f);
            datos[i] *= 1f - t;
        }
        var clip = AudioClip.Create("grito", datos.Length, 1, hz, false);
        clip.SetData(datos, 0);
        return clip;
    }
}