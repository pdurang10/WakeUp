#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Crea el prefab del coleccionable a partir de Deadpool_FBX.fbx.
/// Menu: Tools > Horror Escape Room > Create Deadpool Collectible
/// </summary>
public static class DeadpoolCollectibleBuilder
{
    private const string ModelName = "Deadpool FBX";
    private const string PrefabFolder = "Assets/_WakeUp/Prefabs/Collectibles";
    private const string MaterialFolder = "Assets/Collectibles/Materials";
    private const string TextureFolder = "Assets/Collectibles/Textures";

    private const float TargetHeight = 2.9f; // similar a la figura de prueba anterior
    private const float Yaw = 0f;            // pon 180 si queda mirando hacia atras

    [MenuItem("Tools/Horror Escape Room/Create Deadpool Collectible")]
    public static void CreateModel()
    {
        string modelPath = AssetDatabase.FindAssets(ModelName + " t:Model")
            .Select(AssetDatabase.GUIDToAssetPath)
            .FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == ModelName);
        if (modelPath == null)
        {
            Fail("No encuentro " + ModelName + ".fbx. Arrástralo a la carpeta Assets.");
            return;
        }

        EnsureFolder(PrefabFolder);
        EnsureFolder(MaterialFolder);
        EnsureFolder(TextureFolder);

        // Importacion y extraccion de las texturas incrustadas
        ModelImporter importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
        importer.importAnimation = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.SaveAndReimport();
        importer.ExtractTextures(TextureFolder);
        AssetDatabase.Refresh();

        string basePath = FindTexture("base color");
        string roughPath = FindTexture("roughness");
        if (basePath == null || roughPath == null)
        {
            Fail("No se han encontrado las texturas en " + TextureFolder + ".");
            return;
        }

        Material material = CreateMaterial(
            AssetDatabase.LoadAssetAtPath<Texture2D>(basePath),
            CreateMaskMap(roughPath));
        if (material == null) return;

        GameObject root = new GameObject("Deadpool_Collectible");
        GameObject model = Object.Instantiate(
            AssetDatabase.LoadAssetAtPath<GameObject>(modelPath));
        model.name = "Model";
        model.transform.SetParent(root.transform, false);

        // El FBX trae un suelo de Blender ("Plane.001"): fuera
        foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
        {
            if (r.name.StartsWith("Plane"))
            {
                Object.DestroyImmediate(r.gameObject);
                continue;
            }
            r.sharedMaterials = Enumerable.Repeat(material, r.sharedMaterials.Length).ToArray();
        }

        // Escala, orientacion y pivote en la base, centrado
        model.transform.localRotation = Quaternion.Euler(0, Yaw, 0) * model.transform.localRotation;
        Bounds b = GetBounds(model);
        model.transform.localScale *= TargetHeight / b.size.y;
        b = GetBounds(model);
        model.transform.position -= new Vector3(b.center.x, b.min.y, b.center.z);

        string prefabPath = PrefabFolder + "/Deadpool_Collectible.prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();

        Selection.activeObject = prefab;
        EditorGUIUtility.PingObject(prefab);
        EditorUtility.DisplayDialog("Modelo creado", "Prefab guardado en:\n" + prefabPath, "Aceptar");
    }

    private static string FindTexture(string key)
    {
        return AssetDatabase.FindAssets("t:Texture2D", new[] { TextureFolder })
            .Select(AssetDatabase.GUIDToAssetPath)
            .FirstOrDefault(p => Path.GetFileName(p).ToLowerInvariant().Contains(key));
    }

    // Unity usa suavidad (en el alfa) en lugar de rugosidad: hay que invertirla
    private static Texture2D CreateMaskMap(string roughPath)
    {
        Texture2D source = new Texture2D(2, 2);
        source.LoadImage(File.ReadAllBytes(roughPath));
        Color32[] pixels = source.GetPixels32();
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = new Color32(0, 255, 0, (byte)(255 - pixels[i].r));

        Texture2D mask = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
        mask.SetPixels32(pixels);
        string path = TextureFolder + "/Deadpool_Mask.png";
        File.WriteAllBytes(path, mask.EncodeToPNG());
        Object.DestroyImmediate(source);
        Object.DestroyImmediate(mask);

        AssetDatabase.ImportAsset(path);
        TextureImporter ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.sRGBTexture = false;
        ti.alphaSource = TextureImporterAlphaSource.FromInput;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static Material CreateMaterial(Texture2D baseMap, Texture2D mask)
    {
        RenderPipelineAsset pipeline = GraphicsSettings.currentRenderPipeline;
        bool hdrp = pipeline != null && pipeline.GetType().Name.Contains("HDRender");
        string shaderName = pipeline == null ? "Standard"
            : hdrp ? "HDRP/Lit" : "Universal Render Pipeline/Lit";
        Shader shader = Shader.Find(shaderName);
        if (shader == null)
        {
            Fail("No se encuentra el shader " + shaderName);
            return null;
        }

        string path = MaterialFolder + "/Deadpool.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.shader = shader;

        if (hdrp)
        {
            mat.SetTexture("_BaseColorMap", baseMap);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetTexture("_MaskMap", mask);
            mat.EnableKeyword("_MASKMAP");
        }
        else if (pipeline != null) // URP
        {
            mat.SetTexture("_BaseMap", baseMap);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetTexture("_MetallicGlossMap", mask);
            mat.SetFloat("_Smoothness", 1f);
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
        }
        else // Built-in
        {
            mat.SetTexture("_MainTex", baseMap);
            mat.color = Color.white;
            mat.SetTexture("_MetallicGlossMap", mask);
            mat.SetFloat("_GlossMapScale", 1f);
            mat.EnableKeyword("_METALLICGLOSSMAP");
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Bounds GetBounds(GameObject go)
    {
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer r in renderers) bounds.Encapsulate(r.bounds);
        return bounds;
    }

    private static void Fail(string message)
    {
        EditorUtility.DisplayDialog("Error", message, "Aceptar");
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace("\\", "/");
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
#endif
