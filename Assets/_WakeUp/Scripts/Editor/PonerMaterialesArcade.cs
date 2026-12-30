using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class PonerMaterialesArcade
{
    // Materiales cuya textura se llama distinto
    static readonly Dictionary<string, string> Alias = new Dictionary<string, string>
    {
        { "bpplanet", "planeta" },
        { "bprings", "anillos" },
        { "midfingerarm", "midfinger" },
        { "speakerboarders", "spekaerboarders" },
        { "speakerpannels", "speakerspannel" },
        { "speakersphere", "spekaersphere" },
        { "supportpannel", "supportpannels" },
    };

    [MenuItem("Tools/WakeUp/Poner materiales arcade")]
    static void Ejecutar()
    {
        string modelo = AssetDatabase.GetAssetPath(Selection.activeObject);
        var importador = AssetImporter.GetAtPath(modelo) as ModelImporter;
        if (!importador)
        {
            Aviso("Selecciona primero el archivo .fbx en la ventana Project.");
            return;
        }

        string elegida = EditorUtility.OpenFolderPanel("Elige la carpeta de texturas", Application.dataPath, "");
        if (string.IsNullOrEmpty(elegida)) return;
        if (!elegida.StartsWith(Application.dataPath))
        {
            Aviso("La carpeta tiene que estar dentro de Assets.");
            return;
        }
        string carpetaTexturas = "Assets" + elegida.Substring(Application.dataPath.Length);

        var texturas = new Dictionary<string, string>(); // nombre limpio -> ruta
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { carpetaTexturas }))
        {
            string ruta = AssetDatabase.GUIDToAssetPath(guid);
            texturas[Limpiar(Path.GetFileNameWithoutExtension(ruta))] = ruta;
        }

        string carpetaModelo = Path.GetDirectoryName(modelo).Replace('\\', '/');
        string destino = carpetaModelo + "/MaterialesArcade";
        if (!AssetDatabase.IsValidFolder(destino))
            AssetDatabase.CreateFolder(carpetaModelo, "MaterialesArcade");

        var materiales = new Dictionary<string, Material>();
        foreach (var original in AssetDatabase.LoadAllAssetsAtPath(modelo).OfType<Material>())
        {
            string ruta = destino + "/" + original.name + ".mat";
            var copia = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (!copia)
            {
                copia = new Material(original);
                AssetDatabase.CreateAsset(copia, ruta);
            }
            importador.AddRemap(new AssetImporter.SourceAssetIdentifier(original), copia);
            materiales[original.name] = copia;
        }
        foreach (var par in importador.GetExternalObjectMap())
            if (par.Value is Material m) materiales[par.Key.name] = m;

        var sinTextura = new List<string>();
        foreach (var par in materiales)
        {
            var mat = par.Value;
            string clave = Limpiar(par.Key);
            if (Alias.TryGetValue(clave, out var otra)) clave = otra;

            var color = Buscar(texturas, clave, "albedo", "abedo", "");
            if (color)
            {
                Poner(mat, color, "_BaseMap", "_MainTex", "_BaseColorMap");
                Colorear(mat, Color.white);
            }
            else if (!PintarBoton(mat, par.Key))
                sinTextura.Add(par.Key);

            var normal = Buscar(texturas, clave, TextureImporterType.NormalMap, "normal");
            if (normal && Poner(mat, normal, "_BumpMap", "_NormalMap"))
                mat.EnableKeyword("_NORMALMAP");

            var metal = Buscar(texturas, clave, "metallic", "metal");
            if (metal && Poner(mat, metal, "_MetallicGlossMap"))
            {
                mat.EnableKeyword("_METALLICSPECGLOSSMAP"); // URP
                mat.EnableKeyword("_METALLICGLOSSMAP");     // Built-in
                // brillo suave, para que no parezca un espejo
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.3f);
                if (mat.HasProperty("_GlossMapScale")) mat.SetFloat("_GlossMapScale", 0.3f);
            }

            var oclusion = Buscar(texturas, clave, "ao") ?? (clave == "midfinger" ? Buscar(texturas, "mmidfinger", "ao") : null);
            if (oclusion && Poner(mat, oclusion, "_OcclusionMap"))
                mat.EnableKeyword("_OCCLUSIONMAP");

            var emision = Buscar(texturas, clave, "emissive");
            if (emision && Poner(mat, emision, "_EmissionMap"))
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Color.white);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            EditorUtility.SetDirty(mat);
        }

        AssetDatabase.SaveAssets();
        importador.SaveAndReimport();

        Debug.Log("Materiales sin textura de color: " + string.Join(", ", sinTextura));
        Aviso("Listo: " + materiales.Count + " materiales actualizados.");
    }

    static Texture2D Buscar(Dictionary<string, string> texturas, string clave, params string[] sufijos)
    {
        return Buscar(texturas, clave, TextureImporterType.Default, sufijos);
    }

    static Texture2D Buscar(Dictionary<string, string> texturas, string clave, TextureImporterType tipo, params string[] sufijos)
    {
        foreach (var sufijo in sufijos)
        {
            if (!texturas.TryGetValue(clave + sufijo, out var ruta)) continue;
            var ti = AssetImporter.GetAtPath(ruta) as TextureImporter;
            if (ti && tipo == TextureImporterType.NormalMap && ti.textureType != tipo)
            {
                ti.textureType = tipo;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
        }
        return null;
    }

    static bool Poner(Material mat, Texture2D textura, params string[] propiedades)
    {
        bool puesta = false;
        foreach (var p in propiedades)
            if (mat.HasProperty(p)) { mat.SetTexture(p, textura); puesta = true; }
        return puesta;
    }

    static bool PintarBoton(Material mat, string nombre)
    {
        if (!nombre.StartsWith("B ")) return false;
        if (nombre.Contains("Blue")) Colorear(mat, Color.blue);
        else if (nombre.Contains("Red")) Colorear(mat, Color.red);
        else if (nombre.Contains("Green")) Colorear(mat, Color.green);
        else if (nombre.Contains("Yellow")) Colorear(mat, Color.yellow);
        else if (nombre.Contains("Gray")) Colorear(mat, Color.gray);
        else if (nombre.Contains("White")) Colorear(mat, Color.white);
        else return false;
        return true;
    }

    static void Colorear(Material mat, Color color)
    {
        foreach (var p in new[] { "_BaseColor", "_Color" })
            if (mat.HasProperty(p)) mat.SetColor(p, color);
    }

    static string Limpiar(string s) => new string(s.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());

    static void Aviso(string texto) => EditorUtility.DisplayDialog("Materiales arcade", texto, "Vale");
}