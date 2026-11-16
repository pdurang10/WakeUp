using UnityEngine;

public class MazePathBuilder : MonoBehaviour
{
    [Header("Extremos")]
    public Transform start;   // Exit_Orphanage
    public Transform end;     // Maze_Entrance

    [Header("Curva")]
    public bool curved = true;
    [Tooltip("Cuanto se estira la curva al salir de la puerta (fraccion de la distancia total)")]
    [Range(0.1f, 1.5f)] public float startHandle = 0.4f;
    [Tooltip("Cuanto se estira la curva al llegar al laberinto")]
    [Range(0.1f, 1.5f)] public float endHandle = 0.4f;
    public bool flipStartDirection = false;
    public bool flipEndDirection = false;
    public float segmentLength = 1f;
    [Tooltip("Si esta marcado, el camino sube o baja suavemente hasta la altura del final")]
    public bool followEndHeight = false;

    [Header("Camino")]
    public float width = 3f;
    public float thickness = 0.3f;
    public Material groundMaterial;

    [Header("Muros laterales")]
    public bool buildWalls = true;
    public float wallHeight = 3f;
    public float wallThickness = 0.6f;
    public Material wallMaterial;

    const string RootName = "Path_Generated";
    const float Overlap = 1.25f;   // las piezas se solapan para no dejar huecos en las curvas

    void GetControlPoints(out Vector3 p0, out Vector3 p1, out Vector3 p2, out Vector3 p3)
    {
        p0 = start.position;
        p3 = end.position;
        if (!followEndHeight) p3.y = p0.y;

        Vector3 flat = p3 - p0; flat.y = 0f;
        float dist = flat.magnitude;

        if (!curved)
        {
            p1 = Vector3.Lerp(p0, p3, 1f / 3f);
            p2 = Vector3.Lerp(p0, p3, 2f / 3f);
            return;
        }

        Vector3 sDir = start.forward; sDir.y = 0f;
        Vector3 eDir = end.forward;   eDir.y = 0f;     // apunta desde el laberinto hacia fuera
        if (sDir.sqrMagnitude < 0.001f) sDir = flat;
        if (eDir.sqrMagnitude < 0.001f) eDir = -flat;
        sDir.Normalize(); eDir.Normalize();
        if (flipStartDirection) sDir = -sDir;
        if (flipEndDirection)   eDir = -eDir;

        p1 = p0 + sDir * (dist * startHandle);
        p2 = p3 + eDir * (dist * endHandle);
        p1.y = p0.y;
        p2.y = p3.y;
    }

    static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
    {
        float u = 1f - t;
        return u * u * u * a + 3f * u * u * t * b + 3f * u * t * t * c + t * t * t * d;
    }

    [ContextMenu("Build Path")]
    public void Build()
    {
        if (start == null || end == null) { Debug.LogError("[MazePath] Asigna 'Start' y 'End'."); return; }
        Clear();

        GetControlPoints(out Vector3 p0, out Vector3 p1, out Vector3 p2, out Vector3 p3);

        float approx = 0f; Vector3 prev = p0;
        for (int i = 1; i <= 40; i++)
        {
            Vector3 p = Bezier(p0, p1, p2, p3, i / 40f);
            approx += Vector3.Distance(prev, p); prev = p;
        }
        if (approx < 0.5f) { Debug.LogError("[MazePath] Los marcadores estan demasiado cerca."); return; }

        int seg = Mathf.Max(2, Mathf.CeilToInt(approx / Mathf.Max(0.25f, segmentLength)));

        var root = new GameObject(RootName).transform;
        root.SetParent(transform, true);

        for (int i = 0; i < seg; i++)
        {
            Vector3 a = Bezier(p0, p1, p2, p3, i / (float)seg);
            Vector3 b = Bezier(p0, p1, p2, p3, (i + 1) / (float)seg);
            Vector3 d = b - a;
            float len = d.magnitude;
            if (len < 0.01f) continue;

            Quaternion rot = Quaternion.LookRotation(d, Vector3.up);
            Vector3 mid = (a + b) * 0.5f;
            Vector3 right = rot * Vector3.right;
            Vector3 up = rot * Vector3.up;

            Piece("Ground_" + i, root, mid - up * (thickness * 0.5f), rot,
                  new Vector3(width, thickness, len * Overlap), groundMaterial);

            if (buildWalls)
            {
                float off = width * 0.5f + wallThickness * 0.5f;
                Vector3 size = new Vector3(wallThickness, wallHeight, len * Overlap);
                Piece("Wall_L_" + i, root, mid - right * off + up * (wallHeight * 0.5f), rot, size, wallMaterial);
                Piece("Wall_R_" + i, root, mid + right * off + up * (wallHeight * 0.5f), rot, size, wallMaterial);
            }
        }
        Debug.Log($"[MazePath] Camino creado: {approx:F1} m, {seg} tramos.");
    }

    [ContextMenu("Clear Path")]
    public void Clear()
    {
        var old = transform.Find(RootName);
        if (old == null) return;
        if (Application.isPlaying) Destroy(old.gameObject);
        else DestroyImmediate(old.gameObject);
    }

    void Piece(string name, Transform parent, Vector3 pos, Quaternion rot, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, true);
        go.transform.SetPositionAndRotation(pos, rot);
        go.transform.localScale = scale;
        if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }

    void OnDrawGizmosSelected()
    {
        if (start == null || end == null) return;
        GetControlPoints(out Vector3 p0, out Vector3 p1, out Vector3 p2, out Vector3 p3);

        Gizmos.color = Color.yellow;
        Vector3 prev = p0;
        for (int i = 1; i <= 40; i++)
        {
            Vector3 p = Bezier(p0, p1, p2, p3, i / 40f);
            Gizmos.DrawLine(prev, p); prev = p;
        }
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(p0, p1); Gizmos.DrawLine(p3, p2);
        Gizmos.DrawSphere(p1, 0.2f); Gizmos.DrawSphere(p2, 0.2f);
    }
}