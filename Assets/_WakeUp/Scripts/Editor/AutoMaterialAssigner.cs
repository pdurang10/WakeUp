
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.IO;

public class AutoMaterialAssigner : EditorWindow
{
    [MenuItem("Tools/Auto Material Assigner")]
    static void Open()
    {
        GetWindow<AutoMaterialAssigner>("Material Assigner");
    }

    [System.Serializable]
    public class MaterialSetup
    {
        public string materialName;
        public string albedoName;
        public string normalName;
        public string aoName;
    }

    MaterialSetup[] setups =
    {
        new MaterialSetup {
            materialName = "lambert4",
            albedoName = "lambert1_albedo",
            normalName = "lambert1_normal",
            aoName = "lambert1_AO"
        },
        new MaterialSetup {
            materialName = "lambert6",
            albedoName = "lambert2221_albedo"
        },
        new MaterialSetup {
            materialName = "zombie_lambert2",
            albedoName = "lambert3_albedo",
            normalName = "lambert3_normal",
            aoName = "lambert3_AO"
        },
        new MaterialSetup {
            materialName = "zombie_lambert3",
            albedoName = "lambert3_albedo",
            normalName = "lambert3_normal",
            aoName = "lambert3_AO"
        }
    };

    
    Texture2D FindTexture(string textureName)
    {
        // Evitar errores cuando no hay nombre de textura
        if (string.IsNullOrEmpty(textureName))
            return null;

        string[] guids = AssetDatabase.FindAssets(
            textureName + " t:Texture2D"
        );

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);

            if (Path.GetFileNameWithoutExtension(path)
                .ToLower().Contains(textureName.ToLower()))
            {
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
        }

        Debug.LogWarning("No se encontró la textura: " + textureName);
        return null;
    }


    void OnGUI()
    {
        GUILayout.Label("Automatic Material Setup",
            EditorStyles.boldLabel);

        if (GUILayout.Button("Apply Materials To Selected Machine"))
        {
            ApplyMaterials();
        }
    }

    void ApplyMaterials()
    {
        GameObject machine = Selection.activeGameObject;

        if (machine == null)
        {
            Debug.LogError("Select the arcade machine first!");
            return;
        }

        foreach (MaterialSetup setup in setups)
        {
            string[] guids = AssetDatabase.FindAssets(
                setup.materialName + " t:Material"
            );

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);

                Material mat =
                    AssetDatabase.LoadAssetAtPath<Material>(path);

                if (mat == null ||
                    mat.name.ToLower() != setup.materialName.ToLower())
                    continue;

                mat.shader = Shader.Find(
                    "Universal Render Pipeline/Lit"
                );

                Texture2D albedo = FindTexture(setup.albedoName);

                if (albedo != null)
                    mat.SetTexture("_BaseMap", albedo);

                Texture2D normal = FindTexture(setup.normalName);

                if (normal != null)
                {
                    string normalPath =
                        AssetDatabase.GetAssetPath(normal);

                    TextureImporter importer =
                        AssetImporter.GetAtPath(normalPath)
                        as TextureImporter;

                    if (importer != null &&
                        importer.textureType !=
                        TextureImporterType.NormalMap)
                    {
                        importer.textureType =
                            TextureImporterType.NormalMap;
                        importer.SaveAndReimport();
                    }

                    mat.SetTexture("_BumpMap", normal);
                    mat.EnableKeyword("_NORMALMAP");
                }

                Texture2D ao = FindTexture(setup.aoName);

                if (ao != null)
                    mat.SetTexture("_OcclusionMap", ao);

                EditorUtility.SetDirty(mat);

                Debug.Log("Updated material: " + mat.name);
            }
        }

        AssetDatabase.SaveAssets();

        Debug.Log("Material assignment completed!");
    }
}
