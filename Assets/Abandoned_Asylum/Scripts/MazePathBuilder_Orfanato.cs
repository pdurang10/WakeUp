using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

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
    [Tooltip("Longitud de la transición en la que el pasillo cambia de anchura antes de llegar al laberinto.")]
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

    [Header("Luces del techo")]
    public bool buildLights = true;
    public GameObject lightPrefab;
    [Min(0.5f)] public float lightSpacing = 5f;
    [Min(0f)] public float lightHeight = 0.3f;
    [Min(0f)] public float lightIntensity = 2f;
    [Min(0.1f)] public float lightRange = 8f;
    public Color lightColor = new Color(1f, 0.85f, 0.65f);
    public LightShadows lightShadows = LightShadows.None;

    [Header("Zocalos")]
    public bool buildBaseboards = true;
    [Min(0.05f)] public float baseboardHeight = 0.35f;
    [Min(0.01f)] public float baseboardDepth = 0.12f;
    public Material baseboardMaterial;

    [Header("Cuadros y decoracion de pared")]
    public bool buildDecorations = true;
    [Tooltip("Prefabs con la cara frontal orientada hacia su eje local Z positivo.")]
    public GameObject[] wallDecorations;
    [Min(0.5f)] public float decorationSpacing = 4f;
    [Min(0.1f)] public float decorationHeight = 1.8f;
    [Min(0f)] public float decorationOffset = 0.03f;
    public bool decorationsBothSides = true;
    public bool alternateDecorationSides = false;

    [Header("Apliques de pared")]
    public bool buildWallSconces = true;
    public GameObject wallSconcePrefab;
    [Min(0.5f)] public float wallSconceSpacing = 6f;
    [Min(0.1f)] public float sconceHeight = 2.2f;
    [Min(0f)] public float sconceOffset = 0.08f;
    public bool sconcesBothSides = true;
    [Min(0f)] public float sconceIntensity = 1.5f;
    [Min(0.1f)] public float sconceRange = 6f;
    public Color sconceColor = new Color(1f, 0.72f, 0.42f);
    public LightShadows sconceShadows = LightShadows.None;

    [Header("Calidad de curva")]
    [Tooltip("Muestreo maximo de la curva. Valores menores producen curvas mas suaves y mallas mas densas.")]
    [Min(0.1f)] public float meshSampleSpacing = 0.35f;

    private const string RootName = "Path_Generated";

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
            // Cada quad usa los vertices a, b, c, d y dos triangulos:
            // (a,b,c) y (b,d,c). Para invertir la cara NO hay que intercambiar
            // b y d (eso cruza la diagonal y deforma el quad); hay que invertir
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

    [ContextMenu("Build Path")]
    public void Build()
    {
        if (start == null || end == null)
        {
            Debug.LogError("[MazePath] Asigna Start y End.");
            return;
        }

        Clear();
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

        float sampleStep = Mathf.Max(0.1f, Mathf.Min(segmentLength, meshSampleSpacing));
        int sampleCount = Mathf.Max(2, Mathf.CeilToInt(approx / sampleStep));

        GameObject rootObject = new GameObject(RootName);
        Transform root = rootObject.transform;
        root.SetParent(transform, true);

        List<PathSample> samples = BuildSamples(
            p0, p1, p2, p3, sampleCount);

        // Mallas continuas: una sola superficie para cada elemento, sin cubos
        // independientes que puedan separarse al girar.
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

        Debug.Log("[MazePath] Camino continuo creado: " +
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
        CreateMeshObject("Ground_Continuous", root, mesh, groundMaterial);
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
                         root, mesh, wallMaterial);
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
        float topY = wallHeight + roofThickness;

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

        CreateMeshObject("Roof_Continuous", root, mesh, roofMaterial);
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
                         root, mesh, baseboardMaterial);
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

        // Conserva la colision que antes proporcionaban los cubos.
        MeshCollider meshCollider = go.AddComponent<MeshCollider>();
        meshCollider.sharedMesh = mesh;
        meshCollider.convex = false;
        meshCollider.cookingOptions = MeshColliderCookingOptions.CookForFasterSimulation;
    }

    private void PlaceDecorationsAndLights(Transform root, List<PathSample> s)
    {
        float nextCeilingLight = Mathf.Max(0.5f, lightSpacing);
        float nextDecoration = Mathf.Max(0.5f, decorationSpacing);
        float nextSconce = Mathf.Max(0.5f, wallSconceSpacing);

        int decorationIndex = 0;
        int sconceIndex = 0;
        int ceilingIndex = 0;

        for (int i = 1; i < s.Count; i++)
        {
            PathSample p = s[i];

            if (buildLights && p.distance >= nextCeilingLight)
            {
                Vector3 position = p.position +
                    Vector3.up * (wallHeight - lightHeight);
                CreateCeilingLight(root, position,
                    Quaternion.LookRotation(p.forward, Vector3.up), ceilingIndex++);
                nextCeilingLight += Mathf.Max(0.5f, lightSpacing);
            }

            if (buildDecorations && buildWalls &&
                wallDecorations != null && wallDecorations.Length > 0 &&
                p.distance >= nextDecoration)
            {
                int side = alternateDecorationSides
                    ? ((decorationIndex % 2 == 0) ? -1 : 1) : -1;

                CreateDecoration(root, p, side, decorationIndex);

                if (decorationsBothSides && !alternateDecorationSides)
                    CreateDecoration(root, p, 1, decorationIndex);

                decorationIndex++;
                nextDecoration += Mathf.Max(0.5f, decorationSpacing);
            }

            if (buildWallSconces && buildWalls && p.distance >= nextSconce)
            {
                CreateWallSconce(root, p, -1, sconceIndex);

                if (sconcesBothSides)
                    CreateWallSconce(root, p, 1, sconceIndex);

                sconceIndex++;
                nextSconce += Mathf.Max(0.5f, wallSconceSpacing);
            }
        }
    }

    private void CreateCeilingLight(
        Transform root, Vector3 position, Quaternion rotation, int index)
    {
        if (lightPrefab != null)
        {
            GameObject instance = Instantiate(lightPrefab, position, rotation, root);
            instance.name = "CeilingLight_" + index;
            return;
        }

        GameObject go = new GameObject("CeilingLight_" + index);
        go.transform.SetParent(root, true);
        go.transform.SetPositionAndRotation(position, rotation);

        Light point = go.AddComponent<Light>();
        point.type = LightType.Point;
        point.color = lightColor;
        point.intensity = lightIntensity;
        point.range = lightRange;
        point.shadows = lightShadows;
    }

    private void CreateDecoration(Transform root, PathSample p, int side, int index)
    {
        GameObject prefab = wallDecorations[index % wallDecorations.Length];
        if (prefab == null) return;

        Vector3 inward = -p.right * side;
        Vector3 position = p.position
            + p.right * (side * p.width * 0.5f)
            + inward * decorationOffset
            + Vector3.up * decorationHeight;

        Quaternion rotation = Quaternion.LookRotation(inward, Vector3.up);
        GameObject instance = Instantiate(prefab, position, rotation, root);
        instance.name = "Decoration_" + (side < 0 ? "L_" : "R_") + index;
    }

    private void CreateWallSconce(Transform root, PathSample p, int side, int index)
    {
        Vector3 inward = -p.right * side;
        Vector3 position = p.position
            + p.right * (side * p.width * 0.5f)
            + inward * sconceOffset
            + Vector3.up * sconceHeight;

        Quaternion rotation = Quaternion.LookRotation(inward, Vector3.up);

        if (wallSconcePrefab != null)
        {
            GameObject instance = Instantiate(
                wallSconcePrefab, position, rotation, root);
            instance.name = "WallSconce_" + (side < 0 ? "L_" : "R_") + index;
            return;
        }

        GameObject sconce = new GameObject(
            "WallSconce_" + (side < 0 ? "L_" : "R_") + index);
        sconce.transform.SetParent(root, true);
        sconce.transform.SetPositionAndRotation(position, rotation);

        CreatePrimitivePart("Sconce_Plate", PrimitiveType.Cube, sconce.transform,
            new Vector3(0f, 0f, -0.045f), Vector3.zero,
            new Vector3(0.18f, 0.32f, 0.07f));
        CreatePrimitivePart("Sconce_Arm", PrimitiveType.Cylinder, sconce.transform,
            new Vector3(0f, 0.015f, 0.09f), new Vector3(90f, 0f, 0f),
            new Vector3(0.045f, 0.12f, 0.045f));
        CreatePrimitivePart("Sconce_Bulb", PrimitiveType.Sphere, sconce.transform,
            new Vector3(0f, 0.12f, 0.16f), Vector3.zero,
            new Vector3(0.12f, 0.16f, 0.12f));

        GameObject lightObject = new GameObject("Sconce_PointLight");
        lightObject.transform.SetParent(sconce.transform, false);
        lightObject.transform.localPosition = new Vector3(0f, 0.12f, 0.22f);

        Light point = lightObject.AddComponent<Light>();
        point.type = LightType.Point;
        point.color = sconceColor;
        point.intensity = sconceIntensity;
        point.range = sconceRange;
        point.shadows = sconceShadows;
    }

    private static GameObject CreatePrimitivePart(
        string partName, PrimitiveType type, Transform parent,
        Vector3 localPosition, Vector3 localEuler, Vector3 localScale)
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
        return part;
    }

    [ContextMenu("Clear Path")]
    public void Clear()
    {
        Transform old = transform.Find(RootName);
        if (old == null) return;

        if (Application.isPlaying)
            Destroy(old.gameObject);
        else
            DestroyImmediate(old.gameObject);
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
