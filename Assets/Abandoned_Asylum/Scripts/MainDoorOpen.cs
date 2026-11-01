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
    public bool splitInTwoLeaves = true;
    [Range(30f, 100f)] public float openAngle = 90f;
    public float speed = 120f;
    public float interactDistance = 2.5f;
    public bool startLocked = false;
    public bool openAwayFromPlayer = true;
    public bool flipFixedDirection = false;

    [Header("Evitar paredes")]
    [Tooltip("Metros que se mete la bisagra hacia el centro del hueco")]
    public float hingeInset = 0.08f;
    [Tooltip("Frena la hoja si va a chocar con algo")]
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

        Transform t = door.transform;
        Bounds b = mesh.bounds;
        bool widthIsX = b.size.x >= b.size.z;
        Vector3 widthLocal = widthIsX ? Vector3.right : Vector3.forward;
        normalWorld = t.TransformDirection(widthIsX ? Vector3.forward : Vector3.right).normalized;
        doorCenter = t.TransformPoint(b.center);
        reach = interactDistance + (widthIsX ? b.size.x : b.size.z) * 0.5f * t.lossyScale.x;

        bool split = splitInTwoLeaves;
        if (split && !mesh.isReadable)
        {
            Debug.LogWarning("[MainDoor] La malla no tiene Read/Write: la puerta girara entera.");
            split = false;
        }

        if (split)
        {
            float mid = widthIsX ? b.center.x : b.center.z;
            leaves.Add(MakeLeaf(BuildHalf(mesh, true, mid, widthIsX), true, mr, t, widthIsX, widthLocal));
            leaves.Add(MakeLeaf(BuildHalf(mesh, false, mid, widthIsX), false, mr, t, widthIsX, widthLocal));
        }
        else leaves.Add(MakeLeaf(mesh, true, mr, t, widthIsX, widthLocal));

        mr.enabled = false;
        if (col != null) col.enabled = false;
    }

    Mesh BuildHalf(Mesh src, bool wantMin, float mid, bool widthIsX)
    {
        var v = src.vertices;
        var m = new Mesh { name = src.name + (wantMin ? "_A" : "_B"), indexFormat = src.indexFormat };
        m.vertices = v; m.normals = src.normals; m.tangents = src.tangents;
        m.uv = src.uv; m.uv2 = src.uv2; m.uv3 = src.uv3; m.colors = src.colors;
        m.subMeshCount = src.subMeshCount;
        for (int s = 0; s < src.subMeshCount; s++)
        {
            var tris = src.GetTriangles(s);
            var keep = new List<int>();
            for (int i = 0; i < tris.Length; i += 3)
            {
                Vector3 c = (v[tris[i]] + v[tris[i + 1]] + v[tris[i + 2]]) / 3f;
                float a = widthIsX ? c.x : c.z;
                if ((a < mid) == wantMin) { keep.Add(tris[i]); keep.Add(tris[i + 1]); keep.Add(tris[i + 2]); }
            }
            m.SetTriangles(keep, s);
        }
        m.RecalculateBounds();
        return m;
    }

    Leaf MakeLeaf(Mesh m, bool hingeAtMin, MeshRenderer src, Transform t, bool widthIsX, Vector3 widthLocal)
    {
        Bounds b = m.bounds;
        float scale = Mathf.Max(0.0001f, t.lossyScale.x);
        float inset = hingeInset / scale;

        Vector3 h = b.center; h.y = b.min.y;
        float edge = hingeAtMin ? (widthIsX ? b.min.x : b.min.z) : (widthIsX ? b.max.x : b.max.z);
        edge += hingeAtMin ? inset : -inset;           // bisagra hacia dentro del hueco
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
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterials = src.sharedMaterials;
        r.shadowCastingMode = src.shadowCastingMode;
        r.receiveShadows = src.receiveShadows;
        r.lightmapIndex = src.lightmapIndex;
        r.lightmapScaleOffset = src.lightmapScaleOffset;
        r.realtimeLightmapIndex = src.realtimeLightmapIndex;
        r.realtimeLightmapScaleOffset = src.realtimeLightmapScaleOffset;
        var mc = go.AddComponent<MeshCollider>();
        mc.sharedMesh = m;
        ignore.Add(mc);

        float w = (widthIsX ? b.size.x : b.size.z) * scale - hingeInset;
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
            if (stopOnObstacle && opening && Blocked(l, next))
            {
                l.target = l.current;   // se queda donde esta
                next = l.current;
            }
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