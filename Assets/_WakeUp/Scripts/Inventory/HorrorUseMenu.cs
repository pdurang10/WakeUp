using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;

/// <summary>Menú del clic derecho. Se crea solo; no hay que añadirlo a la escena.</summary>
public class HorrorUseMenu : MonoBehaviour
{
    private const float Width = 230f;
    private const float Row = 46f;

    private TMP_FontAsset font;

    public static void Show(HorrorItemData item, HorrorInventoryUI ui, Transform root, Vector2 screenPosition)
    {
        // Capa invisible a pantalla completa: un clic fuera cierra el menú.
        RectTransform blocker = Create("UseMenu", root, Color.clear);
        blocker.anchorMin = Vector2.zero;
        blocker.anchorMax = Vector2.one;
        blocker.offsetMin = blocker.offsetMax = Vector2.zero;
        HorrorUseMenu menu = blocker.gameObject.AddComponent<HorrorUseMenu>();
        TMP_Text sample = root.GetComponentInChildren<TMP_Text>(true);
        if (sample != null) menu.font = sample.font;
        blocker.gameObject.AddComponent<Button>().onClick.AddListener(() => Destroy(blocker.gameObject));

        RectTransform panel = Create("Panel", blocker, new Color(0.2f, 0.03f, 0.035f, 1f));
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
        panel.sizeDelta = new Vector2(Width, Row * 2 + 6);
        float scale = root.GetComponentInParent<Canvas>().scaleFactor;
        panel.pivot = new Vector2(
            screenPosition.x + Width * scale > Screen.width ? 1 : 0,
            screenPosition.y - panel.sizeDelta.y * scale < 0 ? 0 : 1);
        panel.position = screenPosition;

        menu.AddOption(panel, "Seleccionar", 0, () =>
        {
            ui.CloseInventory();
            HorrorEquippedHUD.Equip(item, menu.font);
        });
        menu.AddOption(panel, "Cancelar", 1, () => Destroy(blocker.gameObject));
    }

    private void AddOption(RectTransform panel, string label, int index, UnityAction action)
    {
        RectTransform rt = Create(label, panel, new Color(0.24f, 0.08f, 0.085f, 1f));
        Place(rt, 3 + index * Row, Row);
        Button button = rt.gameObject.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = colors.selectedColor = new Color(0.35f, 0.35f, 0.35f);
        colors.highlightedColor = Color.white;
        button.colors = colors;
        button.onClick.AddListener(action);
        AddText(rt, label);
    }

    private void AddText(RectTransform parent, string value)
    {
        RectTransform rt = Create("Text", parent, null);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        TMP_Text text = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.text = value;
        text.fontSize = 21;
        text.color = new Color(0.86f, 0.76f, 0.62f);
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
    }

    private static void Place(RectTransform rt, float top, float height)
    {
        rt.anchorMin = new Vector2(0, 1);
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 1);
        rt.offsetMin = new Vector2(3, -top - height);
        rt.offsetMax = new Vector2(-3, -top);
    }

    private static RectTransform Create(string objectName, Transform parent, Color? color)
    {
        RectTransform rt = (RectTransform)new GameObject(objectName, typeof(RectTransform)).transform;
        rt.SetParent(parent, false);
        if (color.HasValue) rt.gameObject.AddComponent<Image>().color = color.Value;
        return rt;
    }

    // Si se cierra el inventario con el menú abierto, el menú desaparece.
    private void OnDisable() => Destroy(gameObject);
}
