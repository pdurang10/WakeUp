using UnityEngine;

/// <summary>
/// Haz de luz rectangular del proyector hacia la pantalla.
/// Ponlo en FilmProjector.
/// </summary>
public class ProjectorBeam : MonoBehaviour
{
    [Header("Referencias")]
    public Light projectorLight;      // ProjectorLight
    public Transform lensPoint;       // LensPoint
    public Renderer screen;           // ProjectorCloth
    public Material beamMaterial;     // material transparente aditivo

    [Header("Tamaño del haz en la pantalla (0 = automático)")]
    public float beamWidth = 0f;
    public float beamHeight = 0f;
    public float sizeMultiplier = 1f;

    [Header("Posición del rectángulo en la pantalla")]
    [Tooltip("Opcional: objeto vacío que marca el centro del rectángulo")]
    public Transform aimTarget;
    [Tooltip("Desplazamiento en metros: X = derecha/izquierda, Y = arriba/abajo")]
    public Vector2 targetOffset = Vector2.zero;

    [Header("Ajustes")]
    [Range(0f, 1f)] public float beamOpacity = 0.35f;
    public bool beamOn = true;
    [Range(0f, 0.2f)] public float flicker = 0.05f;

    GameObject beam;
    Texture2D cookie;
    float baseIntensity;

    Vector3 BaseCenter => aimTarget ? aimTarget.position : screen.bounds.center;

    // Centro del rectángulo (con el desplazamiento aplicado)
    Vector3 Center
    {
        get
        {
            GetAxes(out var r, out var u);
            return BaseCenter + r * targetOffset.x + u * targetOffset.y;
        }
    }

    Vector3 Dir => Center - lensPoint.position;

    void GetAxes(out Vector3 right, out Vector3 up)
    {
        Vector3 d = (BaseCenter - lensPoint.position).normalized;
        right = Vector3.Cross(Vector3.up, d).normalized;
        up = Vector3.Cross(d, right);
    }

    // Ancho y alto del rectángulo proyectado sobre la pantalla
    Vector2 Size()
    {
        GetAxes(out var r, out var u);
        var b = screen.bounds;
        float minR = float.MaxValue, maxR = float.MinValue, minU = float.MaxValue, maxU = float.MinValue;
        for (int i = 0; i < 8; i++)
        {
            Vector3 o = new Vector3(((i & 1) == 0 ? -1 : 1) * b.extents.x,
                                    ((i & 2) == 0 ? -1 : 1) * b.extents.y,
                                    ((i & 4) == 0 ? -1 : 1) * b.extents.z);
            float pr = Vector3.Dot(o, r), pu = Vector3.Dot(o, u);
            minR = Mathf.Min(minR, pr); maxR = Mathf.Max(maxR, pr);
            minU = Mathf.Min(minU, pu); maxU = Mathf.Max(maxU, pu);
        }
        float w = beamWidth > 0f ? beamWidth : maxR - minR;
        float h = beamHeight > 0f ? beamHeight : maxU - minU;
        return new Vector2(w, h) * sizeMultiplier;
    }

    [ContextMenu("Apuntar luz a la pantalla")]
    void AimLight()
    {
        if (!projectorLight || !lensPoint || !screen) return;
        Vector2 s = Size();
        float len = Dir.magnitude;
        projectorLight.type = LightType.Spot;
        projectorLight.transform.position = lensPoint.position;
        projectorLight.transform.rotation = Quaternion.LookRotation(Dir);
        projectorLight.spotAngle = Mathf.Clamp(2f * Mathf.Atan(Mathf.Max(s.x, s.y) * 0.5f / len) * Mathf.Rad2Deg, 1f, 179f);
        projectorLight.range = len * 1.3f;
    }

    void Start()
    {
        if (!projectorLight || !lensPoint || !screen) { Debug.LogWarning("ProjectorBeam: faltan referencias", this); return; }
        AimLight();
        Vector2 s = Size();
        cookie = MakeCookie(s.x, s.y);
        projectorLight.cookie = cookie;
        baseIntensity = projectorLight.intensity;
        BuildBeam(s.x, s.y);
        Apply();
    }

    void Update()
    {
        if (!projectorLight) return;
        if (projectorLight.enabled != beamOn ||
            (beam != null && beam.activeSelf != beamOn))
        {
            Apply();
        }
        if (beamOn && flicker > 0f)
            projectorLight.intensity = baseIntensity * (1f + (Mathf.PerlinNoise(Time.time * 18f, 0f) - 0.5f) * 2f * flicker);
    }

    void Apply()
    {
        projectorLight.enabled = beamOn;
        if (beam) beam.SetActive(beamOn);
    }

    // Máscara rectangular para que el foco redondo solo ilumine un rectángulo
    Texture2D MakeCookie(float w, float h)
    {
        float m = Mathf.Max(w, h), fx = w / m, fy = h / m;
        const int S = 256;
        var t = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float nx = (x + 0.5f) / S * 2f - 1f, ny = (y + 0.5f) / S * 2f - 1f;
                px[y * S + x] = (Mathf.Abs(nx) <= fx && Mathf.Abs(ny) <= fy) ? Color.white : Color.black;
            }
        t.SetPixels(px);
        t.Apply();
        return t;
    }

    void BuildBeam(float w, float h)
    {
        float len = Dir.magnitude, hw = w * 0.5f, hh = h * 0.5f;
        var v = new Vector3[5]
        {
            Vector3.zero,
            new Vector3(-hw, -hh, len), new Vector3(hw, -hh, len),
            new Vector3(hw, hh, len),   new Vector3(-hw, hh, len)
        };
        float aStart = 0.25f * beamOpacity, aEnd = 0.02f * beamOpacity;
        var c = new Color[5]
        {
            new Color(1, 1, 1, aStart), new Color(1, 1, 1, aEnd), new Color(1, 1, 1, aEnd),
            new Color(1, 1, 1, aEnd), new Color(1, 1, 1, aEnd)
        };
        var t = new int[4 * 6];
        for (int i = 0; i < 4; i++)
        {
            int a = i + 1, b = (i + 1) % 4 + 1;
            t[i * 6] = 0; t[i * 6 + 1] = a; t[i * 6 + 2] = b;
            t[i * 6 + 3] = 0; t[i * 6 + 4] = b; t[i * 6 + 5] = a;
        }
        var mesh = new Mesh { name = "ProjectorBeam", vertices = v, colors = c, triangles = t };
        mesh.RecalculateBounds();

        beam = new GameObject("ProjectorBeam");
        beam.transform.SetPositionAndRotation(lensPoint.position, Quaternion.LookRotation(Dir));
        beam.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = beam.AddComponent<MeshRenderer>();
        mr.sharedMaterial = beamMaterial;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
    }

    // Vista previa en el editor
    void OnDrawGizmosSelected()
    {
        if (!lensPoint || !screen) return;
        Vector2 s = Size();
        GetAxes(out var r, out var u);
        Vector3 start = lensPoint.position, end = Center;
        Vector3 a = end + r * s.x * 0.5f + u * s.y * 0.5f, b = end - r * s.x * 0.5f + u * s.y * 0.5f;
        Vector3 c = end - r * s.x * 0.5f - u * s.y * 0.5f, d = end + r * s.x * 0.5f - u * s.y * 0.5f;
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(start, a); Gizmos.DrawLine(start, b); Gizmos.DrawLine(start, c); Gizmos.DrawLine(start, d);
        Gizmos.DrawLine(a, b); Gizmos.DrawLine(b, c); Gizmos.DrawLine(c, d); Gizmos.DrawLine(d, a);
    }

    void OnDestroy()
    {
        if (beam) Destroy(beam);
        if (cookie) Destroy(cookie);
    }
}