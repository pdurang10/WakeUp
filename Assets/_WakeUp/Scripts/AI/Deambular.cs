using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

/// <summary>
/// Hace que el monstruo deambule por el mapa. Divide el NavMesh en celdas (por zona y por planta),
/// recuerda cuánto tiempo ha pasado en cada una y elige como destino las zonas menos visitadas.
/// Así recorre todo el edificio y no repite siempre los mismos sitios.
/// Calibra su velocidad para que los pies no patinen (foot sliding).
/// Requiere un NavMeshAgent y un NavMesh generado (bake) en la escena.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class Deambular : MonoBehaviour
{
    // Estados de solo lectura para el sistema de sonido.
    public bool EstaPersiguiendo => persiguiendo;
    public bool EstaSospechando => sospechando;
    public bool EstaEnAlerta => investigando || buscando || sospechando;
    public bool EstaAtacando => atacando;
    public bool EstaCaminando => agente != null && agente.isActiveAndEnabled
        && agente.isOnNavMesh && !agente.isStopped
        && agente.velocity.sqrMagnitude > 0.01f;
    public bool EstaCalibrando => calibrando;

    [Header("Zona de deambulación")]
    [Tooltip("Radio alrededor del centro. Solo se usa si 'Usar Todo El Nav Mesh' está desactivado.")]
    public float radio = 20f;
    [Tooltip("Opcional: punto central. Si está vacío, usa la posición inicial del monstruo.")]
    public Transform centro;

    [Header("Movimiento")]
    public float velocidadCaminar = 0.8f;
    public float distanciaParada = 0.5f;
    [Tooltip("Si está activado, el agente frena poco a poco al llegar y se arrastra lento (patina). Mejor desactivado.")]
    public bool frenadoAutomatico = false;
    [Tooltip("Margen extra para considerar que ya llegó y pasar a idle.")]
    public float margenLlegada = 0.3f;
    [Tooltip("Si va más lento que esto cerca del destino, se considera parado y pasa a idle.")]
    public float velocidadMinimaMovimiento = 0.2f;
    [Tooltip("Si tarda más de esto en llegar (se atascó), elige otro destino.")]
    public float tiempoMaxPorTrayecto = 60f;

    [Header("Duración del paseo")]
    [Tooltip("Distancia mínima (m) al siguiente destino.")]
    public float distanciaMinimaDestino = 6f;
    [Tooltip("Cuántos destinos encadena caminando antes de parar a descansar (mínimo).")]
    public int destinosAntesDeDescansarMin = 2;
    [Tooltip("Cuántos destinos encadena caminando antes de parar a descansar (máximo).")]
    public int destinosAntesDeDescansarMax = 4;
    [Tooltip("Elige los destinos en TODO el NavMesh (todas las plantas conectadas). " +
             "Si está desactivado, solo dentro del Radio.")]
    public bool usarTodoElNavMesh = true;
    [Tooltip("Cuántos destinos recientes recuerda para no volver a ellos.")]
    public int memoriaDestinos = 8;
    [Tooltip("Distancia mínima (m) a los destinos recientes.")]
    public float distanciaEvitarRepetir = 10f;

    [Header("Variedad de recorridos")]
    [Tooltip("Tamaño (m) de cada celda en horizontal. Más pequeño = reparto más fino.")]
    public float tamanoCelda = 8f;
    [Tooltip("Altura (m) que separa una planta de otra. Ajústala a la altura de tus plantas.")]
    public float alturaPlanta = 3f;
    [Tooltip("Puntos aleatorios que se reparten por el NavMesh para crear las celdas.")]
    public int muestrasNavMesh = 3000;
    [Tooltip("Segundos de diferencia de visita que hacen que una celda pierda prioridad. " +
             "Más bajo = más empeño en ir a zonas poco visitadas.")]
    public float escalaVisitas = 20f;
    [Tooltip("Da a cada planta las mismas opciones de ser elegida, aunque una sea mucho más grande.")]
    public bool equilibrarPlantas = true;
    [Tooltip("Escribe en la consola celdas, destinos elegidos y motivos de descarte.")]
    public bool depurar = false;

    [Header("Giros naturales")]
    [Tooltip("Al encadenar destinos sin parar, descarta los que le obligarían a girar más de estos grados " +
             "respecto a hacia dónde mira. Más bajo = sigue más recto. 180 = sin límite.")]
    public float anguloMaximoGiro = 100f;
    [Tooltip("Metros antes de llegar a un destino a partir de los cuales ya elige el siguiente (solo si encadena), " +
             "para no llegar, frenar y girar en seco.")]
    public float distanciaAnticipacion = 2.5f;
    [Tooltip("Velocidad de giro del agente (grados/s). Más bajo = curvas más amplias y suaves.")]
    public float velocidadGiro = 90f;

    [Header("Puertas")]
    [Tooltip("Si está activado, abre las puertas cerradas (Door / DoorPivot) que encuentra en su camino.")]
    public bool abrirPuertas = true;
    [Tooltip("A qué distancia (m) por delante detecta una puerta cerrada.")]
    public float distanciaDeteccionPuerta = 1.8f;
    [Tooltip("Altura (m) desde el suelo a la que lanza el detector. Debe quedar a la altura de la puerta.")]
    public float alturaDeteccionPuerta = 1f;
    [Tooltip("Grosor (m) del detector.")]
    public float radioDeteccionPuerta = 0.3f;
    [Tooltip("Segundos que se queda parado abriendo la puerta antes de seguir (la puerta tarda ~1 s en abrirse).")]
    public float tiempoAbrirPuerta = 1.2f;
    [Tooltip("Capas donde buscar puertas. Si pones las puertas en su propia capa, es más fiable.")]
    public LayerMask capasPuertas = ~0;
    [Tooltip("Forma más sencilla: nombre EXACTO del estado de atacar en el Animator (el rectángulo en la ventana Animator). " +
             "Si lo rellenas, reproduce ese estado directamente, sin trigger ni transición de entrada.")]
    public string estadoAbrirPuerta = "";
    [Tooltip("Alternativa: nombre del parámetro Trigger del Animator que lanza la animación (necesita transición desde Any State). " +
             "Solo se usa si 'Estado Abrir Puerta' está vacío. Vacío en los dos = se queda en idle.")]
    public string disparadorAbrirPuerta = "Atacar";
    [Tooltip("Segundos desde que empieza la animación hasta que la puerta se abre (cuando la mano llega a la puerta).")]
    public float retrasoAperturaPuerta = 0.5f;

    [Header("Detección por ruido (el monstruo es ciego)")]
    [Tooltip("Si está activado, el monstruo oye al jugador cuando camina o corre.")]
    public bool detectarRuido = true;
    [Tooltip("Opcional. Si está vacío, busca el objeto con el script FpsController.")]
    public Transform jugador;
    [Tooltip("Distancia (m) a la que oye al jugador CAMINANDO.")]
    public float radioRuidoCaminar = 3f;
    [Tooltip("Distancia (m) a la que oye al jugador CORRIENDO. Es el radio máximo.")]
    public float radioRuidoCorrer = 5f;
    [Tooltip("Por debajo de esta velocidad (m/s) el jugador está parado y no hace ruido.")]
    public float velocidadMinimaRuido = 0.5f;
    [Tooltip("Si está activado, el ruido atraviesa paredes. Desactivado: el sonido tiene que poder " +
             "llegar andando (por puertas y pasillos), no solo en línea recta.")]
    public bool ruidoAtraviesaParedes = false;
    [Tooltip("Con el ruido que no atraviesa paredes: el camino hasta el jugador puede ser como mucho " +
             "este múltiplo del radio (el sonido rodea esquinas).")]
    public float toleranciaCaminoRuido = 1.5f;
    [Tooltip("Diferencia máxima de altura (m) para oír al jugador. Evita oírlo desde otra planta.")]
    public float alturaMaximaOido = 2.5f;
    [Tooltip("Cada cuántos segundos comprueba si oye algo.")]
    public float intervaloOido = 0.2f;
    [Tooltip("Al oír algo, el monstruo se mueve más rápido (1 = igual que paseando).")]
    public float multiplicadorVelocidadAlerta = 1.4f;

    [Header("Persecución y búsqueda")]
    public bool permitirPersecucion = true;
    public string estadoCorrer = "RUN";
    public float tiempoRuidoParaCorrer = 2f;
    public float multiplicadorVelocidadCorrer = 2.5f;
    public float memoriaRuido = 3f;
    public float duracionBusqueda = 15f;
    public float radioBusqueda = 5f;
    public float transicionCorrer = 0.15f;
    [Tooltip("Velocidad natural del clip RUN a 1x. Cero = estimación automática.")]
    public float velocidadReferenciaCorrer = 0f;
    bool persiguiendo, buscando;
    float inicioRuido = -1000f, ultimoRuido = -1000f, finBusqueda;

    [Header("Ataque al jugador")]
    [Tooltip("Si está activado, ataca cuando toca al jugador.")]
    public bool atacarAlTocar = true;
    [Tooltip("Distancia (m) a la que considera que te ha tocado.")]
    public float distanciaAtaque = 1.6f;
    [Tooltip("Nombre EXACTO del estado de atacar en el Animator (ej. ATTACK o KRIT ATT).")]
    public string estadoAtaque = "ATTACK";
    [Tooltip("Segundos que dura el ataque (la duración del clip, aprox.).")]
    public float tiempoAtaque = 3f;
    [Tooltip("Segundos desde que empieza la animación hasta que el golpe da al jugador.")]
    public float retrasoGolpe = 1f;
    [Tooltip("Tiempo desde el inicio del ataque normal hasta el segundo golpe.")]
    public float retrasoSegundoGolpe = 2.2f;
    public SonidosMonstruo sonidosMonstruo;
    [Min(0)] public int danoNormal = 25;
    [Min(0)] public int danoCritico = 40;
    [Tooltip("Segundos entre el inicio del sonido de impacto y la comprobación del daño. No modifica el audio.")]
    [Min(0f)] public float retrasoAplicacionDano = 0.25f;
    [Tooltip("Segundos de pausa después de un ataque antes de poder atacar otra vez.")]
    public float pausaEntreAtaques = 1.5f;
    [Header("Ataque alternativo")]
    public string estadoAtaqueAlternativo = "KRIT ATTACK";
    [Range(0f, 1f)] public float probabilidadAtaqueAlternativo = 0.3f;
    public float tiempoAtaqueAlternativo = 3f;
    public float retrasoGolpeAlternativo = 1f;
    public float transicionAtaque = 0.15f;
    [Header("Obstáculos del ataque")]
    public LayerMask capasObstaculosAtaque = ~0;
    public float alturaComprobacionAtaque = 1f;
    float retrasoGolpeActual;
    [Header("Giro durante el ataque")]
    public float velocidadGiroAtaque = 120f;
    public float anticipacionBloqueoGiro = 0.25f;
    [Range(5f, 180f)] public float anguloImpacto = 55f;

    [Header("Sospecha")]
    public bool permitirSospecha = true;
    public string estadoSospecha = "IDOL 2";
    public float duracionSospecha = 1.5f;
    public float velocidadGiroSospecha = 90f;
    bool sospechando;
    float tiempoSospecha;

    [Tooltip("Se ejecuta cuando el golpe alcanza al jugador. Aquí enlazarás la muerte / reinicio más adelante.")]
    public UnityEvent alAtacarJugador;

    [Header("Animación de caminar")]
    [Tooltip("Nombre EXACTO del estado de caminar en el Animator (ej. WALKING). Con 'Permitir Idle' desactivado, " +
             "al terminar un ataque o abrir una puerta vuelve directamente a este estado, sin pasar por idle.")]
    public string estadoCaminar = "WALKING";

    [Header("Esperas (idle)")]
    [Tooltip("Desactivado: el monstruo NUNCA se queda parado en idle; después de cada destino o ataque sigue andando.")]
    public bool permitirIdle = false;
    public float esperaMin = 2f;
    public float esperaMax = 6f;

    [Header("Animación")]
    public Animator animator;
    [Tooltip("Parámetro bool del Animator: true = caminando, false = idle.")]
    public string parametroCaminando = "Caminando";

    [Header("Sincronizar animación con el movimiento")]
    [Tooltip("Ajusta la velocidad de la animación según la velocidad real del agente.")]
    public bool sincronizarAnimacion = true;
    [Tooltip("Velocidad de movimiento (m/s) a la que la animación, con Speed = 1 en el Animator, se ve natural.")]
    public float velocidadReferenciaAnimacion = 0.8f;
    public float animacionMin = 0.3f;
    public float animacionMax = 2f;
    public float suavizado = 8f;

    [Header("Calibración anti foot sliding")]
    [Tooltip("Paso 1: si el clip tiene movimiento de root, usa su velocidad.")]
    public bool velocidadDesdeClip = true;
    [Tooltip("Parte del nombre del clip de caminar (ej. 'walk'). Vacío = busca 'walk' o 'camin'.")]
    public string nombreClipCaminar = "";
    [Tooltip("Paso 2: si el clip no tiene root motion, mide el movimiento de los pies. " +
             "Se hace al instante, en el primer fotograma, sin que se vea.")]
    public bool calibrarConPies = true;
    [Tooltip("Cuántos ciclos de paso medir. Más ciclos = más preciso.")]
    public int ciclosAMedir = 2;
    [Tooltip("Ajuste fino sobre la velocidad calculada. Si los pies van más rápido que el cuerpo: >1. Más lentos: <1.")]
    public float multiplicadorVelocidad = 1f;
    [Tooltip("Ritmo del monstruo, aplicado DESPUÉS de calibrar. 1 = velocidad original de la animación; " +
             "1.3 = un 30 % más rápido (animación y movimiento a la vez, sin patinar). " +
             "No supera 'Animacion Max'.")]
    [Range(0.5f, 2f)] public float factorRitmo = 1.3f;

    class Celda
    {
        public Vector3 centro;
        public readonly List<Vector3> puntos = new List<Vector3>();
        public float tiempo;   // segundos que el monstruo ha pasado en esta celda
        public int planta;
    }

    NavMeshAgent agente;
    Vector3 puntoBase;
    bool esperando;
    bool calibrando = true;
    float tiempoEspera;
    float tiempoTrayecto;
    float longitudClipCaminar;
    int destinosRestantes; // destinos que aún encadena antes de parar a descansar

    // Generador propio: no depende de Random.InitState que pueda fijar otro script del juego.
    System.Random rng;
    readonly List<Vector3> destinosRecientes = new List<Vector3>();

    // Datos del NavMesh para muestrear puntos en toda su superficie.
    NavMeshTriangulation triangulacion;
    float[] areasAcumuladas;
    float areaTotal;
    NavMeshPath caminoTemporal;

    // Celdas del mapa.
    readonly List<Celda> celdas = new List<Celda>();
    readonly Dictionary<Vector3Int, Celda> mapaCeldas = new Dictionary<Vector3Int, Celda>();
    readonly Dictionary<int, int> celdasPorPlanta = new Dictionary<int, int>();
    readonly List<Celda> candidatos = new List<Celda>();
    readonly List<float> pesos = new List<float>();

    // Ruido.
    FpsController controlJugador;
    CharacterController cuerpoJugador;
    Vector3 posJugadorPrevia;
    float velocidadJugador;
    float proximoOido;
    bool investigando;      // va hacia un ruido que ha oído
    Vector3 puntoRuido;

    // Ataque.
    bool atacando;
    bool golpeDado;
    bool segundoGolpeDado;
    bool primerDanoPendiente, segundoDanoPendiente;
    float momentoPrimerDano, momentoSegundoDano;
    bool ataqueCriticoActual;
    float retrasoSegundoGolpeActual;
    float tiempoAtaqueRestante;
    float tiempoDesdeAtaque;
    float proximoAtaque;

    // Puertas.
    bool abriendoPuerta;
    float tiempoPuerta;
    float tiempoDesdeInicioPuerta;
    Door puertaNormalPendiente;
    DoorPivot puertaPivotePendiente;
    readonly RaycastHit[] golpesPuerta = new RaycastHit[16];

    void Awake()
    {
        rng = new System.Random(System.Guid.NewGuid().GetHashCode());
        agente = GetComponent<NavMeshAgent>();
        if (sonidosMonstruo == null) sonidosMonstruo = GetComponentInChildren<SonidosMonstruo>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
    }

    void Start()
    {
        puntoBase = centro != null ? centro.position : transform.position;

        agente.speed = velocidadCaminar;
        agente.stoppingDistance = distanciaParada;
        agente.autoBraking = frenadoAutomatico;
        agente.angularSpeed = velocidadGiro;

        bool calibradoPorClip = CalibrarDesdeClip();

        if (!calibradoPorClip && calibrarConPies)
        {
            CalibrarConPies(); // instantáneo: no se nota en pantalla
        }

        if (velocidadReferenciaCorrer <= 0f && animator != null && animator.runtimeAnimatorController != null)
        {
            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
            {
                if (!clip.name.ToLowerInvariant().Contains("run")) continue;
                Vector3 v = clip.averageSpeed;
                float velocidad = new Vector2(v.x, v.z).magnitude * Mathf.Abs(animator.transform.lossyScale.x);
                if (velocidad > 0.05f) velocidadReferenciaCorrer = velocidad;
                break;
            }
        }
        calibrando = false;
        agente.speed = velocidadCaminar;

        if (!agente.isOnNavMesh)
        {
            Debug.LogWarning("Deambular: el monstruo NO está sobre el NavMesh al empezar. " +
                             "Colócalo sobre una zona azul del bake.", this);
        }

        BuscarJugador();
        PonerAnimacionCaminando(true);
        VolverACaminar();

        PrepararCeldas();
        SortearDestinosSeguidos();
        ElegirNuevoDestino();
    }

    void BuscarJugador()
    {
        // No se usa la etiqueta "Player": el monstruo también la lleva.
        if (jugador == null)
        {
            controlJugador = FindFirstObjectByType<FpsController>();
            if (controlJugador != null) jugador = controlJugador.transform;
        }
        else
        {
            controlJugador = jugador.GetComponentInParent<FpsController>();
        }

        if (jugador != null)
        {
            cuerpoJugador = jugador.GetComponent<CharacterController>();
            posJugadorPrevia = jugador.position;
        }
        else if (detectarRuido)
        {
            Debug.LogWarning("Deambular: no encuentro al jugador (FpsController). " +
                             "Arrástralo al campo 'Jugador' para que el monstruo pueda oírlo.", this);
        }
    }

    void Update()
    {
        if (calibrando || !agente.isOnNavMesh) return;

        // Permite cambiar la velocidad en el Inspector mientras juegas.
        agente.speed = velocidadCaminar * (persiguiendo ? multiplicadorVelocidadCorrer : investigando ? multiplicadorVelocidadAlerta : 1f);

        ActualizarVelocidadAnimacion();
        RegistrarVisita();
        MedirVelocidadJugador();

        // Ataque: tiene prioridad sobre todo lo demás.
        if (atacando)
        {
            tiempoAtaqueRestante -= Time.deltaTime;
            tiempoDesdeAtaque += Time.deltaTime;
            if (tiempoDesdeAtaque < Mathf.Max(0f, retrasoGolpeActual - anticipacionBloqueoGiro)) MirarAlJugador();

            if (!golpeDado && tiempoDesdeAtaque >= retrasoGolpeActual)
            {
                golpeDado = true;
                ComprobarImpacto(false);
            }
            if (!ataqueCriticoActual && !segundoGolpeDado && tiempoDesdeAtaque >= retrasoSegundoGolpeActual)
            {
                segundoGolpeDado = true;
                ComprobarImpacto(true);
            }

            if (primerDanoPendiente && tiempoDesdeAtaque >= momentoPrimerDano)
            {
                primerDanoPendiente = false;
                AplicarDanoImpacto();
            }
            if (segundoDanoPendiente && tiempoDesdeAtaque >= momentoSegundoDano)
            {
                segundoDanoPendiente = false;
                AplicarDanoImpacto();
            }

            if (tiempoAtaqueRestante <= 0f)
            {
                // Si sigues a su alcance, repite el ataque al momento, sin andar ni pausa.
                if (JugadorAlAlcance(1.3f, true))
                {
                    EmpezarAtaque(true);
                    return;
                }

                atacando = false;
                agente.updateRotation = true;
                VolverACaminar();
                Esperar();
            }
            return;
        }

        if (atacarAlTocar && JugadorAlAlcance())
        {
            EmpezarAtaque();
            return;
        }

        // Mientras abre una puerta se queda parado y en idle.
        if (abriendoPuerta)
        {
            tiempoPuerta -= Time.deltaTime;
            tiempoDesdeInicioPuerta += Time.deltaTime;

            // La puerta se abre cuando la mano llega a ella (o al terminar, si el retraso es mayor que la espera).
            if ((puertaNormalPendiente != null || puertaPivotePendiente != null)
                && (tiempoDesdeInicioPuerta >= retrasoAperturaPuerta || tiempoPuerta <= 0f))
            {
                if (puertaNormalPendiente != null) puertaNormalPendiente.Interact();
                if (puertaPivotePendiente != null) puertaPivotePendiente.Interact();
                puertaNormalPendiente = null;
                puertaPivotePendiente = null;
            }

            if (tiempoPuerta <= 0f)
            {
                abriendoPuerta = false;
                agente.isStopped = false;
                PonerAnimacionCaminando(true);
                if (persiguiendo) ReproducirEstado(estadoCorrer, transicionCorrer);
                else VolverACaminar();
            }
            return;
        }

        if (sospechando)
        {
            if (detectarRuido) EscucharJugador();
            GirarHacia(puntoRuido, velocidadGiroSospecha);
            tiempoSospecha -= Time.deltaTime;
            if (tiempoSospecha <= 0f)
            {
                sospechando = false;
                agente.updateRotation = true;
                investigando = true;
                destinosRestantes = 0;
                VolverACaminar();
                IrA(puntoRuido, false);
            }
            return;
        }

        if (!esperando && !agente.isStopped && abrirPuertas && DetectarPuertaCerrada()) return;

        if (detectarRuido) EscucharJugador();
        if (sospechando) return;

        if (persiguiendo && Time.time - ultimoRuido > Mathf.Max(0.1f, memoriaRuido))
        {
            persiguiendo = false;
            VolverACaminar();
        }
        if (buscando && Time.time >= finBusqueda)
        {
            Esperar();
            return;
        }

        if (esperando)
        {
            tiempoEspera -= Time.deltaTime;
            if (tiempoEspera <= 0f) ElegirNuevoDestino();
            return;
        }

        tiempoTrayecto += Time.deltaTime;

        bool llego = false;
        if (!agente.pathPending)
        {
            float restante = agente.remainingDistance;
            float umbral = agente.stoppingDistance + margenLlegada;
            // Si va a encadenar otro destino, lo elige un poco antes de llegar: sin frenazo ni giro en seco.
            if (destinosRestantes > 0) umbral = Mathf.Max(umbral, distanciaAnticipacion);
            bool cercaDelDestino = restante <= umbral;
            // Evita el arrastre lento final: si está cerca y casi sin moverse, ya llegó.
            bool arrastrandose = restante <= agente.stoppingDistance + 1.5f
                                 && agente.velocity.magnitude < velocidadMinimaMovimiento;
            llego = cercaDelDestino || arrastrandose;
        }

        bool atascado = tiempoTrayecto > tiempoMaxPorTrayecto;

        if (llego || atascado)
        {
            if (investigando)
            {
                if (!atascado && Time.time - ultimoRuido <= Mathf.Max(0.1f, memoriaRuido))
                {
                    // Espera en el último punto oído, sin consultar la posición real del jugador.
                    agente.isStopped = true;
                    if (animator != null) ReproducirEstado("IDOL", 0.15f);
                    return;
                }
                IniciarBusqueda();
                return;
            }
            if (buscando)
            {
                ElegirPuntoBusqueda();
                return;
            }

            if (destinosRestantes > 0)
            {
                // Sigue caminando hacia otro destino sin pasar por idle.
                destinosRestantes--;
                ElegirNuevoDestino(true);
            }
            else
            {
                Esperar();
            }
        }
    }

    // ---------------------------------------------------------------------
    // Calibración
    // ---------------------------------------------------------------------

    /// <summary>Paso 1: lee el avance del clip. Devuelve true si lo consiguió.</summary>
    bool CalibrarDesdeClip()
    {
        if (animator == null || animator.runtimeAnimatorController == null) return false;

        AnimationClip elegido = null;
        AnimationClip masRapido = null;
        float mayorVelocidad = 0f;

        foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
        {
            string nombre = clip.name.ToLowerInvariant();

            bool coincide = !string.IsNullOrEmpty(nombreClipCaminar)
                ? nombre.Contains(nombreClipCaminar.ToLowerInvariant())
                : (nombre.Contains("walk") || nombre.Contains("camin"));

            if (coincide && elegido == null) elegido = clip;

            Vector3 s = clip.averageSpeed;
            float horizontal = new Vector2(s.x, s.z).magnitude;
            if (horizontal > mayorVelocidad)
            {
                mayorVelocidad = horizontal;
                masRapido = clip;
            }
        }

        if (elegido == null) elegido = masRapido;
        if (elegido == null) return false;

        longitudClipCaminar = elegido.length;

        if (!velocidadDesdeClip) return false;

        Vector3 media = elegido.averageSpeed;
        float escala = Mathf.Abs(animator.transform.lossyScale.x);
        float v = new Vector2(media.x, media.z).magnitude * escala * multiplicadorVelocidad;

        if (v < 0.05f) return false; // sin root motion: pasamos a medir con los pies

        AplicarVelocidad(v, "clip '" + elegido.name + "'");
        return true;
    }

    /// <summary>
    /// Paso 2: avanza la animación de caminar "a mano" (Animator.Update) en un solo fotograma y mide
    /// a qué velocidad se mueven los pies cuando están apoyados. Esa es la velocidad a la que debe
    /// avanzar el cuerpo. Como ocurre dentro de Start, antes de dibujar nada, no se ve en pantalla.
    /// </summary>
    void CalibrarConPies()
    {
        if (animator == null) return;

        List<Transform> pies = BuscarPies();
        if (pies.Count == 0)
        {
            Debug.LogWarning("Deambular: no encontré los huesos de los pies para calibrar. " +
                             "Se usa la velocidad manual.", this);
            return;
        }

        const float dt = 1f / 60f;
        float ciclo = longitudClipCaminar > 0.2f ? longitudClipCaminar : 1f;
        float total = ciclo * Mathf.Max(1, ciclosAMedir);

        // Guardamos el estado para dejarlo todo como estaba.
        Vector3 posModelo = animator.transform.position;
        Quaternion rotModelo = animator.transform.rotation;
        float velAnimPrevia = animator.speed;
        bool rootPrevio = animator.applyRootMotion;

        animator.applyRootMotion = false;
        animator.speed = 1f;
        animator.SetBool(parametroCaminando, true);

        // Dejamos pasar la transición Idle -> Walking.
        for (float t = 0f; t < 0.6f; t += dt) animator.Update(dt);

        int n = pies.Count;
        Vector3[] posPrev = new Vector3[n];
        List<float>[] alturas = new List<float>[n];
        List<float>[] velocidades = new List<float>[n];
        for (int i = 0; i < n; i++)
        {
            posPrev[i] = pies[i].position;
            alturas[i] = new List<float>();
            velocidades[i] = new List<float>();
        }

        for (float t = 0f; t < total; t += dt)
        {
            animator.Update(dt);

            Vector3 adelante = animator.transform.forward;
            adelante.y = 0f;
            adelante.Normalize();

            for (int i = 0; i < n; i++)
            {
                Vector3 p = pies[i].position;
                Vector3 vel = (p - posPrev[i]) / dt;
                alturas[i].Add(p.y);
                velocidades[i].Add(Vector3.Dot(vel, adelante));
                posPrev[i] = p;
            }
        }

        // Dejamos el Animator como estaba: en el estado inicial (idle).
        animator.applyRootMotion = rootPrevio;
        animator.SetBool(parametroCaminando, false);
        animator.Rebind();
        animator.Update(0f);
        animator.speed = velAnimPrevia;
        animator.transform.SetPositionAndRotation(posModelo, rotModelo);

        // Nos quedamos con las muestras en las que el pie está apoyado (cerca de su punto más bajo)
        // y se desplaza hacia atrás respecto al cuerpo: su velocidad es la del cuerpo.
        List<float> apoyo = new List<float>();
        for (int i = 0; i < n; i++)
        {
            float minY = float.MaxValue, maxY = float.MinValue;
            foreach (float y in alturas[i]) { if (y < minY) minY = y; if (y > maxY) maxY = y; }
            float umbral = minY + 0.2f * (maxY - minY);

            for (int k = 0; k < alturas[i].Count; k++)
            {
                if (alturas[i][k] <= umbral && velocidades[i][k] < -0.05f)
                {
                    apoyo.Add(-velocidades[i][k]);
                }
            }
        }

        if (apoyo.Count < 5)
        {
            Debug.LogWarning("Deambular: no pude medir los pies (pocas muestras). Se usa la velocidad manual.", this);
            return;
        }

        apoyo.Sort();
        float mediana = apoyo[apoyo.Count / 2];
        float v = Mathf.Clamp(mediana * multiplicadorVelocidad, 0.1f, 6f);

        AplicarVelocidad(v, "medición de pies");
    }

    List<Transform> BuscarPies()
    {
        List<Transform> lista = new List<Transform>();

        if (animator.isHuman)
        {
            Transform izq = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            Transform der = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            if (izq != null) lista.Add(izq);
            if (der != null) lista.Add(der);
        }

        if (lista.Count == 0)
        {
            foreach (Transform tr in animator.GetComponentsInChildren<Transform>())
            {
                string n = tr.name.ToLowerInvariant();
                if ((n.Contains("foot") || n.Contains("ankle")) && !n.Contains("toe") && !n.Contains("end"))
                {
                    lista.Add(tr);
                    if (lista.Count >= 4) break;
                }
            }
        }

        return lista;
    }

    void AplicarVelocidad(float v, string origen)
    {
        // v = velocidad a la que la animación se ve natural (a 1x).
        // La referencia se queda en v y el cuerpo avanza v * factorRitmo, así la animación
        // se acelera exactamente lo mismo que el movimiento (sincronizarAnimacion debe estar activo).
        velocidadReferenciaAnimacion = v;
        velocidadCaminar = v * factorRitmo;
        Debug.Log("Deambular: velocidad base " + v.ToString("F3") + " m/s (desde " + origen + "), " +
                  "ritmo x" + factorRitmo.ToString("F2") + " -> camina a " + velocidadCaminar.ToString("F3") + " m/s.", this);
    }

    // ---------------------------------------------------------------------
    // Animación y movimiento
    // ---------------------------------------------------------------------

    void ActualizarVelocidadAnimacion()
    {
        if (!sincronizarAnimacion || animator == null) return;

        float objetivo = 1f; // en idle, la animación va a su velocidad normal

        if (!esperando && !abriendoPuerta && !atacando && !sospechando && velocidadReferenciaAnimacion > 0.01f)
        {
            float velocidadReal = agente.velocity.magnitude;
            float referencia = persiguiendo ? (velocidadReferenciaCorrer > 0.05f ? velocidadReferenciaCorrer : velocidadCaminar * multiplicadorVelocidadCorrer) : velocidadReferenciaAnimacion;
            objetivo = agente.isStopped ? 1f : Mathf.Clamp(velocidadReal / Mathf.Max(0.05f, referencia), animacionMin, animacionMax);
        }

        animator.speed = Mathf.Lerp(animator.speed, objetivo, suavizado * Time.deltaTime);
    }

    // ---------------------------------------------------------------------
    // Celdas: reparto del mapa y elección de destino
    // ---------------------------------------------------------------------

    Vector3Int Clave(Vector3 p)
    {
        return new Vector3Int(
            Mathf.FloorToInt(p.x / Mathf.Max(0.5f, tamanoCelda)),
            Mathf.FloorToInt(p.y / Mathf.Max(0.5f, alturaPlanta)),
            Mathf.FloorToInt(p.z / Mathf.Max(0.5f, tamanoCelda)));
    }

    /// <summary>
    /// Reparte puntos por todo el NavMesh, los agrupa en celdas (zona + planta) y se queda solo con
    /// los puntos a los que el monstruo puede llegar. Cada celda cuenta el tiempo que ha pasado allí.
    /// </summary>
    void PrepararCeldas()
    {
        celdas.Clear();
        mapaCeldas.Clear();
        celdasPorPlanta.Clear();

        triangulacion = NavMesh.CalculateTriangulation();
        CalcularAreas();

        if (areaTotal <= 0f)
        {
            Debug.LogWarning("Deambular: el NavMesh está vacío. ¿Hiciste Bake?", this);
            return;
        }

        Vector3 centroZona = centro != null ? centro.position : puntoBase;

        Dictionary<Vector3Int, Celda> crudo = new Dictionary<Vector3Int, Celda>();
        for (int i = 0; i < muestrasNavMesh; i++)
        {
            Vector3 p = PuntoAleatorioEnNavMesh();
            Vector3Int k = Clave(p);
            if (!crudo.TryGetValue(k, out Celda c))
            {
                c = new Celda();
                c.planta = k.y;
                crudo[k] = c;
            }
            if (c.puntos.Count < 6) c.puntos.Add(p);
        }

        int descartadas = 0;
        foreach (KeyValuePair<Vector3Int, Celda> par in crudo)
        {
            Celda c = par.Value;

            // Fuera las zonas a las que no se puede llegar desde donde está el monstruo.
            c.puntos.RemoveAll(p => !EsAlcanzable(p));
            if (c.puntos.Count == 0) { descartadas++; continue; }

            Vector3 suma = Vector3.zero;
            foreach (Vector3 p in c.puntos) suma += p;
            c.centro = suma / c.puntos.Count;

            if (!usarTodoElNavMesh)
            {
                Vector3 d = c.centro - centroZona;
                d.y = 0f;
                if (d.magnitude > radio) continue;
            }

            celdas.Add(c);
            mapaCeldas[par.Key] = c;
            celdasPorPlanta[c.planta] = celdasPorPlanta.TryGetValue(c.planta, out int cuantas) ? cuantas + 1 : 1;
        }

        if (celdas.Count == 0)
        {
            Debug.LogWarning("Deambular: no hay ninguna celda alcanzable. " +
                             "¿El monstruo está sobre el NavMesh? ¿Hay puertas u obstáculos que cortan el mapa?", this);
        }
        else if (depurar)
        {
            string plantas = "";
            foreach (KeyValuePair<int, int> par in celdasPorPlanta)
                plantas += " [planta " + par.Key + ": " + par.Value + " celdas]";
            Debug.Log("Deambular: " + celdas.Count + " celdas alcanzables (" + descartadas +
                      " descartadas por inalcanzables)." + plantas, this);
        }
    }

    // Suma el tiempo que el monstruo pasa en cada celda, para empujarlo hacia las menos visitadas.
    void RegistrarVisita()
    {
        if (mapaCeldas.Count == 0) return;
        if (mapaCeldas.TryGetValue(Clave(transform.position), out Celda c)) c.tiempo += Time.deltaTime;
    }

    // Comprueba que el primer tramo del camino calculado no obliga a un giro demasiado brusco.
    bool GiroAceptable()
    {
        Vector3 adelante = transform.forward;
        adelante.y = 0f;

        Vector3[] esquinas = caminoTemporal.corners;
        for (int i = 1; i < esquinas.Length; i++)
        {
            Vector3 d = esquinas[i] - transform.position;
            d.y = 0f;
            if (d.magnitude < 0.5f) continue;
            return Vector3.Angle(adelante, d) <= anguloMaximoGiro;
        }
        return true;
    }

    void ElegirNuevoDestino(bool continuarRecto = false)
    {
        Vector3 pos = transform.position;

        // Pasada 0: reglas completas. Pasada 1: menos exigente con distancia y repetidos.
        // Pasada 2: sin límite de giro, por si el mapa es pequeño.
        for (int pasada = 0; pasada < 3; pasada++)
        {
            candidatos.Clear();
            float minT = float.MaxValue;
            float distMin = pasada == 0 ? distanciaMinimaDestino : distanciaMinimaDestino * 0.5f;

            foreach (Celda c in celdas)
            {
                if (Vector3.Distance(pos, c.centro) < distMin) continue;
                if (pasada == 0 && EsDestinoReciente(c.centro)) continue;
                candidatos.Add(c);
                if (c.tiempo < minT) minT = c.tiempo;
            }

            for (int intento = 0; intento < 12 && candidatos.Count > 0; intento++)
            {
                Celda elegida = ElegirCeldaPonderada(minT);
                Vector3 punto = elegida.puntos[rng.Next(elegida.puntos.Count)];

                if (NavMesh.SamplePosition(punto, out NavMeshHit hit, 1f, NavMesh.AllAreas)
                    && EsAlcanzable(hit.position)
                    && (!(continuarRecto && pasada < 2) || GiroAceptable()))
                {
                    if (depurar)
                    {
                        Debug.Log("Deambular: destino " + hit.position + " (planta " + elegida.planta +
                                  ", visitada " + elegida.tiempo.ToString("F0") + " s, " +
                                  candidatos.Count + " candidatas, pasada " + pasada + ").", this);
                    }
                    IrA(hit.position);
                    return;
                }

                candidatos.Remove(elegida);
            }
        }

        // Nunca mandamos al monstruo a un punto inalcanzable (acabaría pegado a una esquina).
        if (depurar) Debug.Log("Deambular: ninguna celda candidata; espera y reintenta.", this);
        Esperar();
    }

    // Cuanto menos tiempo ha pasado el monstruo en una celda, más probable es que la elija.
    Celda ElegirCeldaPonderada(float minT)
    {
        pesos.Clear();
        float suma = 0f;

        foreach (Celda c in candidatos)
        {
            float f = 1f + (c.tiempo - minT) / Mathf.Max(1f, escalaVisitas);
            float w = 1f / (f * f);
            if (equilibrarPlantas && celdasPorPlanta.TryGetValue(c.planta, out int n) && n > 0) w /= n;
            pesos.Add(w);
            suma += w;
        }

        float r = (float)(rng.NextDouble() * suma);
        for (int i = 0; i < candidatos.Count; i++)
        {
            r -= pesos[i];
            if (r <= 0f) return candidatos[i];
        }
        return candidatos[candidatos.Count - 1];
    }

    void CalcularAreas()
    {
        int n = triangulacion.indices.Length / 3;
        areasAcumuladas = new float[n];

        float acumulado = 0f;
        for (int i = 0; i < n; i++)
        {
            Vector3 a = triangulacion.vertices[triangulacion.indices[i * 3]];
            Vector3 b = triangulacion.vertices[triangulacion.indices[i * 3 + 1]];
            Vector3 c = triangulacion.vertices[triangulacion.indices[i * 3 + 2]];
            acumulado += Vector3.Cross(b - a, c - a).magnitude * 0.5f;
            areasAcumuladas[i] = acumulado;
        }
        areaTotal = acumulado;
    }

    // Punto uniforme sobre toda la superficie del NavMesh (los triángulos grandes pesan más).
    Vector3 PuntoAleatorioEnNavMesh()
    {
        float objetivo = (float)(rng.NextDouble() * areaTotal);

        int bajo = 0, alto = areasAcumuladas.Length - 1;
        while (bajo < alto)
        {
            int medio = (bajo + alto) / 2;
            if (areasAcumuladas[medio] < objetivo) bajo = medio + 1;
            else alto = medio;
        }

        Vector3 a = triangulacion.vertices[triangulacion.indices[bajo * 3]];
        Vector3 b = triangulacion.vertices[triangulacion.indices[bajo * 3 + 1]];
        Vector3 c = triangulacion.vertices[triangulacion.indices[bajo * 3 + 2]];

        float r1 = Mathf.Sqrt((float)rng.NextDouble());
        float r2 = (float)rng.NextDouble();
        return (1f - r1) * a + r1 * (1f - r2) * b + r1 * r2 * c;
    }

    // Evita destinos en zonas del NavMesh desconectadas de donde está el monstruo.
    bool EsAlcanzable(Vector3 punto)
    {
        if (caminoTemporal == null) caminoTemporal = new NavMeshPath();
        return agente.CalculatePath(punto, caminoTemporal)
               && caminoTemporal.status == NavMeshPathStatus.PathComplete;
    }

    bool EsDestinoReciente(Vector3 punto)
    {
        foreach (Vector3 anterior in destinosRecientes)
        {
            if (Vector3.Distance(anterior, punto) < distanciaEvitarRepetir) return true;
        }
        return false;
    }

    void RecordarDestino(Vector3 punto)
    {
        if (memoriaDestinos <= 0) return;
        destinosRecientes.Add(punto);
        while (destinosRecientes.Count > memoriaDestinos) destinosRecientes.RemoveAt(0);
    }

    // ---------------------------------------------------------------------
    // Oído
    // ---------------------------------------------------------------------

    // Velocidad horizontal real del jugador (suavizada). Ignora teletransportes (cargar partida).
    void MedirVelocidadJugador()
    {
        if (jugador == null || Time.deltaTime <= 0f) return;

        Vector3 delta = jugador.position - posJugadorPrevia;
        delta.y = 0f;
        posJugadorPrevia = jugador.position;

        float v = delta.magnitude / Time.deltaTime;
        if (v > 30f) v = 0f;
        velocidadJugador = Mathf.Lerp(velocidadJugador, v, 15f * Time.deltaTime);
    }

    bool JugadorAgachado()
    {
        if (cuerpoJugador == null || controlJugador == null) return false;
        return cuerpoJugador.height < (controlJugador.standingHeight + controlJugador.crouchHeight) * 0.5f;
    }

    // Radio de ruido del jugador ahora mismo: 0 si está parado o agachado.
    float RadioRuidoJugador()
    {
        if (velocidadJugador < velocidadMinimaRuido) return 0f;
        if (JugadorAgachado()) return 0f;

        bool corriendo = controlJugador != null
            && velocidadJugador >= (controlJugador.walkSpeed + controlJugador.runSpeed) * 0.5f;
        return corriendo ? radioRuidoCorrer : radioRuidoCaminar;
    }

    void EscucharJugador()
    {
        if (jugador == null || Time.time < proximoOido) return;
        proximoOido = Time.time + Mathf.Max(0.05f, intervaloOido);

        float radio = RadioRuidoJugador();
        if (radio <= 0f) return;

        Vector3 d = jugador.position - transform.position;
        if (Mathf.Abs(d.y) > alturaMaximaOido) return;
        d.y = 0f;
        if (d.magnitude > radio) return;

        if (!NavMesh.SamplePosition(jugador.position, out NavMeshHit hit, 2f, NavMesh.AllAreas)) return;

        // El sonido tiene que poder llegar andando, no solo en línea recta a través de las paredes.
        if (!ruidoAtraviesaParedes && !CaminoHastaRuidoCorto(hit.position, radio * toleranciaCaminoRuido)) return;

        OirRuido(hit.position);
    }

    bool CaminoHastaRuidoCorto(Vector3 punto, float maximo)
    {
        if (caminoTemporal == null) caminoTemporal = new NavMeshPath();
        if (!agente.CalculatePath(punto, caminoTemporal)
            || caminoTemporal.status != NavMeshPathStatus.PathComplete) return false;

        float largo = 0f;
        Vector3[] c = caminoTemporal.corners;
        for (int i = 1; i < c.Length; i++) largo += Vector3.Distance(c[i - 1], c[i]);
        return largo <= maximo;
    }

    void OirRuido(Vector3 punto)
    {
        if (Time.time - ultimoRuido > Mathf.Max(0.1f, intervaloOido * 2.5f)) inicioRuido = Time.time;
        ultimoRuido = Time.time;
        if (buscando) { buscando = false; investigando = true; agente.isStopped = true; }
        bool correr = permitirPersecucion && investigando && !sospechando &&
            Time.time - inicioRuido >= Mathf.Max(0f, tiempoRuidoParaCorrer) &&
            animator != null && animator.HasState(0, Animator.StringToHash(estadoCorrer));
        if (correr && !persiguiendo)
        {
            persiguiendo = true;
            ReproducirEstado(estadoCorrer, transicionCorrer);
        }
        if (sospechando)
        {
            puntoRuido = punto;
            return;
        }
        if (permitirSospecha && !investigando && animator != null &&
            !string.IsNullOrEmpty(estadoSospecha) && animator.HasState(0, Animator.StringToHash(estadoSospecha)))
        {
            sospechando = true;
            esperando = false;
            puntoRuido = punto;
            tiempoSospecha = Mathf.Max(0.1f, duracionSospecha);
            agente.isStopped = true;
            agente.ResetPath();
            agente.updateRotation = false;
            animator.speed = 1f;
            animator.CrossFadeInFixedTime(Animator.StringToHash(estadoSospecha), 0.15f, 0, 0f);
            return;
        }
        // Si ya va hacia un sitio casi igual, no recalcula el camino en cada comprobación.
        if (investigando && !esperando && !agente.isStopped && Vector3.Distance(punto, puntoRuido) < 0.5f) return;

        if (depurar) Debug.Log("Deambular: oye al jugador en " + punto + ".", this);

        investigando = true;
        puntoRuido = punto;
        destinosRestantes = 0;
        IrA(punto, false);
        ReproducirEstado(persiguiendo ? estadoCorrer : estadoCaminar, transicionCorrer);
    }

    void ReproducirEstado(string estado, float transicion)
    {
        if (animator == null || string.IsNullOrEmpty(estado)) return;
        int hash = Animator.StringToHash(estado);
        if (!animator.HasState(0, hash)) return;
        if (animator.IsInTransition(0) && animator.GetNextAnimatorStateInfo(0).shortNameHash == hash) return;
        if (!animator.IsInTransition(0) && animator.GetCurrentAnimatorStateInfo(0).shortNameHash == hash) return;
        animator.CrossFadeInFixedTime(hash, Mathf.Max(0f, transicion), 0, 0f);
    }

    void IniciarBusqueda()
    {
        investigando = false;
        persiguiendo = false;
        buscando = true;
        finBusqueda = Time.time + Mathf.Max(0f, duracionBusqueda);
        destinosRestantes = 0;
        VolverACaminar();
        ElegirPuntoBusqueda();
    }

    void ElegirPuntoBusqueda()
    {
        for (int i = 0; i < 20; i++)
        {
            Vector2 offset = UnityEngine.Random.insideUnitCircle * Mathf.Max(1f, radioBusqueda);
            Vector3 p = puntoRuido + new Vector3(offset.x, 0f, offset.y);
            if (!NavMesh.SamplePosition(p, out NavMeshHit hit, 1.5f, agente.areaMask)) continue;
            if (Mathf.Abs(hit.position.y - puntoRuido.y) > 1.5f || Vector3.Distance(hit.position, transform.position) < 1.5f) continue;
            if (!EsAlcanzable(hit.position)) continue;
            IrA(hit.position, false);
            ReproducirEstado(estadoCaminar, 0.15f);
            return;
        }
        Esperar();
    }

    // ---------------------------------------------------------------------
    // Ataque
    // ---------------------------------------------------------------------

    bool JugadorAlAlcance(float margen = 1f, bool ignorarPausa = false)
    {
        if (jugador == null || (!ignorarPausa && Time.time < proximoAtaque)) return false;
        Vector3 d = jugador.position - transform.position;
        if (Mathf.Abs(d.y) > 1.5f) return false;
        d.y = 0f;
        return d.magnitude <= distanciaAtaque * margen && !ObstaculoEntreJugador();
    }

    // Si el jugador está muy cerca (aunque no lo toque aún), se acerca hasta tocarlo. Devuelve true si lo hace.
    bool AcercarseAlJugadorCercano()
    {
        if (!atacarAlTocar || jugador == null) return false;

        Vector3 d = jugador.position - transform.position;
        if (Mathf.Abs(d.y) > 1.5f) return false;
        d.y = 0f;
        if (d.magnitude > distanciaAtaque * 2f) return false;

        if (!NavMesh.SamplePosition(jugador.position, out NavMeshHit hit, 2f, NavMesh.AllAreas)) return false;

        IrA(hit.position, false);
        return true;
    }

    bool ObstaculoEntreJugador()
    {
        if (jugador == null) return true;
        Vector3 origen = transform.position + Vector3.up * alturaComprobacionAtaque;
        Vector3 destino = cuerpoJugador != null
            ? cuerpoJugador.transform.TransformPoint(cuerpoJugador.center)
            : jugador.position + Vector3.up * alturaComprobacionAtaque;
        Vector3 direccion = destino - origen;
        if (direccion.sqrMagnitude < 0.0001f) return false;
        foreach (RaycastHit hit in Physics.RaycastAll(origen, direccion.normalized,
                     direccion.magnitude, capasObstaculosAtaque, QueryTriggerInteraction.Ignore))
        {
            Transform t = hit.collider.transform;
            if (t == transform || t.IsChildOf(transform)) continue;
            if (t == jugador || t.IsChildOf(jugador)) continue;
            return true;
        }
        return false;
    }

    void EmpezarAtaque(bool repetir = false)
    {
        if (depurar) Debug.Log("Deambular: ataca al jugador.", this);

        // Cancela cualquier otra cosa que estuviera haciendo.
        investigando = false;
        persiguiendo = false;
        buscando = false;
        inicioRuido = ultimoRuido = -1000f;
        sospechando = false;
        agente.updateRotation = false;
        abriendoPuerta = false;
        puertaNormalPendiente = null;
        puertaPivotePendiente = null;

        atacando = true;
        golpeDado = false;
        segundoGolpeDado = false;
        primerDanoPendiente = segundoDanoPendiente = false;
        bool alternativo = animator != null && !string.IsNullOrEmpty(estadoAtaqueAlternativo)
            && animator.HasState(0, Animator.StringToHash(estadoAtaqueAlternativo))
            && rng.NextDouble() < probabilidadAtaqueAlternativo;
        ataqueCriticoActual = alternativo;
        string estadoElegido = alternativo ? estadoAtaqueAlternativo : estadoAtaque;
        float duracion = Mathf.Max(0.1f, alternativo ? tiempoAtaqueAlternativo : tiempoAtaque);
        retrasoGolpeActual = Mathf.Clamp(alternativo ? retrasoGolpeAlternativo : retrasoGolpe, 0f, duracion);
        retrasoSegundoGolpeActual = Mathf.Clamp(retrasoSegundoGolpe, retrasoGolpeActual, duracion);
        tiempoAtaqueRestante = duracion;
        tiempoDesdeAtaque = 0f;
        proximoAtaque = Time.time + duracion + pausaEntreAtaques;

        agente.isStopped = true;
        agente.ResetPath();
        PonerAnimacionCaminando(false);

        if (animator != null && !string.IsNullOrEmpty(estadoElegido))
        {
            int hash = Animator.StringToHash(estadoElegido);
            if (animator.HasState(0, hash))
            {
                animator.speed = 1f;
                animator.CrossFadeInFixedTime(hash, Mathf.Max(0f, transicionAtaque), 0, 0f);
            }
            else Debug.LogWarning("Deambular: el Animator no tiene un estado llamado '" + estadoElegido +
                                  "' en la capa 0.", this);
        }
    }

    void ComprobarImpacto(bool segundo)
    {
        if (!JugadorAlAlcance(1f, true) || !JugadorFrenteAlAtaque()) return;
        if (sonidosMonstruo != null) sonidosMonstruo.ReproducirImpacto(ataqueCriticoActual);

        // El daño se comprueba después, sin cambiar el instante del sonido.
        // No se arrastra un impacto pendiente al siguiente ataque.
        float momento = tiempoDesdeAtaque + Mathf.Min(Mathf.Max(0f, retrasoAplicacionDano), Mathf.Max(0f, tiempoAtaqueRestante));
        if (segundo)
        {
            segundoDanoPendiente = true;
            momentoSegundoDano = momento;
        }
        else
        {
            primerDanoPendiente = true;
            momentoPrimerDano = momento;
        }
    }

    void AplicarDanoImpacto()
    {
        if (!JugadorAlAlcance(1f, true) || !JugadorFrenteAlAtaque()) return;
        SaludJugador salud = jugador.GetComponentInParent<SaludJugador>();
        if (salud != null) salud.RecibirDano(ataqueCriticoActual ? danoCritico : danoNormal);
        alAtacarJugador?.Invoke();
    }

    void MirarAlJugador()
    {
        if (jugador == null) return;
        GirarHacia(jugador.position, velocidadGiroAtaque);
    }

    void GirarHacia(Vector3 punto, float velocidad)
    {
        Vector3 d = punto - transform.position;
        d.y = 0f;
        if (d.sqrMagnitude < 0.01f) return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation,
            Quaternion.LookRotation(d), Mathf.Max(0f, velocidad) * Time.deltaTime);
    }

    bool JugadorFrenteAlAtaque()
    {
        if (jugador == null) return false;
        Vector3 d = jugador.position - transform.position;
        d.y = 0f;
        return d.sqrMagnitude < 0.0001f || Vector3.Angle(transform.forward, d) <= anguloImpacto;
    }

    void IrA(Vector3 destino, bool recordar = true)
    {
        if (recordar) RecordarDestino(destino);
        agente.isStopped = false;
        agente.SetDestination(destino);

        esperando = false;
        tiempoTrayecto = 0f;
        PonerAnimacionCaminando(true);
    }

    void SortearDestinosSeguidos()
    {
        int min = Mathf.Max(1, destinosAntesDeDescansarMin);
        int max = Mathf.Max(min, destinosAntesDeDescansarMax);
        destinosRestantes = rng.Next(min, max + 1) - 1; // el actual ya cuenta como uno
    }

    bool reintentandoSinIdle;

    void Esperar()
    {
        investigando = false;
        persiguiendo = false;
        buscando = false;
        inicioRuido = ultimoRuido = -1000f;
        VolverACaminar();

        // Sin idle: en vez de parar a descansar, elige otro destino y sigue andando.
        if (!permitirIdle && !reintentandoSinIdle)
        {
            reintentandoSinIdle = true;
            ElegirNuevoDestino();
            reintentandoSinIdle = false;
            return; // si no encontró destino, ElegirNuevoDestino ya llamó a Esperar y se paró (caso raro)
        }

        agente.isStopped = true;
        agente.ResetPath();

        SortearDestinosSeguidos();
        esperando = true;
        tiempoEspera = esperaMin + (float)rng.NextDouble() * Mathf.Max(0f, esperaMax - esperaMin);
        PonerAnimacionCaminando(false);
    }

    /// <summary>
    /// Mira por delante en la dirección en la que va. Si hay una puerta cerrada, la abre,
    /// se queda parado el tiempo de apertura y luego sigue. Devuelve true si empezó a abrir una.
    /// </summary>
    bool DetectarPuertaCerrada()
    {
        Vector3 dir = agente.steeringTarget - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) dir = transform.forward;
        dir.Normalize();

        Vector3 origen = transform.position + Vector3.up * alturaDeteccionPuerta;
        int n = Physics.SphereCastNonAlloc(origen, radioDeteccionPuerta, dir, golpesPuerta,
                                           distanciaDeteccionPuerta, capasPuertas,
                                           QueryTriggerInteraction.Ignore);

        for (int i = 0; i < n; i++)
        {
            Collider col = golpesPuerta[i].collider;
            if (col == null || col.transform.IsChildOf(transform)) continue; // ignora al propio monstruo

            Door normal = col.GetComponentInParent<Door>();
            if (normal != null)
            {
                if (normal.IsOpen) continue;
                puertaNormalPendiente = normal;
                EmpezarAbrirPuerta(normal.name);
                return true;
            }

            DoorPivot pivote = col.GetComponentInParent<DoorPivot>();
            if (pivote != null)
            {
                if (pivote.IsOpen) continue;
                puertaPivotePendiente = pivote;
                EmpezarAbrirPuerta(pivote.name);
                return true;
            }
        }

        return false;
    }

    void EmpezarAbrirPuerta(string nombrePuerta)
    {
        if (depurar) Debug.Log("Deambular: abre la puerta '" + nombrePuerta + "'.", this);
        abriendoPuerta = true;
        tiempoPuerta = tiempoAbrirPuerta;
        tiempoDesdeInicioPuerta = 0f;
        agente.isStopped = true;
        PonerAnimacionCaminando(false);

        // Animación de "atacar" (la mano hacia la puerta) en vez de idle.
        if (animator != null)
        {
            if (!string.IsNullOrEmpty(estadoAbrirPuerta))
            {
                int hash = Animator.StringToHash(estadoAbrirPuerta);
                if (animator.HasState(0, hash)) animator.CrossFade(hash, 0.1f, 0);
                else Debug.LogWarning("Deambular: el Animator no tiene un estado llamado '" + estadoAbrirPuerta +
                                      "' en la capa 0. Revisa el nombre en la ventana Animator.", this);
            }
            else if (!string.IsNullOrEmpty(disparadorAbrirPuerta))
            {
                animator.SetTrigger(disparadorAbrirPuerta);
            }
        }
    }

    void VolverACaminar()
    {
        if (animator == null || string.IsNullOrEmpty(estadoCaminar)) return;
        int hash = Animator.StringToHash(estadoCaminar);
        if (animator.HasState(0, hash)) animator.CrossFade(hash, 0.15f, 0);
        else Debug.LogWarning("Deambular: el Animator no tiene un estado llamado '" + estadoCaminar + "'.", this);
    }

    void PonerAnimacionCaminando(bool caminando)
    {
        if (!permitirIdle) caminando = true; // sin idle: el parámetro nunca pasa a false
        if (animator != null && !string.IsNullOrEmpty(parametroCaminando))
        {
            animator.SetBool(parametroCaminando, caminando);
        }
    }

    // Dibuja la zona de deambulación en la vista Scene al seleccionar el monstruo.
    void OnDrawGizmosSelected()
    {
        if (!usarTodoElNavMesh)
        {
            Vector3 c = centro != null ? centro.position : (Application.isPlaying ? puntoBase : transform.position);
            Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.6f);
            Gizmos.DrawWireSphere(c, radio);
        }

        // Radios de oído: amarillo = caminando, rojo = corriendo.
        if (detectarRuido)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, radioRuidoCaminar);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, radioRuidoCorrer);
        }

        // Celdas: más rojas = más visitadas, más verdes = menos visitadas.
        if (Application.isPlaying && celdas.Count > 0)
        {
            float maxT = 1f;
            foreach (Celda c in celdas) if (c.tiempo > maxT) maxT = c.tiempo;
            foreach (Celda c in celdas)
            {
                Gizmos.color = Color.Lerp(Color.green, Color.red, c.tiempo / maxT);
                Gizmos.DrawSphere(c.centro + Vector3.up * 0.3f, 0.4f);
            }
        }
    }
}