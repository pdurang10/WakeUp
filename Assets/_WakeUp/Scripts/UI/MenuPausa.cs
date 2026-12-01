using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(100)]
public class MenuPausa : MonoBehaviour
{
    // Claves de PlayerPrefs del guardado (las usa también MenuPrincipal).
    public const string ClaveGuardada = "PartidaGuardada";
    public const string ClaveCargar = "CargarPartida";
    const string ClaveX = "GuardadoX";
    const string ClaveY = "GuardadoY";
    const string ClaveZ = "GuardadoZ";
    const string ClaveRotY = "GuardadoRotY";
    const string ClavePuertas = "GuardadoPuertas";
    const string ClaveHayMonstruo = "GuardadoHayMonstruo";
    const string ClaveMonX = "GuardadoMonX";
    const string ClaveMonY = "GuardadoMonY";
    const string ClaveMonZ = "GuardadoMonZ";
    const string ClaveMonRotY = "GuardadoMonRotY";

    public GameObject panelPausa;
    public GameObject panelInventario;
    public GameObject panelOpciones;

    [Tooltip("Nombre exacto de la escena del menú principal (debe estar en Build Profiles / Build Settings).")]
    public string escenaMenu = "MenuPrincipal";

    public FpsController controladorJugador;

    [Header("Guardado")]
    [Tooltip("Opcional: objeto (por ejemplo un texto 'Partida guardada') que se muestra unos segundos al guardar.")]
    public GameObject avisoGuardado;
    public float segundosAviso = 2f;
    [Tooltip("Botón de cargar partida: se desactiva (y se ve en gris) si no hay partida guardada.")]
    public Button botonCargar;
    [Tooltip("Panel de confirmación al salir al menú (texto + botones Sí y No). Empieza desactivado.")]
    public GameObject panelConfirmarSalir;
    [Tooltip("Guarda qué puertas están abiertas (scripts Door y DoorPivot).")]
    public bool guardarPuertas = true;
    [Tooltip("Guarda dónde está el monstruo.")]
    public bool guardarMonstruo = true;
    [Tooltip("Si está vacío, busca el monstruo con el script Deambular.")]
    public NavMeshAgent monstruo;

    private bool juegoPausado = false;
    private bool inventarioAbierto = false;
    private Coroutine rutinaAviso;

    class EntradaPuerta
    {
        public string id;
        public Door normal;
        public DoorPivot pivote;
        public bool Abierta { get { return normal != null ? normal.IsOpen : pivote.IsOpen; } }
        public float Velocidad
        {
            get { return normal != null ? normal.openSpeed : pivote.openSpeed; }
            set { if (normal != null) normal.openSpeed = value; else pivote.openSpeed = value; }
        }
        public void Alternar()
        {
            if (normal != null) normal.Interact();
            else pivote.Interact();
        }
    }

    readonly List<EntradaPuerta> puertas = new List<EntradaPuerta>();

    void Awake()
    {
        // Se registran aquí, antes de que DoorPivot mueva las puertas en su Start.
        RegistrarPuertas();
    }

    void Start()
    {
        panelPausa.SetActive(false);
        panelInventario.SetActive(false);
        if (panelOpciones != null) panelOpciones.SetActive(false);
        if (avisoGuardado != null) avisoGuardado.SetActive(false);
        if (panelConfirmarSalir != null) panelConfirmarSalir.SetActive(false);

        Time.timeScale = 1f;
        AudioListener.pause = false;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        ActualizarBotonCargar();

        // Si venimos de "Continuar" o de "Cargar partida", restauramos lo guardado.
        if (PlayerPrefs.GetInt(ClaveCargar, 0) == 1)
        {
            PlayerPrefs.SetInt(ClaveCargar, 0);
            CargarPosicion();
            CargarMundo();
        }
    }

    void Update()
    {
        if (Keyboard.current == null)
            return;

        // Tecla ESC
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (panelConfirmarSalir != null && panelConfirmarSalir.activeSelf)
            {
                CancelarSalir();
            }
            else if (panelOpciones != null && panelOpciones.activeInHierarchy)
            {
                CerrarOpciones();
            }
            else if (juegoPausado)
            {
                Continuar();
            }
            else if (inventarioAbierto)
            {
                CerrarInventario();
            }
            else
            {
                Pausar();
            }
        }

        // Tecla I
        if (Keyboard.current.iKey.wasPressedThisFrame)
        {
            if (!juegoPausado && !inventarioAbierto)
            {
                AbrirInventario();
            }
            else if (inventarioAbierto)
            {
                CerrarInventario();
            }
        }
    }

    public void Pausar()
    {
        panelPausa.SetActive(true);
        ActualizarBotonCargar();

        juegoPausado = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;

        MostrarCursor(true);
    }

    public void AbrirOpciones()
    {
        if (panelOpciones == null) return;
        panelPausa.SetActive(false);
        panelOpciones.SetActive(true);
    }

    public void CerrarOpciones()
    {
        if (panelOpciones != null) panelOpciones.SetActive(false);
        panelPausa.SetActive(true);
    }

    public void Continuar()
    {
        panelPausa.SetActive(false);
        if (panelOpciones != null) panelOpciones.SetActive(false);
        if (panelConfirmarSalir != null) panelConfirmarSalir.SetActive(false);

        juegoPausado = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;

        MostrarCursor(false);
    }

    /// <summary>Se enlaza en el On Click del botón "Salir al menú" de la pausa: pide confirmación.</summary>
    public void PedirSalirAlMenu()
    {
        if (panelConfirmarSalir != null)
            panelConfirmarSalir.SetActive(true);
        else
            VolverAlMenu(); // Si no hay panel asignado, sale directamente como antes.
    }

    /// <summary>Se enlaza en el On Click del botón "No" del aviso.</summary>
    public void CancelarSalir()
    {
        if (panelConfirmarSalir != null) panelConfirmarSalir.SetActive(false);
    }

    /// <summary>Se enlaza en el On Click del botón "Sí" del aviso.</summary>
    public void VolverAlMenu()
    {
        // La pausa deja el tiempo parado y el cursor bloqueado: se devuelven a la normalidad.
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        SceneManager.LoadScene(escenaMenu);
    }

    public void AbrirInventario()
    {
        panelInventario.SetActive(true);

        inventarioAbierto = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;

        MostrarCursor(true);
    }

    public void CerrarInventario()
    {
        panelInventario.SetActive(false);

        inventarioAbierto = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;

        MostrarCursor(false);
    }

    void MostrarCursor(bool mostrar)
    {
        Cursor.visible = mostrar;

        if (mostrar)
        {
            Cursor.lockState = CursorLockMode.None;
        }
        else
        {
            Cursor.lockState = CursorLockMode.Locked;
        }

        if (controladorJugador != null)
        {
            controladorJugador.enabled = !mostrar;
        }
    }

    // ---------------------------------------------------------------------
    // Guardado manual (botones "Guardar partida" y "Cargar partida" de la pausa)
    // ---------------------------------------------------------------------

    /// <summary>Pone el botón "Cargar partida" en gris si no hay partida guardada.</summary>
    void ActualizarBotonCargar()
    {
        if (botonCargar != null)
            botonCargar.interactable = PlayerPrefs.GetInt(ClaveGuardada, 0) == 1;
    }

    // Identifica cada puerta por su nombre y su posición inicial (cerrada).
    // Es estable aunque reordenes la jerarquía; solo se rompe si mueves la puerta de sitio.
    static string IdPuerta(Transform t)
    {
        Vector3 p = t.position;
        return t.name + "@" +
               p.x.ToString("F2", CultureInfo.InvariantCulture) + "," +
               p.y.ToString("F2", CultureInfo.InvariantCulture) + "," +
               p.z.ToString("F2", CultureInfo.InvariantCulture);
    }

    void RegistrarPuertas()
    {
        puertas.Clear();

        foreach (Door d in FindObjectsByType<Door>(FindObjectsSortMode.None))
            puertas.Add(new EntradaPuerta { id = IdPuerta(d.transform), normal = d });

        foreach (DoorPivot p in FindObjectsByType<DoorPivot>(FindObjectsSortMode.None))
            puertas.Add(new EntradaPuerta { id = IdPuerta(p.transform), pivote = p });
    }

    NavMeshAgent ObtenerMonstruo()
    {
        if (monstruo != null) return monstruo;
        Deambular d = FindFirstObjectByType<Deambular>();
        if (d != null) monstruo = d.GetComponent<NavMeshAgent>();
        return monstruo;
    }

    /// <summary>Se enlaza en el On Click del botón "Guardar partida".</summary>
    public void GuardarPartida()
    {
        if (controladorJugador == null)
        {
            Debug.LogWarning("MenuPausa: falta asignar 'Controlador Jugador' para poder guardar.", this);
            return;
        }

        Transform jugador = controladorJugador.transform;

        PlayerPrefs.SetFloat(ClaveX, jugador.position.x);
        PlayerPrefs.SetFloat(ClaveY, jugador.position.y);
        PlayerPrefs.SetFloat(ClaveZ, jugador.position.z);
        PlayerPrefs.SetFloat(ClaveRotY, jugador.eulerAngles.y);

        // Puertas abiertas.
        if (guardarPuertas)
        {
            List<string> abiertas = new List<string>();
            foreach (EntradaPuerta e in puertas)
                if (e.Abierta) abiertas.Add(e.id);
            PlayerPrefs.SetString(ClavePuertas, string.Join("|", abiertas));
        }

        // Monstruo.
        if (guardarMonstruo)
        {
            NavMeshAgent m = ObtenerMonstruo();
            if (m != null)
            {
                PlayerPrefs.SetInt(ClaveHayMonstruo, 1);
                PlayerPrefs.SetFloat(ClaveMonX, m.transform.position.x);
                PlayerPrefs.SetFloat(ClaveMonY, m.transform.position.y);
                PlayerPrefs.SetFloat(ClaveMonZ, m.transform.position.z);
                PlayerPrefs.SetFloat(ClaveMonRotY, m.transform.eulerAngles.y);
            }
        }

        PlayerPrefs.SetInt(ClaveGuardada, 1);
        PlayerPrefs.Save();

        // Ya hay partida guardada: el botón "Cargar partida" deja de estar en gris.
        ActualizarBotonCargar();

        Debug.Log("MenuPausa: partida guardada. Jugador en " + jugador.position);

        if (avisoGuardado != null)
        {
            if (rutinaAviso != null) StopCoroutine(rutinaAviso);
            rutinaAviso = StartCoroutine(MostrarAviso());
        }
    }

    /// <summary>
    /// Se enlaza en el On Click del botón "Cargar partida". Recarga la escena y coloca todo
    /// donde se guardó, igual que "Continuar" desde el menú principal.
    /// </summary>
    public void CargarPartida()
    {
        if (PlayerPrefs.GetInt(ClaveGuardada, 0) != 1)
        {
            Debug.Log("MenuPausa: no hay ninguna partida guardada.");
            return;
        }

        PlayerPrefs.SetInt(ClaveCargar, 1);
        Time.timeScale = 1f;
        AudioListener.pause = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    IEnumerator MostrarAviso()
    {
        avisoGuardado.SetActive(true);
        // Tiempo real: durante la pausa Time.timeScale vale 0.
        yield return new WaitForSecondsRealtime(segundosAviso);
        avisoGuardado.SetActive(false);
        rutinaAviso = null;
    }

    void CargarPosicion()
    {
        if (!PlayerPrefs.HasKey(ClaveX) || controladorJugador == null) return;

        Transform jugador = controladorJugador.transform;

        Vector3 posicion = new Vector3(
            PlayerPrefs.GetFloat(ClaveX),
            PlayerPrefs.GetFloat(ClaveY),
            PlayerPrefs.GetFloat(ClaveZ));
        float giroY = PlayerPrefs.GetFloat(ClaveRotY);

        // Un CharacterController se opone a que le cambien la posición: se apaga un momento.
        CharacterController cc = jugador.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        jugador.SetPositionAndRotation(posicion, Quaternion.Euler(0f, giroY, 0f));

        Rigidbody rb = jugador.GetComponent<Rigidbody>();
        if (rb != null && !rb.isKinematic) rb.linearVelocity = Vector3.zero;

        if (cc != null) cc.enabled = true;
    }

    // Puertas y monstruo se restauran en este mismo Start, antes de que se dibuje el primer fotograma
    // ([DefaultExecutionOrder] hace que este Start vaya después de los de las puertas y el monstruo).
    void CargarMundo()
    {
        if (guardarPuertas)
        {
            HashSet<string> abiertas = new HashSet<string>(
                PlayerPrefs.GetString(ClavePuertas, "").Split(new[] { '|' }, System.StringSplitOptions.RemoveEmptyEntries));

            // Las puertas que cambian de estado se mueven al instante: se les sube la velocidad
            // un momento y luego se les devuelve la original.
            List<EntradaPuerta> cambiadas = new List<EntradaPuerta>();
            List<float> velocidades = new List<float>();

            foreach (EntradaPuerta e in puertas)
            {
                bool debeEstarAbierta = abiertas.Contains(e.id);
                if (e.Abierta != debeEstarAbierta)
                {
                    cambiadas.Add(e);
                    velocidades.Add(e.Velocidad);
                    e.Velocidad = 100000f;
                    e.Alternar();
                }
            }

            if (cambiadas.Count > 0) StartCoroutine(RestaurarVelocidades(cambiadas, velocidades));
        }

        if (guardarMonstruo && PlayerPrefs.GetInt(ClaveHayMonstruo, 0) == 1)
        {
            NavMeshAgent m = ObtenerMonstruo();
            if (m != null)
            {
                Vector3 destino = new Vector3(
                    PlayerPrefs.GetFloat(ClaveMonX),
                    PlayerPrefs.GetFloat(ClaveMonY),
                    PlayerPrefs.GetFloat(ClaveMonZ));

                if (NavMesh.SamplePosition(destino, out NavMeshHit hit, 2f, NavMesh.AllAreas))
                    destino = hit.position;

                m.Warp(destino);
                m.transform.rotation = Quaternion.Euler(0f, PlayerPrefs.GetFloat(ClaveMonRotY), 0f);
            }
        }
    }

    IEnumerator RestaurarVelocidades(List<EntradaPuerta> cambiadas, List<float> velocidades)
    {
        // Las puertas se mueven en su Update: esperamos un par de fotogramas antes de devolver la velocidad.
        yield return null;
        yield return null;
        for (int k = 0; k < cambiadas.Count; k++) cambiadas[k].Velocidad = velocidades[k];
    }

    /// <summary>Borra todo el guardado. Lo llama "Nueva partida" en MenuPrincipal.</summary>
    public static void BorrarGuardado()
    {
        PlayerPrefs.DeleteKey(ClaveGuardada);
        PlayerPrefs.DeleteKey(ClaveCargar);
        PlayerPrefs.DeleteKey(ClaveX);
        PlayerPrefs.DeleteKey(ClaveY);
        PlayerPrefs.DeleteKey(ClaveZ);
        PlayerPrefs.DeleteKey(ClaveRotY);
        PlayerPrefs.DeleteKey(ClavePuertas);
        PlayerPrefs.DeleteKey(ClaveHayMonstruo);
        PlayerPrefs.DeleteKey(ClaveMonX);
        PlayerPrefs.DeleteKey(ClaveMonY);
        PlayerPrefs.DeleteKey(ClaveMonZ);
        PlayerPrefs.DeleteKey(ClaveMonRotY);
        PlayerPrefs.Save();
    }
}