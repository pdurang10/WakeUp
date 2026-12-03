using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Genera un pasillo continuo y tetrico (URP): materiales procedurales sucios,
/// luces tenues que parpadean, cuadros que siguen al jugador con la mirada y
/// cambian si el jugador pasa y se gira, mensajes escritos con sangre, manos
/// ensangrentadas, manchas en el suelo, telaranas, apliques y mas.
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
    [Min(0.5f)] public float wallHeight = 3f;
    [Min(0.05f)] public float wallThickness = 0.6f;
    public Material wallMaterial;

    [Header("Techo")]
    public bool buildRoof = true;
    [Min(0.05f)] public float roofThickness = 0.3f;
    [Min(0f)] public float roofExtraWidth = 0f;
    public Material roofMaterial;

    [Header("Materiales URP procedurales (terror)")]
    [Tooltip("Si esta activo, suelo, paredes, techo y zocalos se generan con texturas procedurales sucias (URP/Lit) e ignoran los materiales asignados arriba. Desactivalo para usar tus propios materiales.")]
    public bool useProceduralMaterials = true;
    [Tooltip("Resolucion de las texturas generadas (potencia de 2). Menos = arranque mas rapido.")]
    public int proceduralTextureSize = 512;
    public Color wallColor = new Color(0.34f, 0.28f, 0.20f);
    public Color floorColor = new Color(0.30f, 0.21f, 0.14f);
    public Color roofColor = new Color(0.26f, 0.24f, 0.21f);

    [Header("Luces del techo")]
    public bool buildLights = true;
    public GameObject lightPrefab;
    [Min(0.5f)] public float lightSpacing = 7f;
    [Min(0f)] public float lightHeight = 0.45f;
    [Min(0f)] public float lightIntensity = 2f;
    [Min(0.1f)] public float lightRange = 8f;
    public Color lightColor = new Color(1f, 0.78f, 0.52f);
    public LightShadows lightShadows = LightShadows.None;

    [Header("Zocalos")]
    public bool buildBaseboards = true;
    [Min(0.05f)] public float baseboardHeight = 0.35f;
    [Min(0.01f)] public float baseboardDepth = 0.12f;
    public Material baseboardMaterial;

    [Header("Cuadros y decoracion de pared")]
    public bool buildDecorations = true;
    [Tooltip("Prefabs opcionales con la cara frontal hacia su eje local Z positivo. Si queda vacio se generan cuadros terrorificos automaticamente.")]
    public GameObject[] wallDecorations;
    [Tooltip("Genera cuadros procedurales (marco + retrato siniestro con ojos 3D) cuando no hay prefabs.")]
    public bool useGeneratedPortraits = true;
    public Vector2 generatedPortraitSize = new Vector2(0.8f, 1.05f);
    [Min(0.5f)] public float decorationSpacing = 5.5f;
    [Min(0.1f)] public float decorationHeight = 1.8f;
    [Min(0f)] public float decorationOffset = 0.03f;
    public bool decorationsBothSides = true;
    public bool alternateDecorationSides = false;

    [Header("Apliques de pared")]
    public bool buildWallSconces = true;
    public GameObject wallSconcePrefab;
    [Min(0.5f)] public float wallSconceSpacing = 8f;
    [Min(0.1f)] public float sconceHeight = 2.2f;
    [Min(0f)] public float sconceOffset = 0.08f;
    public bool sconcesBothSides = true;
    [Min(0f)] public float sconceIntensity = 1.5f;
    [Min(0.1f)] public float sconceRange = 6f;
    public Color sconceColor = new Color(1f, 0.62f, 0.32f);
    public LightShadows sconceShadows = LightShadows.None;

    [Header("Terror - ambiente y luz")]
    public bool enableHorrorEffects = true;
    [Tooltip("Multiplicador general de intensidad de las luces generadas (muy poca luz).")]
    [Range(0.05f, 1f)] public float horrorLightMultiplier = 0.22f;
    [Tooltip("Velocidad media del parpadeo.")]
    [Min(0.1f)] public float flickerSpeed = 3f;
    [Range(0f, 1f)] public float flickerAmount = 0.85f;
    [Tooltip("Probabilidad por segundo (por luz) de apagon breve.")]
    [Min(0f)] public float blackoutChance = 0.12f;
    [Min(0.05f)] public float blackoutDuration = 0.18f;
    [Tooltip("Al empezar Play, oscurece el ambiente y anade niebla densa.")]
    public bool applyAtmosphere = true;
    public Color ambientColor = new Color(0.012f, 0.012f, 0.016f);
    public Color fogColor = new Color(0.012f, 0.010f, 0.012f);
    [Min(0f)] public float fogDensity = 0.055f;

    [Header("Terror - cuadros y ojos")]
    public bool portraitsReactToPlayer = true;
    [Min(0.5f)] public float portraitSpacing = 5f;
    [Tooltip("Inclinacion (grados) con la que los cuadros se balancean.")]
    [Min(0f)] public float portraitSwayAngle = 2.5f;
    [Min(0f)] public float portraitSwaySpeed = 1.2f;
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
    public Color eyeColor = new Color(0.78f, 0.74f, 0.62f);
    public Color pupilColor = new Color(0.012f, 0.004f, 0.006f);
    public Color revealEyeColor = new Color(0.8f, 0.015f, 0.01f);

    [Header("Terror - mensajes en las paredes")]
    public bool writeBloodMessages = true;
    [Min(1f)] public float bloodMessageSpacing = 9f;
    [Min(0.5f)] public float bloodMessageHeight = 1.65f;
    [Tooltip("Altura aproximada de las letras en metros. Ajustala si el texto sale muy grande o pequeno.")]
    [Min(0.01f)] public float bloodTextSize = 0.3f;
    public Color bloodColor = new Color(0.32f, 0.008f, 0.012f);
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
    public bool buildCobwebs = true;
    [Min(1f)] public float cobwebSpacing = 7f;

    [Header("Generacion")]
    [Tooltip("Regenera el pasillo al pulsar Play (necesario para que parpadeos, ojos y cuadros funcionen tras guardar la escena).")]
    public bool buildOnPlay = true;
    [Tooltip("0 = aleatorio cada vez. Otro valor = misma decoracion siempre.")]
    public int randomSeed = 0;

    [Header("Calidad de curva")]
    [Tooltip("Muestreo maximo de la curva. Valores menores producen curvas mas suaves y mallas mas densas.")]
    [Min(0.1f)] public float meshSampleSpacing = 0.35f;

    private const string RootName = "Path_Generated";

    // ------------------------------------------------------------------ estado

    private class HorrorLight
    {
        public Light light;
        public float baseIntensity;
        public float blackoutUntil;
        public float seed;
        public Material emissive;
        public Color emissiveBase;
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
    private readonly List<Vector2> occupied = new List<Vector2>(); // x = distancia, y = lado

    private System.Random rng = new System.Random();
    private float flickerSeed;

    // Materiales activos y en cache (se regeneran en cada Build)
    private Material activeGround, activeWall, activeRoof, activeBaseboard;
    private Shader litShader;
    private Material generatedBloodTextMaterial, bloodSolidMaterial;
    private Material eyeMaterial, pupilMaterial, demonEyeMaterial, demonPupilMaterial;
    private Material frameMaterial, darkMetalMaterial, webMaterial;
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

        public Mesh ToMesh(string meshName, Transform meshTransform)
        {
            Mesh mesh = new Mesh();
            mesh.name = meshName;
            if (vertices.Count > 65000)
                mesh.indexFormat = IndexFormat.UInt32;

            for (int i = 0; i < vertices.Count; i++)
                vertices[i] = meshTransform.InverseTransformPoint(vertices[i]);

            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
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
        horrorLights.Clear();
        movingPortraits.Clear();
        portraitBaseRotations.Clear();
        trackingPupils.Clear();
        portraitReveals.Clear();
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

        PrepareMaterials();

        float sampleStep = Mathf.Max(0.1f, Mathf.Min(segmentLength, meshSampleSpacing));
        int sampleCount = Mathf.Max(2, Mathf.CeilToInt(approx / sampleStep));

        GameObject rootObject = new GameObject(RootName);
        Transform root = rootObject.transform;
        root.SetParent(transform, true);

        List<PathSample> samples = BuildSamples(p0, p1, p2, p3, sampleCount);

        BuildFloorMesh(root, samples);

        if (buildWalls)
        {
            BuildWallMesh(root, samples, -1);
            BuildWallMesh(root, samples, 1);
        }

        if (buildRoof)
            BuildRoofMesh(root, samples);

        if (buildBaseboards && buildWalls)
        {
            BuildBaseboardMesh(root, samples, -1);
            BuildBaseboardMesh(root, samples, 1);
        }

        PlaceDecorationsAndLights(root, samples);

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
        CreateMeshObject("Ground_Continuous", root, mesh, activeGround);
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
                         root, mesh, activeWall);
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

        CreateMeshObject("Roof_Continuous", root, mesh, activeRoof);
    }

    private void BuildBaseboardMesh(Transform root, List<PathSample> s, int side)
    {
        SurfaceBuilder mesh = new SurfaceBuilder();
        float halfDepth = baseboardDepth * 0.5f;

        for (int i = 0; i < s.Count - 1; i++)
        {
            float centerOffset0 = s[i].width * 0.5f - halfDepth;
            float centerOffset1 = s[i + 1].width * 0.5f - halfDepth;
            Vector3 center0 = s[i].position + s[i].right * (side * centerOffset0);
            Vector3 center1 = s[i + 1].position + s[i + 1].right * (side * centerOffset1);
            Vector3 inner0 = center0 - s[i].right * (side * halfDepth);
            Vector3 inner1 = center1 - s[i + 1].right * (side * halfDepth);
            Vector3 outer0 = center0 + s[i].right * (side * halfDepth);
            Vector3 outer1 = center1 + s[i + 1].right * (side * halfDepth);

            Vector3 innerTop0 = inner0 + Vector3.up * baseboardHeight;
            Vector3 innerTop1 = inner1 + Vector3.up * baseboardHeight;
            Vector3 outerTop0 = outer0 + Vector3.up * baseboardHeight;
            Vector3 outerTop1 = outer1 + Vector3.up * baseboardHeight;

            float u0 = s[i].distance;
            float u1 = s[i + 1].distance;
            Vector3 inward = -s[i].right * side;

            mesh.AddQuad(inner0, inner1, innerTop0, innerTop1, inward,
                new Vector2(u0, 0), new Vector2(u1, 0),
                new Vector2(u0, baseboardHeight), new Vector2(u1, baseboardHeight));

            mesh.AddQuad(outer0, outerTop0, outer1, outerTop1, -inward,
                new Vector2(u0, 0), new Vector2(u0, baseboardHeight),
                new Vector2(u1, 0), new Vector2(u1, baseboardHeight));

            mesh.AddQuad(innerTop0, innerTop1, outerTop0, outerTop1, Vector3.up,
                new Vector2(u0, 0), new Vector2(u1, 0),
                new Vector2(u0, baseboardDepth), new Vector2(u1, baseboardDepth));
        }

        CreateMeshObject(side < 0 ? "Baseboard_L_Continuous" : "Baseboard_R_Continuous",
                         root, mesh, activeBaseboard);
    }

    private void CreateMeshObject(
        string objectName, Transform root, SurfaceBuilder builder, Material material)
    {
        GameObject go = new GameObject(objectName);
        go.transform.SetParent(root, true);

        Mesh mesh = builder.ToMesh(objectName + "_Mesh", root);
        MeshFilter filter = go.AddComponent<MeshFilter>();
        MeshRenderer renderer = go.AddComponent<MeshRenderer>();

        filter.sharedMesh = mesh;
        if (material != null)
            renderer.sharedMaterial = material;

        MeshCollider meshCollider = go.AddComponent<MeshCollider>();
        meshCollider.sharedMesh = mesh;
        meshCollider.convex = false;
        meshCollider.cookingOptions = MeshColliderCookingOptions.CookForFasterSimulation;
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

        // 2) Ojos que miran desde la pared
        if (enableHorrorEffects && buildWalls && addWatchingEyes)
        {
            int idx = 0;
            foreach (PathSample p in Steps(s, portraitSpacing, portraitSpacing * 1.5f))
            {
                int side = (idx % 2 == 0) ? -1 : 1;
                if (IsFree(p.distance, side, 1.2f))
                {
                    CreateWatchingEyes(root, p, side, idx);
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
            foreach (PathSample p in Steps(s, bloodMessageSpacing, bloodMessageSpacing * 0.62f))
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

        // 5) Apliques de pared
        if (buildWallSconces && buildWalls)
        {
            int idx = 0;
            foreach (PathSample p in Steps(s, wallSconceSpacing, wallSconceSpacing))
            {
                if (IsFree(p.distance, -1, 1.3f))
                {
                    CreateWallSconce(root, p, -1, idx);
                    Occupy(p.distance, -1);
                }
                if (sconcesBothSides && IsFree(p.distance, 1, 1.3f))
                {
                    CreateWallSconce(root, p, 1, idx);
                    Occupy(p.distance, 1);
                }
                idx++;
            }
        }

        // 6) Luces de techo
        if (buildLights)
        {
            int idx = 0;
            foreach (PathSample p in Steps(s, lightSpacing, lightSpacing))
            {
                Vector3 position = p.position + Vector3.up * (wallHeight - lightHeight);
                CreateCeilingLight(root, position,
                    Quaternion.LookRotation(p.forward, Vector3.up), idx++);
            }
        }

        // 7) Manchas de sangre en el suelo
        if (enableHorrorEffects && buildFloorStains)
        {
            int idx = 0;
            foreach (PathSample p in Steps(s, floorStainSpacing, floorStainSpacing * 0.5f))
                CreateFloorStain(root, p, idx++);
        }

        // 8) Telaranas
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
            RegisterPrefabLights(instance);
            return;
        }

        GameObject lamp = new GameObject("CeilingLight_" + index);
        lamp.transform.SetParent(root, true);
        lamp.transform.SetPositionAndRotation(position, rotation);

        Light point = lamp.AddComponent<Light>();
        point.type = LightType.Point;
        point.color = lightColor;
        point.intensity = enableHorrorEffects ? lightIntensity * horrorLightMultiplier : lightIntensity;
        point.range = lightRange;
        point.shadows = lightShadows;
        HorrorLight h = RegisterHorrorLight(point);

        if (lightHeight > 0.12f)
        {
            CreatePrimitivePart("Cord", PrimitiveType.Cylinder, lamp.transform,
                new Vector3(0f, lightHeight * 0.5f, 0f), Vector3.zero,
                new Vector3(0.012f, lightHeight * 0.5f, 0.012f), GetDarkMetalMaterial());
        }

        Color emission = lightColor * 1.6f;
        Material bulbMat = MakeLit("CeilingBulb", new Color(0.12f, 0.10f, 0.08f), null, 0.4f, emission);
        CreatePrimitivePart("Bulb", PrimitiveType.Sphere, lamp.transform,
            Vector3.zero, Vector3.zero, new Vector3(0.13f, 0.17f, 0.13f), bulbMat);
        h.emissive = bulbMat;
        h.emissiveBase = emission;
    }

    private void CreateWallSconce(Transform root, PathSample p, int side, int index)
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
            RegisterPrefabLights(instance);
            return;
        }

        GameObject sconce = new GameObject(sconceName);
        sconce.transform.SetParent(root, true);
        sconce.transform.SetPositionAndRotation(position, rotation);

        Material metal = GetDarkMetalMaterial();
        CreatePrimitivePart("Sconce_Plate", PrimitiveType.Cube, sconce.transform,
            new Vector3(0f, 0f, -0.045f), Vector3.zero,
            new Vector3(0.18f, 0.32f, 0.07f), metal);
        CreatePrimitivePart("Sconce_Arm", PrimitiveType.Cylinder, sconce.transform,
            new Vector3(0f, 0.015f, 0.09f), new Vector3(90f, 0f, 0f),
            new Vector3(0.045f, 0.12f, 0.045f), metal);

        Color emission = sconceColor * 1.4f;
        Material bulbMat = MakeLit("SconceBulb", new Color(0.10f, 0.08f, 0.06f), null, 0.4f, emission);
        CreatePrimitivePart("Sconce_Bulb", PrimitiveType.Sphere, sconce.transform,
            new Vector3(0f, 0.12f, 0.16f), Vector3.zero,
            new Vector3(0.12f, 0.16f, 0.12f), bulbMat);

        GameObject lightObject = new GameObject("Sconce_PointLight");
        lightObject.transform.SetParent(sconce.transform, false);
        lightObject.transform.localPosition = new Vector3(0f, 0.12f, 0.22f);

        Light point = lightObject.AddComponent<Light>();
        point.type = LightType.Point;
        point.color = sconceColor;
        point.intensity = enableHorrorEffects ? sconceIntensity * horrorLightMultiplier : sconceIntensity;
        point.range = sconceRange;
        point.shadows = sconceShadows;

        HorrorLight h = RegisterHorrorLight(point);
        h.emissive = bulbMat;
        h.emissiveBase = emission;
    }

    private HorrorLight RegisterHorrorLight(Light lightSource)
    {
        if (lightSource == null) return null;
        for (int i = 0; i < horrorLights.Count; i++)
            if (horrorLights[i].light == lightSource) return horrorLights[i];

        HorrorLight h = new HorrorLight
        {
            light = lightSource,
            baseIntensity = lightSource.intensity,
            blackoutUntil = 0f,
            seed = horrorLights.Count * 17.13f + R(0f, 50f)
        };
        horrorLights.Add(h);
        return h;
    }

    private void RegisterPrefabLights(GameObject prefabInstance)
    {
        Light[] found = prefabInstance.GetComponentsInChildren<Light>(true);
        foreach (Light foundLight in found)
        {
            if (enableHorrorEffects)
                foundLight.intensity *= horrorLightMultiplier;
            RegisterHorrorLight(foundLight);
        }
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

    private void CreateDecoration(Transform root, PathSample p, int side, int index)
    {
        Vector3 inward = -p.right * side;
        Vector3 position = p.position
            + p.right * (side * p.width * 0.5f)
            + inward * decorationOffset
            + Vector3.up * decorationHeight;

        // Ligeramente torcidos, como si llevaran anos sin tocarse.
        Quaternion rotation = Quaternion.LookRotation(inward, Vector3.up)
                              * Quaternion.Euler(0f, 0f, R(-2.5f, 2.5f));

        GameObject instance = null;
        GameObject prefab = PickPrefab(wallDecorations, index);
        if (prefab != null)
        {
            instance = Instantiate(prefab, position, rotation, root);
            instance.name = "Decoration_" + (side < 0 ? "L_" : "R_") + index;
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
        float fw = 0.07f;
        float depth = 0.06f;
        Material frame = GetFrameMaterial();

        CreatePrimitivePart("Frame_Top", PrimitiveType.Cube, t,
            new Vector3(0f, h * 0.5f + fw * 0.5f, depth * 0.5f), Vector3.zero,
            new Vector3(w + fw * 2f, fw, depth), frame);
        CreatePrimitivePart("Frame_Bottom", PrimitiveType.Cube, t,
            new Vector3(0f, -h * 0.5f - fw * 0.5f, depth * 0.5f), Vector3.zero,
            new Vector3(w + fw * 2f, fw, depth), frame);
        CreatePrimitivePart("Frame_Left", PrimitiveType.Cube, t,
            new Vector3(-w * 0.5f - fw * 0.5f, 0f, depth * 0.5f), Vector3.zero,
            new Vector3(fw, h, depth), frame);
        CreatePrimitivePart("Frame_Right", PrimitiveType.Cube, t,
            new Vector3(w * 0.5f + fw * 0.5f, 0f, depth * 0.5f), Vector3.zero,
            new Vector3(fw, h, depth), frame);

        int variant = Mathf.Abs(index) % 3;

        // El Quad se ve por su cara -Z; se gira 180 grados para que mire a +Z.
        CreatePrimitivePart("Canvas", PrimitiveType.Quad, t,
            new Vector3(0f, 0f, 0.012f), new Vector3(0f, 180f, 0f),
            new Vector3(w, h, 1f), GetPortraitMaterial(variant, reveal));

        // Ojos 3D sobre las cuencas del retrato; sus pupilas siguen al jugador.
        float eyeDx = reveal ? 0.10f : 0.09f;
        float eyeNy = reveal ? 0.60f : 0.585f;
        float d = w * (reveal ? 0.14f : 0.12f);
        float ey = (eyeNy - 0.5f) * h;
        float ez = 0.012f + d * 0.25f;

        CreateEye(t, "Eye_Left", new Vector3(eyeDx * w, ey, ez), d, reveal);
        CreateEye(t, "Eye_Right", new Vector3(-eyeDx * w, ey, ez), d, reveal);

        return portrait;
    }

    private void CreateEye(Transform parent, string eyeName, Vector3 localPos,
                           float diameter, bool demonic)
    {
        GameObject eyeball = CreatePrimitivePart(eyeName, PrimitiveType.Sphere, parent,
            localPos, Vector3.zero, Vector3.one * diameter,
            demonic ? GetDemonEyeMaterial() : GetEyeMaterial());

        GameObject pupil = CreatePrimitivePart("Pupil", PrimitiveType.Sphere, eyeball.transform,
            new Vector3(0f, 0f, 0.47f), Vector3.zero,
            demonic ? new Vector3(0.14f, 0.62f, 0.12f) : new Vector3(0.42f, 0.42f, 0.14f),
            demonic ? GetDemonPupilMaterial() : GetPupilMaterial());

        trackingPupils.Add(pupil.transform);
    }

    private void CreateWatchingEyes(Transform root, PathSample p, int side, int index)
    {
        Vector3 inward = -p.right * side;
        Vector3 wallPosition = p.position
            + p.right * (side * p.width * 0.5f)
            + inward * 0.02f
            + Vector3.up * (decorationHeight + 0.08f);

        GameObject pair = new GameObject("WatchingEyes_" + index);
        pair.transform.SetParent(root, true);
        pair.transform.SetPositionAndRotation(
            wallPosition, Quaternion.LookRotation(inward, Vector3.up));

        bool demonic = rng.NextDouble() < 0.3;
        float spacing = eyeSize * 1.15f;
        CreateEye(pair.transform, "Eye_Left", new Vector3(-spacing, 0f, 0f), eyeSize, demonic);
        CreateEye(pair.transform, "Eye_Right", new Vector3(spacing, 0f, 0f), eyeSize, demonic);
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

        // El texto se lee mirando hacia +Z del TextMesh: debe apuntar a la pared.
        Quaternion rotation = Quaternion.LookRotation(-inward, Vector3.up);

        GameObject textObject = new GameObject("BloodMessage_" + index);
        textObject.transform.SetParent(root, true);
        textObject.transform.SetPositionAndRotation(position, rotation);

        const int fontSize = 64;
        TextMesh textMesh = textObject.AddComponent<TextMesh>();
        textMesh.text = message;
        textMesh.anchor = TextAnchor.MiddleCenter;
        textMesh.alignment = TextAlignment.Center;
        textMesh.fontSize = fontSize;
        textMesh.characterSize = bloodTextSize / (fontSize * 0.1f);
        textMesh.color = bloodColor;
        textMesh.richText = false;

        MeshRenderer renderer = textObject.GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            Material fontMaterial = renderer.sharedMaterial;
            Texture fontAtlas = fontMaterial != null ? fontMaterial.mainTexture : null;
            Material bloodMaterial = GetBloodTextMaterial(fontAtlas);
            if (bloodMaterial != null) renderer.sharedMaterial = bloodMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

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

    private void CreateFloorStain(Transform root, PathSample p, int index)
    {
        float lateral = R(-0.3f, 0.3f) * p.width;
        float size = R(0.7f, 1.8f);
        Vector3 pos = p.position + p.right * lateral
            + Vector3.up * (0.006f + (index % 10) * 0.0004f);
        Quaternion rot = Quaternion.Euler(0f, R(0f, 360f), 0f) * Quaternion.Euler(90f, 0f, 0f);

        GameObject quad = CreatePrimitivePart("BloodStain_" + index, PrimitiveType.Quad, root,
            Vector3.zero, Vector3.zero, new Vector3(size, size, 1f),
            GetSplatMaterial(index % 3));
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

        if (applyAtmosphere && enableHorrorEffects)
            ApplyAtmosphere();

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
            if (h == null || h.light == null)
            {
                horrorLights.RemoveAt(i);
                continue;
            }

            float slow = Mathf.PerlinNoise(flickerSeed + h.seed, time * flickerSpeed);
            float fast = Mathf.PerlinNoise(h.seed + 91.7f, time * flickerSpeed * 6f);
            float flicker = Mathf.Lerp(1f - flickerAmount, 1f, slow)
                          * Mathf.Lerp(1f - flickerAmount * 0.5f, 1f, fast);

            if (time >= h.blackoutUntil && blackoutChance > 0f &&
                Random.value < blackoutChance * Time.deltaTime)
                h.blackoutUntil = time + blackoutDuration * Random.Range(0.5f, 3f);

            float factor = time < h.blackoutUntil ? 0f : flicker;
            h.light.intensity = h.baseIntensity * factor;

            if (h.emissive != null)
                h.emissive.SetColor("_EmissionColor", h.emissiveBase * factor);
        }

        Transform playerCamera = horrorPlayerCamera != null
            ? horrorPlayerCamera
            : (Camera.main != null ? Camera.main.transform : null);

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
                if (toPlayer.sqrMagnitude > rangeSqr) continue;

                Vector3 dir = eye.InverseTransformDirection(toPlayer).normalized;
                dir.z = Mathf.Max(0.35f, dir.z);
                dir.Normalize();

                pupil.localPosition = Vector3.Lerp(
                    pupil.localPosition, dir * 0.47f, Time.deltaTime * 10f);
                pupil.localRotation = Quaternion.LookRotation(dir, Vector3.up);
            }
        }
    }

    private void OnPortraitRevealed(Vector3 position)
    {
        if (blackoutOnReveal)
        {
            for (int i = 0; i < horrorLights.Count; i++)
            {
                HorrorLight h = horrorLights[i];
                if (h == null || h.light == null) continue;
                if (Vector3.Distance(h.light.transform.position, position) < 12f)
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

    private void PrepareMaterials()
    {
        eyeMaterial = pupilMaterial = demonEyeMaterial = demonPupilMaterial = null;
        frameMaterial = darkMetalMaterial = webMaterial = null;
        generatedBloodTextMaterial = bloodSolidMaterial = null;
        handMaterials = new Material[2];
        splatMaterials = new Material[3];
        portraitMaterials = new Material[3];
        revealMaterials = new Material[3];

        if (useProceduralMaterials)
        {
            int size = Mathf.ClosestPowerOfTwo(Mathf.Clamp(proceduralTextureSize, 64, 1024));
            int seed = randomSeed != 0 ? randomSeed : 7;

            activeGround = MakeLit("Floor_Horror", Color.white,
                MakeFloorTexture(size, floorColor, seed), 0.18f, Color.black);

            activeWall = MakeLit("Wall_Horror", Color.white,
                MakeWallTexture(size, wallColor, seed + 1), 0.08f, Color.black);
            SetTiling(activeWall, new Vector2(0.5f, 0.5f));

            activeRoof = MakeLit("Roof_Horror", Color.white,
                MakeRoofTexture(size, roofColor, seed + 2), 0.05f, Color.black);
            SetTiling(activeRoof, new Vector2(0.5f, 0.5f));

            activeBaseboard = MakeLit("Baseboard_Horror",
                new Color(0.07f, 0.05f, 0.04f), null, 0.3f, Color.black);
        }
        else
        {
            activeGround = groundMaterial;
            activeWall = wallMaterial;
            activeRoof = roofMaterial;
            activeBaseboard = baseboardMaterial;
        }
    }

    private Material GetFrameMaterial()
    {
        if (frameMaterial == null)
            frameMaterial = MakeLit("Frame_Dark", new Color(0.13f, 0.085f, 0.045f), null, 0.35f, Color.black);
        return frameMaterial;
    }

    private Material GetDarkMetalMaterial()
    {
        if (darkMetalMaterial == null)
            darkMetalMaterial = MakeLit("Metal_Dark", new Color(0.05f, 0.045f, 0.04f), null, 0.45f, Color.black);
        return darkMetalMaterial;
    }

    private Material GetEyeMaterial()
    {
        if (eyeMaterial == null)
            eyeMaterial = MakeLit("Eye_White", eyeColor, null, 0.22f, eyeColor * 0.12f);
        return eyeMaterial;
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
            cache[variant] = MakeLit(reveal ? "PortraitReveal" : "Portrait", Color.white,
                MakePortraitTexture(variant, reveal), 0.12f, Color.black);
        return cache[variant];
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

    private static Texture2D NewTexture(int w, int h, string texName, TextureWrapMode wrap)
    {
        Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, true, false);
        t.name = texName;
        t.wrapMode = wrap;
        t.filterMode = FilterMode.Bilinear;
        t.anisoLevel = 4;
        return t;
    }

    private static void FinishTexture(Texture2D t, Color[] px)
    {
        t.SetPixels(px);
        t.Apply(true, true);
    }

    private Texture2D MakeWallTexture(int size, Color baseColor, int seed)
    {
        Texture2D tex = NewTexture(size, size, "Wall_Procedural", TextureWrapMode.Repeat);
        Color[] px = new Color[size * size];
        Color plasterBase = new Color(0.17f, 0.15f, 0.13f);
        Color moldColor = new Color(0.04f, 0.07f, 0.03f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;
                float v = y / (float)size;

                // Papel pintado a rayas con adorno
                float stripe = 0.5f + 0.5f * Mathf.Sin(u * Mathf.PI * 2f * 8f);
                float ornament = Mathf.Abs(Mathf.Sin(v * Mathf.PI * 2f * 4f) *
                                           Mathf.Sin(u * Mathf.PI * 2f * 8f));
                Color c = baseColor * (0.78f + 0.12f * stripe + 0.10f * ornament);

                // Manchas y suciedad
                float stain = Fbm(u, v, 3, 5, seed);
                c *= Mathf.Lerp(0.40f, 1.1f, stain);

                // Chorreras de humedad
                float streak = PNoise(u * 24f, v * 3f, 24, 3, seed + 7);
                streak = Mathf.SmoothStep(0.55f, 0.9f, streak);
                c *= 1f - streak * 0.5f;

                // Papel desprendido que deja ver el yeso
                float peel = Fbm(u, v, 4, 4, seed + 31);
                if (peel > 0.62f)
                {
                    float k = Mathf.Clamp01(Mathf.InverseLerp(0.62f, 0.70f, peel));
                    Color plaster = plasterBase * (0.7f + 0.5f * Fbm(u, v, 16, 2, seed + 5));
                    c = Color.Lerp(c, plaster, k);
                }

                // Moho
                float mold = Fbm(u, v, 5, 4, seed + 77);
                if (mold > 0.60f)
                    c = Color.Lerp(c, moldColor, Mathf.InverseLerp(0.60f, 0.75f, mold) * 0.85f);

                c *= 0.92f + 0.16f * Hash2(x, y, seed);
                c.a = 1f;
                px[y * size + x] = c;
            }
        }

        FinishTexture(tex, px);
        return tex;
    }

    private Texture2D MakeFloorTexture(int size, Color baseColor, int seed)
    {
        Texture2D tex = NewTexture(size, size, "Floor_Procedural", TextureWrapMode.Repeat);
        Color[] px = new Color[size * size];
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
                if (pv < 0.04f || pv > 0.96f) c *= 0.25f;
                float jointU = Hash2(plank, 2, seed);
                if (Mathf.Abs(u - jointU) < 0.004f ||
                    Mathf.Abs(u - Mathf.Repeat(jointU + 0.5f, 1f)) < 0.004f)
                    c *= 0.3f;

                // Suciedad y sangre seca
                float dirt = Fbm(u, v, 3, 5, seed + 3);
                c *= Mathf.Lerp(0.35f, 1.1f, dirt);

                float blood = Fbm(u, v, 2, 4, seed + 9);
                if (blood > 0.68f)
                    c = Color.Lerp(c, dried, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.68f, 0.76f, blood)) * 0.85f);

                c.a = 1f;
                px[y * size + x] = c;
            }
        }

        FinishTexture(tex, px);
        return tex;
    }

    private Texture2D MakeRoofTexture(int size, Color baseColor, int seed)
    {
        Texture2D tex = NewTexture(size, size, "Roof_Procedural", TextureWrapMode.Repeat);
        Color[] px = new Color[size * size];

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

                // Grietas
                float crack = Fbm(u, v, 6, 3, seed + 9);
                if (Mathf.Abs(crack - 0.5f) < 0.008f) c *= 0.15f;

                // Paneles
                if (Mathf.Abs(Mathf.Repeat(u * 2f, 1f) - 0.5f) > 0.485f) c *= 0.5f;
                if (Mathf.Abs(Mathf.Repeat(v * 2f, 1f) - 0.5f) > 0.485f) c *= 0.5f;

                c *= 0.92f + 0.16f * Hash2(x, y, seed);
                c.a = 1f;
                px[y * size + x] = c;
            }
        }

        FinishTexture(tex, px);
        return tex;
    }

    private Texture2D MakePortraitTexture(int variant, bool reveal)
    {
        const int w = 256;
        const int h = 320;
        int seed = 100 + variant * 37 + (reveal ? 500 : 0);
        Texture2D tex = NewTexture(w, h,
            (reveal ? "PortraitReveal_" : "Portrait_") + variant, TextureWrapMode.Clamp);
        Color[] px = new Color[w * h];

        Color[] skins =
        {
            new Color(0.56f, 0.58f, 0.50f),
            new Color(0.50f, 0.54f, 0.60f),
            new Color(0.62f, 0.56f, 0.40f)
        };
        Color skin = reveal ? new Color(0.42f, 0.44f, 0.40f) : skins[variant % 3];
        Color hairCol = new Color(0.035f, 0.028f, 0.022f);
        Color cloth = new Color(0.06f, 0.045f, 0.04f);
        Color bg = reveal ? new Color(0.16f, 0.02f, 0.02f) : new Color(0.08f, 0.06f, 0.045f);
        Color black = new Color(0.01f, 0.005f, 0.005f);
        Color tooth = new Color(0.66f, 0.62f, 0.46f);
        Color blood = new Color(0.36f, 0.01f, 0.012f);
        bool longHair = variant == 1;

        float headRx = reveal ? 0.21f : 0.16f + 0.01f * variant;
        float headRy = reveal ? 0.30f : 0.21f;
        float headCy = reveal ? 0.53f : 0.54f;
        float eyeY = reveal ? 0.60f : 0.585f;
        float eyeDx = reveal ? 0.10f : 0.09f;
        float sockRx = reveal ? 0.075f : 0.055f;
        float sockRy = reveal ? 0.07f : 0.04f;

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

                Color c = bg * Mathf.Lerp(0.5f, 1.4f, Fbm(nx, ny, 4, 4, seed));
                float vx = (nx - 0.5f) * 2f;
                float vy = (ny - 0.5f) * 2f;
                c *= 0.3f + 0.7f * (1f - Mathf.Clamp01((vx * vx + vy * vy) * 0.5f));

                // Cuerpo y cuello
                if (Ell(nx, ny, 0.5f, 0f, 0.38f, 0.30f) < 1f)
                    c = cloth * Mathf.Lerp(0.6f, 1.3f, Fbm(nx, ny, 10, 3, seed + 2));
                if (Mathf.Abs(nx - 0.5f) < 0.055f && ny < headCy - 0.12f && ny > 0.2f)
                    c = skin * 0.38f;

                // Pelo
                if (longHair && Ell(nx, ny, 0.5f, headCy - 0.12f, headRx + 0.07f, headRy + 0.14f) < 1f)
                    c = hairCol;
                if (Ell(nx, ny, 0.5f, headCy + 0.04f, headRx + 0.025f, headRy + 0.035f) < 1f)
                    c = hairCol * Mathf.Lerp(0.6f, 1.6f, Fbm(nx, ny, 24, 2, seed + 5));

                // Cara
                float fd = Ell(nx, ny, 0.5f, headCy, headRx, headRy);
                if (fd < 1f)
                {
                    float shade = 1f - 0.55f * fd;
                    float side = 0.7f + 0.6f * nx;
                    c = skin * shade * side * Mathf.Lerp(0.7f, 1.2f, Fbm(nx, ny, 14, 3, seed + 3));

                    // Cuencas hundidas
                    float s1 = Ell(nx, ny, 0.5f - eyeDx, eyeY, sockRx, sockRy);
                    float s2 = Ell(nx, ny, 0.5f + eyeDx, eyeY, sockRx, sockRy);
                    float sk = Mathf.Clamp01(1.7f - Mathf.Min(s1, s2));
                    c = Color.Lerp(c, black, sk * 0.97f);

                    // Mejillas hundidas
                    float ch = Mathf.Min(
                        Ell(nx, ny, 0.5f - 0.115f, headCy - 0.10f, 0.07f, 0.08f),
                        Ell(nx, ny, 0.5f + 0.115f, headCy - 0.10f, 0.07f, 0.08f));
                    c *= 1f - 0.4f * Mathf.Clamp01(1.4f - ch);

                    // Nariz
                    if (Mathf.Abs(nx - 0.5f) < 0.012f && ny < eyeY - 0.03f && ny > headCy - 0.13f)
                        c *= 0.7f;
                    float nos = Mathf.Min(
                        Ell(nx, ny, 0.485f, headCy - 0.13f, 0.016f, 0.012f),
                        Ell(nx, ny, 0.515f, headCy - 0.13f, 0.016f, 0.012f));
                    if (nos < 1f) c = Color.Lerp(c, black, 0.8f);

                    if (!reveal)
                    {
                        // Boca cosida: linea fina y torcida
                        float mouthY = headCy - 0.17f + 0.008f * Mathf.Sin((nx - 0.5f) * 40f);
                        if (Mathf.Abs(ny - mouthY) < 0.0055f && Mathf.Abs(nx - 0.5f) < 0.065f)
                            c = new Color(0.07f, 0.01f, 0.01f);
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
                                c = black;
                                float tz = Mathf.PingPong(nx * 34f, 1f);
                                float tz2 = Mathf.PingPong(nx * 34f + 0.5f, 1f);
                                if (ny > top - 0.055f * tz)
                                    c = tooth * Mathf.Lerp(0.6f, 1f, Hash2(x / 3, y / 3, seed));
                                else if (ny < bot + 0.045f * tz2)
                                    c = tooth * Mathf.Lerp(0.5f, 0.9f, Hash2(x / 3, y / 3, seed + 1));
                            }
                        }
                    }
                }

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

                // Pintura agrietada y suciedad
                float crack = Fbm(nx, ny, 7, 3, seed + 9);
                if (Mathf.Abs(crack - 0.5f) < 0.006f)
                    c = Color.Lerp(c, new Color(0.02f, 0.015f, 0.01f), 0.8f);
                c *= Mathf.Lerp(0.7f, 1.05f, Fbm(nx, ny, 3, 4, seed + 21));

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