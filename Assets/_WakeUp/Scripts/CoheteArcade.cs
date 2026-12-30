using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Ponlo en el objeto raíz del cohete. NO va en la carpeta Editor.
[DefaultExecutionOrder(10000)] // mueve la cámara después que tus otros scripts
public class CoheteArcade : MonoBehaviour
{
    [Header("Jugador")]
    public Camera camara;                    // vacío = Main Camera
    public Behaviour[] desactivarAlSentarse; // scripts de movimiento y de mirar

    [Header("Interacción")]
    public float distancia = 2f;
    public float alturaOjos = 1.1f;          // en alturas de asiento
    public float ojosAdelante = 0f;

    [Header("Viaje")]
    public float duracion = 30f;
    public int vueltas = 4;                  // vueltas completas (0 = no gira)
    public float inclinacion = 12f;          // grados hacia delante y atrás
    public float segundosPorBalanceo = 3f;
    public AudioClip musica;                 // opcional

    enum Estado { Libre, Sentado, Viajando }
    Estado estado;

    Transform[] piezas;
    Vector3[] posBase;
    Quaternion[] rotBase;
    Vector3 pivote, delante, derecha, ojos;
    Quaternion giro = Quaternion.identity;
    float inicio, miraX, miraY, cercaOriginal;
    Vector3 camPos;
    Quaternion camRot;
    CharacterController cuerpo;
    bool[] estabanActivos;
    bool cuerpoActivo;
    AudioSource audioViaje;

    void Start()
    {
        if (!camara) camara = Camera.main;

        Transform cohete = Buscar("Sphere"), asiento = Buscar("Sphere.001"),
                  volante = Buscar("Torus"), columna = Buscar("Cylinder"), poste = Buscar("Cylinder.004");
        if (!camara || !cohete || !asiento || !volante || !columna || !poste)
        {
            Debug.LogError("Falta la cámara o alguna pieza del cohete. Pon el script en la raíz del modelo.", this);
            enabled = false;
            return;
        }

        piezas = new[] { cohete, asiento, volante, columna };
        posBase = new Vector3[piezas.Length];
        rotBase = new Quaternion[piezas.Length];
        for (int i = 0; i < piezas.Length; i++)
        {
            posBase[i] = piezas[i].position;
            rotBase[i] = piezas[i].rotation;
        }

        Bounds a = Limites(asiento), p = Limites(poste);
        pivote = new Vector3(p.center.x, p.max.y, p.center.z);
        delante = Vector3.ProjectOnPlane(Limites(volante).center - a.center, Vector3.up).normalized;
        derecha = Vector3.Cross(Vector3.up, delante);
        ojos = a.center + Vector3.up * a.size.y * alturaOjos + delante * a.size.y * ojosAdelante;

        audioViaje = gameObject.AddComponent<AudioSource>();
        audioViaje.playOnAwake = false;
        audioViaje.loop = true;
    }

    void Update()
    {
        if (estado == Estado.Libre)
        {
            if (Cerca() && TeclaE()) Subir();
        }
        else if (estado == Estado.Sentado)
        {
            if (TeclaE()) Arrancar();
            else if (TeclaQ()) Bajar();
        }
        else Viajar();
    }

    void LateUpdate()
    {
        if (estado == Estado.Libre) return;

        Vector2 raton = Raton();
        miraX = Mathf.Clamp(miraX + raton.x, -110f, 110f);
        miraY = Mathf.Clamp(miraY - raton.y, -50f, 60f);
        camara.transform.SetPositionAndRotation(
            pivote + giro * (ojos - pivote),
            giro * Quaternion.LookRotation(delante, Vector3.up) * Quaternion.Euler(miraY, miraX, 0f));
    }

    void Subir()
    {
        estado = Estado.Sentado;
        miraX = 0f;
        miraY = 10f;

        camPos = camara.transform.localPosition;
        camRot = camara.transform.localRotation;
        cercaOriginal = camara.nearClipPlane;
        camara.nearClipPlane = 0.03f;

        estabanActivos = new bool[desactivarAlSentarse != null ? desactivarAlSentarse.Length : 0];
        for (int i = 0; i < estabanActivos.Length; i++)
            if (desactivarAlSentarse[i])
            {
                estabanActivos[i] = desactivarAlSentarse[i].enabled;
                desactivarAlSentarse[i].enabled = false;
            }

        cuerpo = camara.GetComponentInParent<CharacterController>();
        if (cuerpo)
        {
            cuerpoActivo = cuerpo.enabled;
            cuerpo.enabled = false;
        }
    }

    // El jugador no se ha movido: solo se devuelve la cámara a su sitio
    void Bajar()
    {
        estado = Estado.Libre;
        camara.transform.localPosition = camPos;
        camara.transform.localRotation = camRot;
        camara.nearClipPlane = cercaOriginal;
        if (cuerpo) cuerpo.enabled = cuerpoActivo;
        for (int i = 0; i < estabanActivos.Length; i++)
            if (desactivarAlSentarse[i]) desactivarAlSentarse[i].enabled = estabanActivos[i];
    }

    void Arrancar()
    {
        estado = Estado.Viajando;
        inicio = Time.time;
        if (musica)
        {
            audioViaje.clip = musica;
            audioViaje.Play();
        }
    }

    void Viajar()
    {
        float t = Time.time - inicio;
        if (t >= duracion)
        {
            Mover(Quaternion.identity);
            audioViaje.Stop();
            estado = Estado.Sentado;
            return;
        }

        // arranca y frena suavemente durante 3 segundos
        float fuerza = Mathf.SmoothStep(0f, 1f, Mathf.Min(t, duracion - t) / 3f);
        float balanceo = Mathf.Sin(t * 2f * Mathf.PI / segundosPorBalanceo) * inclinacion * fuerza;
        float rumbo = 360f * vueltas * Mathf.SmoothStep(0f, 1f, t / duracion);
        Mover(Quaternion.AngleAxis(rumbo, Vector3.up) * Quaternion.AngleAxis(balanceo, derecha));
    }

    void Mover(Quaternion nuevo)
    {
        giro = nuevo;
        for (int i = 0; i < piezas.Length; i++)
            piezas[i].SetPositionAndRotation(pivote + giro * (posBase[i] - pivote), giro * rotBase[i]);
    }

    bool Cerca()
    {
        Vector3 d = camara.transform.position - pivote;
        d.y = 0f;
        return d.magnitude < distancia;
    }

    void OnGUI()
    {
        string texto = null;
        if (estado == Estado.Libre && Cerca()) texto = "[E] Subirte al cohete";
        else if (estado == Estado.Sentado) texto = "[E] Poner en marcha     [Q] Bajarte";
        if (texto == null) return;

        var estilo = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter };
        estilo.fontSize = Mathf.Max(16, Screen.height / 35);
        estilo.normal.textColor = Color.white;
        float ancho = estilo.fontSize * 22f, alto = estilo.fontSize * 2f;
        GUI.Box(new Rect((Screen.width - ancho) / 2f, Screen.height * 0.78f, ancho, alto), texto, estilo);
    }

    Transform Buscar(string nombre)
    {
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
            if (t.name == nombre) return t;
        return null;
    }

    static Bounds Limites(Transform t)
    {
        Renderer[] r = t.GetComponentsInChildren<Renderer>();
        if (r.Length == 0) return new Bounds(t.position, Vector3.zero);
        Bounds b = r[0].bounds;
        foreach (var x in r) b.Encapsulate(x.bounds);
        return b;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Transform p = Buscar("Cylinder.004");
        Gizmos.DrawWireSphere(p ? p.position : transform.position, distancia);
    }

#if ENABLE_INPUT_SYSTEM
    static bool TeclaE() => Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
    static bool TeclaQ() => Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame;
    static Vector2 Raton() => Mouse.current != null ? Mouse.current.delta.ReadValue() * 0.1f : Vector2.zero;
#else
    static bool TeclaE() => Input.GetKeyDown(KeyCode.E);
    static bool TeclaQ() => Input.GetKeyDown(KeyCode.Q);
    static Vector2 Raton() => new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 2f;
#endif
}
