#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.IO;

public static class HauntedPaintingPrefabBuilder
{
    [MenuItem("Tools/Horror/Build Antique Painting Prefabs")]
    public static void Build()
    {
        // AssetDatabase exige rutas relativas al proyecto: "Assets/...".
        // No usar DirectoryInfo.FullName, porque devuelve una ruta absoluta de Windows.
        string[] guids = AssetDatabase.FindAssets("HauntedPaintingPrefabBuilder t:MonoScript");
        string scriptPath = null;

        foreach (string guid in guids)
        {
            string candidate = AssetDatabase.GUIDToAssetPath(guid).Replace("\\", "/");
            if (candidate.EndsWith("/Editor/HauntedPaintingPrefabBuilder.cs"))
            {
                scriptPath = candidate;
                break;
            }
        }

        if (string.IsNullOrEmpty(scriptPath))
        {
            Debug.LogError("[Haunted Paintings] No se encuentra HauntedPaintingPrefabBuilder.cs dentro de una carpeta Editor.");
            return;
        }

        string editorDir = Path.GetDirectoryName(scriptPath).Replace("\\", "/");
        string packageRoot = Path.GetDirectoryName(editorDir).Replace("\\", "/");
        string textureDir = packageRoot + "/Textures";
        string prefabDir = packageRoot + "/Prefabs";

        if (!AssetDatabase.IsValidFolder(packageRoot + "/Textures"))
        {
            Debug.LogError("[Haunted Paintings] No existe la carpeta de texturas: " + textureDir +
                ". Comprueba que has descomprimido el paquete completo dentro de Assets.");
            return;
        }

        if (!AssetDatabase.IsValidFolder(prefabDir))
            AssetDatabase.CreateFolder(packageRoot, "Prefabs");

        string[] names = { "Girl", "Nun", "Boy", "ElderlyWoman" };
        int created = 0;

        foreach (string name in names)
        {
            string normalPath = textureDir + "/Portrait_" + name + "_Normal.png";
            string horrorPath = textureDir + "/Portrait_" + name + "_Horror.png";
            Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
            Texture2D horror = AssetDatabase.LoadAssetAtPath<Texture2D>(horrorPath);

            if (!normal || !horror)
            {
                Debug.LogError("[Haunted Paintings] No se encuentran las dos imágenes de " + name +
                    ". Rutas comprobadas: " + normalPath + " y " + horrorPath);
                continue;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (!shader) shader = Shader.Find("Unlit/Texture");
            if (!shader) shader = Shader.Find("Standard");
            if (!shader)
            {
                Debug.LogError("[Haunted Paintings] No se encontró un shader compatible.");
                return;
            }

            string matPath = packageRoot + "/" + name + "_Material.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (!mat)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.shader = shader;
                EditorUtility.SetDirty(mat);
            }
            mat.mainTexture = normal;

            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "Painting_" + name;
            go.transform.localScale = new Vector3(1.0f, 1.35f, 1f);

            Renderer renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = mat;

            HauntedPaintingPrefab behaviour = go.AddComponent<HauntedPaintingPrefab>();
            behaviour.normalPortrait = normal;
            behaviour.horrorPortrait = horror;
            behaviour.portraitRenderer = renderer;

            string prefabPath = prefabDir + "/Painting_" + name + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            Object.DestroyImmediate(go);
            created++;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[Haunted Paintings] Prefabs creados: " + created + " de 4. Carpeta: " + prefabDir);
        EditorUtility.DisplayDialog(
            created == 4 ? "Cuadros creados" : "Creación incompleta",
            "Se han creado " + created + " de 4 prefabs.\\nUbicación: " + prefabDir +
            (created == 4 ? "" : "\\nRevisa la Consola para ver qué archivo falta."),
            "Aceptar");
    }
}
#endif
