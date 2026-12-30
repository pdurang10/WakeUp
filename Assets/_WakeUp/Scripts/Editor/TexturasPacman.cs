// Guarda este archivo en Assets/_WakeUp/Scripts/Editor/.
// Uso: arrastra la máquina de Pac-Man a la escena, selecciónala y ve a Tools > Montar Pac-Man.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

public static class TexturasPacman
{
    const string SALIDA = "Assets/PacmanMateriales";
    static bool urp;

    [MenuItem("Tools/Montar Pac-Man")]
    static void Montar()
    {
        GameObject raiz = Selection.activeGameObject;
        if (raiz == null || EditorApplication.isPlaying)
        {
            Debug.LogError("Sal del modo Play y selecciona la máquina en la jerarquía.");
            return;
        }
        if (!AssetDatabase.IsValidFolder(SALIDA))
            AssetDatabase.CreateFolder("Assets", "PacmanMateriales");
        urp = GraphicsSettings.currentRenderPipeline != null;

        Material mueble = Mueble(), bichos = Bichos(), cristal = Cristal();

        foreach (Renderer r in raiz.GetComponentsInChildren<Renderer>(true))
        {
            Material[] mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                string n = mats[i].name.ToLowerInvariant();
                if (n.Contains("ghost")) mats[i] = bichos;
                else if (n.Contains("automat")) mats[i] = mueble;
                else if (n.Contains("scheibe")) mats[i] = cristal;
                else Debug.LogWarning("Material sin asignar: " + mats[i].name + " (" + r.name + ")");
            }
            Undo.RecordObject(r, "Montar Pac-Man");
            r.sharedMaterials = mats;
            PrefabUtility.RecordPrefabInstancePropertyModifications(r);
        }

        Animar(raiz);
        AssetDatabase.SaveAssets();
        Debug.Log("Pac-Man montado.");
    }

    static void Animar(GameObject raiz)
    {
        MeshFilter filtro = raiz.GetComponentInChildren<MeshFilter>(true);
        if (filtro == null) return;
        string fbx = AssetDatabase.GetAssetPath(filtro.sharedMesh);
        var imp = AssetImporter.GetAtPath(fbx) as ModelImporter;
        if (imp == null) { Debug.LogWarning("No encuentro el FBX para animarlo."); return; }

        imp.animationType = ModelImporterAnimationType.Generic;
        imp.importAnimation = true;
        imp.animationCompression = ModelImporterAnimationCompression.Off;
        ModelImporterClipAnimation[] clips = imp.defaultClipAnimations;
        foreach (var c in clips) c.loopTime = true;
        imp.clipAnimations = clips;
        imp.SaveAndReimport();

        AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>()
            .FirstOrDefault(c => !c.name.StartsWith("__preview__"));
        if (clip == null) { Debug.LogWarning("El FBX no tiene animación."); return; }

        string ruta = SALIDA + "/Pacman.controller";
        var control = AssetDatabase.LoadAssetAtPath<AnimatorController>(ruta);
        if (control == null) control = AnimatorController.CreateAnimatorControllerAtPathWithClip(ruta, clip);

        GameObject modelo = PrefabUtility.GetNearestPrefabInstanceRoot(filtro.gameObject);
        if (modelo == null) modelo = raiz;
        Animator anim = modelo.GetComponent<Animator>();
        if (anim == null) anim = Undo.AddComponent<Animator>(modelo);
        anim.runtimeAnimatorController = control;
        anim.applyRootMotion = false;
        PrefabUtility.RecordPrefabInstancePropertyModifications(anim);

        foreach (Transform t in modelo.GetComponentsInChildren<Transform>(true))
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
    }

    static Material Mueble()
    {
        Material m = Cargar("Pacman_automat");
        ColorBase(m, Textura("automat_albedo"));
        m.SetTexture("_BumpMap", Textura("automat_normal", false, true));
        m.EnableKeyword("_NORMALMAP");
        m.SetTexture("_OcclusionMap", Textura("automat_AO", false));
        m.EnableKeyword("_OCCLUSIONMAP");
        MetalSmooth(m, "automat");
        Emision(m, Textura("automat_emissive"), 1.2f);
        return m;
    }

    static Material Bichos()
    {
        Material m = Cargar("Pacman_ghost");
        ColorBase(m, Textura("pac___ghost_albedo"));
        m.SetColor(urp ? "_BaseColor" : "_Color", Color.gray);
        m.SetFloat(urp ? "_Smoothness" : "_Glossiness", 0f);
        Emision(m, Textura("pac___ghost_emissive"), 1f);
        return m;
    }

    static Material Cristal()
    {
        Material m = Cargar("Pacman_scheibe");
        Texture2D color = Leer("scheibe_albedo"), alfa = Leer("scheibe_opacity");
        Color32[] a = color.GetPixels32();
        for (int i = 0; i < a.Length; i++)
        {
            float u = (i % color.width + 0.5f) / color.width;
            float v = (i / color.width + 0.5f) / color.height;
            a[i].a = (byte)(Mathf.Max(0.06f, alfa.GetPixelBilinear(u, v).r) * 255);
        }
        ColorBase(m, Guardar(a, color.width, color.height, "cristal", true));
        Object.DestroyImmediate(color);
        Object.DestroyImmediate(alfa);
        MetalSmooth(m, "scheibe");

        m.SetFloat(urp ? "_Surface" : "_Mode", urp ? 1f : 2f);
        m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword(urp ? "_SURFACE_TYPE_TRANSPARENT" : "_ALPHABLEND_ON");
        if (urp) m.SetShaderPassEnabled("ShadowCaster", false);
        m.renderQueue = (int)RenderQueue.Transparent;
        return m;
    }

    static Material Cargar(string nombre)
    {
        string ruta = SALIDA + "/" + nombre + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            m = new Material(Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard"));
            AssetDatabase.CreateAsset(m, ruta);
        }
        return m;
    }

    static void ColorBase(Material m, Texture2D t) => m.SetTexture(urp ? "_BaseMap" : "_MainTex", t);

    static void Emision(Material m, Texture2D t, float fuerza)
    {
        m.SetTexture("_EmissionMap", t);
        m.SetColor("_EmissionColor", Color.white * fuerza);
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
    }

    // Unity quiere metallic en RGB y smoothness (1 - roughness) en el alfa
    static void MetalSmooth(Material m, string prefijo)
    {
        Texture2D metal = Leer(prefijo + "_metallic"), rough = Leer(prefijo + "_roughness");
        Color32[] a = metal.GetPixels32(), b = rough.GetPixels32();
        for (int i = 0; i < a.Length; i++) a[i].a = (byte)(255 - b[i].r);
        m.SetTexture("_MetallicGlossMap", Guardar(a, metal.width, metal.height, prefijo + "_metalSmooth", false));
        m.EnableKeyword(urp ? "_METALLICSPECGLOSSMAP" : "_METALLICGLOSSMAP");
        m.SetFloat(urp ? "_Smoothness" : "_GlossMapScale", 1f);
        Object.DestroyImmediate(metal);
        Object.DestroyImmediate(rough);
    }

    static string Limpio(string s) => new string(s.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();

    // Da igual cuántas barras bajas o espacios lleve el nombre
    static string Ruta(string nombre)
    {
        var vistas = new List<string>();
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets" }))
        {
            string ruta = AssetDatabase.GUIDToAssetPath(guid);
            if (ruta.StartsWith(SALIDA)) continue;
            string n = Limpio(Path.GetFileNameWithoutExtension(ruta));
            if (n == Limpio(nombre)) return ruta;
            if (n.Contains("automat") || n.Contains("ghost") || n.Contains("scheibe")) vistas.Add(ruta);
        }
        throw new FileNotFoundException("Falta la textura '" + nombre + "'. Las que veo:\n" + string.Join("\n", vistas));
    }

    static Texture2D Leer(string nombre)
    {
        var t = new Texture2D(2, 2);
        t.LoadImage(File.ReadAllBytes(Ruta(nombre)));
        return t;
    }

    static Texture2D Textura(string nombre, bool color = true, bool normal = false)
    {
        string ruta = Ruta(nombre);
        var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
        imp.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        if (!normal) imp.sRGBTexture = color;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
    }

    static Texture2D Guardar(Color32[] pixeles, int ancho, int alto, string nombre, bool color)
    {
        var t = new Texture2D(ancho, alto, TextureFormat.RGBA32, false);
        t.SetPixels32(pixeles);
        string ruta = SALIDA + "/" + nombre + ".png";
        File.WriteAllBytes(ruta, t.EncodeToPNG());
        Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(ruta);
        var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
        imp.sRGBTexture = color;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
    }
}
