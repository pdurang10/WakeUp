using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

// Añade este script al mismo objeto que tiene DoorPivot.
public class PuertaCodigo : MonoBehaviour
{
    [Header("Jugador")]
    public Transform jugador;
    public float distancia = 2.5f;
    public float anguloMirada = 35f;
    public MonoBehaviour[] desactivarAlUsar;

    [Header("Puerta")]
    public string codigo = "4721";

    DoorPivot puerta;
    Text aviso, visor;
    GameObject panel;
    string clave = "";
    bool usando, abierta;
    CursorLockMode cursorAntes;
    MonoBehaviour control;      // FpsController, aunque no esté en la lista
    bool visibleAntes;

    void Start()
    {
        puerta = GetComponent<DoorPivot>();
        if (puerta == null)
        {
            Debug.LogError("PuertaCodigo debe estar en el mismo objeto que DoorPivot.", this);
            enabled = false;
            return;
        }
        puerta.bloqueada = true;
        CrearInterfaz();
    }

    void Update()
    {
        if (abierta || jugador == null) return;

        if (usando)
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            if (Tecla(false)) Cerrar();
            else EscribirConTeclado();
            return;
        }

        var r = GetComponentInChildren<Renderer>();
        Vector3 centro = r ? r.bounds.center : transform.position;
        var cam = Camera.main;
        bool disponible = Time.timeScale > 0f &&
                          Vector3.Distance(jugador.position, centro) <= distancia &&
                          (cam == null || Vector3.Angle(cam.transform.forward, centro - cam.transform.position) <= anguloMirada);
        aviso.enabled = disponible;
        if (disponible && Tecla(true)) Abrir();
    }

    // true = E (usar), false = X (salir)
    static bool Tecla(bool usar)
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        return k != null && (usar ? k.eKey : k.xKey).wasPressedThisFrame;
#else
        return Input.GetKeyDown(usar ? KeyCode.E : KeyCode.X);
#endif
    }

    void Abrir()
    {
        usando = true;
        aviso.enabled = false;
        clave = "";
        visor.text = "_ _ _ _";
        visor.color = Color.green;
        cursorAntes = Cursor.lockState;
        visibleAntes = Cursor.visible;
        foreach (var s in desactivarAlUsar) if (s) s.enabled = false;
        control = jugador.GetComponentInParent(System.Type.GetType("FpsController, Assembly-CSharp") ?? typeof(Transform)) as MonoBehaviour;
        if (control && control.enabled) control.enabled = false;
        else control = null;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        panel.SetActive(true);
    }

    void Cerrar()
    {
        usando = false;
        panel.SetActive(false);
        Cursor.lockState = cursorAntes;
        Cursor.visible = visibleAntes;
        foreach (var s in desactivarAlUsar) if (s) s.enabled = true;
        if (control) control.enabled = true;
    }

    // También se puede marcar con los números del teclado
    void EscribirConTeclado()
    {
        for (int n = 0; n <= 9 && usando; n++)
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k == null) return;
            var fila = n == 0 ? Key.Digit0 : Key.Digit1 + (n - 1);
            bool pulsada = k[fila].wasPressedThisFrame || k[Key.Numpad0 + n].wasPressedThisFrame;
#else
            bool pulsada = Input.GetKeyDown(KeyCode.Alpha0 + n) || Input.GetKeyDown(KeyCode.Keypad0 + n);
#endif
            if (pulsada) Pulsar(n.ToString());
        }
    }

    void Pulsar(string digito)
    {
        if (clave.Length >= codigo.Length) return;
        clave += digito;
        visor.color = Color.green;
        visor.text = clave;
        if (clave.Length < codigo.Length) return;

        if (clave == codigo)
        {
            abierta = true;
            Cerrar();
            puerta.bloqueada = false;
            puerta.Interact();      // usa tu animación y tus sonidos
        }
        else
        {
            visor.color = Color.red;
            visor.text = "ERROR";
            clave = "";
        }
    }

    void CrearInterfaz()
    {
        if (EventSystem.current == null)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        var go = new GameObject("CanvasPuerta", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var c = go.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 80;
        var escala = go.GetComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1280, 720);

        aviso = UIFactory.Texto(go.transform, "Puerta cerrada. Pulsa E", new Vector2(0, -250), new Vector2(600, 40));
        aviso.enabled = false;

        panel = UIFactory.Caja(go.transform, Vector2.zero, new Vector2(340, 520), new Color(0.12f, 0.13f, 0.15f));
        var t = panel.transform;
        var pantalla = UIFactory.Caja(t, new Vector2(0, 190), new Vector2(280, 80), Color.black).transform;
        visor = UIFactory.Texto(pantalla, "", Vector2.zero, new Vector2(280, 80), 40);
        for (int i = 0; i < 10; i++)
        {
            string d = ((i + 1) % 10).ToString();
            var pos = i == 9 ? new Vector2(0, -170) : new Vector2(-95 + i % 3 * 95, 100 - i / 3 * 90);
            UIFactory.Boton(t, d, pos, new Vector2(80, 75), () => Pulsar(d), new Color(0.35f, 0.37f, 0.4f));
        }
        UIFactory.Texto(t, "Pulsa X para salir", new Vector2(0, -237), new Vector2(300, 30), 17);
        panel.SetActive(false);
    }
}