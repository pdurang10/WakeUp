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
    private static readonly Color Bone = new Color(0.80f, 0.76f, 0.70f);
    private static readonly Color Dim = new Color(0.52f, 0.44f, 0.43f);
    private static readonly Color Blood = new Color(0.48f, 0.035f, 0.055f);
    private static readonly Color Panel = new Color(0.062f, 0.05f, 0.056f);

    [MenuItem("Tools/Horror Inventory/1 - Crear inventario horizontal")]
    public static void Generate()
    {
        Behaviour player = null, uiAudio = null;
        Object openSound = null, closeSound = null;
        List<HorrorInventoryUI> old = FindInScene<HorrorInventoryUI>();

        if (old.Count > 0 && !EditorUtility.DisplayDialog("Inventario anterior",
            "Se sustituirá la interfaz de inventario que ya hay en la escena (se puede deshacer con Ctrl+Z).",
            "Sustituir", "Cancelar")) return;

        foreach (HorrorInventoryUI previous in old)
        {
            if (previous == null) continue;
            SerializedObject so = new SerializedObject(previous);
            if (player == null) player = so.FindProperty("playerController").objectReferenceValue as Behaviour;
            if (uiAudio == null) uiAudio = so.FindProperty("uiAudio").objectReferenceValue as AudioSource;
            if (openSound == null) openSound = so.FindProperty("openSound").objectReferenceValue;
            if (closeSound == null) closeSound = so.FindProperty("closeSound").objectReferenceValue;

            Transform child = previous.transform.Find("HorrorInventoryCanvas");
            if (child != null) Undo.DestroyObjectImmediate(child.gameObject);
            if (previous.name == "InventoryCanvas_Auto" || previous.name == "HorrorInventoryCanvas_V2")
                Undo.DestroyObjectImmediate(previous.gameObject);
            else
                Undo.DestroyObjectImmediate(previous);
        }

        if (player == null)
            player = FindInScene<MonoBehaviour>().Find(b => b != null &&
                (b.GetType().Name == "FpsController" || b.GetType().Name == "FirstPersonController"));

        SetupEventSystem();
        if (FindInScene<HorrorInventory>().Count == 0)
            Undo.RegisterCreatedObjectUndo(new GameObject("InventorySystem", typeof(HorrorInventory)), "Inventario");

        HorrorInventorySlot slotPrefab = CreateSlotPrefab();

        GameObject canvasGO = new GameObject("HorrorInventoryCanvas_V2",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasGO, "Inventario");
        Canvas canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform root = Box("InventoryRoot", canvasGO.transform, 0, 0, 1, 1, new Color(0.018f, 0.014f, 0.017f, 0.98f));

        // Cabecera
        TMP_Text title = Text("Title", root, "I N V E N T A R I O", 46, Bone, .035f, .905f, .5f, .975f);
        title.fontStyle = FontStyles.Bold;
        TMP_Text page = Text("PageTitle", root, "ARCHIVO COMPLETO", 20, Dim, .55f, .915f, .84f, .96f);
        page.alignment = TextAlignmentOptions.Right;
        TMP_Text count = Text("Count", root, "00 / 00", 26, Bone, .85f, .915f, .965f, .96f);
        count.alignment = TextAlignmentOptions.Right;
        Box("BloodLine", root, .035f, .898f, .965f, .901f, Blood);

        // Pestañas horizontales
        string[] names = { "TODO", "OBJETOS", "PISTAS", "DOCUMENTOS", "CINTAS", "OBJ. CLAVE", "COLECCIONABLES" };
        Button[] tabs = new Button[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            float x = .035f + i * (.93f / names.Length);
            tabs[i] = MakeButton("Tab_" + i, root, names[i], x, .83f, x + .93f / names.Length - .004f, .885f);
        }

        // Visor 3D
        RectTransform frame = Box("ViewerFrame", root, .035f, .305f, .625f, .815f, new Color(0.17f, 0.06f, 0.065f));
        RectTransform view = Rect("Viewer", frame, 0, 0, 1, 1, typeof(RawImage), typeof(RectMask2D));
        view.offsetMin = new Vector2(2, 2);
        view.offsetMax = new Vector2(-2, -2);
        view.GetComponent<RawImage>().color = new Color(0.028f, 0.022f, 0.026f);
        RectTransform flat = Box("FlatImage", view, .15f, .08f, .85f, .92f, Color.white);
        flat.GetComponent<Image>().raycastTarget = false;
        flat.gameObject.SetActive(false);
        HorrorModelViewer viewer = view.gameObject.AddComponent<HorrorModelViewer>();
        Assign(viewer, "flatImage", flat.GetComponent<Image>());

        // Ficha del objeto
        RectTransform info = Box("Info", root, .64f, .305f, .965f, .815f, Panel);
        TMP_Text itemName = Text("ItemName", info, "", 32, new Color(0.80f, 0.12f, 0.13f), .06f, .84f, .94f, .98f);
        itemName.fontStyle = FontStyles.Bold;
        itemName.enableAutoSizing = true;
        itemName.fontSizeMin = 20;
        itemName.fontSizeMax = 32;
        TMP_Text desc = Text("Description", info, "", 20, Bone, .06f, .60f, .94f, .83f);
        desc.alignment = TextAlignmentOptions.TopLeft;
        desc.overflowMode = TextOverflowModes.Ellipsis;
        Box("Separator", info, .06f, .585f, .94f, .588f, Blood);

        RectTransform loreArea = Box("LoreScroll", info, .06f, .17f, .94f, .565f, Color.clear);
        loreArea.gameObject.AddComponent<RectMask2D>();
        TMP_Text lore = Text("Lore", loreArea, "", 18, Dim, 0, 1, 1, 1);
        lore.alignment = TextAlignmentOptions.TopLeft;
        lore.fontStyle = FontStyles.Italic;
        lore.rectTransform.pivot = new Vector2(.5f, 1);
        lore.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        ScrollRect loreScroll = loreArea.gameObject.AddComponent<ScrollRect>();
        loreScroll.horizontal = false;
        loreScroll.content = lore.rectTransform;
        loreScroll.viewport = loreArea;
        loreScroll.movementType = ScrollRect.MovementType.Clamped;
        loreScroll.scrollSensitivity = 20;

        Button play = MakeButton("PlayTape", info, "REPRODUCIR CINTA", .06f, .04f, .94f, .14f);

        HorrorInventoryInspector inspector = info.gameObject.AddComponent<HorrorInventoryInspector>();
        Assign(inspector, "viewer", viewer);
        Assign(inspector, "itemName", itemName);
        Assign(inspector, "itemDescription", desc);
        Assign(inspector, "itemLore", lore);
        Assign(inspector, "loreScroll", loreScroll);
        Assign(inspector, "playTapeButton", play);
        Assign(inspector, "playTapeButtonLabel", play.GetComponentInChildren<TMP_Text>());

        // Tira horizontal de objetos
        RectTransform strip = Box("ItemStrip", root, .035f, .085f, .965f, .285f, Panel);
        strip.gameObject.AddComponent<RectMask2D>();
        RectTransform content = Rect("Slots", strip, 0, 0, 0, 1);
        content.pivot = new Vector2(0, .5f);
        HorizontalLayoutGroup layout = content.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(18, 18, 14, 14);
        layout.spacing = 16;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = layout.childControlHeight = false;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        content.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        ScrollRect scroll = strip.gameObject.AddComponent<ScrollRect>();
        scroll.vertical = false;
        scroll.content = content;
        scroll.viewport = strip;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40;

        Text("Hint", root, "ARRASTRAR: girar   ·   RUEDA: zoom   ·   CLIC DERECHO: reiniciar vista", 17, Dim,
            .035f, .022f, .72f, .068f);
        Button close = MakeButton("Close", root, "CERRAR  [ I ]", .825f, .022f, .965f, .068f);

        // Ambiente (por encima de todo, sin bloquear el ratón)
        RawImage grain = Overlay("Grain", root);
        RawImage vignette = Overlay("Vignette", root);
        HorrorInventoryAtmosphere atmosphere = root.gameObject.AddComponent<HorrorInventoryAtmosphere>();
        Assign(atmosphere, "grain", grain);
        Assign(atmosphere, "vignette", vignette);
        Assign(atmosphere, "title", title);

        HorrorInventoryUI ui = canvasGO.AddComponent<HorrorInventoryUI>();
        Assign(ui, "inventoryRoot", root.gameObject);
        Assign(ui, "inspector", inspector);
        Assign(ui, "slotContainer", content);
        Assign(ui, "slotPrefab", slotPrefab);
        Assign(ui, "slotScroll", scroll);
        Assign(ui, "pageTitle", page);
        Assign(ui, "itemCountText", count);
        Assign(ui, "closeButton", close);
        Assign(ui, "playerController", player);
        Assign(ui, "uiAudio", uiAudio);
        Assign(ui, "openSound", openSound);
        Assign(ui, "closeSound", closeSound);

        SerializedObject uiSO = new SerializedObject(ui);
        SerializedProperty list = uiSO.FindProperty("categoryButtons");
        list.arraySize = tabs.Length;
        for (int i = 0; i < tabs.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = tabs[i];
        uiSO.ApplyModifiedProperties();

        root.gameObject.SetActive(false);
        Selection.activeGameObject = canvasGO;
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

        EditorUtility.DisplayDialog("Inventario creado", player != null
            ? "Listo. Controlador del jugador conectado: " + player.GetType().Name
            : "Listo. Arrastra tu script de movimiento/cámara al campo 'Player Controller' de HorrorInventoryCanvas_V2.",
            "Aceptar");
    }

    [MenuItem("Tools/Horror Inventory/2 - Añadir objetos de prueba")]
    public static void AddSamples()
    {
        List<HorrorInventory> found = FindInScene<HorrorInventory>();
        if (found.Count == 0) { Debug.LogWarning("Crea primero el inventario (paso 1)."); return; }
        EnsureFolder();

        HorrorItemData[] samples =
        {
            Sample("prueba_llave", "Llave oxidada", HorrorItemCategory.KeyItems, PrimitiveType.Cylinder, new Vector3(.2f, 1, .2f)),
            Sample("prueba_cinta", "Cinta nº 4", HorrorItemCategory.Tapes, PrimitiveType.Cube, new Vector3(1.6f, 1, .25f)),
            Sample("prueba_nota", "Nota arrugada", HorrorItemCategory.Clues, null, Vector3.one),
            Sample("prueba_muneco", "Muñeco sin rostro", HorrorItemCategory.Collectibles, PrimitiveType.Capsule, Vector3.one)
        };

        SerializedObject so = new SerializedObject(found[0]);
        SerializedProperty list = so.FindProperty("startingItems");
        foreach (HorrorItemData sample in samples)
        {
            bool exists = false;
            for (int i = 0; i < list.arraySize; i++)
                exists |= list.GetArrayElementAtIndex(i).objectReferenceValue == sample;
            if (exists) continue;
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = sample;
        }
        so.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }

    private static HorrorItemData Sample(string id, string name, HorrorItemCategory category,
        PrimitiveType? shape, Vector3 size)
    {
        string path = Folder + "/" + id + ".asset";
        HorrorItemData data = AssetDatabase.LoadAssetAtPath<HorrorItemData>(path);
        if (data != null) return data;

        data = ScriptableObject.CreateInstance<HorrorItemData>();
        data.itemId = id;
        data.displayName = name;
        data.category = category;
        data.inspectionText = "Objeto de prueba. Gíralo y acércalo con el ratón.";
        data.loreText = "«No mires detrás de la puerta cuando se apaguen las luces.»";
        data.isImportant = category == HorrorItemCategory.KeyItems;

        if (shape.HasValue)
        {
            GameObject holder = new GameObject(id);
            GameObject mesh = GameObject.CreatePrimitive(shape.Value);
            mesh.transform.SetParent(holder.transform, false);
            mesh.transform.localScale = size;
            data.inspectionPrefab = PrefabUtility.SaveAsPrefabAsset(holder, Folder + "/" + id + ".prefab");
            Object.DestroyImmediate(holder);
        }
        AssetDatabase.CreateAsset(data, path);
        AssetDatabase.SaveAssets();
        return data;
    }

    private static HorrorInventorySlot CreateSlotPrefab()
    {
        EnsureFolder();
        GameObject go = new GameObject("InventorySlotHorizontal",
            typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
        ((RectTransform)go.transform).sizeDelta = new Vector2(170, 184);
        Button button = go.GetComponent<Button>();
        button.targetGraphic = go.GetComponent<Image>();
        Tint(button, new Color(.72f, .72f, .72f));
        Outline outline = go.GetComponent<Outline>();
        outline.effectColor = new Color(.85f, .10f, .12f);
        outline.effectDistance = new Vector2(4, -4);
        outline.enabled = false;

        RectTransform icon = Box("Icon", go.transform, .1f, .28f, .9f, .93f, Color.white);
        icon.GetComponent<Image>().raycastTarget = false;
        TMP_Text name = Text("Name", go.transform, "OBJETO", 16, Bone, .04f, .02f, .96f, .27f);
        name.alignment = TextAlignmentOptions.Center;
        name.overflowMode = TextOverflowModes.Ellipsis;
        RectTransform marker = Box("NewMarker", go.transform, .55f, .84f, .98f, .98f, Blood);
        marker.GetComponent<Image>().raycastTarget = false;
        Text("Label", marker, "NUEVO", 12, Bone, 0, 0, 1, 1).alignment = TextAlignmentOptions.Center;

        HorrorInventorySlot slot = go.AddComponent<HorrorInventorySlot>();
        Assign(slot, "iconImage", icon.GetComponent<Image>());
        Assign(slot, "nameText", name);
        Assign(slot, "newMarker", marker.gameObject);
        Assign(slot, "backgroundImage", go.GetComponent<Image>());
        Assign(slot, "selectionOutline", outline);

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, Folder + "/InventorySlotHorizontal.prefab");
        Object.DestroyImmediate(go);
        return saved.GetComponent<HorrorInventorySlot>();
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

    private static void EnsureFolder()
    {
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets", "HorrorInventoryGenerated");
    }

    private static RectTransform Rect(string name, Transform parent, float x0, float y0, float x1, float y1,
        params System.Type[] components)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        foreach (System.Type type in components) go.AddComponent(type);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(x0, y0);
        rt.anchorMax = new Vector2(x1, y1);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    private static RectTransform Box(string name, Transform parent, float x0, float y0, float x1, float y1, Color color)
    {
        RectTransform rt = Rect(name, parent, x0, y0, x1, y1, typeof(Image));
        rt.GetComponent<Image>().color = color;
        return rt;
    }

    private static RawImage Overlay(string name, Transform parent)
    {
        RawImage image = Rect(name, parent, 0, 0, 1, 1, typeof(RawImage)).GetComponent<RawImage>();
        image.raycastTarget = false;
        image.color = Color.clear;
        return image;
    }

    private static TMP_Text Text(string name, Transform parent, string value, float size, Color color,
        float x0, float y0, float x1, float y1)
    {
        TMP_Text t = Rect(name, parent, x0, y0, x1, y1, typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
        t.text = value;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.Left;
        t.raycastTarget = false;
        return t;
    }

    private static Button MakeButton(string name, Transform parent, string label, float x0, float y0, float x1, float y1)
    {
        RectTransform rt = Box(name, parent, x0, y0, x1, y1, new Color(0.10f, 0.08f, 0.09f));
        Button button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = rt.GetComponent<Image>();
        Tint(button, new Color(.8f, .8f, .8f));
        Text("Label", rt, label, 18, Bone, 0, 0, 1, 1).alignment = TextAlignmentOptions.Center;
        return button;
    }

    private static void Tint(Button button, Color normal)
    {
        ColorBlock colors = button.colors;
        colors.normalColor = colors.selectedColor = normal;
        colors.highlightedColor = Color.white;
        colors.pressedColor = new Color(.6f, .6f, .6f);
        colors.colorMultiplier = 1.25f;
        button.colors = colors;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
    }

    private static void Assign(Object target, string field, Object value)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(field);
        if (p == null) { Debug.LogWarning("No existe el campo " + field + " en " + target.GetType().Name); return; }
        p.objectReferenceValue = value;
        so.ApplyModifiedProperties();
    }
}
#endif
