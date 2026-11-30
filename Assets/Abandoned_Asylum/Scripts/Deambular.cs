using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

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

    [Header("Esperas (idle)")]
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

        calibrando = false;
        agente.speed = velocidadCaminar;

        if (!agente.isOnNavMesh)
        {
            Debug.LogWarning("Deambular: el monstruo NO está sobre el NavMesh al empezar. " +
                             "Colócalo sobre una zona azul del bake.", this);
        }

        PrepararCeldas();
        SortearDestinosSeguidos();
        ElegirNuevoDestino();
    }

    void Update()
    {
        if (calibrando || !agente.isOnNavMesh) return;

        // Permite cambiar la velocidad en el Inspector mientras juegas.
        agente.speed = velocidadCaminar;

        ActualizarVelocidadAnimacion();
        RegistrarVisita();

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
            }
            return;
        }

        if (!esperando && abrirPuertas && DetectarPuertaCerrada()) return;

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
        PonerAnimacionCaminando(true);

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
        PonerAnimacionCaminando(false);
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

        if (!esperando && !abriendoPuerta && velocidadReferenciaAnimacion > 0.01f)
        {
            float velocidadReal = agente.velocity.magnitude;
            objetivo = Mathf.Clamp(velocidadReal / velocidadReferenciaAnimacion, animacionMin, animacionMax);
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

    void IrA(Vector3 destino)
    {
        RecordarDestino(destino);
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

    void Esperar()
    {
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

    void PonerAnimacionCaminando(bool caminando)
    {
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