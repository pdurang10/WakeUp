#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class NewCollectiblesBuilder
{
    private const string Folder = "Assets/_WakeUp/Prefabs/Collectibles";
    private const float Height = 2.9f;

    // archivo del modelo, nombre, id, nombre visible, giro en Y
    private static readonly (string file, string name, string id, string title, float yaw)[] Models =
    {
        ("ech", "Echo", "collectible_echo_001", "Figura Echo", 0f),
        ("Mr_Potato_Head", "Potato", "collectible_potato_001", "Figura Mr. Potato", 0f),
        ("Poly", "Poly", "collectible_poly_001", "Figura escaneada", 270f),
    };

    [MenuItem("Tools/Horror Escape Room/Create New Collectibles")]
    public static void CreateAll()
    {
        var ui = Resources.FindObjectsOfTypeAll<HorrorCollectibleInspectionUI>()
            .FirstOrDefault(c => c.gameObject.scene.IsValid());
        string missing = "";
        int index = 0;

        foreach (var m in Models)
        {
            string modelPath = AssetDatabase.FindAssets(m.file + " t:Model")
                .Select(AssetDatabase.GUIDToAssetPath)
                .FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == m.file);
            if (modelPath == null) { missing += "\n" + m.file; continue; }

            string normal = Path.GetDirectoryName(modelPath).Replace("\\", "/") + "/" + m.file + "_normal.jpg";
            TextureImporter ni = AssetImporter.GetAtPath(normal) as TextureImporter;
            if (ni != null) { ni.textureType = TextureImporterType.NormalMap; ni.SaveAndReimport(); }

            ModelImporter mi = (ModelImporter)AssetImporter.GetAtPath(modelPath);
            mi.importAnimation = false;
            mi.importCameras = false;
            mi.importLights = false;
            mi.SaveAndReimport();

            // Prefab: conserva los materiales y colores del modelo
            GameObject root = new GameObject(m.name + "_Collectible");
            GameObject model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(modelPath));
            model.transform.SetParent(root.transform, false);
            model.transform.localRotation = Quaternion.Euler(0, m.yaw, 0) * model.transform.localRotation;

            Bounds b = GetBounds(model);
            model.transform.localScale *= Height / Mathf.Max(b.size.x, b.size.y, b.size.z);
            b = GetBounds(model);
            model.transform.position -= new Vector3(b.center.x, b.min.y, b.center.z);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, Folder + "/" + m.name + "_Collectible.prefab");
            Object.DestroyImmediate(root);

            Sprite icon = CreateIcon(prefab, Folder + "/" + m.name + "_Icon.png");

            // Ficha: si ya existe, se respetan tus textos
            string dataPath = Folder + "/Collectible_" + m.name + "_001.asset";
            HorrorItemData data = AssetDatabase.LoadAssetAtPath<HorrorItemData>(dataPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<HorrorItemData>();
                data.itemId = m.id;
                data.displayName = m.title;
                data.shortDescription = "Una figura de colección.";
                data.inspectionText = "Una figura de colección.";
                data.category = HorrorItemCategory.Collectibles;
                data.inspectionScale = 1f;
                AssetDatabase.CreateAsset(data, dataPath);
            }
            data.inspectionPrefab = prefab;
            data.inventoryIcon = icon;
            EditorUtility.SetDirty(data);

            CreatePickup(prefab, data, ui, index++);
        }

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkAllScenesDirty();
        EditorUtility.DisplayDialog("Terminado",
            missing == "" ? "Coleccionables creados." : "No encuentro estos modelos:" + missing, "Aceptar");
    }

    private static void CreatePickup(GameObject prefab, HorrorItemData data,
        HorrorCollectibleInspectionUI ui, int index)
    {
        string name = "Pickup_" + prefab.name;
        if (GameObject.Find(name) != null) return;

        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.name = name;
        Undo.RegisterCreatedObjectUndo(go, "Create pickup");

        // En fila junto a Deadpool, para que los encuentres y los coloques
        GameObject reference = GameObject.Find("Deadpool_Collectible");
        if (reference == null) reference = GameObject.Find("Pickup_Deadpool");
        Vector3 start = reference != null ? reference.transform.position : Vector3.zero;

        Bounds b = GetBounds(go);
        BoxCollider box = go.AddComponent<BoxCollider>();
        box.center = b.center - go.transform.position;
        box.size = b.size;
        go.transform.localScale = Vector3.one * 0.1f;
        go.transform.position = start + Vector3.right * 0.5f * (index + 1);

        SerializedObject so = new SerializedObject(go.AddComponent<HorrorCollectiblePickup>());
        so.FindProperty("itemData").objectReferenceValue = data;
        so.FindProperty("inspectionUI").objectReferenceValue = ui;
        so.ApplyModifiedProperties();
    }

    private static Sprite CreateIcon(GameObject prefab, string path)
    {
        const int size = 512;
        GameObject model = Object.Instantiate(prefab, Vector3.one * 5000f, Quaternion.identity);
        Bounds b = GetBounds(model);

        Camera cam = new GameObject("IconCamera").AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = Mathf.Max(b.extents.x, b.extents.y) * 1.05f;
        cam.transform.position = b.center + Vector3.forward * 10f;
        cam.transform.LookAt(b.center);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.magenta;
        cam.allowHDR = false;
        cam.allowMSAA = false;

        Light light = new GameObject("IconLight").AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(25, 160, 0);

        RenderTexture rt = new RenderTexture(size, size, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        Texture2D shot = new Texture2D(size, size, TextureFormat.RGBA32, false);
        shot.ReadPixels(new Rect(0, 0, size, size), 0, 0);
        RenderTexture.active = null;

        Color32[] px = shot.GetPixels32();
        for (int i = 0; i < px.Length; i++)
            if (px[i].r > 250 && px[i].g < 5 && px[i].b > 250) px[i] = new Color32(0, 0, 0, 0);
            else px[i].a = 255;
        shot.SetPixels32(px);
        File.WriteAllBytes(path, shot.EncodeToPNG());

        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(shot);
        Object.DestroyImmediate(cam.gameObject);
        Object.DestroyImmediate(light.gameObject);
        Object.DestroyImmediate(model);

        AssetDatabase.ImportAsset(path);
        TextureImporter ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.alphaIsTransparency = true;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static Bounds GetBounds(GameObject go)
    {
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
        Bounds b = renderers[0].bounds;
        foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
        return b;
    }
}
#endif
