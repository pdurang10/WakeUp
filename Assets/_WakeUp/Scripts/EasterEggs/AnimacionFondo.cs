using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Estrellas fugaces y árboles que aparecen en el fondo del escritorio. Se añade solo.
public class AnimacionFondo : MonoBehaviour
{
    class Efecto
    {
        public CanvasGroup grupo;
        public Vector2 velocidad;
        public float edad, vida, fundido;
    }

    static Sprite circulo, triangulo;
    public static Sprite Circulo
    {
        get
        {
            if (circulo == null)
                circulo = Crear((x, y) => Mathf.Clamp01((0.5f - Vector2.Distance(new Vector2(x, y), new Vector2(0.5f, 0.5f))) * 64));
            return circulo;
        }
    }
    static Sprite Triangulo
    {
        get
        {
            if (triangulo == null)
                triangulo = Crear((x, y) => Mathf.Clamp01(((1 - y) / 2 - Mathf.Abs(x - 0.5f)) * 64));
            return triangulo;
        }
    }

    static Sprite Crear(System.Func<float, float, float> alfa)
    {
        var tex = new Texture2D(64, 64);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
                tex.SetPixel(x, y, new Color(1, 1, 1, alfa((x + 0.5f) / 64, (y + 0.5f) / 64)));
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f));
    }

    readonly List<Efecto> efectos = new List<Efecto>();
    Transform capa;
    float proximaEstrella = 1f, proximoArbol = 2f;

    void Awake()
    {
        capa = new GameObject("CapaFondo", typeof(RectTransform)).transform;
        capa.SetParent(transform, false);
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        proximaEstrella -= dt;
        proximoArbol -= dt;
        if (proximaEstrella <= 0) { Estrella(); proximaEstrella = Random.Range(2f, 6f); }
        if (proximoArbol <= 0) { Arbol(); proximoArbol = Random.Range(4f, 9f); }

        for (int i = efectos.Count - 1; i >= 0; i--)
        {
            var e = efectos[i];
            e.edad += dt;
            ((RectTransform)e.grupo.transform).anchoredPosition += e.velocidad * dt;
            // Aparece y desaparece suavemente
            e.grupo.alpha = Mathf.Clamp01(Mathf.Min(e.edad, e.vida - e.edad) / e.fundido);
            if (e.edad >= e.vida)
            {
                Destroy(e.grupo.gameObject);
                efectos.RemoveAt(i);
            }
        }
    }

    Transform Nuevo(Vector2 pos, Vector2 velocidad, float vida, float fundido)
    {
        var go = new GameObject("Efecto", typeof(RectTransform), typeof(CanvasGroup));
        go.transform.SetParent(capa, false);
        ((RectTransform)go.transform).anchoredPosition = pos;
        var grupo = go.GetComponent<CanvasGroup>();
        grupo.alpha = 0;
        efectos.Add(new Efecto { grupo = grupo, velocidad = velocidad, vida = vida, fundido = fundido });
        return go.transform;
    }

    static void Forma(Transform padre, Sprite sprite, Vector2 pos, Vector2 tam, Color color)
    {
        var img = UIFactory.Panel(padre, pos, tam, color).GetComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
    }

    void Estrella()
    {
        var velocidad = new Vector2(-520, -200);
        var e = Nuevo(new Vector2(Random.Range(-100f, 520f), Random.Range(160f, 300f)), velocidad, 0.9f, 0.2f);
        e.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(velocidad.y, velocidad.x) * Mathf.Rad2Deg);
        Forma(e, null, new Vector2(-45, 0), new Vector2(90, 2), new Color(1, 1, 1, 0.5f));
        Forma(e, Circulo, Vector2.zero, new Vector2(7, 7), Color.white);
    }

    void Arbol()
    {
        float x = Random.Range(-250f, 520f);
        float tx = (x + 550) / 2.5f;
        float suelo = (58 + 22 * Mathf.Sin(tx * 0.021f + 4f)) * 2.5f - 320;
        float tam = Random.Range(0.7f, 1.3f);
        var a = Nuevo(new Vector2(x, suelo), Vector2.zero, Random.Range(8f, 14f), 2f);
        a.localScale = Vector3.one * tam;
        var verde = new Color(0.02f, 0.09f, 0.08f);
        Forma(a, null, new Vector2(0, 8), new Vector2(10, 26), verde);
        for (int i = 0; i < 3; i++)
            Forma(a, Triangulo, new Vector2(0, 40 + i * 22), new Vector2(66 - i * 14, 46), verde);
    }
}
