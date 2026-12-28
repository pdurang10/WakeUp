#if UNITY_EDITOR
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public static class CollectibleInspectionUIBuilder
{
    [MenuItem("Tools/Horror Escape Room/Create Collectible Inspection UI")]
    public static void Create()
    {
        if (InScene<HorrorCollectibleInspectionUI>().Length > 0)
        {
            EditorUtility.DisplayDialog("Ya existe",
                "La escena ya tiene un HorrorCollectibleInspectionUI. Bórralo antes de crear otro.", "Aceptar");
            return;
        }

        // El componente va en el Canvas (siempre activo); el panel es su hijo
        GameObject canvasGo = new GameObject("CollectibleInspectionCanvas",
            typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasGo, "Create Inspection UI");
        Canvas canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform panel = Box("Panel", canvasGo.transform, Vector2.zero, Vector2.zero);
        panel.anchorMin = Vector2.zero;
        panel.anchorMax = Vector2.one;
        panel.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.92f);

        TMP_Text title = Text("Title", panel, new Vector2(0, 450), new Vector2(1400, 80), 56);

        RectTransform view = Box("Viewer", panel, new Vector2(0, 80), new Vector2(960, 600));
        view.gameObject.AddComponent<RawImage>().color = new Color(0.028f, 0.022f, 0.026f);
        HorrorModelViewer viewer = view.gameObject.AddComponent<HorrorModelViewer>();

        TMP_Text description = Text("Description", panel, new Vector2(0, -285), new Vector2(1100, 100), 30);

        Button collect = MakeButton("CollectButton", panel, new Vector2(-190, -420),
            "COLECCIONAR", new Color(0.5f, 0.05f, 0.05f), out TMP_Text collectLabel);
        Button cancel = MakeButton("CancelButton", panel, new Vector2(190, -420),
            "CANCELAR", new Color(0.2f, 0.2f, 0.22f), out _);

        HorrorCollectibleInspectionUI ui = canvasGo.AddComponent<HorrorCollectibleInspectionUI>();

        // El script de movimiento del jugador (FpsController o similar)
        MonoBehaviour player = InScene<MonoBehaviour>().FirstOrDefault(m =>
        {
            if (m == null) return false;
            string n = m.GetType().Name.ToLowerInvariant();
            return n.Contains("fpscontroller") || n.Contains("firstperson");
        });

        SerializedObject so = new SerializedObject(ui);
        Set(so, "panelRoot", panel.gameObject);
        Set(so, "modelViewer", viewer);
        Set(so, "titleText", title);
        Set(so, "descriptionText", description);
        Set(so, "collectButton", collect);
        Set(so, "cancelButton", cancel);
        Set(so, "collectButtonLabel", collectLabel);
        Set(so, "playerController", player);
        so.ApplyModifiedProperties();

        foreach (HorrorCollectiblePickup pickup in InScene<HorrorCollectiblePickup>())
        {
            SerializedObject p = new SerializedObject(pickup);
            Set(p, "inspectionUI", ui);
            p.ApplyModifiedProperties();
        }

        if (InScene<EventSystem>().Length == 0)
        {
            GameObject es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            Undo.RegisterCreatedObjectUndo(es, "Create EventSystem");
        }

        panel.gameObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(canvasGo.scene);
        Selection.activeGameObject = canvasGo;

        EditorUtility.DisplayDialog("Listo", player != null
            ? "Pantalla creada. Player Controller: " + player.GetType().Name
            : "Pantalla creada. Asigna a mano el campo Player Controller.", "Aceptar");
    }

    private static T[] InScene<T>() where T : Component
    {
        return Resources.FindObjectsOfTypeAll<T>().Where(c => c.gameObject.scene.IsValid()).ToArray();
    }

    private static void Set(SerializedObject so, string field, Object value)
    {
        so.FindProperty(field).objectReferenceValue = value;
    }

    private static RectTransform Box(string name, Transform parent, Vector2 position, Vector2 size)
    {
        RectTransform rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
        return rt;
    }

    private static TMP_Text Text(string name, Transform parent, Vector2 position, Vector2 size, float fontSize)
    {
        TextMeshProUGUI text = Box(name, parent, position, size).gameObject.AddComponent<TextMeshProUGUI>();
        text.fontSize = fontSize;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return text;
    }

    private static Button MakeButton(string name, Transform parent, Vector2 position,
        string label, Color color, out TMP_Text text)
    {
        RectTransform rt = Box(name, parent, position, new Vector2(340, 80));
        Image image = rt.gameObject.AddComponent<Image>();
        image.color = color;
        Button button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        text = Text("Label", rt, Vector2.zero, rt.sizeDelta, 32);
        text.text = label;
        return button;
    }
}
#endif
