using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

// Funciones de ayuda para crear la interfaz por código. No se añade a ningún objeto.
public static class UIFactory
{
    static Font fuente;
    static Font Fuente
    {
        get
        {
            if (fuente == null)
            {
#if UNITY_2022_2_OR_NEWER
                fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
                fuente = Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
            }
            return fuente;
        }
    }

    static RectTransform Rect(string nombre, Transform padre, Vector2 pos, Vector2 tam)
    {
        var rt = new GameObject(nombre, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(padre, false);
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;
        return rt;
    }

    static Sprite redondo;
    // Sprite blanco con esquinas redondeadas, generado por código
    public static Sprite Redondo
    {
        get
        {
            if (redondo != null) return redondo;
            const int n = 32; const float r = 10f;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    var centro = new Vector2(Mathf.Clamp(px, r, n - r), Mathf.Clamp(py, r, n - r));
                    float a = Mathf.Clamp01(r - Vector2.Distance(new Vector2(px, py), centro) + 0.5f);
                    tex.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            tex.Apply();
            redondo = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100, 0,
                                    SpriteMeshType.FullRect, new Vector4(11, 11, 11, 11));
            return redondo;
        }
    }

    public static GameObject Caja(Transform padre, Vector2 pos, Vector2 tam, Color color)
    {
        var go = Panel(padre, pos, tam, color);
        var img = go.GetComponent<Image>();
        img.sprite = Redondo;
        img.type = Image.Type.Sliced;
        return go;
    }

    public static GameObject Panel(Transform padre, Vector2 pos, Vector2 tam, Color color)
    {
        var rt = Rect("Panel", padre, pos, tam);
        rt.gameObject.AddComponent<Image>().color = color;
        return rt.gameObject;
    }

    public static Text Texto(Transform padre, string contenido, Vector2 pos, Vector2 tam,
                             int letra = 24, TextAnchor alineado = TextAnchor.MiddleCenter)
    {
        var t = Rect("Texto", padre, pos, tam).gameObject.AddComponent<Text>();
        t.font = Fuente;
        t.text = contenido;
        t.fontSize = letra;
        t.alignment = alineado;
        t.color = Color.white;
        t.raycastTarget = false;
        return t;
    }

    public static Button Boton(Transform padre, string etiqueta, Vector2 pos, Vector2 tam, UnityAction accion,
                               Color? color = null)
    {
        var go = Caja(padre, pos, tam, color ?? new Color(0.2f, 0.4f, 0.7f));
        var b = go.AddComponent<Button>();
        b.targetGraphic = go.GetComponent<Image>();
        var c = b.colors;
        c.normalColor = new Color(0.82f, 0.82f, 0.82f);
        c.highlightedColor = Color.white;
        c.selectedColor = c.normalColor;
        c.pressedColor = new Color(0.6f, 0.6f, 0.6f);
        c.disabledColor = new Color(0.4f, 0.4f, 0.4f);
        b.colors = c;
        b.onClick.AddListener(accion);
        Texto(go.transform, etiqueta, Vector2.zero, tam, 20);
        return b;
    }
}