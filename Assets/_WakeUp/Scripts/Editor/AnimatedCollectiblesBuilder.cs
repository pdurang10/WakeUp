#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class AnimatedCollectiblesBuilder
{
    private const string Folder = "Assets/_WakeUp/Prefabs/Collectibles";

    private class Entry
    {
        public string file, name, title, idle, move, left, right, tired;
        public float yaw;
        public CollectibleMover.Mode mode;
    }

    private static Entry Car(string file, string name, string title, string hop)
    {
        return new Entry { file = file, name = name, title = title, mode = CollectibleMover.Mode.Flee,
            idle = "emo_idle_zero_mph_01", move = hop, tired = "emo_idle_lookdown" };
    }

    private static readonly Entry[] Entries =
    {
        new Entry { file = "Lightning McQueen Materdor", name = "McQueen", title = "McQueen Torero",
            mode = CollectibleMover.Mode.Dodge, idle = "MCQD_BEF_BOUNCE",
            left = "MCQD_BEFT_SidestepL", right = "MCQD_BEFT_SidestepR", tired = "McQD_BEFT_TAUNT0" },
        Car("Miguel Camino", "Miguel", "Miguel Camino", "tour_bunnyhop"),
        Car("DJ", "DJ", "DJ", "rally_bunnyhop"),
        Car("Wingo", "Wingo", "Wingo", "rally_bunnyhop"),
    };

    [MenuItem("Tools/Horror Escape Room/Create Animated Collectibles")]
    public static void CreateAll()
    {
        if (!AssetDatabase.IsValidFolder(Folder + "/Animations"))
            AssetDatabase.CreateFolder(Folder, "Animations");

        var ui = Resources.FindObjectsOfTypeAll<HorrorCollectibleInspectionUI>()
            .FirstOrDefault(c => c.gameObject.scene.IsValid());
        string missing = "";
        int index = 0;

        foreach (Entry e in Entries)
        {
            string path = AssetDatabase.FindAssets(e.file)
                .Select(AssetDatabase.GUIDToAssetPath)
                .FirstOrDefault(p => Path.GetFileName(p) == e.file + ".glb");
            GameObject source = path == null ? null : AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (source == null) { missing += "\n" + e.file + ".glb"; continue; }

            GameObject root = new GameObject(e.name + "_Collectible");
            GameObject model = Object.Instantiate(source, root.transform);
            model.name = "Model";

            // El componente Animation va donde estaba el del importador
            Animator animator = model.GetComponentInChildren<Animator>();
            Animation old = model.GetComponentInChildren<Animation>();
            GameObject host = animator != null ? animator.gameObject : old != null ? old.gameObject : model;
            if (animator != null) Object.DestroyImmediate(animator);
            if (old != null) Object.DestroyImmediate(old);
            Animation anim = host.AddComponent<Animation>();

            AnimationClip[] clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().ToArray();
            AnimationClip idle = AddClip(anim, clips, e, "idle", e.idle);
            AddClip(anim, clips, e, "move", e.move);
            AddClip(anim, clips, e, "left", e.left);
            AddClip(anim, clips, e, "right", e.right);
            AddClip(anim, clips, e, "tired", e.tired);
            anim.clip = idle;
            if (idle == null) missing += "\nAnimaciones de " + e.file;
            else idle.SampleAnimation(host, 0f);

            model.transform.localRotation = Quaternion.Euler(0, e.yaw, 0) * model.transform.localRotation;
            Bounds b = GetBounds(root);
            model.transform.localScale *= 2.9f / Mathf.Max(b.size.x, b.size.y, b.size.z);
            b = GetBounds(root);
            model.transform.position -= new Vector3(b.center.x, b.min.y, b.center.z);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, Folder + "/" + e.name + "_Collectible.prefab");
            Object.DestroyImmediate(root);

            Sprite icon = CreateIcon(prefab, Folder + "/" + e.name + "_Icon.png");

            string dataPath = Folder + "/Collectible_" + e.name + "_001.asset";
            HorrorItemData data = AssetDatabase.LoadAssetAtPath<HorrorItemData>(dataPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<HorrorItemData>();
                data.itemId = "collectible_" + e.name.ToLowerInvariant() + "_001";
                data.displayName = e.title;
                data.shortDescription = "Una figura de colección.";
                data.inspectionText = "Una figura de colección.";
                data.category = HorrorItemCategory.Collectibles;
                data.inspectionScale = 1f;
                data.inspectionRotationOffset = new Vector3(0, 180, 0);
                AssetDatabase.CreateAsset(data, dataPath);
            }
            data.inspectionPrefab = prefab;
            data.inventoryIcon = icon;
            EditorUtility.SetDirty(data);

            CreatePickup(prefab, data, ui, e.mode, index++);
        }

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkAllScenesDirty();
        EditorUtility.DisplayDialog("Terminado",
            missing == "" ? "Coleccionables creados." : "No encuentro:" + missing, "Aceptar");
    }

    // Copia el clip como "legacy" para poder reproducirlo sin Animator Controller
    private static AnimationClip AddClip(Animation anim, AnimationClip[] clips, Entry e, string key, string clipName)
    {
        if (clipName == null) return null;
        AnimationClip source = clips.FirstOrDefault(c => c.name.ToLowerInvariant() == clipName.ToLowerInvariant());
        if (source == null) return null;

        string path = Folder + "/Animations/" + e.name + "_" + key + ".anim";
        AnimationClip copy = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (copy == null)
        {
            copy = Object.Instantiate(source);
            copy.legacy = true;
            AssetDatabase.CreateAsset(copy, path);
        }
        anim.AddClip(copy, key);
        return copy;
    }

    private static void CreatePickup(GameObject prefab, HorrorItemData data,
        HorrorCollectibleInspectionUI ui, CollectibleMover.Mode mode, int index)
    {
        string name = "Pickup_" + prefab.name;
        if (GameObject.Find(name) != null) return;

        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.name = name;
        Undo.RegisterCreatedObjectUndo(go, "Create pickup");

        Bounds b = GetBounds(go);
        BoxCollider box = go.AddComponent<BoxCollider>();
        box.center = b.center - go.transform.position;
        box.size = b.size;

        GameObject reference = GameObject.Find("Deadpool_Collectible");
        Vector3 start = reference != null ? reference.transform.position : Vector3.zero;
        go.transform.localScale = Vector3.one * 0.1f;
        go.transform.position = start + Vector3.forward * 0.7f * (index + 1);

        SerializedObject so = new SerializedObject(go.AddComponent<HorrorCollectiblePickup>());
        so.FindProperty("itemData").objectReferenceValue = data;
        so.FindProperty("inspectionUI").objectReferenceValue = ui;
        so.ApplyModifiedProperties();

        go.AddComponent<CollectibleMover>().mode = mode;
    }

    private static Sprite CreateIcon(GameObject prefab, string path)
    {
        const int size = 512;
        GameObject model = Object.Instantiate(prefab, Vector3.one * 5000f, Quaternion.identity);
        Animation anim = model.GetComponentInChildren<Animation>();
        if (anim != null && anim.clip != null) anim.clip.SampleAnimation(anim.gameObject, 0f);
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
