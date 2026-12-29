using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Archivos interactivos y secretos (parte de OrdenadorSeguridad)
public partial class OrdenadorSeguridad
{
    static readonly Color Tinta = new Color(0.1f, 0.1f, 0.1f);
    static readonly Color Papel = new Color(0.92f, 0.88f, 0.76f);
    static readonly Color Oscuro = new Color(0.08f, 0.09f, 0.1f);

    void CrearArchivosExtra(Transform pantalla)
    {
        Icono(pantalla, "Expedientes", "RH", 5, new Color(0.95f, 0.75f, 0.25f), Expedientes);
        Icono(pantalla, "Diario Rosa", "✎", 6, new Color(0.6f, 0.35f, 0.25f), Diario);
        Icono(pantalla, "Cinta 07", "►", 7, new Color(0.45f, 0.2f, 0.6f), Cinta);
        Icono(pantalla, "Cámaras", "◉", 8, new Color(0.25f, 0.3f, 0.35f), Camaras);
        Icono(pantalla, "Papelera", "♻", 9, new Color(0.7f, 0.75f, 0.8f), Papelera);
        Icono(pantalla, "Privado", "***", 10, new Color(0.15f, 0.15f, 0.15f), Privado);

        // Secreto escondido: la luna del fondo
        var luna = UIFactory.Boton(pantalla, "", new Vector2(350, 180), new Vector2(100, 100),
            () => AbrirTexto("???", "Has mirado la luna.\n\nElla también te mira.\n\nTomás escondió algo en la papelera."), Color.clear);
        luna.transition = Selectable.Transition.None;
        luna.transform.SetAsFirstSibling();
    }

    Text Escribir(Transform v, string s, float x, float y, float ancho, float alto, int letra, Color color,
                  TextAnchor alineado = TextAnchor.UpperLeft)
    {
        var t = UIFactory.Texto(v, s, new Vector2(x, y), new Vector2(ancho, alto), letra, alineado);
        t.color = color;
        return t;
    }

    // ---------- Expedientes con datos censurados ----------
    void Expedientes()
    {
        bool nueva = !ventanas.ContainsKey("Expedientes");
        var v = Ventana("Expedientes", new Vector2(680, 460), Papel);
        if (!nueva) return;

        string[] nombres = { "Martín", "Rosa", "Tomás" };
        string[] fichas = {
            "MARTÍN SALAS\nVigilante nocturno\nEstado: DESAPARECIDO",
            "ROSA VIDAL\nLimpieza\nEstado: BAJA VOLUNTARIA",
            "TOMÁS GIL\nMantenimiento\nEstado: DESCONOCIDO" };
        string[] testimonios = {
            "«Los pasillos del laberinto cambian.\nHoy había una pared donde ayer no.»",
            "«Alguien ordena los peluches del sótano.\nYo no soy. Allí no baja nadie.»",
            "«Arreglé la máquina tres veces.\nSigue encendiéndose cuando me acerco.»" };
        string[,] censurado = {
            { "Visto por última vez:", "junto al botón rojo" },
            { "Motivo de la baja:", "oyó su nombre en la cinta" },
            { "Año de la primera avería:", "1987" } };

        var hojas = new GameObject[3];
        for (int i = 0; i < 3; i++)
        {
            int n = i;
            var h = UIFactory.Panel(v, new Vector2(0, -50), new Vector2(660, 330), Color.clear).transform;
            h.GetComponent<Image>().raycastTarget = false;
            hojas[i] = h.gameObject;
            // Foto de carnet
            var foto = UIFactory.Panel(h, new Vector2(-230, 75), new Vector2(140, 170), Oscuro).transform;
            var piel = new Color(0.45f, 0.45f, 0.45f);
            UIFactory.Caja(foto, new Vector2(0, 25), new Vector2(60, 70), piel);
            UIFactory.Caja(foto, new Vector2(0, -50), new Vector2(110, 60), piel);
            Escribir(h, fichas[i], 80, 110, 420, 100, 22, Tinta);
            Escribir(h, testimonios[i], 80, 10, 420, 90, 20, new Color(0.2f, 0.15f, 0.35f));
            Escribir(h, censurado[i, 0], -150, -75, 300, 36, 20, Tinta, TextAnchor.MiddleLeft);
            Button barra = null;
            barra = UIFactory.Boton(h, "CENSURADO", new Vector2(150, -75), new Vector2(280, 36), () =>
            {
                barra.GetComponentInChildren<Text>().text = censurado[n, 1];
            }, Color.black);
        }
        for (int i = 0; i < 3; i++)
        {
            int n = i;
            UIFactory.Boton(v, nombres[i], new Vector2(-200 + i * 200, 160), new Vector2(180, 36),
                () => { for (int k = 0; k < 3; k++) hojas[k].SetActive(k == n); });
            hojas[i].SetActive(i == 0);
        }
    }

    // ---------- Diario con páginas ----------
    void Diario()
    {
        bool nueva = !ventanas.ContainsKey("Diario de Rosa");
        var v = Ventana("Diario de Rosa", new Vector2(560, 420), Papel);
        if (!nueva) return;

        string[] paginas = {
            "3 de marzo\n\nPrimer día. El sitio es enorme.\nMe han dicho que no pise el laberinto de noche.",
            "19 de marzo\n\nHe encontrado una moneda en el suelo.\nLuego otra. Y un gnomo de jardín mirando a la pared.",
            "2 de abril\n\nTomás dice que si las juntas todas,\nalgo se enciende.",
            "11 de abril\n\nEl gnomo ya no mira a la pared.\nMe mira a mí.\n\nNo vuelvo." };
        for (int i = 0; i < 6; i++)
            UIFactory.Panel(v, new Vector2(0, 110 - i * 40), new Vector2(500, 1), new Color(0.4f, 0.5f, 0.7f, 0.5f));
        var texto = Escribir(v, paginas[0], 0, -5, 480, 270, 23, Tinta);
        var numero = Escribir(v, "1 / 4", 0, -175, 100, 30, 18, Tinta, TextAnchor.MiddleCenter);
        int p = 0;
        System.Action<int> pasar = d =>
        {
            p = Mathf.Clamp(p + d, 0, paginas.Length - 1);
            texto.text = paginas[p];
            numero.text = (p + 1) + " / " + paginas.Length;
        };
        UIFactory.Boton(v, "< Anterior", new Vector2(-180, -175), new Vector2(140, 36), () => pasar(-1));
        UIFactory.Boton(v, "Siguiente >", new Vector2(180, -175), new Vector2(140, 36), () => pasar(1));
    }

    // ---------- Grabación con onda animada ----------
    void Cinta()
    {
        bool nueva = !ventanas.ContainsKey("Cinta 07");
        var v = Ventana("Cinta 07", new Vector2(600, 400), Oscuro);
        if (!nueva) return;

        var barras = new RectTransform[30];
        for (int i = 0; i < barras.Length; i++)
            barras[i] = (RectTransform)UIFactory.Panel(v, new Vector2(-232 + i * 16, 90), new Vector2(9, 6),
                                                       new Color(0.3f, 1f, 0.5f)).transform;
        var texto = Escribir(v, "Grabación de Martín Salas.", 0, -50, 520, 150, 22, Color.white);
        bool sonando = false;
        UIFactory.Boton(v, "► Reproducir", new Vector2(0, -160), new Vector2(200, 40), () =>
        {
            if (!sonando) StartCoroutine(Reproducir());
        });

        IEnumerator Reproducir()
        {
            sonando = true;
            string todo = "«Son las tres y doce. Las luces se han encendido solas...\n" +
                          "Hay música. Viene del laberinto. Yo no he tocado el botón.\n" +
                          "...¿Quién anda ahí?... ¿Cómo sabes mi nombre?»\n\n[FIN DE LA CINTA]";
            for (int i = 1; i <= todo.Length && v.gameObject.activeInHierarchy; i++)
            {
                texto.text = todo.Substring(0, i);
                foreach (var b in barras) b.sizeDelta = new Vector2(9, Random.Range(6f, 90f));
                yield return new WaitForSecondsRealtime(0.06f);
            }
            foreach (var b in barras) b.sizeDelta = new Vector2(9, 6);
            sonando = false;
        }
    }

    // ---------- Cámaras con interferencias ----------
    void Camaras()
    {
        bool nueva = !ventanas.ContainsKey("Cámaras");
        var v = Ventana("Cámaras", new Vector2(640, 440), Oscuro);
        if (!nueva) return;

        var img = UIFactory.Panel(v, new Vector2(0, 10), new Vector2(560, 290), Color.white).GetComponent<Image>();
        var tex = new Texture2D(112, 58);
        tex.filterMode = FilterMode.Point;
        img.sprite = Sprite.Create(tex, new Rect(0, 0, 112, 58), new Vector2(0.5f, 0.5f));
        var etiqueta = Escribir(img.transform, "", 0, 120, 540, 30, 20, Color.white);
        Button figura = null;
        figura = UIFactory.Boton(img.transform, "", new Vector2(150, -35), new Vector2(100, 200), () =>
        {
            figura.gameObject.SetActive(false);
            etiqueta.text = "TE HA VISTO";
        }, Color.clear);
        figura.transition = Selectable.Transition.None;
        DibujarPersona(figura.transform);

        string[] nombres = { "CAM 1 · Entrada", "CAM 2 · Laberinto", "CAM 3 · Sótano" };
        int camaraActual = 0;
        System.Action<int> cambiar = n =>
        {
            camaraActual = n;
            etiqueta.text = nombres[n] + "   ● REC";
            figura.gameObject.SetActive(false);
        };
        for (int i = 0; i < 3; i++)
        {
            int n = i;
            UIFactory.Boton(v, "CAM " + (i + 1), new Vector2(-160 + i * 160, -180), new Vector2(130, 36), () => cambiar(n));
        }
        cambiar(0);
        StartCoroutine(Ruido());

        IEnumerator Ruido()
        {
            while (true)
            {
                if (v.gameObject.activeInHierarchy)
                {
                    for (int y = 0; y < 58; y++)
                        for (int x = 0; x < 112; x++)
                        {
                            float g = Random.Range(0.08f, 0.24f);
                            // Cada cámara dibuja unas paredes distintas
                            if ((x + camaraActual * 13) % 37 < 4 || y < 10 + camaraActual * 4) g += 0.15f;
                            tex.SetPixel(x, y, new Color(g, g, g));
                        }
                    tex.Apply();
                    // En las cámaras 2 y 3 a veces aparece alguien
                    if (camaraActual > 0 && Random.value < 0.04f)
                        figura.gameObject.SetActive(!figura.gameObject.activeSelf);
                }
                yield return new WaitForSecondsRealtime(0.1f);
            }
        }
    }

    static void DibujarPersona(Transform p)
    {
        var sombra = new Color(0.01f, 0.01f, 0.01f);
        System.Action<float, float, float, float, float, bool> parte = (x, y, ancho, alto, giro, redonda) =>
        {
            var go = UIFactory.Caja(p, new Vector2(x, y), new Vector2(ancho, alto), sombra);
            go.transform.localRotation = Quaternion.Euler(0, 0, giro);
            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            if (redonda) { img.sprite = AnimacionFondo.Circulo; img.type = Image.Type.Simple; }
        };
        parte(3, 76, 36, 42, -10, true);    // cabeza ladeada
        parte(0, 52, 14, 18, 0, false);     // cuello
        parte(0, 36, 62, 26, 0, true);      // hombros
        parte(0, 12, 42, 62, 0, false);     // torso
        parte(0, -20, 36, 24, 0, false);    // cadera
        parte(-32, 8, 13, 72, -10, false);  // brazos
        parte(32, 8, 13, 72, 10, false);
        parte(-38, -32, 14, 20, -10, true); // manos
        parte(38, -32, 14, 20, 10, true);
        parte(-12, -58, 16, 72, -4, false); // piernas
        parte(12, -58, 16, 72, 4, false);
        parte(-18, -94, 24, 11, 0, false);  // pies
        parte(18, -94, 24, 11, 0, false);
        sombra = Color.white;
        parte(-3, 79, 5, 4, 0, true);       // ojos
        parte(9, 78, 5, 4, 0, true);
    }

    // ---------- Papelera ----------
    void Papelera()
    {
        bool nueva = !ventanas.ContainsKey("Papelera");
        var v = Ventana("Papelera", new Vector2(520, 320), Papel);
        if (!nueva) return;

        var texto = Escribir(v, "1 elemento eliminado:\n\nno_abrir.txt", 0, 0, 460, 190, 23, Tinta);
        UIFactory.Boton(v, "Restaurar", new Vector2(0, -115), new Vector2(160, 38), () =>
            texto.text = "De Tomás:\n\nLa carpeta Privado pide cuatro números.\nEs el año en que la máquina falló por primera vez.");
    }

    // ---------- Carpeta con contraseña ----------
    void Privado()
    {
        bool nueva = !ventanas.ContainsKey("Privado");
        var v = Ventana("Privado", new Vector2(420, 460), Oscuro);
        if (!nueva) return;

        var teclado = UIFactory.Panel(v, new Vector2(0, -20), new Vector2(400, 390), Color.clear).transform;
        teclado.GetComponent<Image>().raycastTarget = false;
        var visor = Escribir(teclado, "_ _ _ _", 0, 160, 300, 50, 34, Color.green, TextAnchor.MiddleCenter);
        string clave = "";
        for (int i = 0; i < 10; i++)
        {
            string d = ((i + 1) % 10).ToString();
            var pos = i == 9 ? new Vector2(0, -165) : new Vector2(-90 + i % 3 * 90, 90 - i / 3 * 85);
            UIFactory.Boton(teclado, d, pos, new Vector2(75, 70), () =>
            {
                clave += d;
                visor.text = clave;
                if (clave.Length < 4) return;
                if (clave == "1987")
                {
                    teclado.gameObject.SetActive(false);
                    Escribir(v, "ÚLTIMA NOTA DE TOMÁS\n\nLa máquina de peluches está en el sótano.\n" +
                        "Puse una puerta con código para que nadie más bajara.\n\nEl código lo tiene la banca.",
                        0, -20, 370, 340, 22, Color.white);
                }
                else
                {
                    visor.text = "ERROR";
                    clave = "";
                }
            });
        }
    }
}