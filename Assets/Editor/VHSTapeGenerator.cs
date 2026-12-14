#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Genera prefabs de cintas VHS detallados.
/// Menú: Tools > Cintas > VHS > ...
/// Colócalo en una carpeta "Editor". Requiere TapeItem.cs en el proyecto.
///
/// Orientación del modelo (tumbada, vista desde arriba):
///   +Y = cara superior (etiqueta + ventana de carretes)
///   +Z = borde frontal (tapa abatible)
///   -Z = lomo (etiqueta del canto)
/// </summary>
public static class VHSTapeGenerator
{
    // Medidas reales de una VHS, en metros: 18.8 x 10.4 x 2.5 cm
    const float W = 0.188f, D = 0.104f, H = 0.025f;
    const float HalfH = H * 0.5f;

    // Ventana de los carretes
    const float WinX = 0.150f, WinZ0 = 0.003f, WinZ1 = 0.043f;
    const float ReelX = 0.0375f, ReelZ = 0.023f;

    const string Folder = "Assets/Prefabs/Cintas";
    const string MatFolder = Folder + "/Materials";

    struct Style
    {
        public string id, displayName, stripeText, subtitle, spineText, description;
        public Color stripeColor, stripeTextColor, paperColor;
    }

    // Materiales y fuente compartidos durante la generación
    static Material mShellLow, mShellUp, mHub, mHubHole, mPack, mFlap, mScrew, mBlack, mRuled, mPaper, mStripe;
    static Font font;

    // ------------------------------------------------------------------ MENÚS

    [MenuItem("Tools/Cintas/VHS/Generar cinta base")]
    static void GenerateBase()
    {
        Prepare();
        var path = BuildAndSave(new Style
        {
            id = "base",
            displayName = "Cinta VHS",
            stripeText = "VHS",
            subtitle = "Sin título",
            spineText = "VHS",
            description = "Una cinta de VHS sin etiquetar.",
            stripeColor = new Color(0.75f, 0.10f, 0.10f),
            stripeTextColor = Color.white,
            paperColor = new Color(0.93f, 0.91f, 0.85f)
        });
        Finish(path);
    }

    [MenuItem("Tools/Cintas/VHS/Generar las 4 cintas")]
    static void GenerateAll()
    {
        Prepare();
        var styles = new[]
        {
            new Style {
                id = "shinchan", displayName = "Cinta Capítulo Shin Chan",
                stripeText = "SHIN CHAN", subtitle = "Capítulo grabado de la tele", spineText = "SHIN CHAN",
                description = "A algún niño se le tuvo que olvidar esta cinta con una grabación de un capítulo de Shin Chan.",
                stripeColor = new Color(0.88f, 0.15f, 0.12f), stripeTextColor = new Color(1f, 0.92f, 0.2f),
                paperColor = new Color(0.96f, 0.95f, 0.90f)
            },
            new Style {
                id = "franco", displayName = "Cinta Adoctrinamiento Infantil",
                stripeText = "EDUCACIÓN\nNACIONAL", subtitle = "Cinta educativa", spineText = "EDUCACIÓN NACIONAL",
                description = "Material de propaganda de la dictadura franquista dirigido a niños. Inquietante.",
                stripeColor = new Color(0.35f, 0.06f, 0.06f), stripeTextColor = new Color(0.95f, 0.88f, 0.70f),
                paperColor = new Color(0.80f, 0.74f, 0.56f)
            },
            new Style {
                id = "flor", displayName = "Cinta Flor Floreciendo",
                stripeText = "FLOR", subtitle = "Time-lapse", spineText = "FLOR FLORECIENDO",
                description = "Una grabación en time-lapse de una flor floreciendo. Es extrañamente relajante.",
                stripeColor = new Color(0.30f, 0.62f, 0.30f), stripeTextColor = Color.white,
                paperColor = new Color(0.95f, 0.97f, 0.90f)
            },
            new Style {
                id = "memes", displayName = "Cinta Memes Españoles",
                stripeText = "MEMES\nESPAÑOLES", subtitle = "Recopilatorio", spineText = "MEMES ESPAÑOLES",
                description = "Una recopilación de memes españoles grabada en cinta. Alguien se lo tomó muy en serio.",
                stripeColor = new Color(0.52f, 0.28f, 0.74f), stripeTextColor = new Color(1f, 0.85f, 0.2f),
                paperColor = new Color(0.95f, 0.93f, 0.98f)
            }
        };

        string last = null;
        foreach (var s in styles) last = BuildAndSave(s);
        Finish(last);
    }

    // ------------------------------------------------------------- PREPARACIÓN

    static void Prepare()
    {
        Directory.CreateDirectory(MatFolder);
        AssetDatabase.Refresh();

#if UNITY_2022_2_OR_NEWER
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
        font = Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif

        mShellLow = MakeMat("VHS_CarcasaInferior", new Color(0.045f, 0.045f, 0.050f), 0.0f, 0.45f);
        mShellUp  = MakeMat("VHS_CarcasaSuperior", new Color(0.065f, 0.065f, 0.070f), 0.0f, 0.55f);
        mHub      = MakeMat("VHS_Buje",            new Color(0.88f, 0.88f, 0.86f),    0.0f, 0.30f);
        mHubHole  = MakeMat("VHS_BujeHueco",       new Color(0.02f, 0.02f, 0.02f),    0.0f, 0.10f);
        mPack     = MakeMat("VHS_CintaMagnetica",  new Color(0.14f, 0.08f, 0.05f),    0.1f, 0.55f);
        mFlap     = MakeMat("VHS_Tapa",            new Color(0.02f, 0.02f, 0.025f),   0.0f, 0.85f);
        mScrew    = MakeMat("VHS_Tornillo",        new Color(0.25f, 0.25f, 0.26f),    0.8f, 0.60f);
        mBlack    = MakeMat("VHS_Negro",           new Color(0.02f, 0.02f, 0.02f),    0.0f, 0.20f);
        mRuled    = MakeMat("VHS_LineaEtiqueta",   new Color(0.45f, 0.52f, 0.72f),    0.0f, 0.10f);
    }

    static void Finish(string lastPath)
    {
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        if (!string.IsNullOrEmpty(lastPath))
        {
            var obj = AssetDatabase.LoadAssetAtPath<GameObject>(lastPath);
            Selection.activeObject = obj;
            EditorGUIUtility.PingObject(obj);
        }
        Debug.Log("Cintas VHS generadas en " + Folder);
    }

    // ------------------------------------------------------------ CONSTRUCCIÓN

    static string BuildAndSave(Style s)
    {
        mPaper  = MakeMat("VHS_" + s.id + "_papel", s.paperColor, 0.0f, 0.15f);
        mStripe = MakeMat("VHS_" + s.id + "_banda", s.stripeColor, 0.0f, 0.20f);

        var root = new GameObject("Cinta_VHS_" + s.id);
        Color ink = new Color(0.10f, 0.10f, 0.12f);

        // ---- Carcasa -------------------------------------------------------
        // Mitad inferior (de y=-HalfH a y=0)
        Box("CarcasaInferior", root.transform, new Vector3(0, -HalfH * 0.5f, 0), new Vector3(W, HalfH, D), mShellLow);

        // Mitad superior en 4 piezas alrededor de la ventana (y=0 a y=HalfH)
        float yUp = HalfH * 0.5f;
        float rearDepth = WinZ0 + D * 0.5f;
        Box("SuperiorTrasera", root.transform, new Vector3(0, yUp, (-D * 0.5f + WinZ0) * 0.5f), new Vector3(W, HalfH, rearDepth), mShellUp);

        float frontDepth = D * 0.5f - WinZ1;
        Box("SuperiorFrontal", root.transform, new Vector3(0, yUp, (WinZ1 + D * 0.5f) * 0.5f), new Vector3(W, HalfH, frontDepth), mShellUp);

        float sideW = (W - WinX) * 0.5f;
        float sideX = WinX * 0.5f + sideW * 0.5f;
        float winDepth = WinZ1 - WinZ0;
        float winCenterZ = (WinZ0 + WinZ1) * 0.5f;
        Box("SuperiorIzq", root.transform, new Vector3(-sideX, yUp, winCenterZ), new Vector3(sideW, HalfH, winDepth), mShellUp);
        Box("SuperiorDer", root.transform, new Vector3(sideX, yUp, winCenterZ), new Vector3(sideW, HalfH, winDepth), mShellUp);

        // ---- Carretes (visibles por la ventana) ----------------------------
        for (int side = -1; side <= 1; side += 2)
        {
            string tag = side < 0 ? "Izq" : "Der";
            var reel = new GameObject("Carrete" + tag);
            reel.transform.SetParent(root.transform, false);
            reel.transform.localPosition = new Vector3(ReelX * side, 0, ReelZ);

            // Cinta magnética enrollada: más en el carrete izquierdo
            float packR = side < 0 ? 0.0200f : 0.0130f;
            Cyl("CintaEnrollada", reel.transform, new Vector3(0, 0.00325f, 0), packR, 0.00325f, mPack);
            // Buje blanco
            Cyl("Buje", reel.transform, new Vector3(0, 0.0040f, 0), 0.0105f, 0.0040f, mHub);
            // Hueco central
            Cyl("Hueco", reel.transform, new Vector3(0, 0.0080f, 0), 0.0065f, 0.0002f, mHubHole);
            // Dientes del buje
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI * 2f / 6f;
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var tooth = Box("Diente" + i, reel.transform, dir * 0.0050f + new Vector3(0, 0.0082f, 0),
                                new Vector3(0.0016f, 0.0012f, 0.0030f), mHub);
                tooth.transform.localRotation = Quaternion.LookRotation(dir);
            }
        }

        // Tramo de cinta que cruza la ventana por delante de los carretes
        Box("CintaTramo", root.transform, new Vector3(0, 0.0035f, 0.0385f), new Vector3(0.075f, 0.0065f, 0.0002f), mPack);

        // ---- Tapa frontal con bisagra --------------------------------------
        var pivot = new GameObject("TapaPivot");
        pivot.transform.SetParent(root.transform, false);
        pivot.transform.localPosition = new Vector3(0, HalfH - 0.0005f, D * 0.5f + 0.0012f);
        Box("Tapa", pivot.transform, new Vector3(0, -0.0105f, 0), new Vector3(0.176f, 0.0215f, 0.0024f), mFlap);
        // Pequeño relieve en la tapa
        Box("TapaRelieve", pivot.transform, new Vector3(0, -0.0105f, 0.0013f), new Vector3(0.150f, 0.0030f, 0.0003f), mShellUp);

        // ---- Cara inferior: tornillos, huecos de los ejes, pestaña ---------
        float yBottom = -HalfH - 0.0001f;
        Vector2[] screws =
        {
            new Vector2(-0.082f, 0.043f), new Vector2(0.082f, 0.043f),
            new Vector2(-0.082f, -0.043f), new Vector2(0.082f, -0.043f),
            new Vector2(0f, -0.043f)
        };
        for (int i = 0; i < screws.Length; i++)
            Cyl("Tornillo" + i, root.transform, new Vector3(screws[i].x, yBottom, screws[i].y), 0.0028f, 0.0003f, mScrew);
        Cyl("EjeIzq", root.transform, new Vector3(-ReelX, yBottom, ReelZ), 0.0105f, 0.0003f, mBlack);
        Cyl("EjeDer", root.transform, new Vector3(ReelX, yBottom, ReelZ), 0.0105f, 0.0003f, mBlack);
        Box("PestanaProteccion", root.transform, new Vector3(-0.075f, -0.0095f, -D * 0.5f + 0.0005f), new Vector3(0.007f, 0.004f, 0.003f), mBlack);

        // ---- Etiquetas cara superior ---------------------------------------
        var top = new GameObject("AnclaSuperior");
        top.transform.SetParent(root.transform, false);
        top.transform.localPosition = new Vector3(0, HalfH + 0.00005f, 0);
        top.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // local +Y = mundo +Z, local -Z = mundo +Y

        Quad("EtiquetaPapel", top.transform, new Vector2(0, -0.027f), -0.0001f, new Vector2(0.152f, 0.046f), mPaper);
        Quad("EtiquetaBanda", top.transform, new Vector2(0, -0.0110f), -0.0002f, new Vector2(0.152f, 0.014f), mStripe);

        int lines = s.stripeText.Split('\n').Length;
        Txt("TituloBanda", top.transform, s.stripeText, new Vector2(0, -0.0110f), -0.0003f,
            lines == 1 ? 0.0075f : 0.0050f, s.stripeTextColor, TextAnchor.MiddleCenter, true);

        Txt("Subtitulo", top.transform, s.subtitle, new Vector2(0, -0.0235f), -0.0003f, 0.0045f, ink, TextAnchor.MiddleCenter, false);
        Quad("LineaA", top.transform, new Vector2(0, -0.0295f), -0.0002f, new Vector2(0.136f, 0.0003f), mRuled);
        Quad("LineaB", top.transform, new Vector2(0, -0.0360f), -0.0002f, new Vector2(0.136f, 0.0003f), mRuled);

        Txt("Duracion", top.transform, "E-180", new Vector2(-0.073f, -0.0455f), -0.0003f, 0.0042f, ink, TextAnchor.MiddleLeft, true);
        Quad("LogoFondo", top.transform, new Vector2(0.060f, -0.0455f), -0.0002f, new Vector2(0.022f, 0.0075f), mBlack);
        Txt("LogoVHS", top.transform, "VHS", new Vector2(0.060f, -0.0455f), -0.0003f, 0.0050f, Color.white, TextAnchor.MiddleCenter, true);

        // Texto impreso en la franja frontal de la carcasa
        Txt("TextoFrontal", top.transform, "VHS   HQ   VIDEO CASSETTE", new Vector2(0, (WinZ1 + D * 0.5f) * 0.5f), -0.0001f,
            0.0038f, new Color(0.65f, 0.65f, 0.68f), TextAnchor.MiddleCenter, false);

        // ---- Etiqueta del lomo (cara trasera, -Z) --------------------------
        var spine = new GameObject("AnclaLomo");
        spine.transform.SetParent(root.transform, false);
        spine.transform.localPosition = new Vector3(0, 0, -D * 0.5f - 0.0001f);

        Quad("LomoPapel", spine.transform, Vector2.zero, -0.0001f, new Vector2(0.172f, 0.021f), mPaper);
        Quad("LomoBanda", spine.transform, new Vector2(-0.071f, 0), -0.0002f, new Vector2(0.030f, 0.021f), mStripe);
        Txt("LomoVHS", spine.transform, "VHS", new Vector2(-0.071f, 0), -0.0003f, 0.0070f, s.stripeTextColor, TextAnchor.MiddleCenter, true);
        Txt("LomoTitulo", spine.transform, s.spineText, new Vector2(0.017f, 0), -0.0003f, 0.0075f, ink, TextAnchor.MiddleCenter, true);

        // ---- Collider y datos ---------------------------------------------
        var col = root.AddComponent<BoxCollider>();
        col.size = new Vector3(W, H, D);

        var item = root.AddComponent<TapeItem>();
        item.tapeId = s.id;
        item.tapeName = s.displayName;
        item.description = s.description;
        item.labelColor = s.stripeColor;

        string path = Folder + "/Cinta_VHS_" + s.id + ".prefab";
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return path;
    }

    // ---------------------------------------------------------------- HELPERS

    static GameObject Box(string n, Transform p, Vector3 pos, Vector3 size, Material m)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = n;
        g.transform.SetParent(p, false);
        g.transform.localPosition = pos;
        g.transform.localScale = size;
        g.GetComponent<MeshRenderer>().sharedMaterial = m;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }

    // El cilindro primitivo de Unity tiene radio 0.5 y altura 2 (eje Y)
    static GameObject Cyl(string n, Transform p, Vector3 pos, float radius, float halfHeight, Material m)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        g.name = n;
        g.transform.SetParent(p, false);
        g.transform.localPosition = pos;
        g.transform.localScale = new Vector3(radius * 2f, halfHeight, radius * 2f);
        g.GetComponent<MeshRenderer>().sharedMaterial = m;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }

    static GameObject Quad(string n, Transform p, Vector2 pos, float z, Vector2 size, Material m)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Quad);
        g.name = n;
        g.transform.SetParent(p, false);
        g.transform.localPosition = new Vector3(pos.x, pos.y, z);
        g.transform.localScale = new Vector3(size.x, size.y, 1f);
        g.GetComponent<MeshRenderer>().sharedMaterial = m;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }

    // Con fontSize=100 y characterSize=0.1, 1 unidad de escala = altura de 1 "em"
    static void Txt(string n, Transform p, string text, Vector2 pos, float z, float em, Color c, TextAnchor anchor, bool bold)
    {
        var g = new GameObject(n);
        g.transform.SetParent(p, false);
        g.transform.localPosition = new Vector3(pos.x, pos.y, z);
        g.transform.localScale = Vector3.one * em;

        var tm = g.AddComponent<TextMesh>();
        tm.font = font;
        tm.text = text;
        tm.fontSize = 100;
        tm.characterSize = 0.1f;
        tm.anchor = anchor;
        tm.alignment = anchor == TextAnchor.MiddleLeft ? TextAlignment.Left : TextAlignment.Center;
        tm.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        tm.color = c;
        g.GetComponent<MeshRenderer>().sharedMaterial = font.material;
    }

    static Material MakeMat(string name, Color c, float metallic, float smoothness)
    {
        string path = MatFolder + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool isNew = m == null;
        if (isNew)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            m = new Material(shader);
        }

        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);

        if (isNew) AssetDatabase.CreateAsset(m, path);
        else EditorUtility.SetDirty(m);
        return m;
    }
}
#endif
