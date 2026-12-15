using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InteractionPrompt : MonoBehaviour
{
    static InteractionPrompt instance;
    static object currentOwner;
    TMP_Text label;

    void Awake()
    {
        instance = this;
        label = GetComponent<TMP_Text>();
        if (label != null)
            label.enabled = false;
    }

    void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
            currentOwner = null;
        }
    }

    static void EnsureInstance()
    {
        if (instance != null)
            return;

        // Crea automáticamente un Canvas y el texto si no existe uno en la escena.
        GameObject canvasObject = new GameObject(
            "InteractionPromptCanvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster)
        );

        DontDestroyOnLoad(canvasObject);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject textObject = new GameObject(
            "InteractionPromptText",
            typeof(RectTransform),
            typeof(TextMeshProUGUI)
        );

        textObject.transform.SetParent(canvasObject.transform, false);

        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 90f);
        rect.sizeDelta = new Vector2(900f, 90f);

        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.text = "";
        text.fontSize = 34f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.outlineWidth = 0.2f;
        text.outlineColor = Color.black;
        text.enabled = false;

        instance = textObject.AddComponent<InteractionPrompt>();
        // Awake asigna label al añadir el componente.
    }

    public static void Show(object owner, string text)
    {
        EnsureInstance();

        currentOwner = owner;
        instance.label.text = text;
        instance.label.enabled = true;
    }

    public static void Hide(object owner)
    {
        if (instance == null || currentOwner != owner)
            return;

        currentOwner = null;
        instance.label.enabled = false;
    }
}


// Lectura de teclas compatible con el Input System nuevo y el antiguo.
public static class GameInput
{
    public static bool Interact()
    {
#if ENABLE_INPUT_SYSTEM
        return UnityEngine.InputSystem.Keyboard.current != null &&
               UnityEngine.InputSystem.Keyboard.current.eKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.E);
#endif
    }

    public static bool NextTape()
    {
#if ENABLE_INPUT_SYSTEM
        return UnityEngine.InputSystem.Keyboard.current != null &&
               UnityEngine.InputSystem.Keyboard.current.qKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Q);
#endif
    }
}
