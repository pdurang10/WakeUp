#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif
using UnityEditor.Events;
using UnityEngine.Events;
using System.IO;

/// <summary>
/// Generador básico del sistema de inspección de coleccionables.
/// Selecciona en la escena el objeto raíz del modelo 3D y ejecuta:
/// Tools > Horror Escape Room > Create Collectible System
/// </summary>
public class CollectibleAutoSetup : EditorWindow
{
    private HorrorItemData itemData;
    private GameObject modelRoot;
    private Behaviour playerController;
    private string outputFolder = "Assets/Collectibles";
    private bool createPrefabFromSelectedModel = true;
    private bool addBoxColliderIfMissing = true;

    [MenuItem("Tools/Horror Escape Room/Create Collectible System")]
    private static void Open()
    {
        GetWindow<CollectibleAutoSetup>("Collectible Setup");
    }

    private void OnGUI()
    {
        EditorGUILayout.HelpBox(
            "Selecciona el objeto raíz del modelo 3D en la escena. El generador creará el prefab de inspección, el panel UI y conectará los componentes del sistema.",
            MessageType.Info);

        itemData = (HorrorItemData)EditorGUILayout.ObjectField("Horror Item Data", itemData, typeof(HorrorItemData), false);
        modelRoot = (GameObject)EditorGUILayout.ObjectField("Modelo 3D (Scene)", modelRoot, typeof(GameObject), true);
        playerController = (Behaviour)EditorGUILayout.ObjectField("Controlador del jugador (opcional)", playerController, typeof(Behaviour), true);
        outputFolder = EditorGUILayout.TextField("Carpeta de salida", outputFolder);
        createPrefabFromSelectedModel = EditorGUILayout.Toggle("Crear prefab desde el modelo", createPrefabFromSelectedModel);
        addBoxColliderIfMissing = EditorGUILayout.Toggle("Añadir BoxCollider si falta", addBoxColliderIfMissing);

        if (GUILayout.Button("Crear sistema de coleccionable", GUILayout.Height(34)))
            CreateSystem();
    }

    private void CreateSystem()
    {
        if (itemData == null)
        {
            EditorUtility.DisplayDialog("Falta el asset", "Asigna el HorrorItemData del coleccionable.", "Aceptar");
            return;
        }
        if (modelRoot == null)
        {
            EditorUtility.DisplayDialog("Falta el modelo", "Asigna el objeto raíz del modelo 3D que está en la escena.", "Aceptar");
            return;
        }
        if (itemData.category != HorrorItemCategory.Collectibles)
        {
            EditorUtility.DisplayDialog("Categoría incorrecta", "Cambia la categoría del HorrorItemData a Collectibles.", "Aceptar");
            return;
        }

        EnsureFolder(outputFolder);
        EnsureFolder(outputFolder + "/Prefabs");

        GameObject inspectionPrefab = itemData.inspectionPrefab;
        if (createPrefabFromSelectedModel)
        {
            string safeName = MakeSafeFileName(itemData.displayName);
            string prefabPath = outputFolder + "/Prefabs/" + safeName + "_Inspection.prefab";
            GameObject prefabSource = PrefabUtility.IsPartOfPrefabInstance(modelRoot)
                ? PrefabUtility.GetCorrespondingObjectFromSource(modelRoot)
                : modelRoot;

            if (prefabSource == null) prefabSource = modelRoot;
            GameObject prefabAsset = PrefabUtility.SaveAsPrefabAsset(prefabSource, prefabPath);
            if (prefabAsset == null)
            {
                EditorUtility.DisplayDialog("Error", "No se pudo crear el prefab. Comprueba que el modelo seleccionado sea un objeto válido de la escena.", "Aceptar");
                return;
            }
            inspectionPrefab = prefabAsset;
            Undo.RecordObject(itemData, "Assign inspection prefab");
            itemData.inspectionPrefab = inspectionPrefab;
            EditorUtility.SetDirty(itemData);
        }

        // Crear Canvas e interfaz.
        GameObject canvasGO = new GameObject("CollectibleInspectionCanvas",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasGO, "Create collectible canvas");
        Canvas canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        EnsureEventSystem();

        GameObject panel = CreateUIObject("CollectibleInspectionPanel", canvasGO.transform);
        Stretch(panel.GetComponent<RectTransform>());
        Image panelBg = panel.AddComponent<Image>();
        panelBg.color = new Color(0.025f, 0.02f, 0.025f, 0.96f);

        GameObject content = CreateUIObject("Content", panel.transform);
        RectTransform contentRT = content.GetComponent<RectTransform>();
        contentRT.anchorMin = new Vector2(0.08f, 0.08f);
        contentRT.anchorMax = new Vector2(0.92f, 0.92f);
        contentRT.offsetMin = Vector2.zero;
        contentRT.offsetMax = Vector2.zero;

        TMP_Text title = CreateText("Title", content.transform, itemData.displayName.ToUpperInvariant(), 34, TextAlignmentOptions.Center);
        SetRect(title.rectTransform, new Vector2(0.05f, 0.88f), new Vector2(0.95f, 0.99f));

        TMP_Text description = CreateText("Description", content.transform,
            string.IsNullOrWhiteSpace(itemData.inspectionText) ? itemData.shortDescription : itemData.inspectionText,
            20, TextAlignmentOptions.Center);
        SetRect(description.rectTransform, new Vector2(0.08f, 0.76f), new Vector2(0.92f, 0.87f));

        GameObject viewerGO = CreateUIObject("ModelViewer", content.transform);
        RectTransform viewerRT = viewerGO.GetComponent<RectTransform>();
        SetRect(viewerRT, new Vector2(0.18f, 0.20f), new Vector2(0.82f, 0.74f));
        RawImage raw = viewerGO.AddComponent<RawImage>();
        raw.color = Color.white;
        raw.raycastTarget = true;
        HorrorModelViewer viewer = viewerGO.AddComponent<HorrorModelViewer>();

        Button collectButton = CreateButton("CollectButton", content.transform, "COLECCIONAR", new Vector2(0.54f, 0.04f), new Vector2(0.78f, 0.15f));
        Button cancelButton = CreateButton("CancelButton", content.transform, "CANCELAR", new Vector2(0.22f, 0.04f), new Vector2(0.46f, 0.15f));

        GameObject managerGO = new GameObject("CollectibleInspectionManager");
        Undo.RegisterCreatedObjectUndo(managerGO, "Create collectible inspection manager");
        HorrorCollectibleInspectionUI inspectionUI = managerGO.AddComponent<HorrorCollectibleInspectionUI>();

        SetObject(inspectionUI, "panelRoot", panel);
        SetObject(inspectionUI, "modelViewer", viewer);
        SetObject(inspectionUI, "titleText", title);
        SetObject(inspectionUI, "descriptionText", description);
        SetObject(inspectionUI, "collectButton", collectButton);
        SetObject(inspectionUI, "cancelButton", cancelButton);
        SetObject(inspectionUI, "collectButtonLabel", collectButton.GetComponentInChildren<TMP_Text>());
        SetObject(inspectionUI, "playerController", playerController);
        panel.SetActive(false);

        // Conectar el objeto del mundo al asset y al panel de inspección.
        HorrorCollectiblePickup pickup = modelRoot.GetComponent<HorrorCollectiblePickup>();
        if (pickup == null) pickup = Undo.AddComponent<HorrorCollectiblePickup>(modelRoot);
        SetObject(pickup, "itemData", itemData);
        SetObject(pickup, "inspectionUI", inspectionUI);

        if (addBoxColliderIfMissing && modelRoot.GetComponentInChildren<Collider>() == null)
        {
            BoxCollider box = Undo.AddComponent<BoxCollider>(modelRoot);
            Renderer[] renderers = modelRoot.GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0)
            {
                Bounds b = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
                box.center = modelRoot.transform.InverseTransformPoint(b.center);
                Vector3 localSize = modelRoot.transform.InverseTransformVector(b.size);
                box.size = new Vector3(Mathf.Abs(localSize.x), Mathf.Abs(localSize.y), Mathf.Abs(localSize.z));
            }
        }

        EditorSceneManager.MarkSceneDirty(modelRoot.scene);
        Selection.activeGameObject = modelRoot;
        EditorUtility.DisplayDialog("Sistema creado",
            "Se ha creado el Canvas de inspección y se han conectado los componentes.\n\nComprueba el controlador del jugador y que PlayerInteractor detecte HorrorCollectiblePickup.\n\nEl prefab usa el modelo seleccionado; no genera geometría Funko nueva.",
            "Aceptar");
    }

    private static void SetObject(Object target, string propertyName, Object value)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty prop = so.FindProperty(propertyName);
        if (prop == null)
        {
            Debug.LogWarning("No se encontró el campo '" + propertyName + "' en " + target.GetType().Name);
            return;
        }
        prop.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(target);
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        go.transform.SetParent(parent, false);
        return go;
    }

    private static TMP_Text CreateText(string name, Transform parent, string value, float size, TextAlignmentOptions alignment)
    {
        GameObject go = CreateUIObject(name, parent);
        TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = size;
        text.alignment = alignment;
        text.color = Color.white;
        text.textWrappingMode = TMPro.TextWrappingModes.Normal;
        if (TMP_Settings.defaultFontAsset != null) text.font = TMP_Settings.defaultFontAsset;
        return text;
    }

    private static Button CreateButton(string name, Transform parent, string label, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject go = CreateUIObject(name, parent);
        RectTransform rt = go.GetComponent<RectTransform>();
        SetRect(rt, anchorMin, anchorMax);
        Image image = go.AddComponent<Image>();
        image.color = name == "CollectButton" ? new Color(0.55f, 0.08f, 0.10f, 1f) : new Color(0.18f, 0.18f, 0.20f, 1f);
        Button button = go.AddComponent<Button>();
        button.targetGraphic = image;

        TMP_Text text = CreateText("Label", go.transform, label, 22, TextAlignmentOptions.Center);
        Stretch(text.rectTransform);
        text.raycastTarget = false;
        return button;
    }

    private static void SetRect(RectTransform rt, Vector2 min, Vector2 max)
    {
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void EnsureEventSystem()
    {
        if (Object.FindAnyObjectByType<EventSystem>() != null)
            return;

#if ENABLE_INPUT_SYSTEM
        GameObject es = new GameObject(
            "EventSystem",
            typeof(EventSystem),
            typeof(InputSystemUIInputModule)
        );
#else
    GameObject es = new GameObject(
        "EventSystem",
        typeof(EventSystem),
        typeof(StandaloneInputModule)
    );
#endif

        Undo.RegisterCreatedObjectUndo(es, "Create EventSystem");
    }

    private static void EnsureFolder(string path)
    {
        string[] parts = path.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }

    private static string MakeSafeFileName(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) value = "Collectible";
        foreach (char c in Path.GetInvalidFileNameChars()) value = value.Replace(c, '_');
        return value.Replace(' ', '_');
    }
}
#endif
