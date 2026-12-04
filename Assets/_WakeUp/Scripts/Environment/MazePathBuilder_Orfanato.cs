using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Genera un pasillo continuo y tetrico (URP) inspirado en un pasillo victoriano embrujado:
/// papel pintado damasco sucio y con sangre, zocalo de madera con paneles y moldura, cornisa,
/// techo agrietado con rosetones, lamparas colgantes con cadena, apliques de pared con pantalla,
/// alfombra gastada, cuadros barrocos dorados con retratos siniestros cuyos ojos siguen al jugador
/// (y que cambian si el jugador pasa y se gira), mensajes de sangre, manos, salpicaduras,
/// papeles en el suelo, mesas auxiliares con urnas, telaranas y polvo en suspension.
/// Crea sus propias luces (unas fijas y otras parpadeantes) y no toca ninguna luz, niebla ni ambiente de la escena.
/// Todo es procedural: no hace falta ningun prefab (aunque se pueden asignar los tuyos).
/// </summary>
public class MazePathBuilder_Orfanato : MonoBehaviour
{
    [Header("Extremos")]
    public Transform start;
    public Transform end;

    [Header("Curva")]
    public bool curved = true;
    [Range(0.1f, 1.5f)] public float startHandle = 0.4f;
    [Range(0.1f, 1.5f)] public float endHandle = 0.4f;
    public bool flipStartDirection = false;
    public bool flipEndDirection = false;
    [Min(0.25f)] public float segmentLength = 1f;
    public bool followEndHeight = false;

    [Header("Camino")]
    [Min(0.1f)] public float width = 3f;
    [Tooltip("Anchura del pasillo al llegar al laberinto. Pon el mismo valor que Width para mantener una anchura constante.")]
    [Min(0.1f)] public float endWidth = 3f;
    [Tooltip("Longitud de la transicion en la que el pasillo cambia de anchura antes de llegar al laberinto.")]
    [Min(0f)] public float endWidthTransitionLength = 2f;
    [Min(0.05f)] public float thickness = 0.3f;
    public Material groundMaterial;

    [Header("Muros laterales")]
    public bool buildWalls = true;
    [Min(0.5f)] public float wallHeight = 3.4f;
    [Min(0.05f)] public float wallThickness = 0.6f;
    public Material wallMaterial;

    [Header("Techo")]
    public bool buildRoof = true;
    [Min(0.05f)] public float roofThickness = 0.3f;
    [Min(0f)] public float roofExtraWidth = 0f;
    public Material roofMaterial;
    [Tooltip("Rosetones de yeso en el techo, de donde cuelgan las lamparas.")]
    public bool buildCeilingMedallions = true;

    [Header("Materiales URP procedurales (terror)")]
    [Tooltip("Si esta activo, suelo, paredes, techo y zocalos se generan con texturas procedurales sucias (URP/Lit) e ignoran los materiales asignados arriba. Desactivalo para usar tus propios materiales.")]
    public bool useProceduralMaterials = true;
    [Tooltip("Resolucion de las texturas generadas (potencia de 2). Menos = arranque mas rapido.")]
    public int proceduralTextureSize = 512;
    [Tooltip("Genera mapas de normales (relieve del damasco, tablas y paneles). Tarda un poco mas al arrancar.")]
    public bool useNormalMaps = true;
    public Color wallColor = new Color(0.50f, 0.44f, 0.32f);
    public Color floorColor = new Color(0.20f, 0.125f, 0.07f);
    public Color roofColor = new Color(0.34f, 0.29f, 0.23f);
    [Tooltip("Paneles de madera oscura en la parte baja de ambas paredes, con moldura superior.")]
    public bool buildWoodWainscoting = true;
    [Min(0.3f)] public float wainscotingHeight = 1.0f;
    [Min(0.01f)] public float wainscotingThickness = 0.05f;
    public Color wainscotingColor = new Color(0.14f, 0.075f, 0.04f);

    [Header("Alfombra central")]
    public bool buildCarpetRunner = true;
    [Min(0.3f)] public float carpetWidth = 1.3f;
    public Color carpetColor = new Color(0.22f, 0.085f, 0.07f);

    [Header("Cornisa")]
    public bool buildCornice = true;
    [Min(0.05f)] public float corniceHeight = 0.16f;
    [Min(0.02f)] public float corniceDepth = 0.14f;

    [Header("Lamparas colgantes del techo")]
    public bool buildLights = true;
    public GameObject lightPrefab;
    [Min(0.5f)] public float lightSpacing = 3.2f;
    [Tooltip("Longitud de la cadena desde el techo hasta la bombilla.")]
    [Min(0f)] public float lightHeight = 0.9f;
    [Min(0f)] public float lightIntensity = 0.48f;
    [Min(0.1f)] public float lightRange = 5.2f;
    public Color lightColor = new Color(1f, 0.74f, 0.42f);
    public LightShadows lightShadows = LightShadows.None;

    [Header("Zocalos")]
    public bool buildBaseboards = true;
    [Min(0.05f)] public float baseboardHeight = 0.22f;
    [Min(0.01f)] public float baseboardDepth = 0.07f;
    public Material baseboardMaterial;

    [Header("Cuadros y decoracion de pared")]
    public bool buildDecorations = true;
    [Tooltip("Prefabs opcionales con la cara frontal hacia su eje local Z positivo. Si queda vacio se generan cuadros terrorificos automaticamente.")]
    public GameObject[] wallDecorations;
    [Tooltip("Genera cuadros procedurales (marco barroco dorado + retrato siniestro con ojos 3D) cuando no hay prefabs.")]
    public bool useGeneratedPortraits = true;
    [Tooltip("Tamano del lienzo (sin marco) en metros.")]
    public Vector2 generatedPortraitSize = new Vector2(1.0f, 1.3f);
    [Tooltip("Anchura del marco dorado en metros.")]
    [Min(0.04f)] public float frameWidth = 0.15f;
    [Tooltip("OPCIONAL: tus propias pinturas (retratos oscuros realistas). Si se asignan, se usan en lugar de los retratos procedurales.")]
    public Texture2D[] portraitTextures;
    [Tooltip("OPCIONAL: pinturas que aparecen tras el cambio al mirar atras. Si estan vacias se usa el rostro deformado procedural.")]
    public Texture2D[] portraitRevealTextures;
    [Tooltip("Carga automaticamente los retratos antiguos incluidos en Resources/HauntedPortraits si las listas anteriores estan vacias.")]
    public bool useBundledAntiquePortraits = true;

    private void LoadBundledAntiquePortraits()
    {
        if (!useBundledAntiquePortraits) return;

        if (portraitTextures == null || portraitTextures.Length == 0)
            portraitTextures = Resources.LoadAll<Texture2D>("HauntedPortraits/Normal");

        if (portraitRevealTextures == null || portraitRevealTextures.Length == 0)
            portraitRevealTextures = Resources.LoadAll<Texture2D>("HauntedPortraits/Horror");

        if (portraitTextures == null || portraitTextures.Length == 0 ||
            portraitRevealTextures == null || portraitRevealTextures.Length == 0)
        {
            Debug.LogWarning("[Orfanato] No se encontraron los retratos incluidos. Comprueba Assets/Resources/HauntedPortraits/Normal y /Horror.");
        }
    }
    [Tooltip("Ojos por defecto para TUS texturas: x = separacion desde el centro (fraccion del ancho, 0-0.5), y = altura (0 abajo, 1 arriba), z = diametro del ojo en metros.")]
    public Vector3 customPortraitEyes = new Vector3(0.07f, 0.60f, 0.085f);
    [Tooltip("OPCIONAL: ojos de CADA pintura de Portrait Textures, en el mismo orden (x, y, diametro). Si un elemento queda en (0,0,0) se usa Custom Portrait Eyes. La ventana Orfanato > Cuadro desde imagen te da estos valores.")]
    public Vector3[] portraitTextureEyes;
    [Tooltip("Igual que Portrait Texture Eyes pero para Portrait Reveal Textures.")]
    public Vector3[] portraitRevealTextureEyes;
    [Min(0.5f)] public float decorationSpacing = 6f;
    [Min(0.1f)] public float decorationHeight = 1.85f;
    [Min(0f)] public float decorationOffset = 0.03f;
    public bool decorationsBothSides = true;
    public bool alternateDecorationSides = false;

    [Header("Apliques de pared con pantalla")]
    public bool buildWallSconces = true;
    public GameObject wallSconcePrefab;
    [Min(0.5f)] public float wallSconceSpacing = 3.8f;
    [Min(0.1f)] public float sconceHeight = 2.1f;
    [Min(0f)] public float sconceOffset = 0.01f;
    public bool sconcesBothSides = true;
    [Min(0f)] public float sconceIntensity = 0.62f;
    [Min(0.1f)] public float sconceRange = 4.2f;
    public Color sconceColor = new Color(1f, 0.68f, 0.38f);
    public LightShadows sconceShadows = LightShadows.None;

    [Header("Terror - oscuridad y parpadeo")]
    [Tooltip("Multiplica la intensidad de lamparas y apliques. Mas bajo = mas oscuro.")]
    [Range(0.05f, 4f)] public float corridorLightLevel = 2.2f;
    [Range(0.3f, 1.5f)] public float lightRangeScale = 0.8f;
    [Range(0f, 1f)] public float fillLightLevel = 0.35f;
    [Tooltip("Brillo propio de paredes, techo y paneles (antes aclaraba todo).")]
    [Range(0f, 3f)] public float surfaceGlowLevel = 1.2f;
    [Tooltip("Probabilidad por segundo de una rafaga de parpadeo rapido (encendido/apagado).")]
    [Min(0f)] public float lightBurstChance = 0.3f;
    [Tooltip("Si esta activo, cada vez que se genera el pasillo se aplica el preset oscuro y tetrico por encima de los valores del inspector (asi no pueden quedar valores antiguos guardados). DESMARCALO para ajustar los valores a mano.")]
    public bool forceDarkPresetOnBuild = true;
    [Tooltip("Oscurece el color de paredes, suelo, techo, madera y alfombra del pasillo. Es lo que lo hace oscuro aunque la escena tenga luz ambiente (que este script no toca).")]
    [Range(0.1f, 1f)] public float surfaceBrightness = 0.75f;
    [Tooltip("Proporcion de lamparas/apliques APAGADOS (solo sueltan alguna chispa).")]
    [Range(0f, 1f)] public float deadLampFraction = 0.15f;

    [Header("Terror - diseno tetrico del pasillo")]
    [Tooltip("Deterioro de las paredes: papel desprendido con ladrillo al aire, moho, humedad y grietas.")]
    [Range(0f, 1f)] public float wallDecay = 0.75f;
    [Tooltip("Fuerza del relieve (mapa de normales) de las paredes.")]
    [Range(1f, 15f)] public float wallReliefStrength = 9f;
    [Tooltip("Vigas de madera oscura cruzando el techo.")]
    public bool buildCeilingBeams = true;
    [Min(1.5f)] public float ceilingBeamSpacing = 3.9f;
    [Tooltip("Tiras de papel pintado despegadas que cuelgan de las paredes.")]
    public bool buildPeelingStrips = true;
    [Min(1f)] public float peelingStripSpacing = 4.2f;

    [Header("Terror - ambiente y luz")]
    public bool enableHorrorEffects = true;
    [Tooltip("Crea luces puntuales reales en las lamparas y apliques del pasillo. Solo se crean/animan las luces que genera este script: las luces y el ambiente del orfanato no se tocan. Si lo desactivas, solo brilla la emision de las pantallas.")]
    public bool createRealLights = true;
    [Tooltip("Proporcion de lamparas/apliques que se quedan ENCENDIDOS FIJOS (0 = todos parpadean, 1 = ninguno parpadea). El resto parpadea constantemente.")]
    [Range(0f, 1f)] public float steadyLightFraction = 0.1f;
    [Tooltip("Parametro antiguo conservado por compatibilidad. No se usa.")]
    [Range(0.05f, 1f)] public float horrorLightMultiplier = 0.22f;
    [Tooltip("Velocidad del parpadeo de las luces que parpadean (constante, durante todo el juego).")]
    [Min(0.1f)] public float lightFlickerSpeed = 4f;
    [Tooltip("Intensidad del parpadeo: 0 = sin parpadeo, 1 = llega casi a apagarse.")]
    [Range(0f, 1f)] public float lightFlickerDepth = 0.78f;
    [Tooltip("Probabilidad por segundo (por luz) de un apagon breve aleatorio.")]
    [Min(0f)] public float lightOutageChance = 0.12f;
    [Min(0.05f)] public float lightOutageDuration = 0.35f;
    [Tooltip("Parametro antiguo conservado por compatibilidad. YA NO SE USA: el script no modifica la niebla ni el ambiente de la escena.")]
    public bool applyAtmosphere = false;
    public Color ambientColor = new Color(0.04f, 0.032f, 0.026f);
    public Color fogColor = new Color(0.075f, 0.058f, 0.042f);
    [Min(0f)] public float fogDensity = 0.04f;
    [Tooltip("Particulas de polvo flotando alrededor de las lamparas.")]
    public bool buildDust = true;

    [Header("Terror - cuadros y ojos")]
    public bool portraitsReactToPlayer = true;
    [Min(0.5f)] public float portraitSpacing = 5f;
    [Tooltip("Inclinacion (grados) con la que los cuadros se balancean.")]
    [Min(0f)] public float portraitSwayAngle = 1.2f;
    [Min(0f)] public float portraitSwaySpeed = 0.8f;
    [Tooltip("Distancia a la que los ojos siguen al jugador (0 = sin limite).")]
    [Min(0f)] public float portraitLookAtRange = 14f;

    [Header("Terror - retratos que cambian al mirar atras")]
    [Tooltip("Opcional. Si se deja vacio, se utiliza la camara con tag MainCamera.")]
    public Transform horrorPlayerCamera;
    [Tooltip("Opcional. Prefabs que sustituyen al cuadro cuando el jugador pasa y se gira.")]
    public GameObject[] portraitRevealPrefabs;
    [Min(1f)] public float portraitRevealRange = 14f;
    [Range(0.1f, 0.99f)] public float portraitRevealLookThreshold = 0.68f;
    [Min(0f)] public float portraitRevealDelay = 0.25f;
    [Tooltip("Si no hay prefabs alternativos, aparece un retrato deformado generado automaticamente.")]
    public bool useGeneratedRevealFace = true;
    [Tooltip("Al cambiar el cuadro, las luces cercanas se apagan un instante.")]
    public bool blackoutOnReveal = true;
    public AudioClip revealSound;
    [Range(0f, 1f)] public float revealSoundVolume = 0.8f;
    public bool addWatchingEyes = true;
    [Min(0.01f)] public float eyeSize = 0.09f;
    [Tooltip("Color de la esclerotica (blanco del ojo), envejecido.")]
    public Color eyeColor = new Color(0.62f, 0.58f, 0.46f);
    [Tooltip("Color del iris.")]
    public Color irisColor = new Color(0.07f, 0.05f, 0.04f);
    public Color pupilColor = new Color(0.012f, 0.004f, 0.006f);
    public Color revealEyeColor = new Color(0.8f, 0.015f, 0.01f);

    [Header("Terror - mensajes en las paredes")]
    public bool writeBloodMessages = true;
    [Min(1f)] public float bloodMessageSpacing = 9f;
    [Min(0.5f)] public float bloodMessageHeight = 1.65f;
    [Tooltip("Altura aproximada de las letras en metros. Ajustala si el texto sale muy grande o pequeno.")]
    [Min(0.01f)] public float bloodTextSize = 0.3f;
    public Color bloodColor = new Color(0.32f, 0.008f, 0.012f);
    [Tooltip("Distancia a la que empieza a dibujarse el mensaje cuando el jugador pasa cerca.")]
    [Min(0.5f)] public float textTriggerDistance = 4.2f;
    [Tooltip("Caracteres por segundo del efecto de escritura.")]
    [Min(1f)] public float textRevealCharsPerSecond = 8f;
    [Range(0.1f, 0.95f)] public float textTriggerLookDot = 0.45f;
    [Tooltip("Opcional: fuente propia (ej. una manuscrita) para los mensajes.")]
    public Font bloodFont;
    [TextArea(2, 5)]
    public string[] bloodMessages = new string[]
    {
        "NO MIRES ATRAS", "TE ESTOY VIENDO", "NO ESTAS SOLO",
        "SAL DE AQUI", "ELLOS SIGUEN AQUI", "NO HAY SALIDA",
        "CORRE", "NO CONFIES EN LOS CUADROS", "VOLVERAS A MIRAR",
        "NOS DEJARON AQUI"
    };

    [Header("Terror - decoracion extra")]
    public bool buildFloorStains = true;
    [Min(1f)] public float floorStainSpacing = 6f;
    public bool buildHandPrints = true;
    [Min(1f)] public float handPrintSpacing = 11f;
    public bool buildWallSplatters = true;
    [Min(1f)] public float wallSplatterSpacing = 4.5f;
    public bool buildCobwebs = true;
    [Min(1f)] public float cobwebSpacing = 7f;
    [Tooltip("Papeles viejos tirados por el suelo.")]
    public bool buildPapers = true;
    [Min(0.5f)] public float paperSpacing = 3f;
    [Tooltip("Mesas auxiliares de madera con una urna, pegadas a la pared.")]
    public bool buildFurniture = true;
    [Min(4f)] public float furnitureSpacing = 18f;

    [Header("Generacion")]
    [Tooltip("Regenera el pasillo al pulsar Play (necesario para que parpadeos, ojos y cuadros funcionen tras guardar la escena).")]
    public bool buildOnPlay = true;
    [Tooltip("0 = aleatorio cada vez. Otro valor = misma decoracion siempre.")]
    public int randomSeed = 0;

    [Header("Calidad de curva")]
    [Tooltip("Muestreo maximo de la curva. Valores menores producen curvas mas suaves y mallas mas densas.")]
    [Min(0.1f)] public float meshSampleSpacing = 0.35f;
    [Tooltip("Divide las mallas largas en trozos (m) para que cada luz afecte a su tramo. 0 = una sola malla.")]
    [Min(0f)] public float meshChunkSize = 5f;

    private const string RootName = "Path_Generated";

    // Perfil de la moldura del marco barroco: x = desplazamiento hacia fuera (0..1 del ancho del marco),
    // y = relieve en metros (para un marco de 0.15 m).
    private static readonly Vector2[] FrameProfile =
    {
        new Vector2(0.00f, 0.020f), new Vector2(0.00f, 0.040f), new Vector2(0.07f, 0.046f),
        new Vector2(0.12f, 0.036f), new Vector2(0.18f, 0.052f), new Vector2(0.30f, 0.074f),
        new Vector2(0.38f, 0.084f), new Vector2(0.46f, 0.070f), new Vector2(0.52f, 0.044f),
        new Vector2(0.58f, 0.058f), new Vector2(0.70f, 0.092f), new Vector2(0.80f, 0.086f),
        new Vector2(0.90f, 0.060f), new Vector2(0.97f, 0.034f), new Vector2(1.00f, 0.020f),
        new Vector2(1.00f, 0.000f)
    };

    // ------------------------------------------------------------------ preset

    /// <summary>
    /// Aplica los valores que reproducen el pasillo de la imagen de referencia.
    /// Util si el componente ya existia en la escena y conserva valores serializados antiguos.
    /// </summary>
    [ContextMenu("Aplicar preset: pasillo de la imagen de referencia")]
    public void ApplyReferencePreset()
    {
        useProceduralMaterials = true;
        useNormalMaps = true;
        wallHeight = 3.4f;
        wallThickness = 0.6f;
        wallColor = new Color(0.50f, 0.44f, 0.32f);
        floorColor = new Color(0.20f, 0.125f, 0.07f);
        roofColor = new Color(0.34f, 0.29f, 0.23f);
        buildWoodWainscoting = true;
        wainscotingHeight = 1.0f;
        wainscotingThickness = 0.05f;
        wainscotingColor = new Color(0.14f, 0.075f, 0.04f);
        buildCarpetRunner = true;
        buildCornice = true;
        buildCeilingMedallions = true;
        baseboardHeight = 0.22f;
        baseboardDepth = 0.07f;
        lightSpacing = 3.2f;
        lightHeight = 0.9f;
        lightIntensity = 0.48f;
        lightRange = 5.2f;
        lightColor = new Color(1f, 0.74f, 0.42f);
        decorationSpacing = 6f;
        decorationHeight = 1.85f;
        generatedPortraitSize = new Vector2(1.0f, 1.3f);
        frameWidth = 0.15f;
        wallSconceSpacing = 3.8f;
        sconceHeight = 2.1f;
        sconceOffset = 0.01f;
        sconceIntensity = 0.62f;
        sconceRange = 4.2f;
        sconceColor = new Color(1f, 0.68f, 0.38f);
        lightFlickerSpeed = 4f;
        lightFlickerDepth = 0.78f;
        lightOutageChance = 0.12f;
        lightOutageDuration = 0.35f;
        portraitSwayAngle = 1.2f;
        portraitSwaySpeed = 0.8f;
        createRealLights = true;
        steadyLightFraction = 0.1f;
        eyeColor = new Color(0.62f, 0.58f, 0.46f);
        buildDust = true;
        buildWallSplatters = true;
        buildPapers = true;
        buildFurniture = true;
    }

    [ContextMenu("Aplicar preset: pasillo oscuro y tetrico")]
    public void ApplyDarkHorrorPreset()
    {
        // Materiales procedurales (damasco sucio, tablas, paneles): sin esto se usan los materiales lisos asignados.
        useProceduralMaterials = true;
        useNormalMaps = true;
        if (proceduralTextureSize < 512) proceduralTextureSize = 512;
        wallColor = new Color(0.50f, 0.44f, 0.32f);
        floorColor = new Color(0.20f, 0.125f, 0.07f);
        roofColor = new Color(0.34f, 0.29f, 0.23f);
        wainscotingColor = new Color(0.14f, 0.075f, 0.04f);
        carpetColor = new Color(0.22f, 0.085f, 0.07f);
        buildWoodWainscoting = true;
        buildCarpetRunner = true;
        buildCornice = true;
        buildCeilingMedallions = true;
        surfaceBrightness = 0.75f;
        surfaceGlowLevel = 1.2f;
        corridorLightLevel = 2.0f;
        lightRangeScale = 1f;
        fillLightLevel = 0.6f;
        steadyLightFraction = 0.1f;
        deadLampFraction = 0.3f;
        lightFlickerDepth = 0.85f;
        lightBurstChance = 0.3f;
        lightSpacing = 4.5f;
        wallSconceSpacing = 7f;
        sconceIntensity = 0.3f;
        sconceRange = 3.5f;
        wallDecay = 0.75f;
        wallReliefStrength = 9f;
        buildCeilingBeams = true;
        buildPeelingStrips = true;
        buildCobwebs = true;
        cobwebSpacing = 4f;
        buildWallSplatters = true;
        wallSplatterSpacing = 3.5f;
        buildFloorStains = true;
        floorStainSpacing = 4f;
        buildPapers = true;
        paperSpacing = 2f;
        bloodMessageSpacing = 6f;
    }

    private void Reset()
    {
        ApplyReferencePreset();
        ApplyDarkHorrorPreset();
    }

    // ------------------------------------------------------------------ estado

    private class HorrorLight
    {
        public Light light;
        public Transform anchor;
        public bool steady;
        public float baseIntensity;
        public float blackoutUntil;
        public float burstUntil;
        public bool dead;
        public float seed;
        public Material emissive;
        public Color emissiveBase;
    }

    private class BloodTextReveal
    {
        public TextMesh textMesh;
        public string fullText;
        public bool started;
        public float startedAt;
    }

    private class PortraitReveal
    {
        public Transform original;
        public Transform reveal;
        public Vector3 pathForward;
        public bool hasBeenPassed;
        public bool revealed;
        public float passedAt;
    }

    private readonly List<HorrorLight> horrorLights = new List<HorrorLight>();
    private readonly List<Transform> movingPortraits = new List<Transform>();
    private readonly List<Quaternion> portraitBaseRotations = new List<Quaternion>();
    private readonly List<Transform> trackingPupils = new List<Transform>();
    private readonly List<PortraitReveal> portraitReveals = new List<PortraitReveal>();
    private readonly List<BloodTextReveal> bloodTextReveals = new List<BloodTextReveal>();
    private readonly List<Vector2> occupied = new List<Vector2>(); // x = distancia, y = lado
    private readonly Dictionary<Texture2D, Material> customCanvasMats = new Dictionary<Texture2D, Material>();

    private System.Random rng = new System.Random();
    private float flickerSeed;

    // Materiales activos y en cache (se regeneran en cada Build)
    private Material activeGround, activeWall, activeRoof, activeBaseboard;
    private Material wainscotMat, railMat, corniceMat, carpetMat, paperMat, goldMat, brassMat, dustMat;
    private Shader litShader;
    private Material generatedBloodTextMaterial, bloodSolidMaterial;
    private Material eyeMaterial, irisMaterial, pupilMaterial, demonEyeMaterial, demonPupilMaterial, socketMaterial;
    private Material darkMetalMaterial, webMaterial, woodMaterial, bronzeMaterial, peelMat;
    private Material[] handMaterials = new Material[2];
    private Material[] splatMaterials = new Material[3];
    private Material[] portraitMaterials = new Material[3];
    private Material[] revealMaterials = new Material[3];

    private struct PathSample
    {
        public Vector3 position;
        public Vector3 right;
        public Vector3 forward;
        public float distance;
        public float width;
    }

    private class SurfaceBuilder
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector3> normals = new List<Vector3>();
        private readonly List<Vector2> uvs = new List<Vector2>();
        private readonly List<int> triangles = new List<int>();

        public void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d,
                            Vector3 desiredNormal, Vector2 uvA, Vector2 uvB,
                            Vector2 uvC, Vector2 uvD)
        {
            // Dos triangulos: (a,b,c) y (b,d,c). Para invertir la cara se invierte
            // el orden de los indices de ambos triangulos.
            bool reverseWinding =
                Vector3.Dot(Vector3.Cross(b - a, c - a), desiredNormal) < 0f;

            int first = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);

            Vector3 n = desiredNormal.normalized;
            normals.Add(n); normals.Add(n); normals.Add(n); normals.Add(n);
            uvs.Add(uvA); uvs.Add(uvB); uvs.Add(uvC); uvs.Add(uvD);

            if (!reverseWinding)
            {
                triangles.Add(first);
                triangles.Add(first + 1);
                triangles.Add(first + 2);

                triangles.Add(first + 1);
                triangles.Add(first + 3);
                triangles.Add(first + 2);
            }
            else
            {
                triangles.Add(first);
                triangles.Add(first + 2);
                triangles.Add(first + 1);

                triangles.Add(first + 1);
                triangles.Add(first + 2);
                triangles.Add(first + 3);
            }
        }

        public List<Mesh> ToMeshes(string meshName, Transform meshTransform, float cellSize)
        {
            List<Mesh> result = new List<Mesh>();
            int quadCount = vertices.Count / 4;
            var groups = new Dictionary<long, List<int>>();
            for (int q = 0; q < quadCount; q++)
            {
                Vector3 c = (vertices[q * 4] + vertices[q * 4 + 1] + vertices[q * 4 + 2] + vertices[q * 4 + 3]) * 0.25f;
                long key = ((long)(Mathf.FloorToInt(c.x / cellSize) + 100000)) * 200003L
                         + (Mathf.FloorToInt(c.z / cellSize) + 100000);
                List<int> list;
                if (!groups.TryGetValue(key, out list)) { list = new List<int>(); groups[key] = list; }
                list.Add(q);
            }
            int n = 0;
            foreach (var kv in groups)
            {
                var v = new List<Vector3>(); var nr = new List<Vector3>();
                var uv = new List<Vector2>(); var tr = new List<int>();
                foreach (int q in kv.Value)
                {
                    int baseIndex = v.Count;
                    for (int k = 0; k < 4; k++)
                    {
                        Vector3 p = vertices[q * 4 + k];
                        v.Add(meshTransform != null ? meshTransform.InverseTransformPoint(p) : p);
                        nr.Add(normals[q * 4 + k]);
                        uv.Add(uvs[q * 4 + k]);
                    }
                    for (int t = 0; t < 6; t++) tr.Add(baseIndex + triangles[q * 6 + t] - q * 4);
                }
                Mesh m = new Mesh();
                m.name = meshName + "_" + n++;
                m.SetVertices(v); m.SetNormals(nr); m.SetUVs(0, uv); m.SetTriangles(tr, 0);
                m.RecalculateBounds();
                m.RecalculateTangents();
                result.Add(m);
            }
            return result;
        }

        // meshTransform = null -> los vertices ya estan en espacio local.
        public Mesh ToMesh(string meshName, Transform meshTransform)
        {
            Mesh mesh = new Mesh();
            mesh.name = meshName;
            if (vertices.Count > 65000)
                mesh.indexFormat = IndexFormat.UInt32;

            if (meshTransform != null)
            {
                for (int i = 0; i < vertices.Count; i++)
                    vertices[i] = meshTransform.InverseTransformPoint(vertices[i]);
            }

            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }
    }

    // ------------------------------------------------------------------ curva

    private void GetControlPoints(out Vector3 p0, out Vector3 p1,
                                  out Vector3 p2, out Vector3 p3)
    {
        p0 = start.position;
        p3 = end.position;
        if (!followEndHeight) p3.y = p0.y;

        Vector3 flat = p3 - p0;
        flat.y = 0f;
        float dist = flat.magnitude;

        if (!curved)
        {
            p1 = Vector3.Lerp(p0, p3, 1f / 3f);
            p2 = Vector3.Lerp(p0, p3, 2f / 3f);
            return;
        }

        Vector3 sDir = start.forward;
        Vector3 eDir = end.forward;
        sDir.y = 0f;
        eDir.y = 0f;

        if (sDir.sqrMagnitude < 0.001f) sDir = flat;
        if (eDir.sqrMagnitude < 0.001f) eDir = -flat;
        sDir.Normalize();
        eDir.Normalize();

        if (flipStartDirection) sDir = -sDir;
        if (flipEndDirection) eDir = -eDir;

        p1 = p0 + sDir * (dist * startHandle);
        p2 = p3 + eDir * (dist * endHandle);
        p1.y = p0.y;
        p2.y = p3.y;
    }

    private static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
    {
        float u = 1f - t;
        return u * u * u * a + 3f * u * u * t * b
             + 3f * u * t * t * c + t * t * t * d;
    }

    private static Vector3 BezierTangent(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
    {
        float u = 1f - t;
        return 3f * u * u * (b - a)
             + 6f * u * t * (c - b)
             + 3f * t * t * (d - c);
    }

    private float R(float a, float b)
    {
        return a + (float)rng.NextDouble() * (b - a);
    }

    // ------------------------------------------------------------------ build

    [ContextMenu("Build Path")]
    public void Build()
    {
        if (start == null || end == null)
        {
            Debug.LogError("[MazePath] Asigna Start y End.");
            return;
        }

        Clear();
        if (forceDarkPresetOnBuild) ApplyDarkHorrorPreset();
        horrorLights.Clear();
        movingPortraits.Clear();
        portraitBaseRotations.Clear();
        trackingPupils.Clear();
        portraitReveals.Clear();
        bloodTextReveals.Clear();
        occupied.Clear();
        rng = randomSeed != 0 ? new System.Random(randomSeed) : new System.Random();

        GetControlPoints(out Vector3 p0, out Vector3 p1,
                         out Vector3 p2, out Vector3 p3);

        float approx = 0f;
        Vector3 previous = p0;
        for (int i = 1; i <= 100; i++)
        {
            Vector3 point = Bezier(p0, p1, p2, p3, i / 100f);
            approx += Vector3.Distance(previous, point);
            previous = point;
        }

        if (approx < 0.5f)
        {
            Debug.LogError("[MazePath] Los marcadores estan demasiado cerca.");
            return;
        }

        LoadBundledAntiquePortraits();
        if (!useProceduralMaterials)
            Debug.LogWarning("[MazePath] 'Use Procedural Materials' esta DESACTIVADO: se usan los materiales lisos asignados y no se aplican el damasco, el deterioro, el relieve ni 'Surface Brightness'. Activalo para el aspecto tetrico.");
        PrepareMaterials();

        float sampleStep = Mathf.Max(0.1f, Mathf.Min(segmentLength, meshSampleSpacing));
        int sampleCount = Mathf.Max(2, Mathf.CeilToInt(approx / sampleStep));

        GameObject rootObject = new GameObject(RootName);
        Transform root = rootObject.transform;
        root.SetParent(transform, true);

        List<PathSample> samples = BuildSamples(p0, p1, p2, p3, sampleCount);

        BuildFloorMesh(root, samples);
        if (buildCarpetRunner) BuildCarpetMesh(root, samples);

        if (buildWalls)
        {
            BuildWallMesh(root, samples, -1);
            BuildWallMesh(root, samples, 1);

            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";

                if (buildWoodWainscoting)
                {
                    // Paneles elevados de madera oscura + moldura superior.
                    BuildBoxStrip(root, samples, side, wainscotingThickness, 0f, wainscotingHeight,
                        1.5f, 1f, "Wainscot_" + tag, wainscotMat, false, false);
                    BuildBoxStrip(root, samples, side, wainscotingThickness + 0.04f,
                        wainscotingHeight - 0.01f, wainscotingHeight + 0.07f,
                        1f, 1f, "WainscotRail_" + tag, railMat, true, false);
                }

                if (buildCornice)
                {
                    // Cornisa escalonada en la union pared-techo.
                    BuildBoxStrip(root, samples, side, corniceDepth,
                        wallHeight - corniceHeight, wallHeight,
                        1f, 1f, "Cornice_" + tag, corniceMat, true, false);
                    BuildBoxStrip(root, samples, side, corniceDepth * 0.5f,
                        wallHeight - corniceHeight * 1.9f, wallHeight - corniceHeight,
                        1f, 1f, "CorniceLow_" + tag, corniceMat, false, false);
                }
            }
        }

        if (buildRoof)
            BuildRoofMesh(root, samples);

        if (buildBaseboards && buildWalls)
        {
            BuildBoxStrip(root, samples, -1, baseboardDepth, 0f, baseboardHeight,
                1f, 1f, "Baseboard_L", activeBaseboard, false, false);
            BuildBoxStrip(root, samples, 1, baseboardDepth, 0f, baseboardHeight,
                1f, 1f, "Baseboard_R", activeBaseboard, false, false);
        }

        PlaceDecorationsAndLights(root, samples);
        CreateContinuousFillLights(root, samples);

        Debug.Log("[MazePath] Aspecto oscuro | procedural=" + useProceduralMaterials +
                  " | brillo=" + surfaceBrightness + " | luces=" + corridorLightLevel +
                  " | pared=" + (activeWall != null ? activeWall.name : "NULL"));
        Debug.Log("[MazePath] Pasillo creado: " +
                  samples[samples.Count - 1].distance.ToString("F1") +
                  " m. Muestras: " + samples.Count + ".");
    }

    private List<PathSample> BuildSamples(
        Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, int count)
    {
        List<PathSample> result = new List<PathSample>(count + 1);
        float distance = 0f;
        Vector3 lastPosition = Vector3.zero;

        for (int i = 0; i <= count; i++)
        {
            float t = i / (float)count;
            Vector3 position = Bezier(p0, p1, p2, p3, t);
            Vector3 forward = BezierTangent(p0, p1, p2, p3, t);
            forward.y = 0f;

            if (forward.sqrMagnitude < 0.0001f && result.Count > 0)
                forward = position - lastPosition;

            forward.y = 0f;
            forward.Normalize();

            if (forward.sqrMagnitude < 0.0001f)
                forward = result.Count > 0 ? result[result.Count - 1].forward : Vector3.forward;

            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;

            if (result.Count > 0)
                distance += Vector3.Distance(lastPosition, position);

            result.Add(new PathSample
            {
                position = position,
                forward = forward,
                right = right,
                distance = distance
            });

            lastPosition = position;
        }

        float totalLength = result[result.Count - 1].distance;
        float transitionLength = Mathf.Max(0f, endWidthTransitionLength);
        float transitionStart = Mathf.Max(0f, totalLength - transitionLength);

        for (int i = 0; i < result.Count; i++)
        {
            float t = transitionLength <= 0.001f
                ? 0f
                : Mathf.InverseLerp(transitionStart, totalLength, result[i].distance);

            PathSample sample = result[i];
            sample.width = Mathf.Lerp(width, endWidth, t);
            result[i] = sample;
        }

        return result;
    }

    // ------------------------------------------------------------------ mallas

    private void BuildFloorMesh(Transform root, List<PathSample> s)
    {
        SurfaceBuilder mesh = new SurfaceBuilder();
        for (int i = 0; i < s.Count - 1; i++)
        {
            float half0 = s[i].width * 0.5f;
            float half1 = s[i + 1].width * 0.5f;
            Vector3 l0 = s[i].position - s[i].right * half0;
            Vector3 r0 = s[i].position + s[i].right * half0;
            Vector3 l1 = s[i + 1].position - s[i + 1].right * half1;
            Vector3 r1 = s[i + 1].position + s[i + 1].right * half1;

            Vector3 down = Vector3.down;
            float u0 = s[i].distance;
            float u1 = s[i + 1].distance;

            mesh.AddQuad(l0, r0, l1, r1, Vector3.up,
                new Vector2(u0, 0), new Vector2(u0, width),
                new Vector2(u1, 0), new Vector2(u1, width));

            Vector3 bl0 = l0 + down * thickness;
            Vector3 br0 = r0 + down * thickness;
            Vector3 bl1 = l1 + down * thickness;
            Vector3 br1 = r1 + down * thickness;

            mesh.AddQuad(bl0, bl1, br0, br1, Vector3.down,
                new Vector2(u0, 0), new Vector2(u1, 0),
                new Vector2(u0, thickness), new Vector2(u1, thickness));

            mesh.AddQuad(l0, l1, bl0, bl1, -s[i].right,
                new Vector2(u0, 0), new Vector2(u1, 0),
                new Vector2(u0, thickness), new Vector2(u1, thickness));

            mesh.AddQuad(r0, br0, r1, br1, s[i].right,
                new Vector2(u0, 0), new Vector2(u0, thickness),
                new Vector2(u1, 0), new Vector2(u1, thickness));
        }

        AddFloorEndCaps(mesh, s[0], true);
        AddFloorEndCaps(mesh, s[s.Count - 1], false);
        CreateMeshObject("Ground_Continuous", root, mesh, activeGround, true);
    }

    private void AddFloorEndCaps(SurfaceBuilder mesh, PathSample p, bool startCap)
    {
        float half = p.width * 0.5f;
        Vector3 l = p.position - p.right * half;
        Vector3 r = p.position + p.right * half;
        Vector3 lb = l + Vector3.down * thickness;
        Vector3 rb = r + Vector3.down * thickness;
        Vector3 normal = startCap ? -p.forward : p.forward;
        mesh.AddQuad(l, r, lb, rb, normal, Vector2.zero, Vector2.right,
                     Vector2.up, Vector2.one);
    }

    // Alfombra (camino) larga y estrecha por el centro del pasillo.
    private void BuildCarpetMesh(Transform root, List<PathSample> s)
    {
        SurfaceBuilder mesh = new SurfaceBuilder();
        const float y = 0.006f;
        const float tileLength = 3f; // la textura cubre 3 m de largo

        for (int i = 0; i < s.Count - 1; i++)
        {
            float half0 = Mathf.Max(0.3f, Mathf.Min(carpetWidth, s[i].width - 0.6f)) * 0.5f;
            float half1 = Mathf.Max(0.3f, Mathf.Min(carpetWidth, s[i + 1].width - 0.6f)) * 0.5f;
            Vector3 l0 = s[i].position - s[i].right * half0 + Vector3.up * y;
            Vector3 r0 = s[i].position + s[i].right * half0 + Vector3.up * y;
            Vector3 l1 = s[i + 1].position - s[i + 1].right * half1 + Vector3.up * y;
            Vector3 r1 = s[i + 1].position + s[i + 1].right * half1 + Vector3.up * y;
            float u0 = s[i].distance / tileLength;
            float u1 = s[i + 1].distance / tileLength;

            mesh.AddQuad(l0, r0, l1, r1, Vector3.up,
                new Vector2(u0, 0), new Vector2(u0, 1),
                new Vector2(u1, 0), new Vector2(u1, 1));
        }

        CreateMeshObject("Carpet_Runner", root, mesh, carpetMat, false);
    }

    private void BuildWallMesh(Transform root, List<PathSample> s, int side)
    {
        SurfaceBuilder mesh = new SurfaceBuilder();
        float halfDepth = wallThickness * 0.5f;

        for (int i = 0; i < s.Count - 1; i++)
        {
            float centerOffset0 = s[i].width * 0.5f + wallThickness * 0.5f;
            float centerOffset1 = s[i + 1].width * 0.5f + wallThickness * 0.5f;
            Vector3 center0 = s[i].position + s[i].right * (side * centerOffset0);
            Vector3 center1 = s[i + 1].position + s[i + 1].right * (side * centerOffset1);
            Vector3 inner0 = center0 - s[i].right * (side * halfDepth);
            Vector3 inner1 = center1 - s[i + 1].right * (side * halfDepth);
            Vector3 outer0 = center0 + s[i].right * (side * halfDepth);
            Vector3 outer1 = center1 + s[i + 1].right * (side * halfDepth);

            Vector3 innerTop0 = inner0 + Vector3.up * wallHeight;
            Vector3 innerTop1 = inner1 + Vector3.up * wallHeight;
            Vector3 outerTop0 = outer0 + Vector3.up * wallHeight;
            Vector3 outerTop1 = outer1 + Vector3.up * wallHeight;

            float u0 = s[i].distance;
            float u1 = s[i + 1].distance;
            Vector3 inward = -s[i].right * side;

            mesh.AddQuad(inner0, inner1, innerTop0, innerTop1, inward,
                new Vector2(u0, 0), new Vector2(u1, 0),
                new Vector2(u0, wallHeight), new Vector2(u1, wallHeight));

            mesh.AddQuad(outer0, outerTop0, outer1, outerTop1, -inward,
                new Vector2(u0, 0), new Vector2(u0, wallHeight),
                new Vector2(u1, 0), new Vector2(u1, wallHeight));

            mesh.AddQuad(innerTop0, innerTop1, outerTop0, outerTop1, Vector3.up,
                new Vector2(u0, 0), new Vector2(u1, 0),
                new Vector2(u0, wallThickness), new Vector2(u1, wallThickness));

            mesh.AddQuad(inner0, outer0, inner1, outer1, Vector3.down,
                new Vector2(u0, 0), new Vector2(u0, wallThickness),
                new Vector2(u1, 0), new Vector2(u1, wallThickness));
        }

        AddWallEndCap(mesh, s[0], side, halfDepth, true);
        AddWallEndCap(mesh, s[s.Count - 1], side, halfDepth, false);

        CreateMeshObject(side < 0 ? "Wall_L_Continuous" : "Wall_R_Continuous",
                         root, mesh, activeWall, true);
    }

    private void AddWallEndCap(
        SurfaceBuilder mesh, PathSample p, int side,
        float halfDepth, bool startCap)
    {
        float centerOffset = p.width * 0.5f + halfDepth;
        Vector3 center = p.position + p.right * (side * centerOffset);
        Vector3 inner = center - p.right * (side * halfDepth);
        Vector3 outer = center + p.right * (side * halfDepth);
        Vector3 innerTop = inner + Vector3.up * wallHeight;
        Vector3 outerTop = outer + Vector3.up * wallHeight;
        Vector3 normal = startCap ? -p.forward : p.forward;

        mesh.AddQuad(inner, outer, innerTop, outerTop, normal,
            Vector2.zero, Vector2.right, Vector2.up, Vector2.one);
    }

    private void BuildRoofMesh(Transform root, List<PathSample> s)
    {
        SurfaceBuilder mesh = new SurfaceBuilder();
        float bottomY = wallHeight;

        for (int i = 0; i < s.Count - 1; i++)
        {
            float half0 = (s[i].width + wallThickness * 2f + roofExtraWidth) * 0.5f;
            float half1 = (s[i + 1].width + wallThickness * 2f + roofExtraWidth) * 0.5f;
            Vector3 l0 = s[i].position - s[i].right * half0 + Vector3.up * bottomY;
            Vector3 r0 = s[i].position + s[i].right * half0 + Vector3.up * bottomY;
            Vector3 l1 = s[i + 1].position - s[i + 1].right * half1 + Vector3.up * bottomY;
            Vector3 r1 = s[i + 1].position + s[i + 1].right * half1 + Vector3.up * bottomY;

            Vector3 lt0 = l0 + Vector3.up * roofThickness;
            Vector3 rt0 = r0 + Vector3.up * roofThickness;
            Vector3 lt1 = l1 + Vector3.up * roofThickness;
            Vector3 rt1 = r1 + Vector3.up * roofThickness;

            float u0 = s[i].distance;
            float u1 = s[i + 1].distance;

            mesh.AddQuad(l0, r0, l1, r1, Vector3.down,
                new Vector2(u0, 0), new Vector2(u0, half0 * 2f),
                new Vector2(u1, 0), new Vector2(u1, half1 * 2f));

            mesh.AddQuad(lt0, lt1, rt0, rt1, Vector3.up,
                new Vector2(u0, 0), new Vector2(u1, 0),
                new Vector2(u0, half0 * 2f), new Vector2(u1, half1 * 2f));

            mesh.AddQuad(l0, l1, lt0, lt1, -s[i].right,
                new Vector2(u0, 0), new Vector2(u1, 0),
                new Vector2(u0, roofThickness), new Vector2(u1, roofThickness));

            mesh.AddQuad(r0, rt0, r1, rt1, s[i].right,
                new Vector2(u0, 0), new Vector2(u0, roofThickness),
                new Vector2(u1, 0), new Vector2(u1, roofThickness));
        }

        CreateMeshObject("Roof_Continuous", root, mesh, activeRoof, true);
    }

    // Caja continua pegada a la pared (zocalo, paneles, moldura, cornisa).
    // depth = cuanto sobresale de la pared; y0..y1 = altura; solo se generan las caras visibles.
    private void BuildBoxStrip(Transform root, List<PathSample> s, int side, float depth,
                               float y0, float y1, float uPerMeter, float vRepeat,
                               string objectName, Material material, bool addBottom, bool withCollider)
    {
        SurfaceBuilder mesh = new SurfaceBuilder();

        for (int i = 0; i < s.Count - 1; i++)
        {
            PathSample a = s[i];
            PathSample b = s[i + 1];
            Vector3 wa = a.position + a.right * (side * a.width * 0.5f);
            Vector3 wb = b.position + b.right * (side * b.width * 0.5f);
            Vector3 ia = wa - a.right * (side * depth);
            Vector3 ib = wb - b.right * (side * depth);
            Vector3 lo = Vector3.up * y0;
            Vector3 hi = Vector3.up * y1;
            Vector3 inward = -a.right * side;
            float u0 = a.distance * uPerMeter;
            float u1 = b.distance * uPerMeter;

            // Cara frontal
            mesh.AddQuad(ia + lo, ib + lo, ia + hi, ib + hi, inward,
                new Vector2(u0, 0), new Vector2(u1, 0),
                new Vector2(u0, vRepeat), new Vector2(u1, vRepeat));

            // Cara superior
            mesh.AddQuad(ia + hi, ib + hi, wa + hi, wb + hi, Vector3.up,
                new Vector2(u0, 0f), new Vector2(u1, 0f),
                new Vector2(u0, 0.05f), new Vector2(u1, 0.05f));

            // Cara inferior (molduras que cuelgan, como la cornisa)
            if (addBottom)
                mesh.AddQuad(ia + lo, wa + lo, ib + lo, wb + lo, Vector3.down,
                    new Vector2(u0, 0f), new Vector2(u0, 0.05f),
                    new Vector2(u1, 0f), new Vector2(u1, 0.05f));
        }

        CreateMeshObject(objectName, root, mesh, material, withCollider);
    }

    private void CreateChunkObject(string objectName, Transform parent, Mesh mesh, Material material, bool withCollider)
    {
        GameObject chunk = new GameObject(objectName);
        chunk.transform.SetParent(parent, true);
        chunk.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer r = chunk.AddComponent<MeshRenderer>();
        if (material != null) r.sharedMaterial = material;
        if (withCollider)
        {
            MeshCollider mc = chunk.AddComponent<MeshCollider>();
            mc.sharedMesh = mesh;
            mc.convex = false;
            mc.cookingOptions = MeshColliderCookingOptions.CookForFasterSimulation;
        }
    }

    private void CreateMeshObject(
        string objectName, Transform root, SurfaceBuilder builder, Material material, bool withCollider)
    {
        if (meshChunkSize >= 0.5f)
        {
            List<Mesh> parts = builder.ToMeshes(objectName + "_Mesh", root, meshChunkSize);
            Transform holder = root;
            if (parts.Count > 1)
            {
                GameObject group = new GameObject(objectName);
                group.transform.SetParent(root, true);
                holder = group.transform;
            }
            for (int i = 0; i < parts.Count; i++)
                CreateChunkObject(parts.Count > 1 ? objectName + "_" + i : objectName,
                                  holder, parts[i], material, withCollider);
            return;
        }

        GameObject go = new GameObject(objectName);
        go.transform.SetParent(root, true);

        Mesh mesh = builder.ToMesh(objectName + "_Mesh", root);
        MeshFilter filter = go.AddComponent<MeshFilter>();
        MeshRenderer renderer = go.AddComponent<MeshRenderer>();

        filter.sharedMesh = mesh;
        if (material != null)
            renderer.sharedMaterial = material;

        if (withCollider)
        {
            MeshCollider meshCollider = go.AddComponent<MeshCollider>();
            meshCollider.sharedMesh = mesh;
            meshCollider.convex = false;
            meshCollider.cookingOptions = MeshColliderCookingOptions.CookForFasterSimulation;
        }
    }

    // Malla de revolucion (pantallas de lampara, urnas). El perfil va de arriba a abajo: (radio, y).
    private static Mesh BuildLatheMesh(string meshName, Vector2[] profile, int segments)
    {
        List<Vector3> verts = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();

        for (int i = 0; i < profile.Length; i++)
        {
            for (int s = 0; s <= segments; s++)
            {
                float ang = s / (float)segments * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(ang) * profile[i].x, profile[i].y,
                                      Mathf.Sin(ang) * profile[i].x));
                uvs.Add(new Vector2(s / (float)segments, i / (float)Mathf.Max(1, profile.Length - 1)));
            }
        }

        int ring = segments + 1;
        for (int i = 0; i < profile.Length - 1; i++)
        {
            for (int s = 0; s < segments; s++)
            {
                int a = i * ring + s;
                int b = a + 1;
                int c = a + ring;
                int d = c + 1;
                tris.Add(a); tris.Add(b); tris.Add(c);
                tris.Add(b); tris.Add(d); tris.Add(c);
            }
        }

        Mesh mesh = new Mesh();
        mesh.name = meshName;
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private GameObject CreateLathe(string objName, Transform parent, Vector3 localPos,
                                   Vector2[] profile, int segments, Material material)
    {
        GameObject go = new GameObject(objName);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        MeshFilter mf = go.AddComponent<MeshFilter>();
        mf.sharedMesh = BuildLatheMesh(objName + "_Mesh", profile, segments);
        MeshRenderer mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = material;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        return go;
    }

    private static Vector2[] ScaleProfile(Vector2[] src, float radiusScale, float yOffset)
    {
        Vector2[] result = new Vector2[src.Length];
        for (int i = 0; i < src.Length; i++)
            result[i] = new Vector2(src[i].x * radiusScale, src[i].y + yOffset);
        return result;
    }

    // ------------------------------------------------------------------ colocacion

    private IEnumerable<PathSample> Steps(List<PathSample> s, float spacing, float firstAt)
    {
        float next = Mathf.Max(0.5f, firstAt);
        float step = Mathf.Max(0.5f, spacing);
        float last = s[s.Count - 1].distance - 0.8f;

        for (int i = 1; i < s.Count; i++)
        {
            if (s[i].distance > last) yield break;
            if (s[i].distance >= next)
            {
                yield return s[i];
                next += step;
            }
        }
    }

    private PathSample SampleAtDistance(List<PathSample> samples, float targetDistance)
    {
        if (samples == null || samples.Count == 0)
            return new PathSample { position = transform.position, forward = transform.forward, right = transform.right, width = width };

        if (targetDistance <= samples[0].distance)
            return samples[0];

        for (int i = 1; i < samples.Count; i++)
        {
            if (samples[i].distance >= targetDistance)
            {
                PathSample a = samples[i - 1];
                PathSample b = samples[i];
                float t = Mathf.InverseLerp(a.distance, b.distance, targetDistance);
                Vector3 forward = Vector3.Slerp(a.forward, b.forward, t).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;

                return new PathSample
                {
                    position = Vector3.Lerp(a.position, b.position, t),
                    forward = forward,
                    right = right,
                    distance = targetDistance,
                    width = Mathf.Lerp(a.width, b.width, t)
                };
            }
        }

        return samples[samples.Count - 1];
    }

    private bool IsFree(float distance, int side, float radius)
    {
        for (int i = 0; i < occupied.Count; i++)
        {
            if (Mathf.Approximately(occupied[i].y, side) &&
                Mathf.Abs(occupied[i].x - distance) < radius)
                return false;
        }
        return true;
    }

    private void Occupy(float distance, int side)
    {
        occupied.Add(new Vector2(distance, side));
    }

    private void PlaceDecorationsAndLights(Transform root, List<PathSample> s)
    {
        // 1) Cuadros
        bool canDecorate = buildDecorations && buildWalls &&
                           (HasValidDecorationPrefabs() || useGeneratedPortraits);
        if (canDecorate)
        {
            int idx = 0;
            foreach (PathSample p in Steps(s, decorationSpacing, decorationSpacing))
            {
                if (alternateDecorationSides)
                {
                    int side = (idx % 2 == 0) ? -1 : 1;
                    CreateDecoration(root, p, side, idx * 2 + (side < 0 ? 0 : 1));
                    Occupy(p.distance, side);
                }
                else
                {
                    CreateDecoration(root, p, -1, idx * 2);
                    Occupy(p.distance, -1);
                    if (decorationsBothSides)
                    {
                        CreateDecoration(root, p, 1, idx * 2 + 1);
                        Occupy(p.distance, 1);
                    }
                }
                idx++;
            }
        }

        // 2) Mesas auxiliares con urna, entre los cuadros
        if (buildFurniture && buildWalls)
        {
            int idx = 0;
            foreach (PathSample p in Steps(s, furnitureSpacing, decorationSpacing * 1.5f))
            {
                int side = rng.Next(0, 2) == 0 ? -1 : 1;
                if (!IsFree(p.distance, side, 1.4f)) side = -side;
                if (IsFree(p.distance, side, 1.4f))
                {
                    CreateConsoleTable(root, p, side, idx);
                    Occupy(p.distance, side);
                }
                idx++;
            }
        }

        // 3) Mensajes de sangre
        if (enableHorrorEffects && writeBloodMessages && buildWalls &&
            bloodMessages != null && bloodMessages.Length > 0)
        {
            int idx = 0;
            float bloodStep = bloodMessageSpacing;
            float bloodFirst = bloodMessageSpacing * 0.62f;
            if (canDecorate)
            {
                // En el hueco entre dos cuadros, para que no se solapen ni se descarten.
                bloodStep = decorationSpacing * Mathf.Max(1, Mathf.RoundToInt(bloodMessageSpacing / decorationSpacing));
                bloodFirst = decorationSpacing * 0.5f;
            }
            foreach (PathSample p in Steps(s, bloodStep, bloodFirst))
            {
                int side = (idx % 2 == 0) ? -1 : 1;
                if (!IsFree(p.distance, side, 2.2f)) side = -side;
                if (IsFree(p.distance, side, 2.2f))
                {
                    CreateBloodMessage(root, p, side, idx);
                    Occupy(p.distance, side);
                }
                idx++;
            }
        }

        // 4) Manos ensangrentadas
        if (enableHorrorEffects && buildHandPrints && buildWalls)
        {
            int idx = 0;
            foreach (PathSample p in Steps(s, handPrintSpacing, handPrintSpacing * 0.37f))
            {
                int side = rng.Next(0, 2) == 0 ? -1 : 1;
                if (!IsFree(p.distance, side, 1.4f)) side = -side;
                if (IsFree(p.distance, side, 1.4f))
                {
                    CreateHandPrint(root, p, side, idx);
                    Occupy(p.distance, side);
                }
                idx++;
            }
        }

        // 5) Apliques de pared (a medio camino entre cuadros)
        if (buildWallSconces && buildWalls)
        {
            int idx = 0;
            foreach (PathSample p in Steps(s, wallSconceSpacing, wallSconceSpacing * 0.5f))
            {
                if (IsFree(p.distance, -1, 1.3f))
                {
                    bool illuminateLeft = (idx % 2 == 0);
                    CreateWallSconce(root, p, -1, idx, illuminateLeft);
                    Occupy(p.distance, -1);
                }
                if (sconcesBothSides && IsFree(p.distance, 1, 1.3f))
                {
                    bool illuminateRight = (idx % 2 != 0);
                    CreateWallSconce(root, p, 1, idx, illuminateRight);
                    Occupy(p.distance, 1);
                }
                idx++;
            }
        }

        // 6) Lamparas colgantes de techo
        if (buildLights)
        {
            int idx = 0;
            // Primera lampara cerca del inicio y ultima cerca del final.
            // Se usa una pasada propia para que la iluminacion no dependa
            // del primerAt de Steps ni deje un tramo inicial demasiado largo a oscuras.
            float totalLength = s[s.Count - 1].distance;
            float step = Mathf.Max(1.5f, lightSpacing);
            float nextDistance = Mathf.Min(1.0f, step * 0.5f);
            float lastDistance = Mathf.Max(nextDistance, totalLength - 0.6f);

            while (nextDistance <= lastDistance + 0.001f)
            {
                PathSample p = SampleAtDistance(s, nextDistance);
                Vector3 position = p.position + Vector3.up * (wallHeight - lightHeight);
                CreateCeilingLight(root, position,
                    Quaternion.LookRotation(p.forward, Vector3.up), idx++);
                nextDistance += step;
            }

            // Refuerzo en el extremo si la ultima lampara quedo lejos de la salida.
            if (totalLength > 1.5f && (lastDistance - (nextDistance - step)) > step * 0.55f)
            {
                PathSample endSample = SampleAtDistance(s, lastDistance);
                Vector3 endPosition = endSample.position + Vector3.up * (wallHeight - lightHeight);
                CreateCeilingLight(root, endPosition,
                    Quaternion.LookRotation(endSample.forward, Vector3.up), idx++);
            }
        }

        // 7) Manchas de sangre en el suelo
        if (enableHorrorEffects && buildFloorStains)
        {
            int idx = 0;
            foreach (PathSample p in Steps(s, floorStainSpacing, floorStainSpacing * 0.5f))
                CreateFloorStain(root, p, idx++);
        }

        // 8) Papeles tirados
        if (buildPapers)
        {
            int idx = 0;
            foreach (PathSample p in Steps(s, paperSpacing, paperSpacing * 0.4f))
            {
                CreatePaper(root, p, idx++);
                if (rng.NextDouble() < 0.4) CreatePaper(root, p, idx++);
            }
        }

        // 9) Salpicaduras de sangre en la pared
        if (enableHorrorEffects && buildWallSplatters && buildWalls)
        {
            int idx = 0;
            foreach (PathSample p in Steps(s, wallSplatterSpacing, wallSplatterSpacing * 0.3f))
            {
                int side = rng.Next(0, 2) == 0 ? -1 : 1;
                if (!IsFree(p.distance, side, 0.9f)) side = -side;
                if (IsFree(p.distance, side, 0.9f))
                    CreateWallSplatter(root, p, side, idx);
                idx++;
            }
        }

        // 11) Vigas del techo
        if (buildCeilingBeams && buildRoof)
        {
            int idx = 0;
            foreach (PathSample p in Steps(s, ceilingBeamSpacing, ceilingBeamSpacing * 0.5f))
                CreateCeilingBeam(root, p, idx++);
        }

        // 12) Tiras de papel pintado despegadas
        if (enableHorrorEffects && buildPeelingStrips && buildWalls)
        {
            int idx = 0;
            foreach (PathSample p in Steps(s, peelingStripSpacing, peelingStripSpacing * 0.35f))
            {
                int side = rng.Next(0, 2) == 0 ? -1 : 1;
                if (IsFree(p.distance, side, 0.9f)) CreatePeelingStrip(root, p, side, idx++);
                if (rng.NextDouble() < 0.5 && IsFree(p.distance, -side, 0.9f)) CreatePeelingStrip(root, p, -side, idx++);
            }
        }

        // 10) Telaranas
        if (enableHorrorEffects && buildCobwebs && buildWalls)
        {
            int idx = 0;
            foreach (PathSample p in Steps(s, cobwebSpacing, cobwebSpacing * 0.8f))
            {
                int side = rng.Next(0, 2) == 0 ? -1 : 1;
                CreateCobweb(root, p, side, idx++);
            }
        }
    }

    // ------------------------------------------------------------------ luces

    private void CreateCeilingLight(
        Transform root, Vector3 position, Quaternion rotation, int index)
    {
        if (lightPrefab != null)
        {
            GameObject instance = Instantiate(lightPrefab, position, rotation, root);
            instance.name = "CeilingLight_" + index;
            RegisterPrefabLights(instance, lightIntensity, lightRange, true);
            return;
        }

        GameObject lamp = new GameObject("CeilingLight_" + index);
        lamp.transform.SetParent(root, true);
        lamp.transform.SetPositionAndRotation(position, rotation);

        HorrorLight h;
        if (createRealLights)
        {
            Light point = lamp.AddComponent<Light>();
            point.type = LightType.Point;
            point.color = lightColor;
            point.intensity = lightIntensity * corridorLightLevel;
            point.range = lightRange * lightRangeScale;
            point.shadows = lightShadows;
            h = RegisterHorrorLight(point);
        }
        else
        {
            h = RegisterEmissiveOnly(lamp.transform);
        }

        Material brass = GetBrassMaterial();
        float chain = Mathf.Max(0.2f, lightHeight);

        // Cadena: varilla fina + eslabones alternados.
        CreatePrimitivePart("Chain", PrimitiveType.Cylinder, lamp.transform,
            new Vector3(0f, 0.1f + (chain - 0.1f) * 0.5f, 0f), Vector3.zero,
            new Vector3(0.006f, (chain - 0.1f) * 0.5f, 0.006f), GetDarkMetalMaterial());
        int links = Mathf.Clamp(Mathf.FloorToInt((chain - 0.1f) / 0.06f), 0, 24);
        for (int k = 0; k < links; k++)
        {
            CreatePrimitivePart("Link", PrimitiveType.Sphere, lamp.transform,
                new Vector3(0f, 0.12f + k * 0.06f, 0f), new Vector3(0f, (k % 2) * 90f, 0f),
                new Vector3(0.022f, 0.05f, 0.008f), brass);
        }

        // Roseton de yeso y casquillo metalico en el techo.
        if (buildCeilingMedallions && activeRoof != null)
        {
            CreatePrimitivePart("Ceiling_Rose", PrimitiveType.Cylinder, lamp.transform,
                new Vector3(0f, chain - 0.012f, 0f), Vector3.zero,
                new Vector3(0.62f, 0.012f, 0.62f), activeRoof);
            CreatePrimitivePart("Ceiling_Rose_Ring", PrimitiveType.Cylinder, lamp.transform,
                new Vector3(0f, chain - 0.03f, 0f), Vector3.zero,
                new Vector3(0.44f, 0.014f, 0.44f), activeRoof);
            CreatePrimitivePart("Ceiling_Rose_Core", PrimitiveType.Cylinder, lamp.transform,
                new Vector3(0f, chain - 0.05f, 0f), Vector3.zero,
                new Vector3(0.26f, 0.014f, 0.26f), activeRoof);
        }
        CreatePrimitivePart("Ceiling_Cap", PrimitiveType.Cylinder, lamp.transform,
            new Vector3(0f, chain - 0.07f, 0f), Vector3.zero,
            new Vector3(0.09f, 0.012f, 0.09f), brass);

        // Pantalla de laton con forma de campana, abierta por abajo.
        Vector2[] shade =
        {
            new Vector2(0.025f, 0.10f), new Vector2(0.045f, 0.095f), new Vector2(0.075f, 0.08f),
            new Vector2(0.125f, 0.045f), new Vector2(0.175f, -0.005f), new Vector2(0.205f, -0.055f),
            new Vector2(0.22f, -0.095f), new Vector2(0.225f, -0.105f)
        };
        CreateLathe("Lamp_Shade", lamp.transform, Vector3.zero, shade, 22, brass);

        // Interior luminoso + bombilla: parpadean juntos.
        Color emission = lightColor * 2.2f;
        Material glow = MakeLit("CeilingGlow", new Color(0.55f, 0.46f, 0.32f), null, 0.3f, emission);
        SetCullOff(glow);
        CreateLathe("Lamp_Shade_Inner", lamp.transform, Vector3.zero, ScaleProfile(shade, 0.93f, -0.004f), 22, glow);
        CreatePrimitivePart("Bulb", PrimitiveType.Sphere, lamp.transform,
            new Vector3(0f, 0.01f, 0f), Vector3.zero, new Vector3(0.12f, 0.16f, 0.12f), glow);
        h.emissive = glow;
        h.emissiveBase = emission;
        h.dead = rng.NextDouble() < deadLampFraction;

        if (buildDust && enableHorrorEffects)
            CreateDust(lamp.transform, position + Vector3.down * 0.7f);
    }

    private void CreateCeilingBeam(Transform root, PathSample p, int index)
    {
        float span = p.width + wallThickness;
        Vector3 pos = p.position + Vector3.up * (wallHeight - 0.11f);
        GameObject beam = CreatePrimitivePart("CeilingBeam_" + index, PrimitiveType.Cube, root,
            Vector3.zero, Vector3.zero, new Vector3(R(0.18f, 0.26f), 0.22f, span), GetWoodMaterial());
        beam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(p.right, Vector3.up));
    }

    private Material GetPeelMaterial()
    {
        if (peelMat == null && activeWall != null)
        {
            peelMat = new Material(activeWall);
            peelMat.name = "Wallpaper_Peeling";
            SetCullOff(peelMat);
        }
        return peelMat;
    }

    // Tira de papel pintado despegada: pegada arriba y combada hacia el pasillo por abajo.
    private void CreatePeelingStrip(Transform root, PathSample p, int side, int index)
    {
        Material m = GetPeelMaterial();
        if (m == null) return;

        Vector3 inward = -p.right * side;
        float len = R(0.5f, 0.95f);
        float wd = R(0.25f, 0.5f);
        Vector3 top = p.position
            + p.right * (side * p.width * 0.5f)
            + p.forward * R(-0.6f, 0.6f)
            + inward * 0.012f
            + Vector3.up * (wallHeight - 0.12f);

        GameObject pivot = new GameObject("PeelingStrip_" + index);
        pivot.transform.SetParent(root, true);
        pivot.transform.SetPositionAndRotation(top,
            Quaternion.LookRotation(-inward, Vector3.up) * Quaternion.Euler(R(10f, 28f), 0f, R(-6f, 6f)));

        CreatePrimitivePart("Strip", PrimitiveType.Quad, pivot.transform,
            new Vector3(0f, -len * 0.5f, 0f), Vector3.zero, new Vector3(wd, len, 1f), m);
    }

    private void CreateWallSconce(Transform root, PathSample p, int side, int index, bool illuminate)
    {
        Vector3 inward = -p.right * side;
        Vector3 position = p.position
            + p.right * (side * p.width * 0.5f)
            + inward * sconceOffset
            + Vector3.up * sconceHeight;

        Quaternion rotation = Quaternion.LookRotation(inward, Vector3.up);
        string sconceName = "WallSconce_" + (side < 0 ? "L_" : "R_") + index;

        if (wallSconcePrefab != null)
        {
            GameObject instance = Instantiate(wallSconcePrefab, position, rotation, root);
            instance.name = sconceName;
            RegisterPrefabLights(instance, sconceIntensity, sconceRange, illuminate);
            return;
        }

        GameObject sconce = new GameObject(sconceName);
        sconce.transform.SetParent(root, true);
        sconce.transform.SetPositionAndRotation(position, rotation);
        Transform tr = sconce.transform;

        Material brass = GetBrassMaterial();
        float zb = -sconceOffset; // plano de la pared en espacio local

        // Placa trasera ovalada
        CreatePrimitivePart("Sconce_Plate", PrimitiveType.Cylinder, tr,
            new Vector3(0f, 0f, zb + 0.012f), new Vector3(90f, 0f, 0f),
            new Vector3(0.13f, 0.012f, 0.22f), brass);
        CreatePrimitivePart("Sconce_Plate_Boss", PrimitiveType.Sphere, tr,
            new Vector3(0f, 0f, zb + 0.03f), Vector3.zero,
            new Vector3(0.06f, 0.06f, 0.03f), brass);

        // Brazo curvo: tramo horizontal, codo y poste vertical con casquillo.
        CreatePrimitivePart("Sconce_Arm", PrimitiveType.Cylinder, tr,
            new Vector3(0f, 0f, zb + 0.095f), new Vector3(90f, 0f, 0f),
            new Vector3(0.022f, 0.075f, 0.022f), brass);
        CreatePrimitivePart("Sconce_Elbow", PrimitiveType.Sphere, tr,
            new Vector3(0f, 0f, zb + 0.17f), Vector3.zero, Vector3.one * 0.04f, brass);
        CreatePrimitivePart("Sconce_Post", PrimitiveType.Cylinder, tr,
            new Vector3(0f, 0.075f, zb + 0.17f), Vector3.zero,
            new Vector3(0.018f, 0.075f, 0.018f), brass);
        CreatePrimitivePart("Sconce_Cup", PrimitiveType.Cylinder, tr,
            new Vector3(0f, 0.15f, zb + 0.17f), Vector3.zero,
            new Vector3(0.04f, 0.02f, 0.04f), brass);

        // Bombilla + pantalla de tela crema que brilla.
        Color emission = sconceColor * 1.6f;
        Material glow = MakeLit("SconceGlow", new Color(0.62f, 0.54f, 0.40f), null, 0.15f, emission);
        SetCullOff(glow);
        CreatePrimitivePart("Sconce_Bulb", PrimitiveType.Sphere, tr,
            new Vector3(0f, 0.21f, zb + 0.17f), Vector3.zero,
            new Vector3(0.05f, 0.08f, 0.05f), glow);
        Vector2[] shade =
        {
            new Vector2(0.045f, 0.09f), new Vector2(0.055f, 0.07f),
            new Vector2(0.085f, -0.02f), new Vector2(0.105f, -0.09f)
        };
        CreateLathe("Sconce_Shade", tr, new Vector3(0f, 0.27f, zb + 0.17f), shade, 18, glow);

        HorrorLight h;
        if (createRealLights && illuminate)
        {
            GameObject lightObject = new GameObject("Sconce_PointLight");
            lightObject.transform.SetParent(tr, false);
            lightObject.transform.localPosition = new Vector3(0f, 0.22f, zb + 0.22f);

            Light point = lightObject.AddComponent<Light>();
            point.type = LightType.Point;
            point.color = sconceColor;
            point.intensity = sconceIntensity * corridorLightLevel;
            point.range = sconceRange * lightRangeScale;
            point.shadows = sconceShadows;
            h = RegisterHorrorLight(point);
        }
        else
        {
            h = RegisterEmissiveOnly(tr);
        }
        h.emissive = glow;
        h.emissiveBase = emission;
        h.dead = rng.NextDouble() < deadLampFraction;
    }

    private HorrorLight RegisterHorrorLight(Light lightSource)
    {
        if (lightSource == null) return null;
        for (int i = 0; i < horrorLights.Count; i++)
            if (horrorLights[i].light == lightSource) return horrorLights[i];

        HorrorLight h = new HorrorLight
        {
            light = lightSource,
            anchor = lightSource.transform,
            steady = rng.NextDouble() < steadyLightFraction,
            baseIntensity = lightSource.intensity,
            blackoutUntil = 0f,
            seed = horrorLights.Count * 17.13f + R(0f, 50f)
        };
        horrorLights.Add(h);
        return h;
    }

    // Parpadeo solo del brillo (emision), sin ninguna luz real.
    private HorrorLight RegisterEmissiveOnly(Transform anchor)
    {
        HorrorLight h = new HorrorLight
        {
            light = null,
            anchor = anchor,
            steady = rng.NextDouble() < steadyLightFraction,
            baseIntensity = 0f,
            blackoutUntil = 0f,
            seed = horrorLights.Count * 17.13f + R(0f, 50f)
        };
        horrorLights.Add(h);
        return h;
    }

    private void RegisterPrefabLights(GameObject prefabInstance, float targetIntensity, float targetRange, bool illuminate)
    {
        if (prefabInstance == null) return;

        Light[] found = prefabInstance.GetComponentsInChildren<Light>(true);

        if (!createRealLights || !illuminate)
        {
            foreach (Light existingLight in found)
                existingLight.enabled = false;
            return;
        }

        // Si el prefab solo contiene la malla de la lampara y no una luz real,
        // crear una luz puntual con la intensidad configurada para este tipo de lampara.
        if (found.Length == 0)
        {
            GameObject fillObject = new GameObject("Generated_Fill_PointLight");
            fillObject.transform.SetParent(prefabInstance.transform, false);
            fillObject.transform.localPosition = new Vector3(0f, -0.25f, 0f);

            Light fill = fillObject.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.color = lightColor;
            fill.intensity = targetIntensity * corridorLightLevel;
            fill.range = targetRange * lightRangeScale;
            fill.shadows = lightShadows;
            RegisterHorrorLight(fill);
            return;
        }

        foreach (Light foundLight in found)
        {
            foundLight.enabled = true;
            foundLight.intensity = targetIntensity * corridorLightLevel;
            foundLight.range = targetRange * lightRangeScale;
            RegisterHorrorLight(foundLight);
        }
    }

    // Polvo flotando en el aire, visible en los conos de luz.
    private void CreateDust(Transform parent, Vector3 worldPos)
    {
        Material m = GetDustMaterial();
        if (m == null) return;

        GameObject go = new GameObject("Dust");
        go.transform.SetParent(parent, false);
        go.transform.position = worldPos;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.startLifetime = 9f;
        main.startSpeed = 0.02f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.03f);
        main.startColor = new Color(1f, 0.85f, 0.6f, 0.35f);
        main.maxParticles = 60;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = 7f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 2.2f;

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.15f;
        noise.frequency = 0.4f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f),
                new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f)
            });
        col.color = g;

        ParticleSystemRenderer pr = go.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = m;
        pr.shadowCastingMode = ShadowCastingMode.Off;
    }

    // ------------------------------------------------------------------ cuadros

    private bool HasValidDecorationPrefabs()
    {
        if (wallDecorations == null) return false;
        for (int i = 0; i < wallDecorations.Length; i++)
            if (wallDecorations[i] != null) return true;
        return false;
    }

    private static GameObject PickPrefab(GameObject[] list, int index)
    {
        if (list == null || list.Length == 0) return null;
        int valid = 0;
        for (int i = 0; i < list.Length; i++) if (list[i] != null) valid++;
        if (valid == 0) return null;
        int target = Mathf.Abs(index) % valid;
        for (int i = 0; i < list.Length; i++)
        {
            if (list[i] == null) continue;
            if (target == 0) return list[i];
            target--;
        }
        return null;
    }

    // Devuelve el indice real dentro del array (ignorando huecos vacios), o -1.
    private static int PickTextureIndex(Texture2D[] list, int index)
    {
        if (list == null || list.Length == 0) return -1;
        int valid = 0;
        for (int i = 0; i < list.Length; i++) if (list[i] != null) valid++;
        if (valid == 0) return -1;
        int target = Mathf.Abs(index) % valid;
        for (int i = 0; i < list.Length; i++)
        {
            if (list[i] == null) continue;
            if (target == 0) return i;
            target--;
        }
        return -1;
    }

    private static Texture2D PickTexture(Texture2D[] list, int index)
    {
        if (list == null || list.Length == 0) return null;
        int valid = 0;
        for (int i = 0; i < list.Length; i++) if (list[i] != null) valid++;
        if (valid == 0) return null;
        int target = Mathf.Abs(index) % valid;
        for (int i = 0; i < list.Length; i++)
        {
            if (list[i] == null) continue;
            if (target == 0) return list[i];
            target--;
        }
        return null;
    }

    // Los prefabs de cuadros (creados con el menu Orfanato o propios) tienen hijos "Pupil":
    // se registran aqui para que sus ojos sigan al jugador.
    private void RegisterPrefabPupils(GameObject instance)
    {
        foreach (Transform t in instance.GetComponentsInChildren<Transform>(true))
            if (t.name == "Pupil" && !trackingPupils.Contains(t))
                trackingPupils.Add(t);
    }

    // Baja el brillo de los materiales de los cuadros sin quitarles visibilidad.
    private void DimPortraitMaterials(GameObject instance)
    {
        if (instance == null) return;
        Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer rend in renderers)
        {
            Material[] materials = rend.materials;
            for (int i = 0; i < materials.Length; i++)
            {
                Material mat = materials[i];
                if (mat == null) continue;
                if (mat.HasProperty("_BaseColor"))
                {
                    Color c = mat.GetColor("_BaseColor");
                    mat.SetColor("_BaseColor", new Color(c.r * 0.78f, c.g * 0.78f, c.b * 0.78f, c.a));
                }
                else if (mat.HasProperty("_Color"))
                {
                    Color c = mat.GetColor("_Color");
                    mat.SetColor("_Color", new Color(c.r * 0.78f, c.g * 0.78f, c.b * 0.78f, c.a));
                }
                if (mat.HasProperty("_EmissionColor"))
                    mat.SetColor("_EmissionColor", mat.GetColor("_EmissionColor") * 0.35f);
            }
            rend.materials = materials;
        }
    }

    private void CreateDecoration(Transform root, PathSample p, int side, int index)
    {
        Vector3 inward = -p.right * side;
        Vector3 position = p.position
            + p.right * (side * p.width * 0.5f)
            + inward * decorationOffset
            + Vector3.up * decorationHeight;

        // Los prefabs de este proyecto tienen el frontal orientado hacia -Z local.
        // Invertimos la direccion para que la cara visible mire al interior del pasillo.
        Quaternion rotation = Quaternion.LookRotation(-inward, Vector3.up)
                              * Quaternion.Euler(0f, 0f, R(-2.5f, 2.5f));

        GameObject instance = null;
        GameObject prefab = PickPrefab(wallDecorations, index);
        if (prefab != null)
        {
            instance = Instantiate(prefab, position, rotation, root);
            instance.name = "Decoration_" + (side < 0 ? "L_" : "R_") + index;
            DimPortraitMaterials(instance);
            RegisterPrefabPupils(instance);
        }
        else if (useGeneratedPortraits)
        {
            instance = CreateGeneratedPortrait(root, position, rotation, index, false);
            instance.name = "Decoration_" + (side < 0 ? "L_" : "R_") + index;
        }

        if (instance == null) return;

        if (enableHorrorEffects && portraitsReactToPlayer)
        {
            movingPortraits.Add(instance.transform);
            portraitBaseRotations.Add(instance.transform.rotation);

            Transform reveal = CreatePortraitReveal(instance.transform, index);
            portraitReveals.Add(new PortraitReveal
            {
                original = instance.transform,
                reveal = reveal,
                pathForward = p.forward.normalized,
                hasBeenPassed = false,
                revealed = false,
                passedAt = 0f
            });
        }
    }

    private Transform CreatePortraitReveal(Transform original, int index)
    {
        if (original == null) return null;

        GameObject revealObject = null;
        GameObject prefab = PickPrefab(portraitRevealPrefabs, index);
        if (prefab != null)
        {
            revealObject = Instantiate(prefab, original.position, original.rotation, original.parent);
            revealObject.transform.localScale = original.localScale;
            revealObject.name = "Portrait_Reveal_" + index;
            DimPortraitMaterials(revealObject);
            RegisterPrefabPupils(revealObject);
        }

        if (revealObject == null && useGeneratedRevealFace)
            revealObject = CreateGeneratedPortrait(
                original.parent, original.position, original.rotation, index, true);

        if (revealObject != null)
            revealObject.SetActive(false);

        return revealObject != null ? revealObject.transform : null;
    }

    private GameObject CreateGeneratedPortrait(
        Transform parent, Vector3 position, Quaternion rotation, int index, bool reveal)
    {
        GameObject portrait = new GameObject(
            (reveal ? "Portrait_Reveal_" : "Portrait_Generated_") + index);
        portrait.transform.SetParent(parent, true);
        portrait.transform.SetPositionAndRotation(position, rotation);
        Transform t = portrait.transform;

        float w = Mathf.Max(0.3f, generatedPortraitSize.x);
        float h = Mathf.Max(0.3f, generatedPortraitSize.y);
        float fw = Mathf.Max(0.04f, frameWidth);

        BuildFrame(t, w, h, fw);

        int variant = Mathf.Abs(index) % 3;
        Texture2D[] texList = reveal ? portraitRevealTextures : portraitTextures;
        Vector3[] eyeList = reveal ? portraitRevealTextureEyes : portraitTextureEyes;
        int texIdx = forcedCanvasTexture != null ? -1 : PickTextureIndex(texList, index);
        Texture2D custom = forcedCanvasTexture != null
            ? forcedCanvasTexture
            : (texIdx >= 0 ? texList[texIdx] : null);

        // Posicion y tamano de los ojos
        float eyeDxN, eyeYN, eyeD;
        if (custom != null)
        {
            Vector3 e = customPortraitEyes;
            if (forcedEyes.z > 0f) e = forcedEyes;
            else if (eyeList != null && texIdx >= 0 && texIdx < eyeList.Length && eyeList[texIdx].z > 0f)
                e = eyeList[texIdx];
            eyeDxN = e.x;
            eyeYN = e.y;
            eyeD = Mathf.Max(0.02f, e.z);
        }
        else
        {
            PortraitLayout(variant, reveal, out float hx, out float hy, out float hcy, out eyeYN, out eyeDxN);
            eyeD = hx * w * 0.62f;
        }

        // El lienzo se abre en dos huecos y los ojos quedan HUNDIDOS por detras: asoman por las
        // cuencas del retrato como si formaran parte de la pintura (no van puestos por encima).
        float ex = Mathf.Max(0.02f, eyeDxN * w);
        ex = Mathf.Min(ex, (w * 0.5f - 0.01f) / 1.92f);
        float rx = Mathf.Min(eyeD * 0.44f, ex * 0.7f);
        float ry = rx * (0.40f / 0.44f);
        float cw = ex * 0.92f;
        float ch = ry * 1.8f;
        float ey = Mathf.Clamp((eyeYN - 0.5f) * h, -h * 0.5f + ch + 0.01f, h * 0.5f - ch - 0.01f);

        const float canvasZ = 0.012f;
        float eyeZ = canvasZ - 0.35f * eyeD;
        float backZ = Mathf.Max(canvasZ - 0.40f * eyeD, -Mathf.Max(0.006f, decorationOffset) + 0.003f);

        Material canvasMat = custom != null
            ? GetCustomCanvasMaterial(custom)
            : GetPortraitMaterial(variant, reveal);

        GameObject canvas = new GameObject("Canvas");
        canvas.transform.SetParent(t, false);
        canvas.transform.localPosition = new Vector3(0f, 0f, canvasZ);
        canvas.AddComponent<MeshFilter>().sharedMesh = BuildCanvasMesh(w, h, ex, ey, rx, ry, cw, ch);
        MeshRenderer canvasRenderer = canvas.AddComponent<MeshRenderer>();
        canvasRenderer.sharedMaterial = canvasMat;
        canvasRenderer.shadowCastingMode = ShadowCastingMode.Off;

        // Fondo oscuro tras el lienzo (lo que se ve alrededor del ojo) y tubo de la cuenca.
        CreatePrimitivePart("Canvas_Backing", PrimitiveType.Quad, t,
            new Vector3(0f, 0f, backZ), new Vector3(0f, 180f, 0f),
            new Vector3(w, h, 1f), GetSocketMaterial());

        float tubeDepth = canvasZ - backZ;
        Vector2[] tube = { new Vector2(rx, 0f), new Vector2(rx, -tubeDepth) };
        for (int sd = -1; sd <= 1; sd += 2)
        {
            GameObject tb = CreateLathe("Eye_Socket_Tube", t, new Vector3(sd * ex, ey, canvasZ),
                                        tube, 20, GetSocketMaterial());
            tb.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
            tb.transform.localScale = new Vector3(1f, 1f, ry / rx);
        }

        CreateEye(t, "Eye_Left", new Vector3(ex, ey, eyeZ), eyeD, reveal);
        CreateEye(t, "Eye_Right", new Vector3(-ex, ey, eyeZ), eyeD, reveal);

        return portrait;
    }

    private Texture2D forcedCanvasTexture;
    private Vector3 forcedEyes;

    // La imagen se ve sin espejar desde delante (+Z): u crece hacia -x.
    private static Vector2 CanvasUV(float x, float y, float w, float h)
    {
        return new Vector2(0.5f - x / w, y / h + 0.5f);
    }

    private static void AddPlainCell(SurfaceBuilder sb, float x0, float x1, float y0, float y1, float w, float h)
    {
        if (x1 - x0 < 1e-5f || y1 - y0 < 1e-5f) return;
        sb.AddQuad(new Vector3(x0, y0, 0f), new Vector3(x1, y0, 0f),
                   new Vector3(x0, y1, 0f), new Vector3(x1, y1, 0f), Vector3.forward,
                   CanvasUV(x0, y0, w, h), CanvasUV(x1, y0, w, h),
                   CanvasUV(x0, y1, w, h), CanvasUV(x1, y1, w, h));
    }

    // Celda rectangular (cw x ch de semi-tamano) con un hueco eliptico (rx, ry) en el centro.
    private static void AddHoleCell(SurfaceBuilder sb, float cx, float cy, float cw, float ch,
                                    float rx, float ry, float w, float h)
    {
        float corner = Mathf.Atan2(ch, cw);
        float[] arcStart = { corner, Mathf.PI - corner, Mathf.PI + corner, 2f * Mathf.PI - corner };
        float[] arcEnd = { Mathf.PI - corner, Mathf.PI + corner, 2f * Mathf.PI - corner, 2f * Mathf.PI + corner };
        const int perArc = 6;

        List<float> angles = new List<float>();
        for (int a = 0; a < 4; a++)
            for (int k = 0; k < perArc; k++)
                angles.Add(Mathf.Lerp(arcStart[a], arcEnd[a], k / (float)perArc));

        int n = angles.Count;
        Vector3[] inner = new Vector3[n];
        Vector3[] outer = new Vector3[n];
        for (int i = 0; i < n; i++)
        {
            float c = Mathf.Cos(angles[i]);
            float sn = Mathf.Sin(angles[i]);
            float re = 1f / Mathf.Sqrt((c / rx) * (c / rx) + (sn / ry) * (sn / ry));
            float rr = Mathf.Min(Mathf.Abs(c) > 1e-5f ? cw / Mathf.Abs(c) : float.MaxValue,
                                 Mathf.Abs(sn) > 1e-5f ? ch / Mathf.Abs(sn) : float.MaxValue);
            inner[i] = new Vector3(cx + c * re, cy + sn * re, 0f);
            outer[i] = new Vector3(cx + c * rr, cy + sn * rr, 0f);
        }

        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            sb.AddQuad(inner[i], inner[j], outer[i], outer[j], Vector3.forward,
                CanvasUV(inner[i].x, inner[i].y, w, h), CanvasUV(inner[j].x, inner[j].y, w, h),
                CanvasUV(outer[i].x, outer[i].y, w, h), CanvasUV(outer[j].x, outer[j].y, w, h));
        }
    }

    // Lienzo de w x h metros con dos agujeros elipticos en (+-ex, ey).
    private static Mesh BuildCanvasMesh(float w, float h, float ex, float ey,
                                        float rx, float ry, float cw, float ch)
    {
        float hw = w * 0.5f;
        float hh = h * 0.5f;
        float[] xs = { -hw, -ex - cw, -ex + cw, ex - cw, ex + cw, hw };
        float[] ys = { -hh, ey - ch, ey + ch, hh };

        SurfaceBuilder sb = new SurfaceBuilder();
        for (int r = 0; r < 3; r++)
        {
            for (int c = 0; c < 5; c++)
            {
                if (r == 1 && (c == 1 || c == 3))
                    AddHoleCell(sb, c == 1 ? -ex : ex, ey, cw, ch, rx, ry, w, h);
                else
                    AddPlainCell(sb, xs[c], xs[c + 1], ys[r], ys[r + 1], w, h);
            }
        }
        return sb.ToMesh("Canvas_Mesh", null);
    }

    /// <summary>
    /// Genera un cuadro suelto (marco + lienzo + ojos) para guardarlo como prefab desde el editor.
    /// Lo usa el menu Orfanato/... (Assets/Editor/OrfanatoPrefabCreator.cs).
    /// </summary>
    public GameObject GeneratePortraitForPrefab(int variant, bool reveal, Texture2D customTexture, Vector3 eyes)
    {
        keepTexturesReadable = true;
        ResetMaterialCaches();
        trackingPupils.Clear();
        rng = new System.Random(randomSeed != 0 ? randomSeed : 7);
        forcedCanvasTexture = customTexture;
        forcedEyes = eyes;

        GameObject go = CreateGeneratedPortrait(null, Vector3.zero, Quaternion.identity, variant, reveal);

        forcedCanvasTexture = null;
        forcedEyes = Vector3.zero;
        keepTexturesReadable = false;
        trackingPupils.Clear();
        return go;
    }

    // Marco barroco: moldura extruida con el perfil FrameProfile + adornos dorados en esquinas y centros.
    private void BuildFrame(Transform parent, float w, float h, float fw)
    {
        float hw = w * 0.5f;
        float hh = h * 0.5f;
        float zScale = fw / 0.15f;
        float[] sideLen = { w, h, w, h };
        float[] cum = { 0f, w, w + h, w + h + w };
        Vector3[] outward = { Vector3.up, Vector3.right, Vector3.down, Vector3.left };

        SurfaceBuilder mesh = new SurfaceBuilder();
        int n = FrameProfile.Length;

        for (int k = 0; k < n - 1; k++)
        {
            float o0 = FrameProfile[k].x * fw;
            float o1 = FrameProfile[k + 1].x * fw;
            float z0 = FrameProfile[k].y * zScale;
            float z1 = FrameProfile[k + 1].y * zScale;
            float v0 = k / (float)(n - 1);
            float v1 = (k + 1) / (float)(n - 1);

            for (int sd = 0; sd < 4; sd++)
            {
                Vector3 a = FrameCorner(sd, hw, hh, o0, z0);
                Vector3 b = FrameCorner((sd + 1) % 4, hw, hh, o0, z0);
                Vector3 c = FrameCorner(sd, hw, hh, o1, z1);
                Vector3 d = FrameCorner((sd + 1) % 4, hw, hh, o1, z1);

                Vector3 nrm = outward[sd] * (-(z1 - z0)) + Vector3.forward * (o1 - o0);
                if (nrm.sqrMagnitude < 1e-8f) continue;

                float uA = cum[sd] * 8f;
                float uB = (cum[sd] + sideLen[sd]) * 8f;
                mesh.AddQuad(a, b, c, d, nrm,
                    new Vector2(uA, v0), new Vector2(uB, v0),
                    new Vector2(uA, v1), new Vector2(uB, v1));
            }
        }

        GameObject frame = new GameObject("Frame_Baroque");
        frame.transform.SetParent(parent, false);
        MeshFilter mf = frame.AddComponent<MeshFilter>();
        mf.sharedMesh = mesh.ToMesh("Frame_Mesh", null);
        MeshRenderer mr = frame.AddComponent<MeshRenderer>();
        Material gold = GetGoldMaterial();
        mr.sharedMaterial = gold;
        mr.shadowCastingMode = ShadowCastingMode.Off;

        // Adornos: nudos en las esquinas y cartelas en los centros.
        float cs = fw * 1.25f;
        float zo = 0.075f * zScale;
        for (int sx = -1; sx <= 1; sx += 2)
        {
            for (int sy = -1; sy <= 1; sy += 2)
            {
                Vector3 cp = new Vector3(sx * (hw + fw * 0.5f), sy * (hh + fw * 0.5f), zo);
                CreatePrimitivePart("Corner_Knot", PrimitiveType.Sphere, parent, cp, Vector3.zero,
                    new Vector3(cs, cs, cs * 0.45f), gold);
                CreatePrimitivePart("Corner_Leaf", PrimitiveType.Cube, parent, cp + new Vector3(0f, 0f, 0.01f),
                    new Vector3(0f, 0f, 45f), new Vector3(cs * 0.72f, cs * 0.72f, cs * 0.3f), gold);
            }
        }

        CreatePrimitivePart("Cartouche_Top", PrimitiveType.Sphere, parent,
            new Vector3(0f, hh + fw * 0.5f, zo + 0.01f), Vector3.zero,
            new Vector3(fw * 2.4f, fw * 1.15f, fw * 0.6f), gold);
        CreatePrimitivePart("Cartouche_Bottom", PrimitiveType.Sphere, parent,
            new Vector3(0f, -hh - fw * 0.5f, zo), Vector3.zero,
            new Vector3(fw * 1.9f, fw * 0.95f, fw * 0.5f), gold);
        CreatePrimitivePart("Cartouche_Left", PrimitiveType.Sphere, parent,
            new Vector3(-hw - fw * 0.5f, 0f, zo), Vector3.zero,
            new Vector3(fw * 0.95f, fw * 1.7f, fw * 0.5f), gold);
        CreatePrimitivePart("Cartouche_Right", PrimitiveType.Sphere, parent,
            new Vector3(hw + fw * 0.5f, 0f, zo), Vector3.zero,
            new Vector3(fw * 0.95f, fw * 1.7f, fw * 0.5f), gold);
    }

    // Esquinas del anillo del marco: 0 = arriba-izquierda, 1 = arriba-derecha, 2 = abajo-derecha, 3 = abajo-izquierda.
    private static Vector3 FrameCorner(int i, float hw, float hh, float offset, float z)
    {
        float sx = (i == 0 || i == 3) ? -1f : 1f;
        float sy = (i < 2) ? 1f : -1f;
        return new Vector3(sx * (hw + offset), sy * (hh + offset), z);
    }

    private void CreateEye(Transform parent, string eyeName, Vector3 localPos,
                           float diameter, bool demonic)
    {
        GameObject eyeball = CreatePrimitivePart(eyeName, PrimitiveType.Sphere, parent,
            localPos, Vector3.zero, Vector3.one * diameter,
            demonic ? GetDemonEyeMaterial() : GetEyeMaterial());

        // Contenedor que sigue al jugador; contiene iris y pupila.
        GameObject pupil = new GameObject("Pupil");
        pupil.transform.SetParent(eyeball.transform, false);
        pupil.transform.localPosition = new Vector3(0f, 0f, 0.47f);

        CreatePrimitivePart("Iris", PrimitiveType.Sphere, pupil.transform,
            Vector3.zero, Vector3.zero,
            demonic ? new Vector3(0.62f, 0.62f, 0.08f) : new Vector3(0.56f, 0.56f, 0.08f),
            demonic ? GetDemonEyeMaterial() : GetIrisMaterial());
        CreatePrimitivePart("PupilCore", PrimitiveType.Sphere, pupil.transform,
            new Vector3(0f, 0f, 0.025f), Vector3.zero,
            demonic ? new Vector3(0.14f, 0.5f, 0.08f) : new Vector3(0.26f, 0.26f, 0.08f),
            demonic ? GetDemonPupilMaterial() : GetPupilMaterial());

        trackingPupils.Add(pupil.transform);
    }

    // ------------------------------------------------------------------ mesas

    private void CreateConsoleTable(Transform root, PathSample p, int side, int index)
    {
        Vector3 inward = -p.right * side;
        Vector3 pos = p.position + p.right * (side * p.width * 0.5f) + inward * 0.2f;

        GameObject table = new GameObject("ConsoleTable_" + index);
        table.transform.SetParent(root, true);
        table.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(inward, Vector3.up));
        Transform tr = table.transform;
        Material wood = GetWoodMaterial();

        CreatePrimitivePart("Top", PrimitiveType.Cube, tr, new Vector3(0f, 0.78f, 0f), Vector3.zero,
            new Vector3(0.9f, 0.05f, 0.38f), wood);
        CreatePrimitivePart("Apron", PrimitiveType.Cube, tr, new Vector3(0f, 0.72f, 0f), Vector3.zero,
            new Vector3(0.82f, 0.09f, 0.32f), wood);
        CreatePrimitivePart("Shelf", PrimitiveType.Cube, tr, new Vector3(0f, 0.18f, 0f), Vector3.zero,
            new Vector3(0.8f, 0.03f, 0.3f), wood);
        for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                CreatePrimitivePart("Leg", PrimitiveType.Cube, tr,
                    new Vector3(sx * 0.4f, 0.38f, sz * 0.15f), Vector3.zero,
                    new Vector3(0.05f, 0.76f, 0.05f), wood);

        // Urna de bronce
        Vector2[] urn =
        {
            new Vector2(0.06f, 0.40f), new Vector2(0.075f, 0.38f), new Vector2(0.05f, 0.35f),
            new Vector2(0.045f, 0.32f), new Vector2(0.10f, 0.24f), new Vector2(0.115f, 0.16f),
            new Vector2(0.09f, 0.07f), new Vector2(0.06f, 0.04f), new Vector2(0.07f, 0.0f),
            new Vector2(0.0f, 0.0f)
        };
        CreateLathe("Urn", tr, new Vector3(0.05f, 0.805f, 0f), urn, 20, GetBronzeMaterial());

        BoxCollider box = table.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 0.4f, 0f);
        box.size = new Vector3(0.9f, 0.8f, 0.38f);
    }

    // ------------------------------------------------------------------ sangre y decoracion

    private static string WrapMessage(string message)
    {
        if (message.Length <= 14 || message.Contains("\n")) return message;
        int mid = message.Length / 2;
        int best = -1;
        for (int i = 0; i < message.Length; i++)
        {
            if (message[i] != ' ') continue;
            if (best < 0 || Mathf.Abs(i - mid) < Mathf.Abs(best - mid)) best = i;
        }
        if (best < 0) return message;
        return message.Substring(0, best) + "\n" + message.Substring(best + 1);
    }

    private void CreateBloodMessage(Transform root, PathSample p, int side, int index)
    {
        string message = WrapMessage(bloodMessages[index % bloodMessages.Length]);
        string[] lines = message.Split('\n');
        int maxChars = 0;
        for (int i = 0; i < lines.Length; i++) maxChars = Mathf.Max(maxChars, lines[i].Length);

        Vector3 inward = -p.right * side;
        float height = bloodMessageHeight + R(-0.2f, 0.2f);
        Vector3 position = p.position
            + p.right * (side * p.width * 0.5f)
            + inward * 0.02f
            + Vector3.up * height;

        // TextMesh se lee desde su lado -Z: el +Z debe apuntar hacia la pared.
        Quaternion rotation = Quaternion.LookRotation(-inward, Vector3.up);

        GameObject textObject = new GameObject("BloodMessage_" + index);
        textObject.transform.SetParent(root, true);
        textObject.transform.SetPositionAndRotation(position, rotation);

        const int fontSize = 64;
        TextMesh textMesh = textObject.AddComponent<TextMesh>();
        textMesh.text = "";
        textMesh.anchor = TextAnchor.MiddleCenter;
        textMesh.alignment = TextAlignment.Center;
        textMesh.fontSize = fontSize;
        textMesh.characterSize = bloodTextSize / (fontSize * 0.1f);
        textMesh.color = bloodColor;
        textMesh.richText = false;

        MeshRenderer renderer = textObject.GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            Font bFont = GetBloodFont();
            if (bFont != null) textMesh.font = bFont;
            Material fontMaterial = bFont != null ? bFont.material : renderer.sharedMaterial;
            Texture fontAtlas = fontMaterial != null ? fontMaterial.mainTexture : null;
            // usa el material de la fuente
            if (fontMaterial != null) renderer.sharedMaterial = fontMaterial;
            if (renderer.sharedMaterial != null) SetCullOff(renderer.sharedMaterial);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        // El mensaje empieza invisible y se escribe cuando el jugador pasa cerca.
        bloodTextReveals.Add(new BloodTextReveal
        {
            textMesh = textMesh,
            fullText = message,
            started = false,
            startedAt = 0f
        });

        // Escrito a mano: ligeramente torcido.
        textObject.transform.Rotate(0f, 0f, R(-5f, 5f), Space.Self);

        // Goteo bajo las letras.
        float textWidth = maxChars * bloodTextSize * 0.55f;
        float textHeight = lines.Length * bloodTextSize * 0.9f;
        int drips = rng.Next(3, 6);
        Material bloodSolid = GetBloodSolidMaterial();

        for (int k = 0; k < drips; k++)
        {
            float lateral = R(-0.45f, 0.45f) * textWidth;
            float length = R(0.12f, 0.65f);
            float dripWidth = R(0.012f, 0.026f);
            Vector3 top = position + p.right * lateral - Vector3.up * (textHeight * 0.5f);

            GameObject drip = CreatePrimitivePart("BloodDrip", PrimitiveType.Quad, root,
                Vector3.zero, Vector3.zero, new Vector3(dripWidth, length, 1f), bloodSolid);
            drip.transform.SetPositionAndRotation(
                top + Vector3.down * (length * 0.5f) + inward * 0.002f, rotation);

            GameObject blob = CreatePrimitivePart("BloodDripBlob", PrimitiveType.Sphere, root,
                Vector3.zero, Vector3.zero,
                new Vector3(dripWidth * 1.8f, dripWidth * 2.4f, 0.02f), bloodSolid);
            blob.transform.SetPositionAndRotation(
                top + Vector3.down * length + inward * 0.002f, rotation);
        }
    }

    private void CreateHandPrint(Transform root, PathSample p, int side, int index)
    {
        Vector3 inward = -p.right * side;
        float size = R(0.22f, 0.3f);
        Vector3 pos = p.position
            + p.right * (side * p.width * 0.5f)
            + inward * 0.012f
            + Vector3.up * R(1.0f, 1.9f);
        Quaternion rot = Quaternion.LookRotation(-inward, Vector3.up)
                         * Quaternion.Euler(0f, 0f, R(-25f, 25f));

        GameObject quad = CreatePrimitivePart("BloodHand_" + index, PrimitiveType.Quad, root,
            Vector3.zero, Vector3.zero, new Vector3(size, size * 1.25f, 1f),
            GetHandMaterial(side < 0 ? 0 : 1));
        quad.transform.SetPositionAndRotation(pos, rot);
    }

    // Salpicadura grande en la pared con regueros que chorrean hacia abajo.
    private void CreateWallSplatter(Transform root, PathSample p, int side, int index)
    {
        Vector3 inward = -p.right * side;
        float size = R(0.5f, 1.2f);
        float height = R(0.9f, 2.7f);
        Vector3 pos = p.position
            + p.right * (side * p.width * 0.5f)
            + inward * 0.008f
            + p.forward * R(-0.5f, 0.5f)
            + Vector3.up * height;
        Quaternion rot = Quaternion.LookRotation(-inward, Vector3.up)
                         * Quaternion.Euler(0f, 0f, R(0f, 360f));

        GameObject quad = CreatePrimitivePart("WallSplatter_" + index, PrimitiveType.Quad, root,
            Vector3.zero, Vector3.zero, new Vector3(size, size, 1f), GetSplatMaterial(index % 3));
        quad.transform.SetPositionAndRotation(pos, rot);

        int streaks = rng.Next(1, 4);
        Material bloodSolid = GetBloodSolidMaterial();
        Quaternion flat = Quaternion.LookRotation(-inward, Vector3.up);
        for (int k = 0; k < streaks; k++)
        {
            float len = R(0.25f, Mathf.Min(1.2f, height - 0.2f));
            float sw = R(0.012f, 0.03f);
            Vector3 top = pos + p.right * R(-0.25f, 0.25f) * size + Vector3.down * (size * 0.18f);
            GameObject streak = CreatePrimitivePart("WallStreak", PrimitiveType.Quad, root,
                Vector3.zero, Vector3.zero, new Vector3(sw, len, 1f), bloodSolid);
            streak.transform.SetPositionAndRotation(
                top + Vector3.down * (len * 0.5f) + inward * 0.001f, flat);
        }
    }

    private void CreateFloorStain(Transform root, PathSample p, int index)
    {
        float lateral = R(-0.3f, 0.3f) * p.width;
        float size = R(0.7f, 1.8f);
        Vector3 pos = p.position + p.right * lateral
            + Vector3.up * (0.010f + (index % 10) * 0.0004f);
        Quaternion rot = Quaternion.Euler(0f, R(0f, 360f), 0f) * Quaternion.Euler(90f, 0f, 0f);

        GameObject quad = CreatePrimitivePart("BloodStain_" + index, PrimitiveType.Quad, root,
            Vector3.zero, Vector3.zero, new Vector3(size, size, 1f),
            GetSplatMaterial(index % 3));
        quad.transform.SetPositionAndRotation(pos, rot);
    }

    private void CreatePaper(Transform root, PathSample p, int index)
    {
        float lateral = R(-0.45f, 0.45f) * p.width;
        float sz = R(0.18f, 0.3f);
        Vector3 pos = p.position + p.right * lateral + p.forward * R(-1.2f, 1.2f)
            + Vector3.up * (0.016f + (index % 8) * 0.0006f);
        Quaternion rot = Quaternion.Euler(0f, R(0f, 360f), 0f)
                         * Quaternion.Euler(90f + R(-4f, 4f), 0f, R(-4f, 4f));

        GameObject quad = CreatePrimitivePart("Paper_" + index, PrimitiveType.Quad, root,
            Vector3.zero, Vector3.zero, new Vector3(sz, sz * 1.35f, 1f), GetPaperMaterial());
        quad.transform.SetPositionAndRotation(pos, rot);
    }

    private void CreateCobweb(Transform root, PathSample p, int side, int index)
    {
        Vector3 inward = -p.right * side;
        float size = R(0.9f, 1.5f);
        Vector3 pos = p.position
            + p.right * (side * p.width * 0.5f)
            + inward * 0.01f
            + Vector3.up * (wallHeight - size * 0.5f);
        Quaternion rot = Quaternion.LookRotation(-inward, Vector3.up);

        GameObject quad = CreatePrimitivePart("Cobweb_" + index, PrimitiveType.Quad, root,
            Vector3.zero, Vector3.zero, new Vector3(size, size, 1f), GetWebMaterial());
        quad.transform.SetPositionAndRotation(pos, rot);
    }

    // Luz de relleno fija y suave. Evita que zonas enteras queden negras cuando URP
    // limita el numero de luces adicionales que puede evaluar sobre una malla continua.
    // Estas luces no parpadean ni participan en los apagones de terror.
    private void CreateContinuousFillLights(Transform root, List<PathSample> samples)
    {
        if (!createRealLights || samples == null || samples.Count < 2) return;

        float totalLength = samples[samples.Count - 1].distance;
        const float spacing = 5.5f;
        int fillIndex = 0;
        for (float distance = 1.5f; distance < totalLength; distance += spacing, fillIndex++)
        {
            PathSample sample = SampleAtDistance(samples, distance);
            GameObject holder = new GameObject("Corridor_Fill_Light");
            holder.transform.SetParent(root, true);
            holder.transform.position = sample.position + Vector3.up * 2.15f;

            Light fill = holder.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.color = new Color(1f, 0.72f, 0.48f);
            fill.intensity = 0.16f * fillLightLevel;
            fill.range = 4.0f * lightRangeScale;
            fill.shadows = LightShadows.None;
            fill.renderMode = LightRenderMode.Auto;
            fill.enabled = true;

            // El relleno tambien parpadea, pero permanece muy tenue.
            HorrorLight flicker = RegisterHorrorLight(fill);
            if (flicker != null) flicker.steady = false;
        }
    }

    // ------------------------------------------------------------------ update

    private void Awake()
    {
        if (Application.isPlaying && buildOnPlay && start != null && end != null)
            Build();
    }

    private void Start()
    {
        flickerSeed = Random.Range(0f, 1000f);
        if (!Application.isPlaying) return;

        // Si no se regenera al jugar, recupera al menos luces y ojos del pasillo guardado.
        if (!buildOnPlay && horrorLights.Count == 0)
        {
            Transform root = transform.Find(RootName);
            if (root != null)
            {
                foreach (Light l in root.GetComponentsInChildren<Light>(true))
                    RegisterHorrorLight(l);
                foreach (Transform tr in root.GetComponentsInChildren<Transform>(true))
                    if (tr.name == "Pupil") trackingPupils.Add(tr);
            }
        }
    }

    private void ApplyAtmosphere()
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = fogColor;
        RenderSettings.fogDensity = fogDensity;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = ambientColor;
        RenderSettings.reflectionIntensity = 0.15f;
    }

    private void Update()
    {
        if (!Application.isPlaying || !enableHorrorEffects) return;

        float time = Time.time;

        // Luces: parpadeo + apagones
        for (int i = horrorLights.Count - 1; i >= 0; i--)
        {
            HorrorLight h = horrorLights[i];
            if (h == null || (h.light == null && h.emissive == null))
            {
                horrorLights.RemoveAt(i);
                continue;
            }

            float flicker = 1f;
            if (!h.steady)
            {
                // Perlin se concentra cerca de 0.5: se reescala para aprovechar todo el rango y que el parpadeo se note.
                float slow = Mathf.Clamp01((Mathf.PerlinNoise(flickerSeed + h.seed, time * lightFlickerSpeed) - 0.25f) * 2f);
                float fast = Mathf.Clamp01((Mathf.PerlinNoise(h.seed + 91.7f, time * lightFlickerSpeed * 6f) - 0.25f) * 2f);
                flicker = Mathf.Lerp(1f - lightFlickerDepth, 1f, slow)
                        * Mathf.Lerp(1f - lightFlickerDepth * 0.5f, 1f, fast);

                if (time >= h.blackoutUntil && lightOutageChance > 0f &&
                    Random.value < lightOutageChance * Time.deltaTime)
                    h.blackoutUntil = time + lightOutageDuration * Random.Range(0.5f, 3f);

                if (time >= h.burstUntil && lightBurstChance > 0f &&
                    Random.value < lightBurstChance * Time.deltaTime)
                    h.burstUntil = time + Random.Range(0.25f, 0.9f);

                if (time < h.burstUntil)
                    flicker *= Mathf.PerlinNoise(h.seed + 5.3f, time * 38f) > 0.5f ? 1f : 0.04f;
            }

            float factor = time < h.blackoutUntil ? 0f : flicker;
            if (h.dead) factor = Mathf.PerlinNoise(h.seed + 3.1f, time * 2.5f) > 0.9f ? 0.5f : 0f;
            if (h.light != null)
                h.light.intensity = h.baseIntensity * factor;

            if (h.emissive != null)
                h.emissive.SetColor("_EmissionColor", h.emissiveBase * factor);
        }

        Transform playerCamera = GetPlayerCamera();

        // Los mensajes se dibujan progresivamente cuando el jugador pasa junto a ellos.
        if (playerCamera != null)
        {
            for (int i = bloodTextReveals.Count - 1; i >= 0; i--)
            {
                BloodTextReveal revealText = bloodTextReveals[i];
                if (revealText == null || revealText.textMesh == null)
                {
                    bloodTextReveals.RemoveAt(i);
                    continue;
                }

                Vector3 toMessage = revealText.textMesh.transform.position - playerCamera.position;
                float messageDistance = toMessage.magnitude;
                float messageLookDot = messageDistance > 0.001f
                    ? Vector3.Dot(playerCamera.forward, toMessage / messageDistance)
                    : 1f;

                // Solo comienza a escribirse cuando el jugador se acerca Y mira directamente
                // hacia el mensaje. La escritura queda visible mientras se completa.
                if (!revealText.started && messageDistance <= textTriggerDistance && messageLookDot >= textTriggerLookDot)
                {
                    revealText.started = true;
                    revealText.startedAt = time;
                }

                if (revealText.started)
                {
                    int visible = Mathf.Clamp(
                        Mathf.FloorToInt((time - revealText.startedAt) * textRevealCharsPerSecond),
                        0, revealText.fullText.Length);
                    revealText.textMesh.text = revealText.fullText.Substring(0, visible);
                    if (visible >= revealText.fullText.Length)
                        bloodTextReveals.RemoveAt(i);
                }
            }
        }

        // Los cuadros cambian cuando el jugador ya paso y vuelve a mirarlos.
        if (playerCamera != null)
        {
            Vector3 playerPosition = playerCamera.position;
            Vector3 cameraForward = playerCamera.forward;

            for (int i = 0; i < portraitReveals.Count; i++)
            {
                PortraitReveal portrait = portraitReveals[i];
                if (portrait == null || portrait.revealed ||
                    portrait.original == null || portrait.reveal == null)
                    continue;

                Vector3 fromPortraitToPlayer = playerPosition - portrait.original.position;
                float distance = fromPortraitToPlayer.magnitude;
                if (distance > portraitRevealRange || distance < 0.01f)
                    continue;

                float along = Vector3.Dot(fromPortraitToPlayer, portrait.pathForward);
                if (!portrait.hasBeenPassed && along > 0.8f)
                {
                    portrait.hasBeenPassed = true;
                    portrait.passedAt = time;
                }

                if (!portrait.hasBeenPassed ||
                    time - portrait.passedAt < portraitRevealDelay)
                    continue;

                Vector3 directionToPortrait =
                    (portrait.original.position - playerPosition).normalized;
                float lookDot = Vector3.Dot(cameraForward, directionToPortrait);

                if (lookDot >= portraitRevealLookThreshold)
                {
                    portrait.reveal.SetPositionAndRotation(
                        portrait.original.position, portrait.original.rotation);
                    portrait.original.gameObject.SetActive(false);
                    portrait.reveal.gameObject.SetActive(true);
                    portrait.revealed = true;
                    OnPortraitRevealed(portrait.reveal.position);
                }
            }
        }

        // Balanceo suave de los cuadros
        for (int i = movingPortraits.Count - 1; i >= 0; i--)
        {
            Transform portrait = movingPortraits[i];
            if (portrait == null || !portrait.gameObject.activeSelf) continue;

            float sway = Mathf.Sin(time * portraitSwaySpeed + i * 1.73f) * portraitSwayAngle;
            portrait.rotation = portraitBaseRotations[i] * Quaternion.Euler(0f, 0f, sway);
        }

        // Pupilas siguiendo al jugador
        if (playerCamera != null)
        {
            float rangeSqr = portraitLookAtRange > 0f
                ? portraitLookAtRange * portraitLookAtRange
                : float.MaxValue;

            for (int i = trackingPupils.Count - 1; i >= 0; i--)
            {
                Transform pupil = trackingPupils[i];
                if (pupil == null)
                {
                    trackingPupils.RemoveAt(i);
                    continue;
                }

                Transform eye = pupil.parent;
                if (eye == null) continue;

                Vector3 toPlayer = playerCamera.position - eye.position;
                Vector3 targetLocalPosition = Vector3.zero;
                Quaternion targetLocalRotation = Quaternion.identity;

                if (toPlayer.sqrMagnitude <= rangeSqr)
                {
                    Vector3 dir = eye.InverseTransformDirection(toPlayer).normalized;
                    dir.z = Mathf.Max(0.35f, dir.z);
                    dir.Normalize();

                    targetLocalPosition = dir * 0.47f;
                    targetLocalRotation = Quaternion.LookRotation(dir, Vector3.up);
                }

                pupil.localPosition = Vector3.Lerp(
                    pupil.localPosition, targetLocalPosition, Time.deltaTime * 10f);
                pupil.localRotation = Quaternion.Slerp(
                    pupil.localRotation, targetLocalRotation, Time.deltaTime * 10f);
            }
        }
    }

    private Transform cachedPlayerCamera;
    private Transform GetPlayerCamera()
    {
        if (horrorPlayerCamera != null) return horrorPlayerCamera;
        if (Camera.main != null) return Camera.main.transform;
        if (cachedPlayerCamera != null && cachedPlayerCamera.gameObject.activeInHierarchy) return cachedPlayerCamera;
        foreach (Camera c in Camera.allCameras)
            if (c != null && c.enabled && c.cameraType == CameraType.Game)
            { cachedPlayerCamera = c.transform; return cachedPlayerCamera; }
        return null;
    }

    private void OnPortraitRevealed(Vector3 position)
    {
        if (blackoutOnReveal)
        {
            for (int i = 0; i < horrorLights.Count; i++)
            {
                HorrorLight h = horrorLights[i];
                if (h == null || h.anchor == null) continue;
                if (Vector3.Distance(h.anchor.position, position) < 12f)
                    h.blackoutUntil = Time.time + Random.Range(0.35f, 0.9f);
            }
        }

        if (revealSound != null)
            AudioSource.PlayClipAtPoint(revealSound, position, revealSoundVolume);
    }

    // ------------------------------------------------------------------ materiales URP

    private Shader GetLitShader()
    {
        if (litShader != null) return litShader;
        litShader = Shader.Find("Universal Render Pipeline/Lit");
        if (litShader == null) litShader = Shader.Find("Standard");
        if (litShader == null) litShader = Shader.Find("Sprites/Default");
        return litShader;
    }

    private static void SetURPMaterialColor(Material material, Color color)
    {
        if (material == null) return;
        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color"))
            material.SetColor("_Color", color);
    }

    private static void SetTiling(Material m, Vector2 tiling)
    {
        if (m.HasProperty("_BaseMap")) m.SetTextureScale("_BaseMap", tiling);
        if (m.HasProperty("_MainTex")) m.SetTextureScale("_MainTex", tiling);
    }

    private static void SetNormalMap(Material m, Texture2D normal, float scale)
    {
        if (m == null || normal == null) return;
        if (!m.HasProperty("_BumpMap")) return;
        m.SetTexture("_BumpMap", normal);
        if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", scale);
        m.EnableKeyword("_NORMALMAP");
    }

    // La emision plana aplanaba las paredes (pintaba un color uniforme encima de la textura).
    // Con esto la emision lleva el dibujo de la textura: el damasco, el moho y las grietas se ven
    // aunque haya poca luz, y las paredes nunca quedan en negro puro.
    private static void EmissionFromBase(Material m)
    {
        if (m == null || !m.HasProperty("_EmissionMap") || !m.HasProperty("_BaseMap")) return;
        Texture baseTex = m.GetTexture("_BaseMap");
        if (baseTex != null) m.SetTexture("_EmissionMap", baseTex);
    }

    private static void SetCullOff(Material m)
    {
        if (m != null && m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
    }

    private Material MakeLit(string matName, Color color, Texture2D tex,
                             float smoothness, Color emission)
    {
        Material m = new Material(GetLitShader());
        m.name = matName;
        SetURPMaterialColor(m, color);

        if (tex != null)
        {
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
        }

        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);

        if (emission.maxColorComponent > 0.001f)
        {
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", emission);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        return m;
    }

    private Color Dim(Color c)
    {
        float b = surfaceBrightness;
        return new Color(c.r * b, c.g * b, c.b * b, 1f);
    }

    private static void SetTransparent(Material m)
    {
        if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
        if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
        if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if (m.HasProperty("_SrcBlendAlpha")) m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
        if (m.HasProperty("_DstBlendAlpha")) m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
        if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.DisableKeyword("_ALPHATEST_ON");
        m.SetShaderPassEnabled("ShadowCaster", false);
    }

    private Material MakeTransparentLit(string matName, Texture2D tex, float smoothness)
    {
        Material m = MakeLit(matName, Color.white, tex, smoothness, Color.black);
        SetTransparent(m);
        return m;
    }

    private void ResetMaterialCaches()
    {
        eyeMaterial = irisMaterial = pupilMaterial = demonEyeMaterial = demonPupilMaterial = socketMaterial = null;
        darkMetalMaterial = webMaterial = woodMaterial = bronzeMaterial = null;
        goldMat = brassMat = dustMat = paperMat = peelMat = null;
        generatedBloodTextMaterial = bloodSolidMaterial = null;
        handMaterials = new Material[2];
        splatMaterials = new Material[3];
        portraitMaterials = new Material[3];
        revealMaterials = new Material[3];
        customCanvasMats.Clear();
    }

    private void PrepareMaterials()
    {
        ResetMaterialCaches();

        Color railColor = new Color(wainscotingColor.r * 0.7f, wainscotingColor.g * 0.7f, wainscotingColor.b * 0.7f, 1f);

        if (useProceduralMaterials)
        {
            int size = Mathf.ClosestPowerOfTwo(Mathf.Clamp(proceduralTextureSize, 64, 1024));
            int seed = randomSeed != 0 ? randomSeed : 7;
            Texture2D normal;

            activeGround = MakeLit("Floor_Horror", Dim(Color.white),
                MakeFloorTexture(size, floorColor, seed, out normal), 0.22f, Color.black);
            SetNormalMap(activeGround, normal, 1f);

            // El damasco ocupa un azulejo de 1 m x 1 m.
            activeWall = MakeLit("Wall_Horror", Dim(Color.white),
                MakeWallTexture(size, wallColor, seed + 1, out normal), 0.08f,
                new Color(0.13f, 0.095f, 0.060f) * surfaceGlowLevel);
            SetNormalMap(activeWall, normal, 1f);
            EmissionFromBase(activeWall);

            activeRoof = MakeLit("Roof_Horror", Dim(Color.white),
                MakeRoofTexture(size, roofColor, seed + 2), 0.05f,
                new Color(0.055f, 0.043f, 0.030f) * surfaceGlowLevel);
            SetTiling(activeRoof, new Vector2(0.5f, 0.5f));
            EmissionFromBase(activeRoof);

            activeBaseboard = MakeLit("Baseboard_Horror",
                Dim(new Color(0.085f, 0.045f, 0.025f)), null, 0.3f, Color.black);

            wainscotMat = MakeLit("Wainscot_Horror", Dim(Color.white),
                MakeWainscotTexture(size, wainscotingColor, seed + 3, out normal), 0.32f,
                new Color(0.035f, 0.020f, 0.010f) * surfaceGlowLevel);
            SetNormalMap(wainscotMat, normal, 1f);
            EmissionFromBase(wainscotMat);

            railMat = MakeLit("WainscotRail_Horror", Dim(railColor), null, 0.35f, Color.black);
            corniceMat = MakeLit("Cornice_Horror", Dim(new Color(0.24f, 0.19f, 0.14f)), null, 0.08f, Color.black);
            carpetMat = MakeLit("Carpet_Horror", Dim(Color.white), MakeCarpetTexture(seed + 5), 0.04f, Color.black);
        }
        else
        {
            activeGround = groundMaterial;
            activeWall = wallMaterial;
            activeRoof = roofMaterial;
            activeBaseboard = baseboardMaterial;
            wainscotMat = MakeLit("Wainscot_Simple", wainscotingColor, null, 0.3f, Color.black);
            railMat = MakeLit("WainscotRail_Simple", railColor, null, 0.35f, Color.black);
            corniceMat = MakeLit("Cornice_Simple", new Color(0.24f, 0.19f, 0.14f), null, 0.08f, Color.black);
            carpetMat = MakeLit("Carpet_Simple", carpetColor, null, 0.04f, Color.black);
        }
    }

    private Material GetGoldMaterial()
    {
        if (goldMat == null)
        {
            goldMat = MakeLit("Frame_Gold", Color.white, MakeGoldTexture(3), 0.45f, Color.black);
            if (goldMat.HasProperty("_Metallic")) goldMat.SetFloat("_Metallic", 0.3f);
        }
        return goldMat;
    }

    private Material GetBrassMaterial()
    {
        if (brassMat == null)
        {
            brassMat = MakeLit("Brass_Aged", new Color(0.36f, 0.24f, 0.09f), null, 0.5f, Color.black);
            if (brassMat.HasProperty("_Metallic")) brassMat.SetFloat("_Metallic", 0.5f);
            SetCullOff(brassMat);
        }
        return brassMat;
    }

    private Material GetBronzeMaterial()
    {
        if (bronzeMaterial == null)
        {
            bronzeMaterial = MakeLit("Bronze_Dark", new Color(0.14f, 0.09f, 0.045f), null, 0.4f, Color.black);
            if (bronzeMaterial.HasProperty("_Metallic")) bronzeMaterial.SetFloat("_Metallic", 0.4f);
        }
        return bronzeMaterial;
    }

    private Material GetWoodMaterial()
    {
        if (woodMaterial == null)
            woodMaterial = MakeLit("Old_Walnut", new Color(0.12f, 0.065f, 0.035f), null, 0.3f, Color.black);
        return woodMaterial;
    }

    private Material GetDarkMetalMaterial()
    {
        if (darkMetalMaterial == null)
            darkMetalMaterial = MakeLit("Metal_Dark", new Color(0.05f, 0.045f, 0.04f), null, 0.45f, Color.black);
        return darkMetalMaterial;
    }

    private Material GetSocketMaterial()
    {
        if (socketMaterial == null)
        {
            socketMaterial = MakeLit("Eye_Socket", new Color(0.02f, 0.012f, 0.01f), null, 0.05f, Color.black);
            SetCullOff(socketMaterial);
        }
        return socketMaterial;
    }

    private Material GetEyeMaterial()
    {
        if (eyeMaterial == null)
            eyeMaterial = MakeLit("Eye_White", eyeColor, null, 0.22f, eyeColor * 0.08f);
        return eyeMaterial;
    }

    private Material GetIrisMaterial()
    {
        if (irisMaterial == null)
            irisMaterial = MakeLit("Eye_Iris", irisColor, null, 0.35f, Color.black);
        return irisMaterial;
    }

    private Material GetPupilMaterial()
    {
        if (pupilMaterial == null)
            pupilMaterial = MakeLit("Eye_Pupil", pupilColor, null, 0.08f, Color.black);
        return pupilMaterial;
    }

    private Material GetDemonEyeMaterial()
    {
        if (demonEyeMaterial == null)
            demonEyeMaterial = MakeLit("Eye_Demon", revealEyeColor, null, 0.3f, revealEyeColor * 2.2f);
        return demonEyeMaterial;
    }

    private Material GetDemonPupilMaterial()
    {
        if (demonPupilMaterial == null)
            demonPupilMaterial = MakeLit("Eye_DemonPupil", Color.black, null, 0.05f, Color.black);
        return demonPupilMaterial;
    }

    private Material GetBloodSolidMaterial()
    {
        if (bloodSolidMaterial == null)
            bloodSolidMaterial = MakeLit("Blood_Solid", bloodColor, null, 0.85f, Color.black);
        return bloodSolidMaterial;
    }

    private Material GetPortraitMaterial(int variant, bool reveal)
    {
        Material[] cache = reveal ? revealMaterials : portraitMaterials;
        if (cache[variant] == null)
            cache[variant] = MakeLit(reveal ? "PortraitReveal" : "Portrait", new Color(0.76f, 0.76f, 0.76f, 1f),
                MakePortraitTexture(variant, reveal), 0.2f, Color.black);
        return cache[variant];
    }

    private Material GetCustomCanvasMaterial(Texture2D tex)
    {
        Material m;
        if (!customCanvasMats.TryGetValue(tex, out m))
        {
            m = MakeLit("Portrait_Custom", new Color(0.76f, 0.76f, 0.76f, 1f), tex, 0.2f, Color.black);
            customCanvasMats[tex] = m;
        }
        return m;
    }

    private Material GetHandMaterial(int variant)
    {
        if (handMaterials[variant] == null)
            handMaterials[variant] = MakeTransparentLit("BloodHand",
                MakeHandTexture(variant == 1, 11 + variant), 0.6f);
        return handMaterials[variant];
    }

    private Material GetSplatMaterial(int variant)
    {
        if (splatMaterials[variant] == null)
            splatMaterials[variant] = MakeTransparentLit("BloodSplat",
                MakeSplatTexture(31 + variant * 17), 0.7f);
        return splatMaterials[variant];
    }

    private Material GetWebMaterial()
    {
        if (webMaterial == null)
            webMaterial = MakeTransparentLit("Cobweb", MakeWebTexture(5), 0.1f);
        return webMaterial;
    }

    private Material GetPaperMaterial()
    {
        if (paperMat == null)
        {
            paperMat = MakeLit("Paper_Old", Color.white, MakePaperTexture(17), 0.1f, Color.black);
            SetCullOff(paperMat);
        }
        return paperMat;
    }

    private Material GetDustMaterial()
    {
        if (dustMat != null) return dustMat;

        Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        bool urp = sh != null;
        if (sh == null) sh = Shader.Find("Sprites/Default");
        if (sh == null) return null;

        dustMat = new Material(sh);
        dustMat.name = "Dust";
        Texture2D dot = MakeDustTexture();
        if (dustMat.HasProperty("_BaseMap")) dustMat.SetTexture("_BaseMap", dot);
        if (dustMat.HasProperty("_MainTex")) dustMat.SetTexture("_MainTex", dot);
        if (urp) SetTransparent(dustMat);
        return dustMat;
    }

    private Font cachedBloodFont;
    private Font GetBloodFont()
    {
        if (bloodFont != null) return bloodFont;
        if (cachedBloodFont != null) return cachedBloodFont;
#if UNITY_2022_2_OR_NEWER
        cachedBloodFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
        cachedBloodFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
        return cachedBloodFont;
    }

    private Material GetBloodTextMaterial(Texture fontAtlas)
    {
        if (generatedBloodTextMaterial != null) return generatedBloodTextMaterial;

        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) return null;

        generatedBloodTextMaterial = new Material(shader);
        generatedBloodTextMaterial.name = "Blood_Text";
        if (fontAtlas != null)
        {
            if (generatedBloodTextMaterial.HasProperty("_BaseMap"))
                generatedBloodTextMaterial.SetTexture("_BaseMap", fontAtlas);
            else if (generatedBloodTextMaterial.HasProperty("_MainTex"))
                generatedBloodTextMaterial.SetTexture("_MainTex", fontAtlas);
        }
        SetURPMaterialColor(generatedBloodTextMaterial, bloodColor);
        SetTransparent(generatedBloodTextMaterial);
        return generatedBloodTextMaterial;
    }

    private static GameObject CreatePrimitivePart(
        string partName, PrimitiveType type, Transform parent,
        Vector3 localPosition, Vector3 localEuler, Vector3 localScale, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = partName;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localEulerAngles = localEuler;
        part.transform.localScale = localScale;

        Collider col = part.GetComponent<Collider>();
        if (col != null)
        {
            if (Application.isPlaying) Destroy(col);
            else DestroyImmediate(col);
        }

        Renderer r = part.GetComponent<Renderer>();
        if (r != null)
        {
            if (material != null) r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }
        return part;
    }

    // ------------------------------------------------------------------ texturas procedurales

    private static float Hash2(int x, int y, int seed)
    {
        unchecked
        {
            int h = x * 374761393 + y * 668265263 + seed * 1442695041;
            h = (h ^ (h >> 13)) * 1274126177;
            h ^= h >> 16;
            return (h & 0x7fffffff) / (float)0x7fffffff;
        }
    }

    private static int Wrap(int v, int period)
    {
        int r = v % period;
        return r < 0 ? r + period : r;
    }

    // Ruido de valor periodico: las texturas que lo usan se repiten sin costuras.
    private static float PNoise(float x, float y, int periodX, int periodY, int seed)
    {
        int x0 = Mathf.FloorToInt(x);
        int y0 = Mathf.FloorToInt(y);
        float fx = x - x0;
        float fy = y - y0;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);

        int xa = Wrap(x0, periodX), xb = Wrap(x0 + 1, periodX);
        int ya = Wrap(y0, periodY), yb = Wrap(y0 + 1, periodY);

        float a = Hash2(xa, ya, seed);
        float b = Hash2(xb, ya, seed);
        float c = Hash2(xa, yb, seed);
        float d = Hash2(xb, yb, seed);
        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
    }

    private static float Fbm(float u, float v, int baseFreq, int octaves, int seed)
    {
        float sum = 0f, amp = 0.5f, norm = 0f;
        int f = baseFreq;
        for (int o = 0; o < octaves; o++)
        {
            sum += PNoise(u * f, v * f, f, f, seed + o * 13) * amp;
            norm += amp;
            amp *= 0.5f;
            f *= 2;
        }
        return sum / norm;
    }

    private static float Ell(float x, float y, float cx, float cy, float rx, float ry)
    {
        float dx = (x - cx) / rx;
        float dy = (y - cy) / ry;
        return dx * dx + dy * dy;
    }

    private static float EllRot(float x, float y, float cx, float cy,
                                float rx, float ry, float deg)
    {
        float a = deg * Mathf.Deg2Rad;
        float c = Mathf.Cos(a), s = Mathf.Sin(a);
        float dx = x - cx, dy = y - cy;
        float px = dx * c + dy * s;
        float py = -dx * s + dy * c;
        return (px / rx) * (px / rx) + (py / ry) * (py / ry);
    }

    // Mascara suave a partir del valor de Ell (borde antialiasado).
    private static float Soft(float ellValue, float k)
    {
        return Mathf.Clamp01((1f - ellValue) * k);
    }

    private static Texture2D NewTexture(int w, int h, string texName, TextureWrapMode wrap, bool linear = false)
    {
        Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, true, linear);
        t.name = texName;
        t.wrapMode = wrap;
        t.filterMode = FilterMode.Bilinear;
        t.anisoLevel = 4;
        return t;
    }

    // Solo se activa al generar prefabs desde el editor (las texturas deben poder guardarse como asset).
    private static bool keepTexturesReadable = false;

    private static void FinishTexture(Texture2D t, Color[] px)
    {
        t.SetPixels(px);
        t.Apply(true, !keepTexturesReadable);
    }

    // Convierte un mapa de alturas (0..1) en un mapa de normales repetible.
    private static Texture2D MakeNormalMap(float[] height, int w, int h, float strength, string texName)
    {
        Texture2D t = NewTexture(w, h, texName, TextureWrapMode.Repeat, true);
        Color[] px = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            int yd = (y - 1 + h) % h;
            int yu = (y + 1) % h;
            for (int x = 0; x < w; x++)
            {
                int xl = (x - 1 + w) % w;
                int xr = (x + 1) % w;
                float dx = (height[y * w + xl] - height[y * w + xr]) * strength;
                float dy = (height[yd * w + x] - height[yu * w + x]) * strength;
                Vector3 n = new Vector3(dx, dy, 1f).normalized;
                px[y * w + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
            }
        }
        FinishTexture(t, px);
        return t;
    }

    // ---- Damasco: motivo ornamental repetible (2 motivos grandes + 2 pequenos por azulejo) ----

    private static float DamaskMotif(float x, float y)
    {
        // x >= 0 (simetria especular), y en [-1, 1]
        if (Mathf.Abs(y) > 1f || x > 1f) return 0f;

        float t = (y + 1f) * 0.5f;
        float w = 0.46f * Mathf.Sin(t * Mathf.PI) * (1.15f - 0.3f * t);
        float petal = 1f - Mathf.SmoothStep(0.025f, 0.07f, Mathf.Abs(x - w));

        float bx = x / 0.13f;
        float by = (y - 0.05f) / 0.34f;
        float bud = 1f - Mathf.SmoothStep(0.85f, 1f, bx * bx + by * by);

        float r1 = Mathf.Sqrt((x - 0.74f) * (x - 0.74f) + (y + 0.42f) * (y + 0.42f));
        float scroll1 = (1f - Mathf.SmoothStep(0.02f, 0.06f, Mathf.Abs(r1 - 0.2f))) * (x > 0.5f ? 1f : 0f);
        float r2 = Mathf.Sqrt((x - 0.62f) * (x - 0.62f) + (y - 0.55f) * (y - 0.55f));
        float scroll2 = (1f - Mathf.SmoothStep(0.02f, 0.05f, Mathf.Abs(r2 - 0.14f))) * (x > 0.4f ? 1f : 0f);

        return Mathf.Max(Mathf.Max(petal, bud), Mathf.Max(scroll1, scroll2));
    }

    private static Color BrickColor(float u, float v, int seed)
    {
        float bx = u * 8f;
        float by = v * 16f;
        int row = Mathf.FloorToInt(by);
        float off = (row % 2) * 0.5f;
        float fx = Mathf.Repeat(bx + off, 1f);
        float fy = by - row;
        int brickId = Mathf.FloorToInt(bx + off) % 8;
        float tone = 0.6f + 0.8f * Hash2(brickId, row, seed);
        float n = Fbm(u, v, 24, 2, seed + 9);
        if (fx < 0.07f || fy < 0.13f)
            return new Color(0.16f, 0.15f, 0.13f) * (0.6f + 0.6f * n);
        return new Color(0.30f, 0.12f, 0.08f) * tone * (0.6f + 0.8f * n);
    }

    private static float DamaskSmall(float x, float y)
    {
        float rd = x * 1.3f + Mathf.Abs(y);
        float ring = 1f - Mathf.SmoothStep(0.03f, 0.08f, Mathf.Abs(rd - 0.55f));
        float dot = 1f - Mathf.SmoothStep(0.8f, 1f, (x * x + y * y) / 0.02f);
        return Mathf.Max(ring, dot);
    }

    private static float Damask(float u, float v)
    {
        float best = 0f;
        for (int k = 0; k < 4; k++)
        {
            float cx = (k == 0 || k == 2) ? 0.25f : 0.75f;
            float cy = (k == 0 || k == 3) ? 0.25f : 0.75f;
            float dx = u - cx; dx -= Mathf.Round(dx);
            float dy = v - cy; dy -= Mathf.Round(dy);
            float m = k < 2
                ? DamaskMotif(Mathf.Abs(dx) * 4f, dy * 4f)
                : DamaskSmall(Mathf.Abs(dx) * 3.6f, dy * 3.6f);
            best = Mathf.Max(best, m);
        }
        return best;
    }

    private Texture2D MakeWallTexture(int size, Color baseColor, int seed, out Texture2D normalMap)
    {
        Texture2D tex = NewTexture(size, size, "Wall_Procedural", TextureWrapMode.Repeat);
        Color[] px = new Color[size * size];
        float[] hgt = useNormalMaps ? new float[size * size] : null;

        Color plasterBase = new Color(0.20f, 0.17f, 0.14f);
        Color moldColor = new Color(0.05f, 0.075f, 0.04f);
        Color ink = new Color(baseColor.r * 0.56f, baseColor.g * 0.70f, baseColor.b * 0.62f, 1f);
        Color driedBlood = new Color(0.12f, 0.010f, 0.012f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;
                float v = y / (float)size;

                // Papel pintado damasco: fondo con trama + motivo ornamental
                float dm = Damask(u, v);
                float weave = 0.94f + 0.06f * Mathf.Sin(u * Mathf.PI * 2f * 64f);
                Color c = baseColor * weave;
                c = Color.Lerp(c, ink, dm * 0.8f);

                // Manchas y suciedad
                float stain = Fbm(u, v, 3, 5, seed);
                c *= Mathf.Lerp(0.38f - 0.18f * wallDecay, 1.1f - 0.25f * wallDecay, stain);

                // Chorreras de humedad
                float streak = PNoise(u * 24f, v * 3f, 24, 3, seed + 7);
                streak = Mathf.SmoothStep(0.55f, 0.9f, streak);
                c *= 1f - streak * 0.5f;

                // Papel desprendido que deja ver el yeso
                float peelK = 0f;
                float peel = Fbm(u, v, 4, 4, seed + 31);
                float peelTh = Mathf.Lerp(0.70f, 0.52f, wallDecay);
                if (peel > peelTh)
                {
                    peelK = Mathf.Clamp01(Mathf.InverseLerp(peelTh, peelTh + 0.08f, peel));
                    Color plaster = plasterBase * (0.7f + 0.5f * Fbm(u, v, 16, 2, seed + 5));
                    if (peel > peelTh + 0.07f) plaster = BrickColor(u, v, seed);
                    c = Color.Lerp(c, plaster, peelK);
                }

                // Moho
                float mold = Fbm(u, v, 5, 4, seed + 77);
                if (mold > Mathf.Lerp(0.68f, 0.52f, wallDecay))
                    c = Color.Lerp(c, moldColor, Mathf.InverseLerp(0.60f, 0.75f, mold) * 0.85f);

                // Salpicaduras y regueros de sangre seca integrados en el papel pintado.
                float bloodCloud = Fbm(u * 1.7f + 2.1f, v * 2.3f, 4, 5, seed + 113);
                float bloodSpeckle = Fbm(u * 17f, v * 13f, 3, 3, seed + 127);
                float bloodMask = Mathf.SmoothStep(0.66f, 0.82f, bloodCloud)
                                * Mathf.SmoothStep(0.38f, 0.68f, bloodSpeckle);
                float bloodRun = PNoise(u * 38f, v * 2.5f, 38, 4, seed + 139);
                bloodRun *= Mathf.SmoothStep(0.67f, 0.86f, bloodCloud);
                c = Color.Lerp(c, driedBlood, Mathf.Clamp01(bloodMask * 0.82f + bloodRun * 0.32f));

                // Grietas en la pared
                float crackW = Fbm(u, v, 5, 3, seed + 151);
                if (Mathf.Abs(crackW - 0.5f) < 0.006f * (0.5f + wallDecay)) c *= 0.12f;
                float crackW2 = Fbm(u, v, 9, 2, seed + 161);
                if (Mathf.Abs(crackW2 - 0.5f) < 0.004f * (0.5f + wallDecay)) c *= 0.25f;

                c *= 0.92f + 0.16f * Hash2(x, y, seed);
                c.a = 1f;
                px[y * size + x] = c;

                if (hgt != null)
                    hgt[y * size + x] = 0.5f + dm * 0.35f * (1f - peelK)
                                        + (Hash2(x / 2, y / 2, seed) - 0.5f) * 0.1f - peelK * 0.55f;
            }
        }

        FinishTexture(tex, px);
        normalMap = hgt != null ? MakeNormalMap(hgt, size, size, wallReliefStrength, "Wall_Normal") : null;
        return tex;
    }

    private Texture2D MakeFloorTexture(int size, Color baseColor, int seed, out Texture2D normalMap)
    {
        Texture2D tex = NewTexture(size, size, "Floor_Procedural", TextureWrapMode.Repeat);
        Color[] px = new Color[size * size];
        float[] hgt = useNormalMaps ? new float[size * size] : null;
        const int planks = 6;
        Color dried = new Color(0.14f, 0.012f, 0.012f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;
                float v = y / (float)size;

                int plank = Mathf.Min(planks - 1, Mathf.FloorToInt(v * planks));
                float pv = v * planks - plank;
                float tone = 0.65f + 0.7f * Hash2(plank, 0, seed);
                float offset = Hash2(plank, 1, seed);

                // Veta de la madera a lo largo del pasillo
                float grain = PNoise(u * 8f + offset * 8f, plank * 5.3f + pv * 3f, 8, 64, seed + 4);
                Color c = baseColor * tone * (0.7f + 0.6f * grain);

                // Juntas entre tablas y testas
                float groove = 0f;
                if (pv < 0.04f || pv > 0.96f) { c *= 0.25f; groove = 1f; }
                float jointU = Hash2(plank, 2, seed);
                if (Mathf.Abs(u - jointU) < 0.004f ||
                    Mathf.Abs(u - Mathf.Repeat(jointU + 0.5f, 1f)) < 0.004f)
                { c *= 0.3f; groove = 1f; }

                // Suciedad y sangre seca
                float dirt = Fbm(u, v, 3, 5, seed + 3);
                c *= Mathf.Lerp(0.35f, 1.1f, dirt);

                float blood = Fbm(u, v, 2, 4, seed + 9);
                if (blood > 0.68f)
                    c = Color.Lerp(c, dried, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.68f, 0.76f, blood)) * 0.85f);

                c.a = 1f;
                px[y * size + x] = c;

                if (hgt != null)
                    hgt[y * size + x] = 0.6f - groove * 0.45f + grain * 0.1f;
            }
        }

        FinishTexture(tex, px);
        normalMap = hgt != null ? MakeNormalMap(hgt, size, size, 14f, "Floor_Normal") : null;
        return tex;
    }

    private Texture2D MakeRoofTexture(int size, Color baseColor, int seed)
    {
        Texture2D tex = NewTexture(size, size, "Roof_Procedural", TextureWrapMode.Repeat);
        Color[] px = new Color[size * size];
        Color lath = new Color(0.07f, 0.05f, 0.035f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;
                float v = y / (float)size;

                Color c = baseColor * Mathf.Lerp(0.5f, 1.1f, Fbm(u, v, 3, 5, seed));

                // Manchas de goteras con borde oscuro
                float water = Fbm(u, v, 2, 4, seed + 4);
                if (water > 0.56f)
                    c = Color.Lerp(c, new Color(0.17f, 0.10f, 0.05f),
                        Mathf.InverseLerp(0.56f, 0.70f, water) * 0.7f);
                if (Mathf.Abs(water - 0.56f) < 0.012f)
                    c = Color.Lerp(c, new Color(0.10f, 0.06f, 0.03f), 0.8f);

                // Yeso desprendido
                float flake = Fbm(u, v, 4, 4, seed + 15);
                if (flake > 0.66f)
                    c = Color.Lerp(c, lath, Mathf.InverseLerp(0.66f, 0.72f, flake) * 0.85f);

                // Grietas
                float crack = Fbm(u, v, 6, 3, seed + 9);
                if (Mathf.Abs(crack - 0.5f) < 0.008f) c *= 0.15f;
                float crack2 = Fbm(u, v, 11, 2, seed + 21);
                if (Mathf.Abs(crack2 - 0.5f) < 0.005f) c *= 0.35f;

                c *= 0.92f + 0.16f * Hash2(x, y, seed);
                c.a = 1f;
                px[y * size + x] = c;
            }
        }

        FinishTexture(tex, px);
        return tex;
    }

    // Panel de madera con moldura elevada (un panel por azulejo).
    private Texture2D MakeWainscotTexture(int size, Color baseColor, int seed, out Texture2D normalMap)
    {
        Texture2D tex = NewTexture(size, size, "Wainscot_Procedural", TextureWrapMode.Repeat);
        Color[] px = new Color[size * size];
        float[] hgt = useNormalMaps ? new float[size * size] : null;
        Color dried = new Color(0.13f, 0.012f, 0.012f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;
                float v = y / (float)size;

                float du = Mathf.Min(u - 0.13f, 0.87f - u);
                float dv = Mathf.Min(v - 0.20f, 0.84f - v);
                float d = Mathf.Min(du, dv);
                bool inner = d > 0f;
                float bevel = Mathf.Clamp01(d / 0.035f);

                float hh = inner ? 0.55f + 0.35f * bevel : 0.25f;
                if (d > 0.06f) hh -= 0.12f * Mathf.Clamp01((d - 0.06f) / 0.02f);

                float grain = PNoise(u * 36f, v * 3f, 36, 3, seed);
                float fine = PNoise(u * 150f, v * 8f, 150, 8, seed + 1);
                Color c = baseColor * Mathf.Lerp(0.55f, 1.5f, grain * 0.6f + fine * 0.4f);
                c *= inner ? 0.85f + 0.25f * bevel : 0.7f;

                float dirt = Fbm(u, v, 3, 4, seed + 2);
                c *= Mathf.Lerp(0.45f, 1.2f, dirt);

                float blood = Fbm(u, v, 2, 4, seed + 3);
                if (blood > 0.7f)
                    c = Color.Lerp(c, dried, Mathf.InverseLerp(0.7f, 0.78f, blood) * 0.8f);

                c.a = 1f;
                px[y * size + x] = c;
                if (hgt != null) hgt[y * size + x] = hh + (fine - 0.5f) * 0.02f;
            }
        }

        FinishTexture(tex, px);
        normalMap = hgt != null ? MakeNormalMap(hgt, size, size, 25f, "Wainscot_Normal") : null;
        return tex;
    }

    // Alfombra de pasillo gastada: bordes, rombos y zonas rozadas donde asoma el suelo.
    private Texture2D MakeCarpetTexture(int seed)
    {
        const int w = 512;
        const int h = 256;
        Texture2D tex = NewTexture(w, h, "Carpet_Procedural", TextureWrapMode.Repeat);
        Color[] px = new Color[w * h];

        Color baseC = carpetColor;
        Color border = new Color(0.07f, 0.03f, 0.025f);
        Color stripe = new Color(0.36f, 0.28f, 0.15f);
        Color motifA = new Color(0.30f, 0.22f, 0.12f);
        Color motifB = new Color(0.07f, 0.13f, 0.10f);
        Color floorShow = new Color(0.06f, 0.04f, 0.03f);
        Color dried = new Color(0.13f, 0.012f, 0.012f);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)w;
                float v = y / (float)h;
                float edge = Mathf.Min(v, 1f - v);

                Color c = baseC;
                float pu = Mathf.Repeat(u * 3f, 1f) - 0.5f;
                float pv = (v - 0.5f) * 2f;
                float dia = Mathf.Abs(pu) * 1.6f + Mathf.Abs(pv) * 0.95f;
                if (dia < 0.42f) c = motifB;
                else if (dia < 0.52f) c = motifA;

                if (edge < 0.035f) c = border;
                else if (edge < 0.075f) c = stripe;
                else if (edge < 0.105f) c = border;
                else if (edge < 0.13f) c = baseC * 0.8f;

                c *= 0.9f + 0.2f * PNoise(u * 180f, v * 90f, 180, 90, seed);

                float wear = Fbm(u, v, 4, 4, seed + 1);
                c *= Mathf.Lerp(0.35f, 1.15f, wear);

                float worn = Fbm(u, v, 3, 4, seed + 2);
                if (worn > 0.62f)
                    c = Color.Lerp(c, floorShow, Mathf.InverseLerp(0.62f, 0.74f, worn) * 0.85f);

                float blood = Fbm(u, v, 2, 4, seed + 3);
                if (blood > 0.66f)
                    c = Color.Lerp(c, dried, Mathf.InverseLerp(0.66f, 0.76f, blood) * 0.8f);

                c.a = 1f;
                px[y * w + x] = c;
            }
        }

        FinishTexture(tex, px);
        return tex;
    }

    // Dorado envejecido con patina oscura (se repite a lo largo de la moldura).
    private Texture2D MakeGoldTexture(int seed)
    {
        const int n = 128;
        Texture2D tex = NewTexture(n, n, "Gold_Aged", TextureWrapMode.Repeat);
        Color[] px = new Color[n * n];
        Color gold = new Color(0.66f, 0.45f, 0.16f);
        Color patina = new Color(0.12f, 0.07f, 0.03f);

        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float u = x / (float)n;
                float v = y / (float)n;
                float bead = 0.75f + 0.25f * Mathf.Sin(u * Mathf.PI * 2f * 4f);
                float band = 0.85f + 0.15f * Mathf.Cos(v * Mathf.PI * 2f * 3f);
                float dirt = Fbm(u, v, 4, 4, seed);
                Color c = gold * bead * band * Mathf.Lerp(0.35f, 1.15f, dirt);

                float worn = Fbm(u, v, 6, 3, seed + 3);
                if (worn > 0.6f)
                    c = Color.Lerp(c, patina, Mathf.InverseLerp(0.6f, 0.72f, worn) * 0.7f);

                c.a = 1f;
                px[y * n + x] = c;
            }
        }

        FinishTexture(tex, px);
        return tex;
    }

    private Texture2D MakePaperTexture(int seed)
    {
        const int n = 64;
        Texture2D tex = NewTexture(n, n, "Paper_Old", TextureWrapMode.Clamp);
        Color[] px = new Color[n * n];
        Color paper = new Color(0.66f, 0.62f, 0.50f);

        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float u = x / (float)n;
                float v = y / (float)n;
                Color c = paper * Mathf.Lerp(0.6f, 1.1f, Fbm(u, v, 4, 3, seed));

                // Lineas de texto borrosas
                if ((y % 6) == 2 && u > 0.12f && u < 0.88f && v > 0.1f && v < 0.9f)
                    c *= 0.55f + 0.4f * Hash2(x / 3, y, seed);

                // Pliegue central y bordes quemados
                if (Mathf.Abs(v - 0.5f) < 0.02f) c *= 0.8f;
                float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
                c *= Mathf.Lerp(0.5f, 1f, Mathf.Clamp01(edge * 12f));

                c.a = 1f;
                px[y * n + x] = c;
            }
        }

        FinishTexture(tex, px);
        return tex;
    }

    private Texture2D MakeDustTexture()
    {
        const int n = 32;
        Texture2D tex = NewTexture(n, n, "Dust_Dot", TextureWrapMode.Clamp);
        Color[] px = new Color[n * n];
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f;
                float dy = (y + 0.5f) / n * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - r);
                a *= a;
                px[y * n + x] = new Color(1f, 1f, 1f, a);
            }
        }
        FinishTexture(tex, px);
        return tex;
    }

    // Disposicion de la cabeza en el lienzo (valores normalizados 0..1). La comparten
    // la textura y los ojos 3D, para que las pupilas caigan justo sobre las cuencas.
    private static void PortraitLayout(int variant, bool reveal,
        out float headRx, out float headRy, out float headCy, out float eyeY, out float eyeDx)
    {
        if (reveal)
        {
            headRx = 0.21f;
            headRy = 0.30f;
            headCy = 0.52f;
            eyeDx = headRx * 0.48f;
        }
        else
        {
            headRx = variant == 1 ? 0.135f : (variant == 2 ? 0.125f : 0.145f);
            headRy = variant == 2 ? 0.17f : 0.19f;
            headCy = 0.56f;
            eyeDx = headRx * 0.52f;
        }
        eyeY = headCy + headRy * 0.14f;
    }

    // Retratos al oleo envejecidos. 0 = nina con camison, 1 = monja, 2 = figura desvaida.
    // reveal = version deformada con boca llena de dientes y sangre.
    private Texture2D MakePortraitTexture(int variant, bool reveal)
    {
        const int w = 320;
        const int h = 400;
        int seed = 100 + variant * 37 + (reveal ? 500 : 0);
        Texture2D tex = NewTexture(w, h,
            (reveal ? "PortraitReveal_" : "Portrait_") + variant, TextureWrapMode.Clamp);
        Color[] px = new Color[w * h];

        Color[] skins =
        {
            new Color(0.62f, 0.60f, 0.53f),
            new Color(0.66f, 0.64f, 0.58f),
            new Color(0.50f, 0.48f, 0.44f)
        };
        Color skin = reveal ? new Color(0.45f, 0.46f, 0.42f) : skins[variant % 3];
        Color hairCol = new Color(0.05f, 0.035f, 0.025f);
        Color gown = new Color(0.50f, 0.47f, 0.40f);
        Color veilBlack = new Color(0.025f, 0.022f, 0.02f);
        Color wimple = new Color(0.62f, 0.60f, 0.52f);
        Color bg = reveal ? new Color(0.17f, 0.02f, 0.02f) : new Color(0.075f, 0.058f, 0.042f);
        Color black = new Color(0.01f, 0.005f, 0.005f);
        Color tooth = new Color(0.66f, 0.62f, 0.46f);
        Color blood = new Color(0.36f, 0.01f, 0.012f);

        PortraitLayout(variant, reveal, out float headRx, out float headRy, out float headCy,
                       out float eyeY, out float eyeDx);
        float sockRx = headRx * 0.36f * (reveal ? 1.2f : 1f);
        float sockRy = sockRx * 0.85f;
        bool nun = variant == 1 && !reveal;

        float[,] streaks =
        {
            { 0.5f - eyeDx, eyeY - 0.02f, 0.30f },
            { 0.5f + eyeDx, eyeY - 0.02f, 0.22f },
            { 0.40f, 0.34f, 0.25f },
            { 0.62f, 0.34f, 0.18f },
            { 0.50f, 0.28f, 0.16f }
        };

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float nx = (x + 0.5f) / w;
                float ny = (y + 0.5f) / h;
                float lightL = 0.55f + 0.75f * (1f - nx); // luz lateral desde la izquierda

                // Fondo oscuro con vineta
                Color c = bg * Mathf.Lerp(0.5f, 1.4f, Fbm(nx, ny, 3, 4, seed));
                float vx = (nx - 0.5f) * 2f;
                float vy = (ny - 0.55f) * 2f;
                c *= 0.22f + 0.78f * (1f - Mathf.Clamp01((vx * vx + vy * vy) * 0.6f));

                // Cuerpo
                float bodyM = Soft(Ell(nx, ny, 0.5f, -0.04f, 0.42f, 0.38f), 9f);
                Color body;
                if (variant == 1)
                    body = veilBlack * Mathf.Lerp(0.8f, 1.6f, Fbm(nx, ny, 8, 3, seed + 2));
                else if (variant == 2)
                    body = new Color(0.05f, 0.045f, 0.045f) * Mathf.Lerp(0.8f, 1.5f, Fbm(nx, ny, 8, 3, seed + 2));
                else
                    body = gown * (0.8f + 0.2f * Mathf.Sin(nx * 70f + Fbm(nx, ny, 6, 2, seed + 2) * 5f))
                                * Mathf.Lerp(0.6f, 1.2f, Fbm(nx, ny, 10, 3, seed + 2));
                body *= lightL;
                c = Color.Lerp(c, body, bodyM);

                // Cuello en sombra
                if (variant != 1 && Mathf.Abs(nx - 0.5f) < headRx * 0.4f &&
                    ny < headCy - headRy * 0.55f && ny > 0.2f)
                    c = skin * 0.40f * lightL;

                // Cuello de encaje (nina)
                if (variant == 0)
                {
                    float lace = Soft(Ell(nx, ny, 0.5f, headCy - headRy - 0.025f, 0.12f, 0.05f), 6f);
                    Color lc = gown * 1.3f * Mathf.Lerp(0.7f, 1.1f, Hash2(x / 2, y / 2, seed)) * lightL;
                    c = Color.Lerp(c, lc, lace * 0.85f);
                }

                // Peto blanco (monja)
                if (variant == 1)
                {
                    float bib = Soft(Ell(nx, ny, 0.5f, headCy - headRy - 0.09f, 0.20f, 0.17f), 7f);
                    if (ny > headCy - headRy * 0.5f) bib = 0f;
                    c = Color.Lerp(c, wimple * lightL * Mathf.Lerp(0.7f, 1.1f, Fbm(nx, ny, 12, 2, seed + 4)), bib);
                }

                // Pelo, velo y toca
                if (variant == 0)
                {
                    float hairM = Soft(Ell(nx, ny, 0.5f, headCy - 0.08f, headRx + 0.065f, headRy + 0.14f), 10f);
                    float strand = PNoise(nx * 90f, ny * 5f, 90, 5, seed + 5);
                    c = Color.Lerp(c, hairCol * Mathf.Lerp(0.5f, 1.8f, strand) * lightL, hairM);
                }
                else if (variant == 2)
                {
                    float hairM = Soft(Ell(nx, ny, 0.5f, headCy + 0.03f, headRx + 0.02f, headRy + 0.03f), 8f);
                    float bun = Soft(Ell(nx, ny, 0.5f, headCy + headRy + 0.035f, 0.055f, 0.045f), 8f);
                    c = Color.Lerp(c, hairCol * lightL, Mathf.Max(hairM, bun));
                }
                else
                {
                    float veil = Soft(Ell(nx, ny, 0.5f, headCy + 0.03f, headRx + 0.085f, headRy + 0.09f), 9f);
                    c = Color.Lerp(c, veilBlack * Mathf.Lerp(0.8f, 1.5f, Fbm(nx, ny, 12, 3, seed + 6)) * lightL, veil);
                    if (!reveal)
                    {
                        float coif = Soft(Ell(nx, ny, 0.5f, headCy - 0.015f, headRx + 0.04f, headRy + 0.035f), 10f);
                        c = Color.Lerp(c, wimple * lightL * Mathf.Lerp(0.75f, 1.1f, Fbm(nx, ny, 14, 2, seed + 7)), coif);
                    }
                }

                // Cara
                float fr = nun ? 0.86f : 1f;
                float fd = Ell(nx, ny, 0.5f, headCy, headRx * fr, headRy * (nun ? 0.92f : 1f));
                float faceM = Soft(fd, (variant == 2 && !reveal) ? 3.2f : 11f);
                if (nun && ny > eyeY + headRy * 0.5f) faceM = 0f; // la toca tapa la frente

                if (faceM > 0f)
                {
                    float shade = 1f - 0.5f * fd;
                    Color f = skin * shade * lightL * Mathf.Lerp(0.75f, 1.2f, Fbm(nx, ny, 14, 3, seed + 3));

                    // Cuencas hundidas y ojeras
                    float s1 = Ell(nx, ny, 0.5f - eyeDx, eyeY, sockRx, sockRy);
                    float s2 = Ell(nx, ny, 0.5f + eyeDx, eyeY, sockRx, sockRy);
                    float sk = Mathf.Clamp01(1.9f - Mathf.Min(s1, s2));
                    f = Color.Lerp(f, black, sk * 0.97f);
                    float ringE = Mathf.Min(
                        Ell(nx, ny, 0.5f - eyeDx, eyeY, sockRx * 1.9f, sockRy * 1.9f),
                        Ell(nx, ny, 0.5f + eyeDx, eyeY, sockRx * 1.9f, sockRy * 1.9f));
                    f *= 1f - 0.35f * Mathf.Clamp01(1.4f - ringE);

                    // Mejillas hundidas
                    float ch = Mathf.Min(
                        Ell(nx, ny, 0.5f - 0.115f, headCy - 0.10f, 0.07f, 0.08f),
                        Ell(nx, ny, 0.5f + 0.115f, headCy - 0.10f, 0.07f, 0.08f));
                    f *= 1f - 0.4f * Mathf.Clamp01(1.4f - ch);

                    // Nariz
                    if (Mathf.Abs(nx - 0.5f) < 0.010f && ny < eyeY - 0.03f && ny > headCy - 0.13f)
                        f *= 0.7f;
                    float nos = Mathf.Min(
                        Ell(nx, ny, 0.485f, headCy - 0.13f, 0.014f, 0.011f),
                        Ell(nx, ny, 0.515f, headCy - 0.13f, 0.014f, 0.011f));
                    if (nos < 1f) f = Color.Lerp(f, black, 0.8f);

                    if (!reveal)
                    {
                        // Boca cerrada, fina y torcida
                        float mouthY = headCy - 0.14f + 0.006f * Mathf.Sin((nx - 0.5f) * 40f);
                        if (Mathf.Abs(ny - mouthY) < 0.0045f && Mathf.Abs(nx - 0.5f) < 0.055f)
                            f = new Color(0.07f, 0.01f, 0.01f);
                    }
                    else
                    {
                        // Boca enorme con dientes
                        float ex = (nx - 0.5f) / 0.13f;
                        if (ex * ex < 1f)
                        {
                            float half = 0.08f * Mathf.Sqrt(1f - ex * ex);
                            float cy = headCy - 0.18f;
                            float top = cy + half;
                            float bot = cy - half;
                            if (ny < top && ny > bot)
                            {
                                f = black;
                                float tz = Mathf.PingPong(nx * 34f, 1f);
                                float tz2 = Mathf.PingPong(nx * 34f + 0.5f, 1f);
                                if (ny > top - 0.055f * tz)
                                    f = tooth * Mathf.Lerp(0.6f, 1f, Hash2(x / 3, y / 3, seed));
                                else if (ny < bot + 0.045f * tz2)
                                    f = tooth * Mathf.Lerp(0.5f, 0.9f, Hash2(x / 3, y / 3, seed + 1));
                            }
                        }
                    }

                    c = Color.Lerp(c, f, faceM);
                }

                // Figura desvaida: la cara se disuelve en la niebla del cuadro
                if (variant == 2 && !reveal)
                    c = Color.Lerp(c, bg * 2.0f, 0.15f + 0.3f * Fbm(nx, ny, 5, 3, seed + 8));

                // Sangre que chorrea (retrato alterado)
                if (reveal)
                {
                    for (int k = 0; k < streaks.GetLength(0); k++)
                    {
                        float sx = streaks[k, 0] + 0.004f * Mathf.Sin(ny * 70f + k);
                        if (Mathf.Abs(nx - sx) < 0.0075f && ny < streaks[k, 1] &&
                            ny > streaks[k, 1] - streaks[k, 2])
                            c = blood * Mathf.Lerp(0.6f, 1.2f, Hash2(x, y, seed + k));
                    }
                }

                // Craquelado, suciedad, barniz amarillento y motas de polvo
                float crack = Fbm(nx, ny, 7, 3, seed + 9);
                if (Mathf.Abs(crack - 0.5f) < 0.007f)
                    c = Color.Lerp(c, new Color(0.02f, 0.015f, 0.01f), 0.7f);
                float crack2 = Fbm(nx, ny, 18, 2, seed + 19);
                if (Mathf.Abs(crack2 - 0.5f) < 0.004f) c *= 0.6f;
                c *= Mathf.Lerp(0.65f, 1.05f, Fbm(nx, ny, 3, 4, seed + 21));
                c = new Color(c.r * 1.05f, c.g * 0.97f, c.b * 0.82f, 1f);
                if (Hash2(x, y, seed + 77) > 0.9992f) c = Color.Lerp(c, Color.white * 0.5f, 0.6f);

                c.a = 1f;
                px[y * w + x] = c;
            }
        }

        FinishTexture(tex, px);
        return tex;
    }

    private Texture2D MakeHandTexture(bool mirror, int seed)
    {
        const int w = 128;
        const int h = 160;
        Texture2D tex = NewTexture(w, h, "BloodHand", TextureWrapMode.Clamp);
        Color[] px = new Color[w * h];
        Color blood = new Color(0.30f, 0.006f, 0.010f);

        float[] dripX = { 0.38f, 0.50f, 0.63f };
        float[] dripLen = { 0.13f, 0.20f, 0.10f };

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float nx = (x + 0.5f) / w;
                if (mirror) nx = 1f - nx;
                float ny = (y + 0.5f) / h;

                float a = Mathf.Clamp01((1f - Ell(nx, ny, 0.5f, 0.33f, 0.24f, 0.21f)) * 6f);
                a = Mathf.Max(a, Mathf.Clamp01((1f - EllRot(nx, ny, 0.27f, 0.63f, 0.055f, 0.17f, 18f)) * 6f));
                a = Mathf.Max(a, Mathf.Clamp01((1f - EllRot(nx, ny, 0.40f, 0.72f, 0.055f, 0.18f, 7f)) * 6f));
                a = Mathf.Max(a, Mathf.Clamp01((1f - EllRot(nx, ny, 0.54f, 0.74f, 0.055f, 0.19f, -5f)) * 6f));
                a = Mathf.Max(a, Mathf.Clamp01((1f - EllRot(nx, ny, 0.67f, 0.66f, 0.05f, 0.16f, -16f)) * 6f));
                a = Mathf.Max(a, Mathf.Clamp01((1f - EllRot(nx, ny, 0.80f, 0.40f, 0.06f, 0.15f, -55f)) * 6f));

                // Chorreones bajo la palma
                for (int k = 0; k < dripX.Length; k++)
                    if (Mathf.Abs(nx - dripX[k]) < 0.012f && ny < 0.16f && ny > 0.16f - dripLen[k])
                        a = Mathf.Max(a, 0.9f);

                // Huecos irregulares
                float n = Fbm(nx, ny, 10, 3, seed);
                a *= Mathf.Clamp01((n - 0.2f) * 5f);

                Color c = blood * Mathf.Lerp(0.7f, 1.2f, n);
                c.a = a * 0.9f;
                px[y * w + x] = c;
            }
        }

        FinishTexture(tex, px);
        return tex;
    }

    private Texture2D MakeSplatTexture(int seed)
    {
        const int n = 256;
        Texture2D tex = NewTexture(n, n, "BloodSplat", TextureWrapMode.Clamp);
        Color[] px = new Color[n * n];
        Color blood = new Color(0.26f, 0.008f, 0.012f);

        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float nx = (x + 0.5f) / n;
                float ny = (y + 0.5f) / n;
                float dx = (nx - 0.5f) * 2f;
                float dy = (ny - 0.5f) * 2f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);

                float nz = Fbm(nx, ny, 5, 4, seed);
                float a = Mathf.Clamp01((0.45f + (nz - 0.5f) * 0.7f - r) * 12f);

                // Gotas salpicadas alrededor
                float nz2 = Fbm(nx, ny, 14, 2, seed + 4);
                float drops = Mathf.Clamp01((nz2 - 0.76f) * 20f)
                              * (1f - Mathf.SmoothStep(0.6f, 0.95f, r));
                a = Mathf.Max(a, drops);

                Color c = blood * Mathf.Lerp(0.6f, 1.3f, nz);
                c.a = a * 0.92f;
                px[y * n + x] = c;
            }
        }

        FinishTexture(tex, px);
        return tex;
    }

    private Texture2D MakeWebTexture(int seed)
    {
        const int n = 256;
        Texture2D tex = NewTexture(n, n, "Cobweb", TextureWrapMode.Clamp);
        Color[] px = new Color[n * n];
        const float fan = 1.25f;
        const float spokes = 8f;
        const float ringSpacing = 0.085f;

        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float nx = (x + 0.5f) / n;
                float ny = (y + 0.5f) / n;
                float dx = nx - 0.5f;
                float dy = 1f - ny; // hacia abajo desde el techo
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float ang = Mathf.Atan2(dx, dy);
                float a = 0f;

                if (dy > 0.001f && Mathf.Abs(ang) < fan && r < 0.95f)
                {
                    float t = (ang + fan) / (2f * fan) * spokes;
                    float spokeDist = Mathf.Abs(t - Mathf.Round(t)) * (2f * fan / spokes) * r;

                    float rr = r + 0.015f * Mathf.Sin(ang * 9f);
                    float ringDist = r < 0.06f
                        ? 1f
                        : Mathf.Abs(rr - Mathf.Round(rr / ringSpacing) * ringSpacing);

                    float d = Mathf.Min(spokeDist, ringDist);
                    a = 1f - Mathf.SmoothStep(0.0015f, 0.0055f, d);
                    a *= 0.55f * Mathf.Lerp(0.6f, 1f, Hash2(x / 6, y / 6, seed));
                    a *= 1f - Mathf.SmoothStep(0.7f, 0.95f, r);
                }

                px[y * n + x] = new Color(0.82f, 0.82f, 0.78f, a);
            }
        }

        FinishTexture(tex, px);
        return tex;
    }

    // ------------------------------------------------------------------ limpiar / gizmos

    [ContextMenu("Clear Path")]
    public void Clear()
    {
        Transform old = transform.Find(RootName);
        while (old != null)
        {
            if (Application.isPlaying)
            {
                // Se renombra para que Find no vuelva a encontrarlo mientras se destruye.
                old.name = RootName + "_Old";
                old.gameObject.SetActive(false);
                Destroy(old.gameObject);
            }
            else
            {
                DestroyImmediate(old.gameObject);
            }
            old = transform.Find(RootName);
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (start == null || end == null) return;

        GetControlPoints(out Vector3 p0, out Vector3 p1,
                         out Vector3 p2, out Vector3 p3);

        Gizmos.color = Color.yellow;
        Vector3 previous = p0;
        for (int i = 1; i <= 60; i++)
        {
            Vector3 point = Bezier(p0, p1, p2, p3, i / 60f);
            Gizmos.DrawLine(previous, point);
            previous = point;
        }

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(p0, p1);
        Gizmos.DrawLine(p3, p2);
        Gizmos.DrawSphere(p1, 0.2f);
        Gizmos.DrawSphere(p2, 0.2f);
    }
}