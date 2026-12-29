using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

// Añade este script al objeto del ordenador.
public partial class OrdenadorSeguridad : MonoBehaviour
{
    [Header("Jugador")]
    public Transform jugador;
    public float distancia = 2.5f;
    [Tooltip("Scripts de movimiento y cámara que se desactivan al usar el PC")]
    public MonoBehaviour[] desactivarAlUsar;

    [Tooltip("Cuánto puedes desviar la vista y que siga saliendo el aviso (grados)")]
    public float anguloMirada = 30f;

    [Header("Monstruo")]
    public Transform monstruo;
    public float distanciaPeligro = 8f;

    [Header("Secreto")]
    public string codigoSecreto = "4721";
    public int victoriasParaDesbloquear = 3;

    [Header("Aspecto")]
    [Tooltip("Opcional: tu propia imagen de fondo")]
    public Sprite fondoPantalla;

    Text aviso, reloj;
    GameObject escritorio, iconoSecreto;
    readonly Dictionary<string, GameObject> ventanas = new Dictionary<string, GameObject>();
    Blackjack blackjack;
    bool abierto;
    bool audioPausadoAntes;
    CursorLockMode cursorAntes;
    bool cursorVisibleAntes;

    void Start()
    {
        CrearInterfaz();
    }

    void Update()
    {
        if (jugador == null) return;
        bool cerca = Vector3.Distance(jugador.position, transform.position) <= distancia;
        bool pausado = Time.timeScale == 0f;
        bool disponible = cerca && !pausado && MirandoAlPC();
        aviso.enabled = disponible && !abierto;

        bool peligro = monstruo != null && monstruo.gameObject.activeInHierarchy &&
                       Vector3.Distance(monstruo.position, jugador.position) <= distanciaPeligro;
        aviso.text = peligro ? "No es momento... está demasiado cerca" : "Pulsa E para usar el ordenador";

        if (abierto && peligro && !saliendo)
        {
            // Interrumpe lo que esté haciendo y te saca
            StopCoroutine(transicion);
            transicion = StartCoroutine(SalidaUrgente());
            return;
        }

        if (abierto) reloj.text = System.DateTime.Now.ToString("HH:mm");

        if (enTransicion) return;

        if (!abierto && disponible && !peligro && TeclaUsar()) Abrir();
        else if (abierto && TeclaSalir()) Cerrar();
    }

    // Por si se cambia de escena con el ordenador abierto
    void OnDisable()
    {
        if (abierto) AudioListener.pause = audioPausadoAntes;
    }

    bool MirandoAlPC()
    {
        var cam = Camera.main;
        if (cam == null) return true;
        var r = GetComponentInChildren<Renderer>();
        Vector3 centro = r ? r.bounds.center : transform.position;
        return Vector3.Angle(cam.transform.forward, centro - cam.transform.position) <= anguloMirada;
    }

    // Esfera roja en la escena para ajustar la distancia de peligro
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, distanciaPeligro);
    }

    bool TeclaUsar()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.E);
#endif
    }

    bool TeclaSalir()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.xKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.X);
#endif
    }

    void Abrir()
    {
        abierto = true;
        cursorAntes = Cursor.lockState;
        cursorVisibleAntes = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        foreach (var s in desactivarAlUsar) if (s) s.enabled = false;
        // Silencia el juego (monstruo incluido) mientras se usa el PC
        audioPausadoAntes = AudioListener.pause;
        AudioListener.pause = true;
        transicion = StartCoroutine(Entrar());
        foreach (var v in ventanas.Values) v.SetActive(false);
    }

    public void Cerrar()
    {
        if (!enTransicion) transicion = StartCoroutine(Salir());
    }

    void CrearInterfaz()
    {
        if (FindSystem() == null)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        var go = new GameObject("CanvasOrdenador", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var escala = go.GetComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1280, 720);
        escala.matchWidthOrHeight = 0.5f;

        aviso = UIFactory.Texto(go.transform, "Pulsa E para usar el ordenador",
                                new Vector2(0, -250), new Vector2(600, 40));
        aviso.enabled = false;

        // Marco del monitor y pantalla
        escritorio = UIFactory.Caja(go.transform, Vector2.zero, new Vector2(1124, 664), new Color(0.03f, 0.03f, 0.03f));
        var pantalla = UIFactory.Panel(escritorio.transform, Vector2.zero, new Vector2(1100, 640), Color.white);
        var fondo = pantalla.GetComponent<Image>();
        fondo.sprite = fondoPantalla != null ? fondoPantalla : CrearFondo();
        var t = pantalla.transform;
        pantalla.AddComponent<AnimacionFondo>();

        var amarillo = new Color(0.95f, 0.75f, 0.25f);
        var papel = new Color(0.93f, 0.93f, 0.9f);
        Icono(t, "Registro", "TXT", 0, papel, () => AbrirTexto("registro_guardia.txt",
            "03:12 - Las luces del laberinto se han encendido solas.\n\n03:40 - He oído una máquina en el sótano. Allí no hay nada enchufado."));
        Icono(t, "Aviso jefe", "!", 1, amarillo, () => AbrirTexto("aviso_jefe.txt",
            "Que NADIE pulse el botón rojo del laberinto.\n\nVa en serio."));
        Icono(t, "Notas", "TXT", 2, papel, () => AbrirTexto("notas.txt",
            "El ordenador solo suelta sus secretos a quien gana al blackjack..."));
        Icono(t, "Blackjack", "♠", 3, new Color(0.1f, 0.5f, 0.25f), AbrirBlackjack);
        iconoSecreto = Icono(t, "CLASIFICADO", "?", 4, new Color(0.75f, 0.15f, 0.15f),
            () => AbrirTexto("CLASIFICADO.txt", "Puerta del sótano.\n\nCódigo: " + codigoSecreto));
        iconoSecreto.SetActive(false);

        // Barra de tareas
        var barra = UIFactory.Panel(t, new Vector2(0, -297), new Vector2(1100, 46), new Color(0.08f, 0.1f, 0.16f, 0.95f)).transform;
        UIFactory.Boton(barra, "Inicio", new Vector2(-490, 0), new Vector2(100, 36),
            () => AbrirTexto("Sistema", "SEGURIDAD OS v2.1\n\nUsuario: guardia_nocturno\nEstado: nadie vigila."));
        UIFactory.Texto(barra, "Pulsa X para salir", new Vector2(220, 0), new Vector2(200, 36), 17);
        UIFactory.Boton(barra, "Apagar", new Vector2(390, 0), new Vector2(100, 36), Cerrar, new Color(0.7f, 0.2f, 0.2f));
        reloj = UIFactory.Texto(barra, "", new Vector2(495, 0), new Vector2(90, 36), 20);

        CrearArchivosExtra(t);
        CrearVista(go.transform);
    }

    GameObject Icono(Transform padre, string nombre, string simbolo, int hueco, Color color, UnityAction accion)
    {
        var b = UIFactory.Boton(padre, "", new Vector2(-475 + hueco / 5 * 125, 255 - hueco % 5 * 108), new Vector2(116, 104), accion, Color.white);
        var c = b.colors;
        c.normalColor = c.selectedColor = new Color(1, 1, 1, 0);
        c.highlightedColor = new Color(1, 1, 1, 0.25f);
        c.pressedColor = new Color(1, 1, 1, 0.4f);
        b.colors = c;
        var dibujo = UIFactory.Caja(b.transform, new Vector2(0, 14), new Vector2(54, 64), color).transform;
        dibujo.GetComponent<Image>().raycastTarget = false;
        UIFactory.Texto(dibujo, simbolo, Vector2.zero, new Vector2(54, 64), simbolo.Length > 1 ? 18 : 36).color =
            color.grayscale > 0.6f ? Color.black : Color.white;
        var etiqueta = UIFactory.Texto(b.transform, nombre, new Vector2(0, -36), new Vector2(116, 24), 17);
        etiqueta.gameObject.AddComponent<Shadow>().effectColor = Color.black;
        return b.gameObject;
    }

    // Crea (una sola vez) una ventana que se puede arrastrar y cerrar
    Transform Ventana(string titulo, Vector2 tam, Color color)
    {
        if (!ventanas.TryGetValue(titulo, out var v))
        {
            var padre = iconoSecreto.transform.parent;
            var pos = new Vector2(60 + ventanas.Count % 4 * 25, 30 - ventanas.Count % 4 * 25);
            if (tam.x > 700) pos = new Vector2(60, 20);
            v = UIFactory.Caja(padre, pos, tam, color);
            var barra = UIFactory.Panel(v.transform, new Vector2(0, tam.y / 2 - 20), new Vector2(tam.x, 40), new Color(0.12f, 0.3f, 0.65f));
            barra.AddComponent<ArrastrarVentana>();
            UIFactory.Texto(barra.transform, "  " + titulo, new Vector2(-25, 0), new Vector2(tam.x - 60, 40), 20, TextAnchor.MiddleLeft);
            var ventana = v;
            UIFactory.Boton(barra.transform, "X", new Vector2(tam.x / 2 - 24, 0), new Vector2(40, 32),
                () => ventana.SetActive(false), new Color(0.8f, 0.2f, 0.2f));
            ventanas[titulo] = v;
        }
        v.SetActive(true);
        v.transform.SetAsLastSibling();
        return v.transform;
    }

    void AbrirTexto(string titulo, string contenido)
    {
        bool nueva = !ventanas.ContainsKey(titulo);
        var v = Ventana(titulo, new Vector2(520, 320), new Color(0.96f, 0.96f, 0.93f));
        if (nueva)
            UIFactory.Texto(v, contenido, new Vector2(0, -20), new Vector2(470, 240), 24, TextAnchor.UpperLeft).color =
                new Color(0.1f, 0.1f, 0.1f);
    }

    void AbrirBlackjack()
    {
        var v = Ventana("Blackjack", new Vector2(820, 540), new Color(0.04f, 0.36f, 0.2f));
        if (blackjack == null)
        {
            blackjack = gameObject.AddComponent<Blackjack>();
            blackjack.Crear(v, victoriasParaDesbloquear, victorias =>
            {
                if (victorias < victoriasParaDesbloquear || iconoSecreto.activeSelf) return;
                iconoSecreto.SetActive(true);
                AbrirTexto("¡Aviso del sistema!", "Archivo desbloqueado.\n\nRevisa CLASIFICADO en el escritorio.");
            });
        }
        blackjack.Abrir();
    }

    // Paisaje nocturno propio: cielo, luna y colinas
    static Sprite CrearFondo()
    {
        const int w = 440, h = 256;
        var tex = new Texture2D(w, h);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Color c = Color.Lerp(new Color(0.2f, 0.45f, 0.65f), new Color(0.03f, 0.05f, 0.18f), (float)y / h);
                if (Vector2.Distance(new Vector2(x, y), new Vector2(360, 200)) < 22) c = new Color(0.95f, 0.93f, 0.75f);
                if (y < 90 + 28 * Mathf.Sin(x * 0.014f + 1f)) c = new Color(0.08f, 0.24f, 0.22f);
                if (y < 58 + 22 * Mathf.Sin(x * 0.021f + 4f)) c = new Color(0.04f, 0.15f, 0.13f);
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
    }

    static EventSystem FindSystem()
    {
#if UNITY_2023_1_OR_NEWER
        return FindFirstObjectByType<EventSystem>();
#else
        return FindObjectOfType<EventSystem>();
#endif
    }
}