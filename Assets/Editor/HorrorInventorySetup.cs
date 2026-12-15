#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using TMPro;

public static class HorrorInventorySetup
{
    private const string Folder = "Assets/HorrorInventoryGenerated";
    private static readonly Color Bone = new Color(.80f, .76f, .70f);
    private static readonly Color Gold = new Color(.87f, .76f, .62f);
    private static TMP_FontAsset font;

    [MenuItem("Tools/Horror Inventory/1 - Crear inventario (placa)")]
    public static void Generate()
    {
        foreach (string art in new[] { "placa", "casilla", "seleccion", "pestana_activa" })
            if (AssetImporter.GetAtPath(Folder + "/Art/" + art + ".png") == null)
            {
                EditorUtility.DisplayDialog("Falta una imagen", Folder + "/Art/" + art + ".png", "Aceptar");
                return;
            }

        Behaviour player = null;
        Object uiAudio = null, openSound = null, closeSound = null;
        List<HorrorInventoryUI> old = FindInScene<HorrorInventoryUI>();
        if (old.Count > 0 && !EditorUtility.DisplayDialog("Inventario anterior",
            "Se sustituirá la interfaz de inventario (Ctrl+Z para deshacer).", "Sustituir", "Cancelar")) return;

        foreach (HorrorInventoryUI previous in old)
        {
            if (previous == null) continue;
            SerializedObject so = new SerializedObject(previous);
            if (player == null) player = so.FindProperty("playerController").objectReferenceValue as Behaviour;
            if (uiAudio == null) uiAudio = so.FindProperty("uiAudio").objectReferenceValue;
            if (openSound == null) openSound = so.FindProperty("openSound").objectReferenceValue;
            if (closeSound == null) closeSound = so.FindProperty("closeSound").objectReferenceValue;
            if (previous.name.StartsWith("HorrorInventoryCanvas") || previous.name == "InventoryCanvas_Auto")
                Undo.DestroyObjectImmediate(previous.gameObject);
            else Undo.DestroyObjectImmediate(previous);
        }
        if (player == null)
            player = FindInScene<MonoBehaviour>().Find(b => b != null &&
                (b.GetType().Name == "FpsController" || b.GetType().Name == "FirstPersonController"));

        SetupEventSystem();
        if (FindInScene<HorrorInventory>().Count == 0)
            Undo.RegisterCreatedObjectUndo(new GameObject("InventorySystem", typeof(HorrorInventory)), "Inventario");
        font = FindFont();
        HorrorInventorySlot slotPrefab = CreateSlotPrefab();

        GameObject canvasGO = new GameObject("HorrorInventoryCanvas_V3",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasGO, "Inventario");
        Canvas canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1672, 941);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        RectTransform root = At("InventoryRoot", canvasGO.transform, 0, 0, 0, 0);
        Stretch(root);
        root.gameObject.AddComponent<Image>().color = Color.black;

        // Todo se coloca en píxeles de la imagen de referencia (1672 x 941).
        RectTransform stage = At("Stage", root, 0, 0, 1672, 941);
        stage.anchorMin = stage.anchorMax = stage.pivot = new Vector2(.5f, .5f);
        stage.anchoredPosition = Vector2.zero;
        Picture("Placa", stage, 0, 0, 1672, 941, Art("placa"));

        int[,] tabX = { { 123, 395 }, { 401, 596 }, { 601, 861 }, { 866, 1059 }, { 1065, 1301 } };
        Button[] tabs = new Button[5];
        Image[] tabIcons = new Image[5];
        TMP_Text[] tabLabels = new TMP_Text[5];
        for (int i = 0; i < 5; i++)
        {
            Image back = Picture("Tab" + i, stage, tabX[i, 0], 170, tabX[i, 1], 242, Art("pestana_activa"));
            tabs[i] = Clickable(back);
            float width = tabX[i, 1] - tabX[i, 0];
            tabIcons[i] = Picture("Icon", back.transform, 18, 12, 66, 62, null);
            tabIcons[i].preserveAspect = true;
            tabIcons[i].raycastTarget = false;
            tabLabels[i] = Label("Label", back.transform, 70, 12, width - 8, 60, 23, Bone, TextAlignmentOptions.Center);
            tabLabels[i].enableAutoSizing = true;
            tabLabels[i].fontSizeMin = 14;
            tabLabels[i].fontSizeMax = 23;
        }

        // Cuadrícula 5 x 2
        RectTransform viewport = At("Viewport", stage, 80, 268, 1012, 652);
        viewport.gameObject.AddComponent<RectMask2D>();
        viewport.gameObject.AddComponent<Image>().color = Color.clear;
        RectTransform content = At("Slots", viewport, 0, 0, 932, 384);
        GridLayoutGroup grid = content.gameObject.AddComponent<GridLayoutGroup>();
        grid.padding = new RectOffset(10, 10, 10, 10);
        grid.cellSize = new Vector2(174, 175);
        grid.spacing = new Vector2(10.5f, 14);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 5;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.content = content;
        scroll.viewport = viewport;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 30;

        Image barIcon = Picture("BarIcon", stage, 78, 706, 156, 794, null);
        barIcon.preserveAspect = true;
        TMP_Text barName = Label("BarName", stage, 179, 712, 990, 742, 22, Gold, TextAlignmentOptions.Left);
        TMP_Text barText = Label("BarText", stage, 179, 748, 990, 776, 17, Bone, TextAlignmentOptions.Left);
        barText.overflowMode = TextOverflowModes.Ellipsis;

        // Panel de examen
        RectTransform info = At("Info", stage, 0, 0, 1672, 941);
        TMP_Text itemName = Label("ItemName", info, 1135, 266, 1550, 302, 31, Gold, TextAlignmentOptions.Center);
        itemName.enableAutoSizing = true;
        itemName.fontSizeMin = 20;
        itemName.fontSizeMax = 31;
        RectTransform view = At("Viewer", info, 1135, 316, 1545, 555);
        view.gameObject.AddComponent<RawImage>().color = Color.clear;
        view.gameObject.AddComponent<RectMask2D>();
        Image flat = Picture("FlatImage", view, 20, 5, 390, 234, null);
        flat.preserveAspect = true;
        flat.raycastTarget = false;
        flat.gameObject.SetActive(false);
        HorrorModelViewer viewer = view.gameObject.AddComponent<HorrorModelViewer>();
        Assign(viewer, "flatImage", flat);

        // Descripción y lore: una sola zona con scroll y barra lateral.
        RectTransform textArea = At("TextScroll", info, 1135, 566, 1540, 678);
        textArea.gameObject.AddComponent<RectMask2D>();
        textArea.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .01f);
        RectTransform textContent = At("TextContent", textArea, 0, 0, 405, 112);
        VerticalLayoutGroup column = textContent.gameObject.AddComponent<VerticalLayoutGroup>();
        column.spacing = 10;
        column.childControlWidth = column.childControlHeight = true;
        column.childForceExpandHeight = false;
        textContent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        TMP_Text desc = Label("Description", textContent, 0, 0, 405, 30, 18, Bone, TextAlignmentOptions.TopLeft);
        TMP_Text lore = Label("Lore", textContent, 0, 0, 405, 30, 17, Gold, TextAlignmentOptions.TopLeft);
        lore.fontStyle = FontStyles.Italic;

        Image track = Picture("Scrollbar", info, 1548, 566, 1556, 678, null);
        track.color = new Color(.16f, .11f, .1f);
        Image handle = Picture("Handle", track.transform, 0, 0, 8, 40, null);
        handle.color = Bone;
        Stretch(handle.rectTransform);
        Scrollbar scrollbar = track.gameObject.AddComponent<Scrollbar>();
        scrollbar.handleRect = handle.rectTransform;
        scrollbar.targetGraphic = handle;
        scrollbar.direction = Scrollbar.Direction.BottomToTop;

        ScrollRect loreScroll = textArea.gameObject.AddComponent<ScrollRect>();
        loreScroll.content = textContent;
        loreScroll.viewport = textArea;
        loreScroll.horizontal = false;
        loreScroll.movementType = ScrollRect.MovementType.Clamped;
        loreScroll.scrollSensitivity = 40;
        loreScroll.verticalScrollbar = scrollbar;
        loreScroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

        Image playBack = Picture("PlayTape", info, 1230, 522, 1450, 552, null);
        playBack.color = new Color(.2f, .03f, .04f);
        Button play = Clickable(playBack);
        TMP_Text playLabel = Label("Label", playBack.transform, 0, 0, 220, 30, 16, Bone, TextAlignmentOptions.Center);
        playLabel.text = "REPRODUCIR CINTA";

        HorrorInventoryInspector inspector = info.gameObject.AddComponent<HorrorInventoryInspector>();
        Assign(inspector, "viewer", viewer);
        Assign(inspector, "itemName", itemName);
        Assign(inspector, "itemDescription", desc);
        Assign(inspector, "itemLore", lore);
        Assign(inspector, "loreScroll", loreScroll);
        Assign(inspector, "playTapeButton", play);
        Assign(inspector, "playTapeButtonLabel", playLabel);

        Image darkness = Picture("Darkness", root, 0, 0, 0, 0, null);
        Stretch(darkness.rectTransform);
        darkness.color = Color.clear;
        darkness.raycastTarget = false;
        HorrorInventoryAtmosphere atmosphere = root.gameObject.AddComponent<HorrorInventoryAtmosphere>();
        Assign(atmosphere, "darkness", darkness);
        Assign(atmosphere, "lore", lore);

        HorrorInventoryUI ui = canvasGO.AddComponent<HorrorInventoryUI>();
        Assign(ui, "inventoryRoot", root.gameObject);
        Assign(ui, "inspector", inspector);
        Assign(ui, "slotContainer", content);
        Assign(ui, "slotPrefab", slotPrefab);
        Assign(ui, "slotScroll", scroll);
        // Zonas pulsables sobre las flechas y "I Cerrar" ya dibujados.
        Assign(ui, "closeButton", Hotspot("Close", stage, 42, 856, 185, 908));
        Assign(ui, "prevTab", Hotspot("PrevTab", stage, 58, 184, 100, 232));
        Assign(ui, "nextTab", Hotspot("NextTab", stage, 1320, 184, 1362, 232));
        Assign(ui, "prevItem", Hotspot("PrevItem", stage, 1082, 408, 1118, 466));
        Assign(ui, "nextItem", Hotspot("NextItem", stage, 1558, 408, 1596, 466));
        Assign(ui, "barIcon", barIcon);
        Assign(ui, "barName", barName);
        Assign(ui, "barText", barText);
        Assign(ui, "playerController", player);
        Assign(ui, "uiAudio", uiAudio);
        Assign(ui, "openSound", openSound);
        Assign(ui, "closeSound", closeSound);
        AssignArray(ui, "categoryButtons", tabs);
        AssignArray(ui, "tabIcons", tabIcons);
        AssignArray(ui, "tabLabels", tabLabels);
        // Orden: Todo, Objetos, Pistas, Documentos, Cintas, Clave, Coleccionables.
        AssignArray(ui, "categorySprites", new Object[] {
            ArtOr("tab_todo", "tab_documentos"), ArtOr("item_linterna", "tab_clave"), Art("tab_pistas"),
            Art("tab_documentos"), Art("tab_cintas"), Art("tab_clave"), Art("tab_coleccionables") });

        root.gameObject.SetActive(false);
        Selection.activeGameObject = canvasGO;
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorUtility.DisplayDialog("Inventario creado", player != null
            ? "Controlador conectado: " + player.GetType().Name
            : "Arrastra el script del jugador a 'Player Controller'.", "Aceptar");
    }

    private static HorrorInventorySlot CreateSlotPrefab()
    {
        Image back = Picture("InventorySlotHorizontal", null, 0, 0, 174, 175, Art("casilla"));
        Transform t = back.transform;
        Image glow = Picture("Glow", t, -10, -10, 184, 184, Art("seleccion"));
        glow.raycastTarget = false;
        Image icon = Picture("Icon", t, 7, 7, 167, 168, null);
        icon.raycastTarget = false;
        icon.preserveAspect = true;
        TMP_Text name = Label("Name", t, 12, 20, 162, 155, 20, Bone, TextAlignmentOptions.Center);
        Image marker = Picture("NewMarker", t, 104, 8, 166, 28, null);
        marker.color = new Color(.48f, .035f, .055f);
        marker.raycastTarget = false;
        Label("Label", marker.transform, 0, 0, 62, 20, 12, Bone, TextAlignmentOptions.Center).text = "NUEVO";

        HorrorInventorySlot slot = back.gameObject.AddComponent<HorrorInventorySlot>();
        Assign(slot, "iconImage", icon);
        Assign(slot, "nameText", name);
        Assign(slot, "newMarker", marker.gameObject);
        Assign(slot, "selectionGlow", glow.gameObject);
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(back.gameObject, Folder + "/InventorySlotHorizontal.prefab");
        Object.DestroyImmediate(back.gameObject);
        return saved.GetComponent<HorrorInventorySlot>();
    }

    private static Sprite Art(string name)
    {
        string path = Folder + "/Art/" + name + ".png";
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) { Debug.LogError("Falta " + path); return null; }
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static Sprite ArtOr(string name, string fallback) =>
        AssetImporter.GetAtPath(Folder + "/Art/" + name + ".png") != null ? Art(name) : Art(fallback);

    // Rectángulo en píxeles desde la esquina superior izquierda del padre.
    private static RectTransform At(string name, Transform parent, float left, float top, float right, float bottom)
    {
        RectTransform rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = new Vector2(left, -top);
        rt.sizeDelta = new Vector2(right - left, bottom - top);
        return rt;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    private static Image Picture(string name, Transform parent, float l, float t, float r, float b, Sprite sprite)
    {
        Image image = At(name, parent, l, t, r, b).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        return image;
    }

    private static TMP_Text Label(string name, Transform parent, float l, float t, float r, float b,
        float size, Color color, TextAlignmentOptions alignment)
    {
        TMP_Text text = At(name, parent, l, t, r, b).gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.fontSize = size;
        text.color = color;
        text.alignment = alignment;
        text.raycastTarget = false;
        return text;
    }

    private static Button Clickable(Image image)
    {
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        return button;
    }

    private static Button Hotspot(string name, Transform parent, float l, float t, float r, float b)
    {
        Image image = Picture(name, parent, l, t, r, b, null);
        image.color = Color.clear;
        return Clickable(image);
    }

    private static TMP_FontAsset FindFont()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:TMP_FontAsset"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.Contains("Garamond") || path.Contains("Cormorant") || path.Contains("Crimson"))
                return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        }
        return null;
    }

    private static void SetupEventSystem()
    {
        List<EventSystem> systems = FindInScene<EventSystem>();
        GameObject go = systems.Count > 0 ? systems[0].gameObject : new GameObject("EventSystem", typeof(EventSystem));
        if (systems.Count == 0) Undo.RegisterCreatedObjectUndo(go, "EventSystem");
        StandaloneInputModule legacy = go.GetComponent<StandaloneInputModule>();
        if (legacy != null) Undo.DestroyObjectImmediate(legacy);
        if (go.GetComponent<InputSystemUIInputModule>() == null) Undo.AddComponent<InputSystemUIInputModule>(go);
    }

    private static List<T> FindInScene<T>() where T : Component
    {
        List<T> result = new List<T>();
        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            result.AddRange(root.GetComponentsInChildren<T>(true));
        return result;
    }

    private static void Assign(Object target, string field, Object value)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(field);
        if (p == null) { Debug.LogWarning("No existe el campo " + field); return; }
        p.objectReferenceValue = value;
        so.ApplyModifiedProperties();
    }

    private static void AssignArray(Object target, string field, Object[] values)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(field);
        p.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedProperties();
    }
}
#endif