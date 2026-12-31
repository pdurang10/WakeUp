using UnityEngine;

// Notas, expedientes, dibujos y fotos que se pueden leer.
public class Examinable : MonoBehaviour
{
    public string titulo;
    [TextArea(3, 10)] public string texto;
    public Texture2D imagen;
    public Texture2D imagenSegunda;      // lo que aparece la segunda vez (foto inquietante)
    public Renderer cuadro;              // cuadro de la pared que también cambia
    public float distancia = 2.5f;

    static Examinable abierto;
    bool yaVisto;

    void Update()
    {
        if (abierto == this)
        {
            if (Monedero.TeclaE() || Monedero.TeclaQ() || Interaccion.Distancia(transform.position) > distancia + 1f)
                Cerrar();
            return;
        }
        if (abierto || !Interaccion.Mira(transform, distancia)) return;
        Monedero.Yo.Aviso("[E] Examinar: " + titulo);
        if (Monedero.TeclaE()) abierto = this;
    }

    void Cerrar()
    {
        abierto = null;
        if (!imagenSegunda || yaVisto) return;
        yaVisto = true;
        imagen = imagenSegunda;
        if (cuadro)
        {
            cuadro.material.mainTexture = imagenSegunda;
            if (cuadro.material.HasProperty("_BaseMap")) cuadro.material.SetTexture("_BaseMap", imagenSegunda);
        }
    }

    void OnGUI()
    {
        if (abierto != this) return;
        float w = Screen.width, h = Screen.height;
        var estilo = new GUIStyle(GUI.skin.box) { wordWrap = true, alignment = TextAnchor.UpperCenter };
        estilo.fontSize = Mathf.Max(16, (int)h / 36);
        estilo.normal.textColor = new Color(0.95f, 0.9f, 0.75f);

        GUI.Box(new Rect(w * 0.2f, h * 0.06f, w * 0.6f, h * 0.88f), titulo + "   [E] cerrar", estilo);
        float y = h * 0.14f;
        if (imagen)
        {
            GUI.DrawTexture(new Rect(w * 0.23f, y, w * 0.54f, h * 0.52f), imagen, ScaleMode.ScaleToFit);
            y += h * 0.54f;
        }
        if (!string.IsNullOrEmpty(texto))
            GUI.Label(new Rect(w * 0.23f, y, w * 0.54f, h * 0.9f - y), texto, new GUIStyle(estilo) { normal = { textColor = estilo.normal.textColor } });
    }
}
