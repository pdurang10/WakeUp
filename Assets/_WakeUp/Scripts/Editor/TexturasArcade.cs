// Guarda este archivo en Assets/Editor/.
// Uso: arrastra el FBX a la escena, selecciónalo y ve a Tools > Aplicar texturas arcade.
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class TexturasArcade
{
    const string SALIDA = "Assets/ArcadeMateriales";

    [MenuItem("Tools/Aplicar texturas arcade")]
    static void Aplicar()
    {
        GameObject raiz = Selection.activeGameObject;
        if (raiz == null) { Debug.LogError("Selecciona el modelo en la jerarquía."); return; }
        if (!AssetDatabase.IsValidFolder(SALIDA))
            AssetDatabase.CreateFolder("Assets", "ArcadeMateriales");

        foreach (Renderer r in raiz.GetComponentsInChildren<Renderer>(true))
        {
            Material[] mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                Material nuevo = Crear(mats[i].name);
                if (nuevo != null) mats[i] = nuevo;
                else Debug.LogWarning("Material sin asignar: " + mats[i].name + " (" + r.name + ")");
            }
            Undo.RecordObject(r, "Texturas arcade");
            r.sharedMaterials = mats;
            PrefabUtility.RecordPrefabInstancePropertyModifications(r);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Texturas aplicadas.");
    }

    static Material Crear(string original)
    {
        string nombre = original.Replace(':', '_');
        bool zombi = nombre.Contains("zombie");
        bool maquina = nombre.EndsWith("lambert6");
        bool pistolas = nombre.EndsWith("lambert4");
        if (!zombi && !maquina && !pistolas) return null;

        string ruta = SALIDA + "/" + nombre + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m != null) return m;

        bool urp = GraphicsSettings.currentRenderPipeline != null;
        m = new Material(Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard"));
        string mapa = urp ? "_BaseMap" : "_MainTex";

        if (zombi)
        {
            m.SetTexture(mapa, Textura("maya"));
            m.SetFloat(urp ? "_Smoothness" : "_Glossiness", 0.2f);
        }
        else
        {
            string p = maquina ? "lambert1" : "lambert3";
            m.SetTexture(mapa, Textura(maquina ? "lamber2221_albedo" : "lambert3_albedo"));

            m.SetTexture("_BumpMap", Textura(p + "_normal", true, true));
            m.EnableKeyword("_NORMALMAP");

            m.SetTexture("_OcclusionMap", Textura(p + "_AO", false));
            m.EnableKeyword("_OCCLUSIONMAP");

            m.SetTexture("_MetallicGlossMap", MetalSmooth(p));
            m.EnableKeyword(urp ? "_METALLICSPECGLOSSMAP" : "_METALLICGLOSSMAP");
            m.SetFloat(urp ? "_Smoothness" : "_GlossMapScale", 1f);

            if (maquina)
            {
                m.SetTexture("_EmissionMap", Textura("emm"));
                m.SetColor("_EmissionColor", Color.white * 2f);
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            }
        }
        AssetDatabase.CreateAsset(m, ruta);
        return m;
    }

    // Busca la textura en todo el proyecto por su nombre exacto
    static string Ruta(string nombre)
    {
        foreach (string guid in AssetDatabase.FindAssets(nombre + " t:Texture2D"))
        {
            string ruta = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(ruta) == nombre) return ruta;
        }
        throw new FileNotFoundException("Falta la textura en Assets: " + nombre);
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

    // Unity quiere metallic en RGB y smoothness (1 - roughness) en el alfa
    static Texture2D MetalSmooth(string p)
    {
        var metal = new Texture2D(2, 2);
        var rough = new Texture2D(2, 2);
        metal.LoadImage(File.ReadAllBytes(Ruta(p + "_metallic")));
        rough.LoadImage(File.ReadAllBytes(Ruta(p + "_roughness")));

        Color32[] a = metal.GetPixels32();
        Color32[] b = rough.GetPixels32();
        for (int i = 0; i < a.Length; i++) a[i].a = (byte)(255 - b[i].r);

        var final = new Texture2D(metal.width, metal.height, TextureFormat.RGBA32, false);
        final.SetPixels32(a);
        string salida = SALIDA + "/" + p + "_metalSmooth.png";
        File.WriteAllBytes(salida, final.EncodeToPNG());
        Object.DestroyImmediate(metal);
        Object.DestroyImmediate(rough);
        Object.DestroyImmediate(final);

        AssetDatabase.ImportAsset(salida);
        var imp = (TextureImporter)AssetImporter.GetAtPath(salida);
        imp.sRGBTexture = false;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(salida);
    }
}
