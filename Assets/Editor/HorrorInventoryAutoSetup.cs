#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;

public static class HorrorInventoryAutoSetup
{
    [MenuItem("Tools/Horror Inventory/Generar interfaz completa")]
    public static void Generate()
    {
        if (Object.FindAnyObjectByType<HorrorInventoryUI>() != null)
        {
            if (!EditorUtility.DisplayDialog("Inventario encontrado",
                "Ya existe un HorrorInventoryUI en la escena. ¿Quieres crear otro Canvas de inventario igualmente?",
                "Crear otro", "Cancelar")) return;
        }

        GameObject canvasGO = new GameObject("InventoryCanvas_Auto",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasGO, "Generar inventario");
        Canvas canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        CanvasScaler scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        if (Object.FindAnyObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        if (Object.FindAnyObjectByType<HorrorInventory>() == null)
            new GameObject("InventorySystem").AddComponent<HorrorInventory>();

        GameObject root = MakePanel("InventoryRoot", canvasGO.transform, new Color(.025f,.03f,.035f,.97f));
        Stretch(root.GetComponent<RectTransform>(), 0, 0, 0, 0);
        GameObject panel = MakePanel("InventoryPanel", root.transform, new Color(.055f,.065f,.07f,1));
        Stretch(panel.GetComponent<RectTransform>(), 35, 35, 35, 35);

        TMP_Text title = MakeText("PageTitle", panel.transform, "ARCHIVO DE EVIDENCIAS", 32);
        Anchor(title.rectTransform, .04f,.91f,.65f,.98f);
        TMP_Text count = MakeText("ItemCountText", panel.transform, "00 / 00 OBJETOS", 17);
        count.alignment = TextAlignmentOptions.Right;
        Anchor(count.rectTransform, .76f,.92f,.96f,.98f);

        GameObject categories = MakePanel("CategoryPanel", panel.transform, new Color(.09f,.105f,.11f,1));
        Anchor(categories.GetComponent<RectTransform>(), .035f,.12f,.23f,.87f);
        VerticalLayoutGroup v = categories.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(10,10,12,12);
        v.spacing = 10;
        v.childControlHeight = true; v.childControlWidth = true;
        v.childForceExpandHeight = false; v.childForceExpandWidth = true;

        Button bAll = MakeButton(categories.transform, "AllButton", "ARCHIVO");
        Button bObj = MakeButton(categories.transform, "ObjectsButton", "OBJETOS");
        Button bClue = MakeButton(categories.transform, "CluesButton", "PISTAS");
        Button bDoc = MakeButton(categories.transform, "DocumentsButton", "DOCUMENTOS");
        Button bTape = MakeButton(categories.transform, "TapesButton", "CINTAS");
        Button bKey = MakeButton(categories.transform, "KeyItemsButton", "OBJETOS CLAVE");
        Button bCol = MakeButton(categories.transform, "CollectiblesButton", "COLECCIONABLES");

        GameObject slots = new GameObject("SlotsContainer", typeof(RectTransform), typeof(GridLayoutGroup));
        slots.transform.SetParent(panel.transform, false);
        Anchor(slots.GetComponent<RectTransform>(), .255f,.12f,.68f,.87f);
        GridLayoutGroup grid = slots.GetComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(145,160); grid.spacing = new Vector2(12,12);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = 3;

        GameObject inspectorGO = MakePanel("InspectorPanel", panel.transform, new Color(.09f,.105f,.11f,1));
        Anchor(inspectorGO.GetComponent<RectTransform>(), .705f,.12f,.965f,.87f);
        GameObject modelRoot = new GameObject("ModelRoot", typeof(RectTransform));
        modelRoot.transform.SetParent(inspectorGO.transform, false);
        Anchor(modelRoot.GetComponent<RectTransform>(), .08f,.48f,.92f,.91f);

        TMP_Text itemName = MakeText("ItemName", inspectorGO.transform, "SELECCIONA UNA EVIDENCIA", 21);
        Anchor(itemName.rectTransform, .06f,.39f,.94f,.47f);
        TMP_Text desc = MakeText("ItemDescription", inspectorGO.transform, "Descripción del objeto.", 16);
        Anchor(desc.rectTransform, .07f,.25f,.93f,.38f);
        TMP_Text lore = MakeText("ItemLore", inspectorGO.transform, "Aquí aparecerán las pistas y la historia.", 15);
        Anchor(lore.rectTransform, .07f,.08f,.93f,.23f);

        Button close = MakeButton(inspectorGO.transform, "CloseInspectorButton", "VOLVER");
        Anchor(close.GetComponent<RectTransform>(), .60f,.015f,.94f,.075f);
        Button play = MakeButton(inspectorGO.transform, "PlayTapeButton", "REPRODUCIR CINTA");
        Anchor(play.GetComponent<RectTransform>(), .06f,.015f,.55f,.075f);

        TMP_Text hint = MakeText("ControlsHint", panel.transform,
            "I — CERRAR ARCHIVO     ·     ARRASTRAR: GIRAR     ·     RUEDA: ZOOM", 13);
        Anchor(hint.rectTransform, .25f,.025f,.70f,.08f);

        GameObject prefab = CreateSlotPrefab();
        HorrorInventorySlot slot = prefab.GetComponent<HorrorInventorySlot>();

        HorrorInventoryInspector inspector = inspectorGO.AddComponent<HorrorInventoryInspector>();
        Assign(inspector, "modelRoot", modelRoot.transform);
        Assign(inspector, "itemName", itemName);
        Assign(inspector, "itemDescription", desc);
        Assign(inspector, "itemLore", lore);
        Assign(inspector, "closeButton", close);
        Assign(inspector, "playTapeButton", play);

        HorrorInventoryUI ui = canvasGO.AddComponent<HorrorInventoryUI>();
        Assign(ui, "inventoryRoot", root);
        Assign(ui, "inventoryPanel", panel);
        Assign(ui, "inspector", inspector);
        Assign(ui, "slotContainer", slots.transform);
        Assign(ui, "slotPrefab", slot);
        Assign(ui, "pageTitle", title);
        Assign(ui, "itemCountText", count);
        Assign(ui, "allButton", bAll);
        Assign(ui, "objectsButton", bObj);
        Assign(ui, "cluesButton", bClue);
        Assign(ui, "documentsButton", bDoc);
        Assign(ui, "tapesButton", bTape);
        Assign(ui, "keyItemsButton", bKey);
        Assign(ui, "collectiblesButton", bCol);

        root.SetActive(false);
        Selection.activeGameObject = canvasGO;
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        EditorUtility.DisplayDialog("Listo",
            "Interfaz generada y referencias conectadas. Pulsa Play y luego I. Desactiva tu InventoryCanvas antiguo para evitar duplicados.",
            "Aceptar");
    }

    static GameObject CreateSlotPrefab()
    {
        const string folder = "Assets/HorrorInventoryGenerated";
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets", "HorrorInventoryGenerated");
        GameObject go = new GameObject("InventorySlot", typeof(RectTransform), typeof(Image), typeof(Button), typeof(HorrorInventorySlot));
        Image bg = go.GetComponent<Image>(); bg.color = new Color(.14f,.15f,.15f,1);
        go.GetComponent<Button>().targetGraphic = bg;

        GameObject iconGO = new GameObject("IconImage", typeof(RectTransform), typeof(Image));
        iconGO.transform.SetParent(go.transform, false);
        Anchor(iconGO.GetComponent<RectTransform>(), .08f,.24f,.92f,.94f);
        Image icon = iconGO.GetComponent<Image>(); icon.color = new Color(.35f,.35f,.33f,1); icon.preserveAspect = true;

        TMP_Text name = MakeText("NameText", go.transform, "OBJETO", 14);
        Anchor(name.rectTransform, .04f,.03f,.96f,.22f);

        GameObject marker = MakePanel("NewMarker", go.transform, new Color(.55f,.12f,.10f,1));
        Anchor(marker.GetComponent<RectTransform>(), .65f,.82f,.96f,.98f);
        TMP_Text markerText = MakeText("MarkerText", marker.transform, "NUEVO", 10);
        Stretch(markerText.rectTransform, 0,0,0,0);

        HorrorInventorySlot script = go.GetComponent<HorrorInventorySlot>();
        Assign(script, "iconImage", icon); Assign(script, "nameText", name); Assign(script, "newMarker", marker);
        string path = folder + "/InventorySlot.prefab";
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        return saved;
    }

    static GameObject MakePanel(string name, Transform parent, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false); go.GetComponent<Image>().color = color; return go;
    }
    static TMP_Text MakeText(string name, Transform parent, string value, float size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TMP_Text t = go.GetComponent<TMP_Text>(); t.text=value; t.fontSize=size;
        t.color = new Color(.84f,.81f,.75f,1); t.alignment=TextAlignmentOptions.Left;
        return t;
    }
    static Button MakeButton(Transform parent, string name, string label)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        Image image=go.GetComponent<Image>(); image.color=new Color(.16f,.17f,.17f,1);
        Button b=go.GetComponent<Button>(); b.targetGraphic=image;
        TMP_Text t=MakeText("Label",go.transform,label,15); t.alignment=TextAlignmentOptions.Center;
        Stretch(t.rectTransform,5,5,3,3);
        LayoutElement le=go.AddComponent<LayoutElement>(); le.preferredHeight=55; return b;
    }
    static void Assign(Object target, string field, Object value)
    {
        SerializedObject so=new SerializedObject(target);
        SerializedProperty p=so.FindProperty(field);
        if(p!=null){p.objectReferenceValue=value;so.ApplyModifiedProperties();EditorUtility.SetDirty(target);}
        else Debug.LogWarning("No existe el campo "+field+" en "+target.GetType().Name);
    }
    static void Anchor(RectTransform rt,float xMin,float yMin,float xMax,float yMax)
    {
        rt.anchorMin=new Vector2(xMin,yMin); rt.anchorMax=new Vector2(xMax,yMax);
        rt.offsetMin=Vector2.zero; rt.offsetMax=Vector2.zero; rt.localScale=Vector3.one;
    }
    static void Stretch(RectTransform rt,float left,float right,float top,float bottom)
    {
        rt.anchorMin=Vector2.zero; rt.anchorMax=Vector2.one;
        rt.offsetMin=new Vector2(left,bottom); rt.offsetMax=new Vector2(-right,-top);
    }
}
#endif
