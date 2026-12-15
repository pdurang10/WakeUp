using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

/// <summary>
/// Casilla del objeto seleccionado, abajo a la izquierda. Se crea sola.
/// Si el objeto se puede usar muestra "F: Usar". Se usa mirando el receptor.
/// </summary>
public class HorrorEquippedHUD : MonoBehaviour
{
    private static HorrorEquippedHUD instance;

    private HorrorItemData item;
    private float messageUntil;
    private GameObject box;
    private Image icon;
    private TMP_Text nameText, prompt;

    public static HorrorItemData Selected => instance != null ? instance.item : null;

    /// <summary>Crea la casilla si todavía no existe (la llama HorrorInventory al empezar).</summary>
    public static void Ensure(TMP_FontAsset font = null)
    {
        if (instance == null)
        {
            instance = new GameObject("HorrorEquippedHUD").AddComponent<HorrorEquippedHUD>();
            instance.Build(font);
        }
        else if (font != null)
        {
            instance.nameText.font = font;
            instance.prompt.font = font;
        }
    }

    public static void Equip(HorrorItemData data, TMP_FontAsset font)
    {
        Ensure(font);
        instance.item = data;
        instance.messageUntil = 0f;
    }

    private void Build(TMP_FontAsset font)
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        // Marco rojizo y fondo oscuro.
        RectTransform frame = Create("Box", transform, new Vector2(40, 40), new Vector2(150, 150));
        Paint(frame, new Color(0.42f, 0.08f, 0.08f, 0.95f));
        box = frame.gameObject;
        Paint(Create("Back", frame, new Vector2(4, 4), new Vector2(142, 142)), new Color(0.04f, 0.03f, 0.033f, 0.92f));
        icon = Paint(Create("Icon", frame, new Vector2(15, 15), new Vector2(120, 120)), Color.white);
        icon.preserveAspect = true;
        nameText = Text(Create("Name", frame, new Vector2(10, 10), new Vector2(130, 130)), font, 22);
        nameText.alignment = TextAlignmentOptions.Center;

        prompt = Text(Create("Prompt", transform, new Vector2(210, 40), new Vector2(700, 40)), font, 26);
        prompt.alignment = TextAlignmentOptions.BottomLeft;
    }

    private void Update()
    {
        // Si ya no tienes el objeto, la casilla queda vacía.
        if (item != null && HorrorInventory.Instance != null && !HorrorInventory.Instance.HasItem(item.itemId))
            item = null;

        // La casilla se ve siempre, salvo con el inventario abierto o en pausa.
        bool visible = Time.timeScale > 0f;
        box.SetActive(visible);

        bool hasIcon = item != null && item.inventoryIcon != null;
        icon.sprite = hasIcon ? item.inventoryIcon : null;
        icon.enabled = hasIcon;
        nameText.text = item != null && !hasIcon ? item.displayName : "";
        if (item == null)
        {
            prompt.text = "";
            return;
        }

        // Objetos, cintas y llaves son usables; notas, documentos y coleccionables no.
        bool usable = visible && (item.category == HorrorItemCategory.Objects ||
            item.category == HorrorItemCategory.Tapes || item.category == HorrorItemCategory.KeyItems ||
            HorrorItemReceiver.IsUsable(item));
        // Mirando al proyector con una cinta, el aviso y la tecla F son cosa suya.
        if (!usable || FilmProjectorController.Handles(item))
        {
            prompt.text = "";
            return;
        }

        prompt.text = Time.time < messageUntil ? "No puedes usarlo aquí." : "F: Usar";

        if (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
        {
            HorrorItemReceiver receiver = HorrorItemReceiver.Find(item);
            if (receiver != null) receiver.Use();
            else if (item.throwPrefab != null) Throw();
            else messageUntil = Time.time + 2f;
        }
    }

    private void Throw()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        Transform view = cam.transform;
        GameObject thrown = Instantiate(item.throwPrefab, view.position + view.forward * 0.7f, view.rotation);
        if (!thrown.TryGetComponent(out Rigidbody body)) body = thrown.AddComponent<Rigidbody>();
        body.isKinematic = false;
        body.linearVelocity = view.forward * 11f + Vector3.up * 2f;

        if (HorrorInventory.Instance != null) HorrorInventory.Instance.RemoveItem(item.itemId);
        item = null;
    }

    // Rectángulo medido desde la esquina inferior izquierda del padre.
    private static RectTransform Create(string objectName, Transform parent, Vector2 position, Vector2 size)
    {
        RectTransform rt = (RectTransform)new GameObject(objectName, typeof(RectTransform)).transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
        return rt;
    }

    private static Image Paint(RectTransform rt, Color color)
    {
        Image image = rt.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static TMP_Text Text(RectTransform rt, TMP_FontAsset font, float size)
    {
        TMP_Text text = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.fontSize = size;
        text.color = new Color(0.86f, 0.76f, 0.62f);
        text.raycastTarget = false;
        return text;
    }
}