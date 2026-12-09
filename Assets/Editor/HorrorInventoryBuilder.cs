using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;
using System;

public class HorrorInventoryBuilder : EditorWindow
{
    private HorrorInventoryUI inventoryUI;
    private GameObject slotPrefab;

    [MenuItem("Tools/Survival Horror/Crear inventario horizontal")]
    public static void Open()
    {
        GetWindow<HorrorInventoryBuilder>("Crear inventario");
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Inventario Survival Horror", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Construye una interfaz horizontal a pantalla completa y conecta sus referencias al HorrorInventoryUI de la escena.",
            MessageType.Info);

        inventoryUI = (HorrorInventoryUI)EditorGUILayout.ObjectField(
            "HorrorInventoryUI", inventoryUI, typeof(HorrorInventoryUI), true);

        slotPrefab = (GameObject)EditorGUILayout.ObjectField(
            "Prefab de slot existente", slotPrefab, typeof(GameObject), false);

        if (GUILayout.Button("Buscar HorrorInventoryUI en la escena"))
            inventoryUI = FindObjectOfType<HorrorInventoryUI>();

        EditorGUILayout.Space();

        using (new EditorGUI.DisabledScope(inventoryUI == null || slotPrefab == null))
        {
            if (GUILayout.Button("CREAR / REEMPLAZAR INTERFAZ", GUILayout.Height(38)))
                Build();
        }

        if (inventoryUI == null)
            EditorGUILayout.HelpBox("Asigna o busca el objeto que contiene HorrorInventoryUI.", MessageType.Warning);
        if (slotPrefab == null)
            EditorGUILayout.HelpBox("Arrastra aquí tu prefab de slot (el que contiene HorrorInventorySlot).", MessageType.Warning);
    }

    private static void SetRef(SerializedObject so, string propertyName, UnityEngine.Object value)
    {
        SerializedProperty p = so.FindProperty(propertyName);
        if (p != null)
        {
            p.objectReferenceValue = value;
        }
        else
        {
            Debug.LogWarning("No se encontró el campo serializado '" + propertyName + "' en " + so.targetObject.name);
        }
    }

    private static RectTransform Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return rt;
    }

    private static GameObject MakeUI(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 offsetMin, Vector2 offsetMax, Color color, bool addImage = true)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;

        if (addImage)
        {
            Image img = go.AddComponent<Image>();
            img.color = color;
        }
        return go;
    }

    private static TextMeshProUGUI MakeText(string name, Transform parent, string value, int size,
        Color color, TextAlignmentOptions alignment = TextAlignmentOptions.Left)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.text = value;
        t.fontSize = size;
        t.color = color;
        t.alignment = alignment;
        t.raycastTarget = false;

        RectTransform rt = t.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(12, 5);
        rt.offsetMax = new Vector2(-12, -5);

        return t;
    }

    private static Button MakeButton(string name, Transform parent, string label)
    {
        GameObject go = MakeUI(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
            new Color32(48, 34, 36, 255));
        Button b = go.AddComponent<Button>();
        ColorBlock cb = b.colors;
        cb.normalColor = new Color32(48, 34, 36, 255);
        cb.highlightedColor = new Color32(91, 39, 43, 255);
        cb.pressedColor = new Color32(130, 43, 48, 255);
        cb.selectedColor = new Color32(91, 39, 43, 255);
        cb.disabledColor = new Color32(35, 30, 31, 180);
        b.colors = cb;
        MakeText("Label", go.transform, label, 15, new Color32(230, 218, 216, 255),
            TextAlignmentOptions.Center);
        return b;
    }

    private void Build()
    {
        if (inventoryUI == null || slotPrefab == null) return;

        // Elimina solamente el Canvas generado anteriormente por esta herramienta.
        Transform old = inventoryUI.transform.Find("HorrorInventoryCanvas");
        if (old != null)
        {
            Undo.DestroyObjectImmediate(old.gameObject);
        }

        Canvas canvas = null;
        GameObject canvasGO = new GameObject("HorrorInventoryCanvas",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasGO, "Crear inventario de terror");
        canvasGO.transform.SetParent(inventoryUI.transform, false);

        canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        if (UnityEngine.Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem",
                typeof(UnityEngine.EventSystems.EventSystem),
                typeof(UnityEngine.EventSystems.StandaloneInputModule));
            Undo.RegisterCreatedObjectUndo(es, "Crear EventSystem");
        }

        Color black = new Color32(10, 9, 11, 248);
        Color panel = new Color32(24, 21, 24, 255);
        Color red = new Color32(105, 31, 38, 255);
        Color pale = new Color32(225, 214, 211, 255);

        GameObject root = MakeUI("InventoryRoot", canvasGO.transform, Vector2.zero, Vector2.one,
            Vector2.zero, Vector2.zero, black);
        GameObject frame = MakeUI("MainFrame", root.transform, new Vector2(0.035f, 0.045f),
            new Vector2(0.965f, 0.955f), Vector2.zero, Vector2.zero, panel);

        // Cabecera
        GameObject header = MakeUI("Header", frame.transform, new Vector2(0, 0.86f),
            new Vector2(1, 1), Vector2.zero, Vector2.zero, new Color32(17, 15, 17, 255));
        TextMeshProUGUI title = MakeText("PageTitle", header.transform, "INVENTARIO", 34, pale);
        title.fontStyle = FontStyles.Bold;
        TextMeshProUGUI subtitle = MakeText("Subtitle", header.transform,
            "ARCHIVO DE SUPERVIVENCIA  //  EXAMINA LO QUE HAS ENCONTRADO", 13,
            new Color32(151, 129, 130, 255), TextAlignmentOptions.Right);
        subtitle.rectTransform.offsetMin = new Vector2(12, 5);
        subtitle.rectTransform.offsetMax = new Vector2(-25, -5);

        GameObject countGO = MakeUI("ItemCount", header.transform, new Vector2(0.84f, 0.05f),
            new Vector2(0.99f, 0.48f), Vector2.zero, Vector2.zero, new Color(0,0,0,0), false);
        TextMeshProUGUI count = MakeText("CountText", countGO.transform, "0 OBJETOS", 13,
            new Color32(180, 157, 157, 255), TextAlignmentOptions.Right);

        // Barra de categorías
        GameObject categories = MakeUI("Categories", frame.transform, new Vector2(0, 0.77f),
            new Vector2(1, 0.86f), new Vector2(10, 0), new Vector2(-10, -2),
            new Color32(15, 13, 15, 255));
        HorizontalLayoutGroup hlg = categories.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(8, 8, 7, 7);
        hlg.spacing = 8;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = true;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;

        Button all = MakeButton("AllButton", categories.transform, "TODO");
        Button objects = MakeButton("ObjectsButton", categories.transform, "OBJETOS");
        Button clues = MakeButton("CluesButton", categories.transform, "PISTAS");
        Button documents = MakeButton("DocumentsButton", categories.transform, "DOCUMENTOS");
        Button tapes = MakeButton("TapesButton", categories.transform, "CINTAS");
        Button keyItems = MakeButton("KeyItemsButton", categories.transform, "OBJ. CLAVE");
        Button collectibles = MakeButton("CollectiblesButton", categories.transform, "COLECCIONABLES");

        // Zona inferior: cuadrícula a la izquierda e inspector a la derecha.
        GameObject content = MakeUI("Content", frame.transform, new Vector2(0, 0),
            new Vector2(1, 0.77f), new Vector2(10, 10), new Vector2(-10, -8),
            new Color(0,0,0,0), false);

        GameObject left = MakeUI("ItemsArea", content.transform, new Vector2(0, 0),
            new Vector2(0.61f, 1), Vector2.zero, new Vector2(-10, 0), panel);
        GameObject gridTitle = MakeUI("ItemsHeading", left.transform, new Vector2(0, 0.91f),
            new Vector2(1, 1), Vector2.zero, Vector2.zero, new Color32(31, 26, 29, 255));
        MakeText("HeadingText", gridTitle.transform, "OBJETOS ENCONTRADOS", 15,
            new Color32(190, 166, 164, 255));

        GameObject scrollGO = MakeUI("ItemsScrollView", left.transform, Vector2.zero,
            new Vector2(1, 0.91f), new Vector2(8, 8), new Vector2(-8, -8),
            new Color32(14, 13, 15, 255));
        ScrollRect scroll = scrollGO.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;

        GameObject viewport = MakeUI("Viewport", scrollGO.transform, Vector2.zero, Vector2.one,
            Vector2.zero, Vector2.zero, new Color(1,1,1,0));
        viewport.AddComponent<RectMask2D>();

        GameObject slots = new GameObject("SlotContainer", typeof(RectTransform));
        slots.transform.SetParent(viewport.transform, false);
        RectTransform slotsRT = slots.GetComponent<RectTransform>();
        slotsRT.anchorMin = new Vector2(0, 1);
        slotsRT.anchorMax = new Vector2(1, 1);
        slotsRT.pivot = new Vector2(0.5f, 1);
        slotsRT.anchoredPosition = Vector2.zero;
        slotsRT.sizeDelta = new Vector2(0, 500);

        GridLayoutGroup grid = slots.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(175, 190);
        grid.spacing = new Vector2(12, 12);
        grid.padding = new RectOffset(12, 12, 12, 12);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 3;
        ContentSizeFitter fitter = slots.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.viewport = viewport.GetComponent<RectTransform>();
        scroll.content = slotsRT;

        // Inspector lateral
        GameObject inspectorGO = MakeUI("InspectorPanel", content.transform,
            new Vector2(0.61f, 0), new Vector2(1, 1), new Vector2(10, 0),
            Vector2.zero, new Color32(19, 17, 20, 255));
        HorrorInventoryInspector inspector = inspectorGO.AddComponent<HorrorInventoryInspector>();

        GameObject preview = MakeUI("ModelPreview", inspectorGO.transform,
            new Vector2(0.05f, 0.48f), new Vector2(0.95f, 0.96f),
            Vector2.zero, Vector2.zero, new Color32(12, 11, 13, 255));
        GameObject modelRoot = new GameObject("ModelRoot", typeof(RectTransform));
        modelRoot.transform.SetParent(preview.transform, false);
        RectTransform modelRT = modelRoot.GetComponent<RectTransform>();
        Stretch(modelRT);

        TextMeshProUGUI itemName = MakeText("ItemName", inspectorGO.transform,
            "SELECCIONA UN OBJETO", 23, pale);
        itemName.rectTransform.anchorMin = new Vector2(0.05f, 0.39f);
        itemName.rectTransform.anchorMax = new Vector2(0.95f, 0.47f);
        itemName.rectTransform.offsetMin = Vector2.zero;
        itemName.rectTransform.offsetMax = Vector2.zero;
        itemName.fontStyle = FontStyles.Bold;

        TextMeshProUGUI description = MakeText("ItemDescription", inspectorGO.transform,
            "Selecciona un objeto de la cuadrícula para examinarlo.", 16,
            new Color32(199, 186, 184, 255));
        description.rectTransform.anchorMin = new Vector2(0.05f, 0.19f);
        description.rectTransform.anchorMax = new Vector2(0.95f, 0.38f);
        description.rectTransform.offsetMin = Vector2.zero;
        description.rectTransform.offsetMax = Vector2.zero;

        TextMeshProUGUI lore = MakeText("ItemLore", inspectorGO.transform,
            "", 14, new Color32(145, 127, 129, 255));
        lore.rectTransform.anchorMin = new Vector2(0.05f, 0.09f);
        lore.rectTransform.anchorMax = new Vector2(0.95f, 0.19f);
        lore.rectTransform.offsetMin = Vector2.zero;
        lore.rectTransform.offsetMax = Vector2.zero;

        Button playTape = MakeButton("PlayTapeButton", inspectorGO.transform, "REPRODUCIR CINTA");
        RectTransform playRT = playTape.GetComponent<RectTransform>();
        playRT.anchorMin = new Vector2(0.05f, 0.025f);
        playRT.anchorMax = new Vector2(0.52f, 0.085f);
        playRT.offsetMin = Vector2.zero;
        playRT.offsetMax = Vector2.zero;

        Button closeInspector = MakeButton("CloseInspectorButton", inspectorGO.transform, "CERRAR VISTA");
        RectTransform closeRT = closeInspector.GetComponent<RectTransform>();
        closeRT.anchorMin = new Vector2(0.55f, 0.025f);
        closeRT.anchorMax = new Vector2(0.95f, 0.085f);
        closeRT.offsetMin = Vector2.zero;
        closeRT.offsetMax = Vector2.zero;

        // Conectar el componente Inspector.
        SerializedObject inspectorSO = new SerializedObject(inspector);
        SetRef(inspectorSO, "modelRoot", modelRoot.transform);
        SetRef(inspectorSO, "itemName", itemName);
        SetRef(inspectorSO, "itemDescription", description);
        SetRef(inspectorSO, "itemLore", lore);
        SetRef(inspectorSO, "closeButton", closeInspector);
        SetRef(inspectorSO, "playTapeButton", playTape);
        Transform playLabel = playTape.transform.Find("Label");
        if (playLabel != null)
            SetRef(inspectorSO, "playTapeButtonLabel", playLabel.GetComponent<TextMeshProUGUI>());
        inspectorSO.ApplyModifiedPropertiesWithoutUndo();

        // Conectar el inventario existente.
        SerializedObject uiSO = new SerializedObject(inventoryUI);
        SetRef(uiSO, "inventoryRoot", root);
        SetRef(uiSO, "inventoryPanel", frame);
        SetRef(uiSO, "inspector", inspector);
        SetRef(uiSO, "slotContainer", slots.transform);
        SetRef(uiSO, "slotPrefab", slotPrefab);
        SetRef(uiSO, "pageTitle", title);
        SetRef(uiSO, "itemCountText", count);
        SetRef(uiSO, "allButton", all);
        SetRef(uiSO, "objectsButton", objects);
        SetRef(uiSO, "cluesButton", clues);
        SetRef(uiSO, "documentsButton", documents);
        SetRef(uiSO, "tapesButton", tapes);
        SetRef(uiSO, "keyItemsButton", keyItems);
        SetRef(uiSO, "collectiblesButton", collectibles);
        uiSO.ApplyModifiedPropertiesWithoutUndo();

        // El panel se activa al iniciar y el propio HorrorInventoryUI lo ocultará en Awake.
        EditorUtility.SetDirty(inventoryUI);
        Selection.activeGameObject = canvasGO;
        Debug.Log("Interfaz horizontal creada. Revisa el prefab de slot y prueba Play.");
    }
}
