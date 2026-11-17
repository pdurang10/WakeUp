using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class OrfanatoURPMaterialInstaller
{
    [MenuItem("Tools/Orfanato/Crear materiales URP")]
    public static void CreateMaterials()
    {
        const string root = "Assets/Orfanato_URP_Materials";
        const string textures = root + "/Textures";
        const string materials = root + "/Materials";

        if (!AssetDatabase.IsValidFolder(root))
            AssetDatabase.CreateFolder("Assets", "Orfanato_URP_Materials");
        if (!AssetDatabase.IsValidFolder(materials))
            AssetDatabase.CreateFolder(root, "Materials");

        CreateOne("MAT_Wall_AgedPlaster", textures, materials, 0.82f, 0.22f);
        CreateOne("MAT_Floor_OldStone", textures, materials, 0.88f, 0.18f);
        CreateOne("MAT_Ceiling_AgedPlaster", textures, materials, 0.86f, 0.16f);
        CreateOne("MAT_Wall_Baseboard", textures, materials, 0.84f, 0.20f);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("Orfanato URP",
            "Materiales creados en Assets/Orfanato_URP_Materials/Materials", "OK");
    }

    static void CreateOne(string name, string textureFolder, string materialFolder,
        float aoStrength, float bumpScale)
    {
        string basePath = textureFolder + "/" + name + "_BaseColor.png";
        string normalPath = textureFolder + "/" + name + "_Normal.png";
        string aoPath = textureFolder + "/" + name + "_AO.png";
        string msPath = textureFolder + "/" + name + "_MetallicSmoothness.png";

        Texture2D baseMap = LoadTexture(basePath, false);
        Texture2D normalMap = LoadTexture(normalPath, true);
        Texture2D aoMap = LoadTexture(aoPath, false);
        Texture2D msMap = LoadTexture(msPath, false);

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Simple Lit");
        if (shader == null) shader = Shader.Find("Standard");

        Material mat = new Material(shader);
        mat.name = name;

        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", baseMap);
        else if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", baseMap);

        if (mat.HasProperty("_BumpMap"))
        {
            mat.SetTexture("_BumpMap", normalMap);
            mat.SetFloat("_BumpScale", bumpScale);
            mat.EnableKeyword("_NORMALMAP");
        }

        if (mat.HasProperty("_OcclusionMap"))
        {
            mat.SetTexture("_OcclusionMap", aoMap);
            mat.SetFloat("_OcclusionStrength", aoStrength);
        }

        if (mat.HasProperty("_MetallicGlossMap"))
        {
            mat.SetTexture("_MetallicGlossMap", msMap);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.18f);
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
        }

        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 0f);
        if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 2f);

        string assetPath = materialFolder + "/" + name + ".mat";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
        if (existing != null)
        {
            EditorUtility.CopySerialized(mat, existing);
            Object.DestroyImmediate(mat);
            EditorUtility.SetDirty(existing);
        }
        else
        {
            AssetDatabase.CreateAsset(mat, assetPath);
        }
    }

    static Texture2D LoadTexture(string path, bool isNormal)
    {
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (tex == null)
            Debug.LogWarning("No se encuentra la textura: " + path);
        return tex;
    }
}
