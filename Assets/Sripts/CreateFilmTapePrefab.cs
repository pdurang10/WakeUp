using UnityEditor;
using UnityEngine;

public static class CreateFilmTapePrefab
{
    [MenuItem("Tools/Film Projector/Create FilmTape Prefab")]
    public static void Create()
    {
        const string folder = "Assets/Cintas";

        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder("Assets", "Cintas");

        // URP shader (with fallback for projects using a different URP Lit name).
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Universal Render Pipeline/Simple Lit");

        if (shader == null)
        {
            Debug.LogError("No se encontró el shader URP/Lit. Comprueba que URP está instalado y configurado.");
            return;
        }

        string materialPath = folder + "/FilmTape_Body.mat";
        Material bodyMaterial = AssetDatabase.LoadAssetAtPath<Material>(materialPath);

        if (bodyMaterial == null)
        {
            bodyMaterial = new Material(shader);
            bodyMaterial.name = "FilmTape_Body";
            AssetDatabase.CreateAsset(bodyMaterial, materialPath);
        }
        else
        {
            bodyMaterial.shader = shader;
        }

        bodyMaterial.color = new Color(0.12f, 0.13f, 0.15f);
        EditorUtility.SetDirty(bodyMaterial);

        GameObject tape = GameObject.CreatePrimitive(PrimitiveType.Cube);
        tape.name = "FilmTape";
        tape.transform.position = Vector3.zero;
        tape.transform.rotation = Quaternion.identity;
        tape.transform.localScale = new Vector3(0.18f, 0.12f, 0.04f);
        tape.GetComponent<MeshRenderer>().sharedMaterial = bodyMaterial;

        // The primitive cube already has a BoxCollider.
        tape.GetComponent<BoxCollider>().isTrigger = false;

        // Attach the existing pickup script.
        var pickupType = System.Type.GetType("FilmTapePickup, Assembly-CSharp");
        if (pickupType == null)
        {
            Debug.LogError("No se encontró FilmTapePickup. Comprueba que FilmTapePickup.cs compila y que la clase se llama exactamente FilmTapePickup.");
            Object.DestroyImmediate(tape);
            return;
        }

        tape.AddComponent(pickupType);

        string prefabPath = folder + "/FilmTape.prefab";
        PrefabUtility.SaveAsPrefabAsset(tape, prefabPath);
        Object.DestroyImmediate(tape);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("Prefab FilmTape URP creado/actualizado en " + prefabPath);
        EditorUtility.DisplayDialog("Prefab actualizado", "Se ha actualizado Assets/Cintas/FilmTape.prefab con un material compatible con URP.", "Aceptar");
    }
}
