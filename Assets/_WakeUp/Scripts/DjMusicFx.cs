using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Trasera de DJ como en la escena de la autopista: arcos de neon, puntero,
/// altavoces que laten y luces. WingoNeonFx reutiliza sus herramientas.
/// Las coordenadas estan medidas sobre la malla de cada modelo.
/// </summary>
public class DjMusicFx : MonoBehaviour
{
    [SerializeField] protected float bpm = 128f;

    protected Transform body;
    protected SkinnedMeshRenderer skin;
    private Matrix4x4 bind;
    private readonly List<Object> created = new List<Object>();

    private readonly List<Material> arcs = new List<Material>();
    private readonly List<Transform> speakers = new List<Transform>();
    private readonly List<Material> trims = new List<Material>();
    private Transform needle;
    private readonly List<Light> glows = new List<Light>();

    protected static readonly Color Green = new Color(0.1f, 1f, 0.35f);
    protected static readonly Color Cyan = new Color(0.1f, 0.9f, 1f);
    protected static readonly Color Purple = new Color(0.8f, 0.15f, 1f);
    protected static readonly Color Orange = new Color(1f, 0.45f, 0.05f);

    private void Awake()
    {
        foreach (SkinnedMeshRenderer r in GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            int i = System.Array.FindIndex(r.bones, b => b != null && b.name == "Body");
            if (i < 0) continue;
            skin = r;
            body = r.bones[i];
            bind = r.sharedMesh.bindposes[i];
            break;
        }
        if (body == null) { Debug.LogWarning("No encuentro el hueso Body", this); return; }
        Build();
        Animate(0f);
    }

    // unscaledTime: se sigue moviendo con el juego en pausa (inventario)
    private void Update()
    {
        if (body == null) return;
        // El alcance depende del tamano actual (escena o visor)
        foreach (Light l in glows) l.range = 2f * body.lossyScale.x;
        Animate(Time.unscaledTime);
    }

    // Superficie trasera inclinada de DJ
    private static float Rear(float y) => -1.42f + (y - 0.95f) * 0.31f;
    private static readonly Quaternion Tilt = Quaternion.Euler(17f, 0f, 0f);

    protected virtual void Build()
    {
        // Arcos verdes y naranjas concentricos
        float[] radii = { 0.46f, 0.41f, 0.36f, 0.31f, 0.26f, 0.21f };
        for (int i = 0; i < radii.Length; i++)
        {
            Transform arc = Ring(new Vector3(0f, 1.17f, Rear(1.17f)), radii[i] - (i % 2 == 0 ? 0.03f : 0.015f),
                radii[i], 0f, 180f, Tilt, out Material m);
            arcs.Add(m);
        }

        // Columnas de altavoces: aro morado y centro turquesa
        Vector2[] spots = { new Vector2(0.34f, 1.55f), new Vector2(0.47f, 1.47f), new Vector2(0.55f, 1.39f),
            new Vector2(0.58f, 1.30f), new Vector2(0.61f, 1.21f), new Vector2(0.63f, 1.12f) };
        foreach (float side in new[] { -1f, 1f })
            foreach (Vector2 p in spots)
            {
                Vector3 pos = new Vector3(p.x * side, p.y, Rear(p.y) - 0.01f);
                Transform ring = Ring(pos, 0.028f, 0.048f, 0f, 360f, Tilt, out Material outer);
                outer.color = Purple;
                Ring(pos, 0f, 0.022f, 0f, 360f, Tilt, out Material inner);
                inner.color = Cyan;
                speakers.Add(ring);
            }

        // Puntero central en forma de gota
        needle = Ring(new Vector3(0f, 1.17f, Rear(1.17f) - 0.03f), 0f, 0.095f, 0f, 360f, Tilt, out Material dark);
        dark.color = new Color(0.03f, 0.03f, 0.08f);
        Shape(needle, new[] { new Vector3(0f, 0.085f), new Vector3(0.22f, 0f), new Vector3(0f, -0.085f) },
            new[] { 0, 1, 2 }).color = new Color(0.06f, 0.06f, 0.14f);
        Ring(new Vector3(0f, 1.17f, Rear(1.17f) - 0.04f), 0f, 0.045f, 0f, 360f, Tilt, out Material core);
        core.color = Purple;

        // Pilotos rojos, ribetes del aleron, bajos y ruedas
        foreach (float side in new[] { -1f, 1f })
        {
            Box(new Vector3(0.66f * side, 0.95f, -1.45f), new Vector3(0.2f, 0.045f, 0.02f)).color = new Color(1f, 0.12f, 0.05f);
            Underglow(new Vector3(0.97f * side, 0.14f, 0f), new Vector3(0.03f, 0.04f, 1.2f), Cyan);
            foreach (float z in new[] { 0.83f, -0.83f })
            {
                trims.Add(WheelRing(new Vector3(0.97f * side, 0.42f, z), 0.25f, 0.29f));
            }
        }
        trims.Add(Box(new Vector3(0f, 1.87f, -1.42f), new Vector3(1.9f, 0.03f, 0.03f)));
        Glow(new Vector3(0f, 0.15f, 0f), Cyan);

        // Fuego de los dos escapes
        foreach (float side in new[] { -1f, 1f })
        {
            Vector3 exhaust = new Vector3(0.19f * side, 0.23f, -1.9f);
            Flame(exhaust, new Color(0.75f, 0.15f, 1f, 0.8f), 0.28f, 1.8f, 60f);
            Flame(exhaust, new Color(0.2f, 0.9f, 1f, 0.95f), 0.16f, 0.9f, 45f);
        }
    }

    protected virtual void Animate(float time)
    {
        float beat = time * bpm / 60f;
        float kick = Mathf.Pow(1f - Mathf.Repeat(beat, 1f), 2f);

        // Onda de brillo desde el centro hacia fuera
        for (int i = 0; i < arcs.Count; i++)
        {
            float wave = 0.65f + 0.35f * Mathf.Sin((beat + i * 0.17f) * Mathf.PI * 2f);
            arcs[i].color = (i % 2 == 0 ? Green : Orange) * new Color(wave, wave, wave, 1f);
        }

        foreach (Transform s in speakers) s.localScale = Vector3.one * (1f + kick * 0.35f);
        foreach (Material m in trims) m.color = Cyan * (0.8f + 0.2f * kick);

        // Puntero: a la derecha, sube hasta arriba a la izquierda, se queda temblando y vuelve
        float t = Mathf.Repeat(time, 4f);
        float angle = t < 0.7f ? 20f
            : t < 1.9f ? Mathf.SmoothStep(20f, 130f, (t - 0.7f) / 1.2f)
            : t < 3.6f ? 130f + Mathf.Sin(time * 18f) * 3f
            : Mathf.SmoothStep(130f, 20f, (t - 3.6f) / 0.4f);
        needle.localRotation = bind.rotation * Tilt * Quaternion.Euler(0f, 0f, angle);
    }

    // ---- Herramientas ----
    protected Vector3 ToBone(Vector3 meshPoint) => bind.MultiplyPoint3x4(meshPoint);
    protected Quaternion ToBone(Quaternion meshRotation) => bind.rotation * meshRotation;

    protected Material NewMaterial()
    {
        Material m = new Material(Shader.Find("Sprites/Default"));
        created.Add(m);
        return m;
    }

    protected Material Shape(Transform parent, Vector3[] vertices, int[] triangles)
    {
        Mesh mesh = new Mesh { vertices = vertices, triangles = triangles };
        Color[] white = new Color[vertices.Length];
        for (int i = 0; i < white.Length; i++) white[i] = Color.white;
        mesh.colors = white;
        mesh.RecalculateBounds();
        created.Add(mesh);

        GameObject go = new GameObject("Neon", typeof(MeshFilter), typeof(MeshRenderer));
        go.layer = gameObject.layer;
        go.transform.SetParent(parent, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        Material m = NewMaterial();
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        return m;
    }

    // Aro o arco (grados) alrededor de center
    protected Transform Ring(Vector3 center, float inner, float outer, float from, float to,
        Quaternion rotation, out Material material)
    {
        const int n = 32;
        Vector3[] v = new Vector3[(n + 1) * 2];
        int[] tri = new int[n * 6];
        for (int i = 0; i <= n; i++)
        {
            float a = Mathf.Lerp(from, to, i / (float)n) * Mathf.Deg2Rad;
            Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a));
            v[i * 2] = d * inner;
            v[i * 2 + 1] = d * outer;
            if (i == n) break;
            int k = i * 2, o = i * 6;
            tri[o] = k; tri[o + 1] = k + 1; tri[o + 2] = k + 3;
            tri[o + 3] = k; tri[o + 4] = k + 3; tri[o + 5] = k + 2;
        }
        Transform t = new GameObject("Ring").transform;
        t.SetParent(body, false);
        t.localPosition = ToBone(center);
        t.localRotation = ToBone(rotation);
        material = Shape(t, v, tri);
        return t;
    }

    protected Material Box(Vector3 center, Vector3 size)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.layer = gameObject.layer;
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(body, false);
        go.transform.localPosition = ToBone(center);
        go.transform.localRotation = ToBone(Quaternion.identity);
        go.transform.localScale = size;
        Material m = NewMaterial();
        go.GetComponent<Renderer>().sharedMaterial = m;
        return m;
    }

    protected Light Glow(Vector3 position, Color color)
    {
        Light l = new GameObject("Glow").AddComponent<Light>();
        l.transform.SetParent(body, false);
        l.transform.localPosition = ToBone(position);
        l.type = LightType.Point;
        l.color = color;
        l.intensity = 0.4f;
        glows.Add(l);
        return l;
    }

    protected void Flame(Vector3 position, Color color, float size, float speed, float rate)
    {
        Texture2D soft = SoftTexture();

        GameObject go = new GameObject("Nitro");
        go.layer = gameObject.layer;
        go.transform.SetParent(body, false);
        go.transform.localPosition = ToBone(position);
        go.transform.localRotation = ToBone(Quaternion.Euler(0f, 180f, 0f));

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.useUnscaledTime = true;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.startLifetime = 0.35f;
        main.startSpeed = speed;
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
        main.startColor = color;
        var emission = ps.emission;
        emission.rateOverTime = rate;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 10f;
        shape.radius = 0.08f;
        var grow = ps.sizeOverLifetime;
        grow.enabled = true;
        grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.5f, 1f, 1.6f));

        Material m = NewMaterial();
        m.mainTexture = soft;
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = m;
    }

    // Aro enganchado a la rueda mas cercana, para que se mueva con ella
    protected Material WheelRing(Vector3 center, float inner, float outer)
    {
        Transform ring = Ring(center, inner, outer, 0f, 360f, Quaternion.Euler(0f, 90f, 0f), out Material m);
        int wheel = -1;
        float best = float.MaxValue;
        for (int i = 0; i < skin.bones.Length; i++)
        {
            if (skin.bones[i] == null || !skin.bones[i].name.Contains("SpinJoint")) continue;
            Vector3 p = skin.sharedMesh.bindposes[i].inverse.MultiplyPoint3x4(Vector3.zero);
            float d = (p - center).sqrMagnitude;
            if (d < best) { best = d; wheel = i; }
        }
        if (wheel < 0) return m;

        Matrix4x4 pose = skin.sharedMesh.bindposes[wheel];
        ring.SetParent(skin.bones[wheel], false);
        ring.localPosition = pose.MultiplyPoint3x4(center);
        ring.localRotation = pose.rotation * Quaternion.Euler(0f, 90f, 0f);
        ring.localScale = Vector3.one;
        return m;
    }

    // Neon de los bajos, suave
    protected void Underglow(Vector3 center, Vector3 size, Color color)
    {
        color.a = 0.3f;
        Box(center, size).color = color;
    }

    private Texture2D SoftTexture()
    {
        Texture2D soft = new Texture2D(32, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(15.5f, 15.5f)) / 15.5f;
                soft.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(1f - d)));
            }
        soft.Apply();
        Track(soft);
        return soft;
    }

    protected void Track(Object o) => created.Add(o);

    private void OnDestroy()
    {
        foreach (Object o in created) Destroy(o);
    }
}