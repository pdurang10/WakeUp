/*using System;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class MainDoorOpen : MonoBehaviour
{
    [Header("Referencias")]
    public GameObject door;          // arrastra aquí MainDoor
    public Mesh doorMeshOverride;    // opcional
    public Transform player;         // vacío = busca el tag "Player"

    [Header("Ajustes")]
    [Range(30f, 100f)] public float openAngle = 90f;
    public float speed = 120f;
    public float interactDistance = 2.5f;
    public bool startLocked = false;
    public bool openAwayFromPlayer = true;
    public bool flipFixedDirection = false;

    [Header("Marco y bisagras")]
    [Tooltip("Una pieza que ocupe más de esta fracción del ancho se considera marco (fijo)")]
    [Range(0.5f, 1f)] public float frameWidthFraction = 0.98f;
    [Tooltip("Piezas anchas y más bajas que esto (umbral, listón del suelo) se quedan fijas")]
    public float fixedFlatHeight = 0.2f;
    [Tooltip("Por encima de esta fracción de la altura total (el cristal del arco) todo queda fijo")]
    [Range(0.3f, 1f)] public float leafHeightFraction = 0.72f;
    public float hingeInset = 0.02f;
    public bool stopOnObstacle = true;

    class Leaf
    {
        public Transform pivot; public Quaternion baseRot; public Vector3 freeDir;
        public float current, target, width;
    }

    readonly List<Leaf> leaves = new List<Leaf>();
    readonly HashSet<Collider> ignore = new HashSet<Collider>();
    static readonly float[] rayHeights = { 0.3f, 1.2f, 2.0f };
    Vector3 doorCenter, normalWorld;
    float reach;
    bool locked, open, near;

    void Start()
    {
        if (door == null) { Debug.LogError("[MainDoor] Falta asignar 'Door'."); enabled = false; return; }
        locked = startLocked;
        if (player == null) { var p = GameObject.FindGameObjectWithTag("Player"); if (p) player = p.transform; }

        var mr = door.GetComponent<MeshRenderer>();
        var col = door.GetComponent<MeshCollider>();
        Mesh mesh = doorMeshOverride != null ? doorMeshOverride : (col != null ? col.sharedMesh : null);
        if (mr == null || mesh == null) { Debug.LogError("[MainDoor] No encuentro MeshRenderer o la malla original."); enabled = false; return; }
        if (!mesh.isReadable) { Debug.LogError("[MainDoor] Activa Read/Write en el modelo de la puerta."); enabled = false; return; }

        Transform t = door.transform;
        Bounds total = mesh.bounds;
        bool widthIsX = total.size.x >= total.size.z;
        Vector3 widthLocal = widthIsX ? Vector3.right : Vector3.forward;
        normalWorld = t.TransformDirection(widthIsX ? Vector3.forward : Vector3.right).normalized;
        doorCenter = t.TransformPoint(total.center);
        float totalW = widthIsX ? total.size.x : total.size.z;
        reach = interactDistance + totalW * 0.5f * t.lossyScale.x;

        // Línea de corte en altura: por encima = fijo (cristal del arco)
        float cutY = total.min.y + total.size.y * leafHeightFraction;
        Debug.Log($"[MainDoor] Altura total {total.size.y:F2}. Linea de corte (local Y) = {cutY:F2}. Lo que queda por encima no se mueve.");

        // --- Detectar piezas sueltas (islas) ---
        Vector3[] v = mesh.vertices;
        int[] isl = ComputeIslands(mesh, v);
        var bounds = new Dictionary<int, Bounds>();
        for (int s = 0; s < mesh.subMeshCount; s++)
        {
            var tr = mesh.GetTriangles(s);
            for (int i = 0; i < tr.Length; i++)
            {
                int id = isl[tr[i]];
                if (!bounds.ContainsKey(id)) bounds[id] = new Bounds(v[tr[i]], Vector3.zero);
                else { var bb = bounds[id]; bb.Encapsulate(v[tr[i]]); bounds[id] = bb; }
            }
        }

        var frame = new HashSet<int>();
        float lo = float.MaxValue, hi = float.MinValue;
        foreach (var kv in bounds)
        {
            float w = widthIsX ? kv.Value.size.x : kv.Value.size.z;
            bool isFlatStrip = kv.Value.size.y < fixedFlatHeight && w > totalW * 0.5f;
            bool isFrame = w >= totalW * frameWidthFraction || isFlatStrip;
            if (isFrame) frame.Add(kv.Key);
            Debug.Log($"[MainDoor] Pieza {kv.Key}: ancho {w:F2} de {totalW:F2}, alto {kv.Value.size.y:F2} -> {(isFrame ? "MARCO (fijo)" : "HOJA (se mueve)")}");
        }
        foreach (var kv in bounds)
        {
            if (frame.Contains(kv.Key)) continue;
            lo = Mathf.Min(lo, widthIsX ? kv.Value.min.x : kv.Value.min.z);
            hi = Mathf.Max(hi, widthIsX ? kv.Value.max.x : kv.Value.max.z);
        }

        if (frame.Count == bounds.Count)
        {
            Debug.LogWarning("[MainDoor] No pude separar el marco de las hojas: todo se ha considerado marco. Baja 'Frame Width Fraction'.");
            enabled = false; return;
        }
        if (bounds.Count == 1)
        {
            Debug.LogWarning("[MainDoor] La malla es una sola pieza: no se puede separar el marco.");
            enabled = false; return;
        }

        float mid = (lo + hi) * 0.5f;

        // --- Parte fija: marco + todo lo que esté por encima de la línea de corte ---
        Mesh fm = BuildMesh(mesh, v, isl, widthIsX, (id, a, y) => frame.Contains(id) || y >= cutY, "MainDoor_Fixed");
        var fgo = new GameObject("MainDoor_Frame_Fixed");
        fgo.layer = door.layer;
        fgo.transform.SetPositionAndRotation(t.position, t.rotation);
        fgo.transform.localScale = t.lossyScale;
        fgo.AddComponent<MeshFilter>().sharedMesh = fm;
        CopyRenderer(fgo.AddComponent<MeshRenderer>(), mr);
        var fc = fgo.AddComponent<MeshCollider>(); fc.sharedMesh = fm;
        ignore.Add(fc);

        // --- Hojas: solo por debajo de la línea de corte ---
        Mesh a1 = BuildMesh(mesh, v, isl, widthIsX, (id, a, y) => !frame.Contains(id) && y < cutY && a < mid, "MainDoor_A");
        Mesh b1 = BuildMesh(mesh, v, isl, widthIsX, (id, a, y) => !frame.Contains(id) && y < cutY && a >= mid, "MainDoor_B");
        if (a1.vertexCount > 0) leaves.Add(MakeLeaf(a1, true, mr, t, widthIsX, widthLocal));
        if (b1.vertexCount > 0) leaves.Add(MakeLeaf(b1, false, mr, t, widthIsX, widthLocal));

        mr.enabled = false;
        if (col != null) col.enabled = false;
    }

    int[] ComputeIslands(Mesh m, Vector3[] v)
    {
        int n = v.Length;
        var parent = new int[n];
        for (int i = 0; i < n; i++) parent[i] = i;
        int Find(int x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }
        void Union(int a, int b) { a = Find(a); b = Find(b); if (a != b) parent[a] = b; }

        var weld = new Dictionary<Vector3Int, int>();
        for (int i = 0; i < n; i++)
        {
            var k = new Vector3Int(Mathf.RoundToInt(v[i].x * 1000f), Mathf.RoundToInt(v[i].y * 1000f), Mathf.RoundToInt(v[i].z * 1000f));
            if (weld.TryGetValue(k, out int j)) Union(i, j); else weld[k] = i;
        }
        for (int s = 0; s < m.subMeshCount; s++)
        {
            var tr = m.GetTriangles(s);
            for (int i = 0; i < tr.Length; i += 3) { Union(tr[i], tr[i + 1]); Union(tr[i + 1], tr[i + 2]); }
        }
        var res = new int[n];
        for (int i = 0; i < n; i++) res[i] = Find(i);
        return res;
    }

    // keep(islandId, posicionAnchoLocal, alturaLocalY)
    Mesh BuildMesh(Mesh src, Vector3[] v, int[] isl, bool widthIsX, Func<int, float, float, bool> keep, string name)
    {
        var m = new Mesh { name = name, indexFormat = src.indexFormat };
        m.vertices = v; m.normals = src.normals; m.tangents = src.tangents;
        m.uv = src.uv; m.uv2 = src.uv2; m.uv3 = src.uv3; m.colors = src.colors;
        m.subMeshCount = src.subMeshCount;
        bool any = false; var bb = new Bounds();
        for (int s = 0; s < src.subMeshCount; s++)
        {
            var tris = src.GetTriangles(s);
            var list = new List<int>();
            for (int i = 0; i < tris.Length; i += 3)
            {
                Vector3 c = (v[tris[i]] + v[tris[i + 1]] + v[tris[i + 2]]) / 3f;
                float a = widthIsX ? c.x : c.z;
                if (!keep(isl[tris[i]], a, c.y)) continue;
                list.Add(tris[i]); list.Add(tris[i + 1]); list.Add(tris[i + 2]);
                for (int k = 0; k < 3; k++)
                {
                    if (!any) { bb = new Bounds(v[tris[i + k]], Vector3.zero); any = true; }
                    else bb.Encapsulate(v[tris[i + k]]);
                }
            }
            m.SetTriangles(list, s);
        }
        if (any) m.bounds = bb; else m.Clear();
        return m;
    }

    void CopyRenderer(MeshRenderer r, MeshRenderer src)
    {
        r.sharedMaterials = src.sharedMaterials;
        r.shadowCastingMode = src.shadowCastingMode;
        r.receiveShadows = src.receiveShadows;
        r.lightmapIndex = src.lightmapIndex;
        r.lightmapScaleOffset = src.lightmapScaleOffset;
        r.realtimeLightmapIndex = src.realtimeLightmapIndex;
        r.realtimeLightmapScaleOffset = src.realtimeLightmapScaleOffset;
    }

    Leaf MakeLeaf(Mesh m, bool hingeAtMin, MeshRenderer src, Transform t, bool widthIsX, Vector3 widthLocal)
    {
        Bounds b = m.bounds;
        float scale = Mathf.Max(0.0001f, t.lossyScale.x);
        float inset = hingeInset / scale;

        Vector3 h = b.center; h.y = b.min.y;
        float edge = hingeAtMin ? (widthIsX ? b.min.x : b.min.z) : (widthIsX ? b.max.x : b.max.z);
        edge += hingeAtMin ? inset : -inset;
        if (widthIsX) h.x = edge; else h.z = edge;

        var pivot = new GameObject("Hinge_" + m.name).transform;
        pivot.SetPositionAndRotation(t.TransformPoint(h), t.rotation);

        var go = new GameObject("Leaf_" + m.name);
        go.layer = door.layer;
        go.transform.SetParent(pivot, false);
        go.transform.position = t.position;
        go.transform.rotation = t.rotation;
        go.transform.localScale = t.lossyScale;

        go.AddComponent<MeshFilter>().sharedMesh = m;
        CopyRenderer(go.AddComponent<MeshRenderer>(), src);
        var mc = go.AddComponent<MeshCollider>();
        mc.sharedMesh = m;
        ignore.Add(mc);

        float w = (widthIsX ? b.size.x : b.size.z) * scale;
        return new Leaf
        {
            pivot = pivot,
            baseRot = pivot.rotation,
            width = Mathf.Max(0.1f, w),
            freeDir = t.TransformDirection(widthLocal * (hingeAtMin ? 1f : -1f)).normalized
        };
    }

    bool Blocked(Leaf l, float nextAngle)
    {
        Vector3 dir = Quaternion.Euler(0f, nextAngle, 0f) * l.freeDir;
        float len = l.width * 0.95f;
        foreach (float hgt in rayHeights)
        {
            Vector3 o = l.pivot.position + Vector3.up * hgt;
            if (Physics.Raycast(o, dir, out RaycastHit hit, len, ~0, QueryTriggerInteraction.Ignore))
            {
                if (ignore.Contains(hit.collider)) continue;
                if (player != null && hit.transform.IsChildOf(player)) continue;
                return true;
            }
        }
        return false;
    }

    void Update()
    {
        if (player != null)
        {
            Vector3 d = player.position - doorCenter; d.y = 0f;
            near = d.magnitude <= reach;
            if (near && InteractPressed())
            {
                if (locked) Debug.Log("[MainDoor] La puerta esta cerrada con llave.");
                else Toggle();
            }
        }

        foreach (var l in leaves)
        {
            float next = Mathf.MoveTowards(l.current, l.target, speed * Time.deltaTime);
            bool opening = Mathf.Abs(l.target) > Mathf.Abs(l.current);
            if (stopOnObstacle && opening && Blocked(l, next)) { l.target = l.current; next = l.current; }
            l.current = next;
            l.pivot.rotation = l.baseRot * Quaternion.Euler(0f, l.current, 0f);
        }
    }

    bool InteractPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.E);
#endif
    }

    public void Toggle()
    {
        open = !open;
        Vector3 away = normalWorld;
        if (openAwayFromPlayer && player != null)
            away = Vector3.Dot(normalWorld, player.position - doorCenter) > 0f ? -normalWorld : normalWorld;
        else if (flipFixedDirection) away = -normalWorld;

        foreach (var l in leaves)
        {
            float sign = Mathf.Sign(Vector3.Dot(Vector3.Cross(Vector3.up, l.freeDir), away));
            l.target = open ? openAngle * sign : 0f;
        }
    }

    public void Unlock() { locked = false; }
    public void Lock()   { locked = true; }

    void OnGUI()
    {
        if (near && !locked)
            GUI.Label(new Rect(Screen.width * 0.5f - 60, Screen.height * 0.7f, 140, 30), open ? "[E] Cerrar" : "[E] Abrir");
    }
}*/
using System;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class MainDoorOpen : MonoBehaviour
{
    [Header("Referencias")]
    public GameObject door;          // arrastra aquí MainDoor
    public Mesh doorMeshOverride;    // opcional
    public Transform player;         // vacío = busca el tag "Player"

    [Header("Ajustes")]
    [Range(30f, 100f)] public float openAngle = 90f;
    public float speed = 120f;
    public float interactDistance = 2.5f;
    public bool startLocked = false;
    public bool openAwayFromPlayer = true;
    public bool flipFixedDirection = false;

    [Header("Marco y bisagras")]
    [Tooltip("Una pieza que ocupe más de esta fracción del ancho se considera marco (fijo)")]
    [Range(0.5f, 1f)] public float frameWidthFraction = 0.98f;
    [Tooltip("Por encima de esta fracción de la altura total (el cristal del arco) todo queda fijo")]
    [Range(0.3f, 1f)] public float leafHeightFraction = 0.72f;
    [Tooltip("Piezas anchas y más bajas que esto (umbral, listón del suelo) se quedan fijas")]
    public float fixedFlatHeight = 0.2f;
    [Tooltip("Si está desmarcado, el cristal del arco no tiene collider y no te frena la cabeza")]
    public bool solidTransom = false;
    public float hingeInset = 0.02f;
    public bool stopOnObstacle = true;

    class Leaf
    {
        public Transform pivot; public Quaternion baseRot; public Vector3 freeDir;
        public float current, target, width;
    }

    readonly List<Leaf> leaves = new List<Leaf>();
    readonly HashSet<Collider> ignore = new HashSet<Collider>();
    static readonly float[] rayHeights = { 0.3f, 1.2f, 2.0f };
    Vector3 doorCenter, normalWorld;
    float reach;
    bool locked, open, near;

    void Start()
    {
        if (door == null) { Debug.LogError("[MainDoor] Falta asignar 'Door'."); enabled = false; return; }
        locked = startLocked;
        if (player == null) { var p = GameObject.FindGameObjectWithTag("Player"); if (p) player = p.transform; }

        var mr = door.GetComponent<MeshRenderer>();
        var col = door.GetComponent<MeshCollider>();
        Mesh mesh = doorMeshOverride != null ? doorMeshOverride : (col != null ? col.sharedMesh : null);
        if (mr == null || mesh == null) { Debug.LogError("[MainDoor] No encuentro MeshRenderer o la malla original."); enabled = false; return; }
        if (!mesh.isReadable) { Debug.LogError("[MainDoor] Activa Read/Write en el modelo de la puerta."); enabled = false; return; }

        Transform t = door.transform;
        Bounds total = mesh.bounds;
        bool widthIsX = total.size.x >= total.size.z;
        Vector3 widthLocal = widthIsX ? Vector3.right : Vector3.forward;
        normalWorld = t.TransformDirection(widthIsX ? Vector3.forward : Vector3.right).normalized;
        doorCenter = t.TransformPoint(total.center);
        float totalW = widthIsX ? total.size.x : total.size.z;
        reach = interactDistance + totalW * 0.5f * t.lossyScale.x;

        // Línea de corte en altura: por encima = fijo (cristal del arco)
        float cutY = total.min.y + total.size.y * leafHeightFraction;
        Debug.Log($"[MainDoor] Altura total {total.size.y:F2}. Linea de corte (local Y) = {cutY:F2}. Lo que queda por encima no se mueve.");

        // --- Detectar piezas sueltas (islas) ---
        Vector3[] v = mesh.vertices;
        int[] isl = ComputeIslands(mesh, v);
        var bounds = new Dictionary<int, Bounds>();
        for (int s = 0; s < mesh.subMeshCount; s++)
        {
            var tr = mesh.GetTriangles(s);
            for (int i = 0; i < tr.Length; i++)
            {
                int id = isl[tr[i]];
                if (!bounds.ContainsKey(id)) bounds[id] = new Bounds(v[tr[i]], Vector3.zero);
                else { var bb = bounds[id]; bb.Encapsulate(v[tr[i]]); bounds[id] = bb; }
            }
        }

        var frame = new HashSet<int>();
        float lo = float.MaxValue, hi = float.MinValue;
        foreach (var kv in bounds)
        {
            float w = widthIsX ? kv.Value.size.x : kv.Value.size.z;
            bool isFlatStrip = kv.Value.size.y < fixedFlatHeight && w > totalW * 0.5f;
            bool isFrame = w >= totalW * frameWidthFraction || isFlatStrip;
            if (isFrame) frame.Add(kv.Key);
            Debug.Log($"[MainDoor] Pieza {kv.Key}: ancho {w:F2} de {totalW:F2}, alto {kv.Value.size.y:F2} -> {(isFrame ? "MARCO (fijo)" : "HOJA (se mueve)")}");
        }
        foreach (var kv in bounds)
        {
            if (frame.Contains(kv.Key)) continue;
            lo = Mathf.Min(lo, widthIsX ? kv.Value.min.x : kv.Value.min.z);
            hi = Mathf.Max(hi, widthIsX ? kv.Value.max.x : kv.Value.max.z);
        }

        if (frame.Count == bounds.Count)
        {
            Debug.LogWarning("[MainDoor] No pude separar el marco de las hojas: todo se ha considerado marco. Baja 'Frame Width Fraction'.");
            enabled = false; return;
        }
        if (bounds.Count == 1)
        {
            Debug.LogWarning("[MainDoor] La malla es una sola pieza: no se puede separar el marco.");
            enabled = false; return;
        }

        float mid = (lo + hi) * 0.5f;

        // --- Parte fija: marco + todo lo que esté por encima de la línea de corte ---
        Mesh fm = BuildMesh(mesh, v, isl, widthIsX, (id, a, y) => frame.Contains(id) || y >= cutY, "MainDoor_Fixed");
        var fgo = new GameObject("MainDoor_Frame_Fixed");
        fgo.layer = door.layer;
        fgo.transform.SetPositionAndRotation(t.position, t.rotation);
        fgo.transform.localScale = t.lossyScale;
        fgo.AddComponent<MeshFilter>().sharedMesh = fm;
        CopyRenderer(fgo.AddComponent<MeshRenderer>(), mr);

        // Collider del arco: si solidTransom está desmarcado, el cristal de arriba no frena la cabeza
        Mesh colMesh = solidTransom
            ? fm
            : BuildMesh(mesh, v, isl, widthIsX, (id, a, y) => frame.Contains(id) && y < cutY, "MainDoor_FixedCol");
        var fc = fgo.AddComponent<MeshCollider>();
        fc.sharedMesh = colMesh;
        ignore.Add(fc);

        // --- Hojas: solo por debajo de la línea de corte ---
        Mesh a1 = BuildMesh(mesh, v, isl, widthIsX, (id, a, y) => !frame.Contains(id) && y < cutY && a < mid, "MainDoor_A");
        Mesh b1 = BuildMesh(mesh, v, isl, widthIsX, (id, a, y) => !frame.Contains(id) && y < cutY && a >= mid, "MainDoor_B");
        if (a1.vertexCount > 0) leaves.Add(MakeLeaf(a1, true, mr, t, widthIsX, widthLocal));
        if (b1.vertexCount > 0) leaves.Add(MakeLeaf(b1, false, mr, t, widthIsX, widthLocal));

        mr.enabled = false;
        if (col != null) col.enabled = false;
    }

    int[] ComputeIslands(Mesh m, Vector3[] v)
    {
        int n = v.Length;
        var parent = new int[n];
        for (int i = 0; i < n; i++) parent[i] = i;
        int Find(int x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }
        void Union(int a, int b) { a = Find(a); b = Find(b); if (a != b) parent[a] = b; }

        var weld = new Dictionary<Vector3Int, int>();
        for (int i = 0; i < n; i++)
        {
            var k = new Vector3Int(Mathf.RoundToInt(v[i].x * 1000f), Mathf.RoundToInt(v[i].y * 1000f), Mathf.RoundToInt(v[i].z * 1000f));
            if (weld.TryGetValue(k, out int j)) Union(i, j); else weld[k] = i;
        }
        for (int s = 0; s < m.subMeshCount; s++)
        {
            var tr = m.GetTriangles(s);
            for (int i = 0; i < tr.Length; i += 3) { Union(tr[i], tr[i + 1]); Union(tr[i + 1], tr[i + 2]); }
        }
        var res = new int[n];
        for (int i = 0; i < n; i++) res[i] = Find(i);
        return res;
    }

    // keep(islandId, posicionAnchoLocal, alturaLocalY)
    Mesh BuildMesh(Mesh src, Vector3[] v, int[] isl, bool widthIsX, Func<int, float, float, bool> keep, string name)
    {
        var m = new Mesh { name = name, indexFormat = src.indexFormat };
        m.vertices = v; m.normals = src.normals; m.tangents = src.tangents;
        m.uv = src.uv; m.uv2 = src.uv2; m.uv3 = src.uv3; m.colors = src.colors;
        m.subMeshCount = src.subMeshCount;
        bool any = false; var bb = new Bounds();
        for (int s = 0; s < src.subMeshCount; s++)
        {
            var tris = src.GetTriangles(s);
            var list = new List<int>();
            for (int i = 0; i < tris.Length; i += 3)
            {
                Vector3 c = (v[tris[i]] + v[tris[i + 1]] + v[tris[i + 2]]) / 3f;
                float a = widthIsX ? c.x : c.z;
                if (!keep(isl[tris[i]], a, c.y)) continue;
                list.Add(tris[i]); list.Add(tris[i + 1]); list.Add(tris[i + 2]);
                for (int k = 0; k < 3; k++)
                {
                    if (!any) { bb = new Bounds(v[tris[i + k]], Vector3.zero); any = true; }
                    else bb.Encapsulate(v[tris[i + k]]);
                }
            }
            m.SetTriangles(list, s);
        }
        if (any) m.bounds = bb; else m.Clear();
        return m;
    }

    void CopyRenderer(MeshRenderer r, MeshRenderer src)
    {
        r.sharedMaterials = src.sharedMaterials;
        r.shadowCastingMode = src.shadowCastingMode;
        r.receiveShadows = src.receiveShadows;
        r.lightmapIndex = src.lightmapIndex;
        r.lightmapScaleOffset = src.lightmapScaleOffset;
        r.realtimeLightmapIndex = src.realtimeLightmapIndex;
        r.realtimeLightmapScaleOffset = src.realtimeLightmapScaleOffset;
    }

    Leaf MakeLeaf(Mesh m, bool hingeAtMin, MeshRenderer src, Transform t, bool widthIsX, Vector3 widthLocal)
    {
        Bounds b = m.bounds;
        float scale = Mathf.Max(0.0001f, t.lossyScale.x);
        float inset = hingeInset / scale;

        Vector3 h = b.center; h.y = b.min.y;
        float edge = hingeAtMin ? (widthIsX ? b.min.x : b.min.z) : (widthIsX ? b.max.x : b.max.z);
        edge += hingeAtMin ? inset : -inset;
        if (widthIsX) h.x = edge; else h.z = edge;

        var pivot = new GameObject("Hinge_" + m.name).transform;
        pivot.SetPositionAndRotation(t.TransformPoint(h), t.rotation);

        var go = new GameObject("Leaf_" + m.name);
        go.layer = door.layer;
        go.transform.SetParent(pivot, false);
        go.transform.position = t.position;
        go.transform.rotation = t.rotation;
        go.transform.localScale = t.lossyScale;

        go.AddComponent<MeshFilter>().sharedMesh = m;
        CopyRenderer(go.AddComponent<MeshRenderer>(), src);
        var mc = go.AddComponent<MeshCollider>();
        mc.sharedMesh = m;
        ignore.Add(mc);

        float w = (widthIsX ? b.size.x : b.size.z) * scale;
        return new Leaf
        {
            pivot = pivot,
            baseRot = pivot.rotation,
            width = Mathf.Max(0.1f, w),
            freeDir = t.TransformDirection(widthLocal * (hingeAtMin ? 1f : -1f)).normalized
        };
    }

    bool Blocked(Leaf l, float nextAngle)
    {
        Vector3 dir = Quaternion.Euler(0f, nextAngle, 0f) * l.freeDir;
        float len = l.width * 0.95f;
        foreach (float hgt in rayHeights)
        {
            Vector3 o = l.pivot.position + Vector3.up * hgt;
            if (Physics.Raycast(o, dir, out RaycastHit hit, len, ~0, QueryTriggerInteraction.Ignore))
            {
                if (ignore.Contains(hit.collider)) continue;
                if (player != null && hit.transform.IsChildOf(player)) continue;
                return true;
            }
        }
        return false;
    }

    void Update()
    {
        if (player != null)
        {
            Vector3 d = player.position - doorCenter; d.y = 0f;
            near = d.magnitude <= reach;
            if (near && InteractPressed())
            {
                if (locked) Debug.Log("[MainDoor] La puerta esta cerrada con llave.");
                else Toggle();
            }
        }

        foreach (var l in leaves)
        {
            float next = Mathf.MoveTowards(l.current, l.target, speed * Time.deltaTime);
            bool opening = Mathf.Abs(l.target) > Mathf.Abs(l.current);
            if (stopOnObstacle && opening && Blocked(l, next)) { l.target = l.current; next = l.current; }
            l.current = next;
            l.pivot.rotation = l.baseRot * Quaternion.Euler(0f, l.current, 0f);
        }
    }

    bool InteractPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.E);
#endif
    }

    public void Toggle()
    {
        open = !open;
        Vector3 away = normalWorld;
        if (openAwayFromPlayer && player != null)
            away = Vector3.Dot(normalWorld, player.position - doorCenter) > 0f ? -normalWorld : normalWorld;
        else if (flipFixedDirection) away = -normalWorld;

        foreach (var l in leaves)
        {
            float sign = Mathf.Sign(Vector3.Dot(Vector3.Cross(Vector3.up, l.freeDir), away));
            l.target = open ? openAngle * sign : 0f;
        }
    }

    public void Unlock() { locked = false; }
    public void Lock()   { locked = true; }

    void OnGUI()
    {
        if (near && !locked)
            GUI.Label(new Rect(Screen.width * 0.5f - 60, Screen.height * 0.7f, 140, 30), open ? "[E] Cerrar" : "[E] Abrir");
    }
}