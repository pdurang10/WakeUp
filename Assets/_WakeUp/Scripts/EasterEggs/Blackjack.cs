using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Lo añade OrdenadorSeguridad automáticamente. No hace falta ponerlo a mano.
public class Blackjack : MonoBehaviour
{
    readonly List<int> mazo = new List<int>();      // 0..51
    readonly List<int> mano = new List<int>();
    readonly List<int> banca = new List<int>();
    readonly List<RectTransform> cartasMano = new List<RectTransform>();
    readonly List<RectTransform> cartasBanca = new List<RectTransform>();
    static readonly Vector2 posMazo = new Vector2(330, 85);

    Transform mesa;
    Text textoBanca, textoMano, textoEstado, marcador;
    Button pedir, plantarse, repartir;
    Action<int> alGanar;
    int victorias, meta;
    bool jugando, ocupado, empezado;

    public void Crear(Transform padre, int victoriasObjetivo, Action<int> alGanarPartida)
    {
        mesa = padre;
        meta = victoriasObjetivo;
        alGanar = alGanarPartida;

        textoBanca = UIFactory.Texto(mesa, "", new Vector2(0, 190), new Vector2(400, 30), 22);
        textoEstado = UIFactory.Texto(mesa, "", new Vector2(0, -2), new Vector2(560, 40), 28);
        textoMano = UIFactory.Texto(mesa, "", new Vector2(0, -175), new Vector2(400, 30), 22);
        marcador = UIFactory.Texto(mesa, "", new Vector2(-290, 190), new Vector2(200, 30), 20, TextAnchor.MiddleLeft);
        marcador.color = new Color(1f, 0.85f, 0.3f);
        Dorso(UIFactory.Caja(mesa, posMazo, new Vector2(90, 126), Color.white).transform);

        pedir = UIFactory.Boton(mesa, "PEDIR", new Vector2(-210, -228), new Vector2(180, 52), () => StartCoroutine(Pedir()),
                                new Color(0.2f, 0.45f, 0.8f));
        plantarse = UIFactory.Boton(mesa, "PLANTARSE", new Vector2(0, -228), new Vector2(180, 52), () => StartCoroutine(Plantarse()),
                                    new Color(0.8f, 0.3f, 0.2f));
        repartir = UIFactory.Boton(mesa, "REPARTIR", new Vector2(210, -228), new Vector2(180, 52), () => StartCoroutine(Repartir()),
                                   new Color(0.75f, 0.55f, 0.1f));
    }

    public void Abrir()
    {
        if (!empezado) StartCoroutine(Repartir());
    }

    IEnumerator Repartir()
    {
        empezado = jugando = ocupado = true;
        Botones();
        foreach (var c in cartasMano) Destroy(c.gameObject);
        foreach (var c in cartasBanca) Destroy(c.gameObject);
        cartasMano.Clear(); cartasBanca.Clear();
        mano.Clear(); banca.Clear(); mazo.Clear();
        for (int i = 0; i < 52; i++) mazo.Add(i);
        textoEstado.text = "Repartiendo...";
        textoEstado.color = Color.white;
        textoMano.text = textoBanca.text = "";
        marcador.text = "Victorias: " + victorias + " / " + meta;

        for (int i = 0; i < 2; i++)
        {
            yield return Dar(mano, cartasMano, -90, false);
            yield return Dar(banca, cartasBanca, 90, i == 1);
        }

        ocupado = false;
        textoEstado.text = "¿Pides o te plantas?";
        if (Valor(mano) == 21 || Valor(banca) == 21) yield return Terminar();
        else Botones();
    }

    IEnumerator Pedir()
    {
        ocupado = true;
        Botones();
        yield return Dar(mano, cartasMano, -90, false);
        ocupado = false;
        if (Valor(mano) > 21) yield return Terminar();
        else if (Valor(mano) == 21) yield return Plantarse();
        else Botones();
    }

    IEnumerator Plantarse()
    {
        ocupado = true;
        Botones();
        yield return Destapar();
        while (Valor(banca) < 17) yield return Dar(banca, cartasBanca, 90, false);
        yield return Terminar();
    }

    IEnumerator Terminar()
    {
        ocupado = true;
        Botones();
        if (cartasBanca[1].name == "Oculta") yield return Destapar();
        jugando = ocupado = false;
        int j = Valor(mano), b = Valor(banca);
        textoBanca.text = "BANCA: " + b;

        if (j > 21) Resultado("Te has pasado. Gana la banca.", new Color(1f, 0.45f, 0.4f));
        else if (b > 21 || j > b)
        {
            victorias = Mathf.Min(victorias + 1, meta);   // no pasa del máximo
            Resultado("¡HAS GANADO!", new Color(1f, 0.85f, 0.2f));
            marcador.text = "Victorias: " + victorias + " / " + meta;
            alGanar?.Invoke(victorias);
        }
        else if (j < b) Resultado("Gana la banca.", new Color(1f, 0.45f, 0.4f));
        else Resultado("Empate.", Color.white);
        Botones();
    }

    void Resultado(string texto, Color color)
    {
        textoEstado.text = texto;
        textoEstado.color = color;
    }

    void Botones()
    {
        pedir.interactable = plantarse.interactable = jugando && !ocupado;
        repartir.interactable = !jugando;
    }

    // Saca una carta del mazo y la desliza hasta la mesa
    IEnumerator Dar(List<int> cartas, List<RectTransform> vistas, float y, bool oculta)
    {
        cartas.Add(Robar());
        var rt = UIFactory.Caja(mesa, posMazo, new Vector2(90, 126), Color.white).GetComponent<RectTransform>();
        if (oculta) { Dorso(rt); rt.name = "Oculta"; }
        else Cara(rt, cartas[cartas.Count - 1]);
        vistas.Add(rt);

        float paso = Mathf.Min(100f, 500f / vistas.Count);
        var inicio = new Vector2[vistas.Count];
        for (int i = 0; i < vistas.Count; i++) inicio[i] = vistas[i].anchoredPosition;

        for (float t = 0; t < 1f; )
        {
            t = Mathf.Min(1f, t + Time.unscaledDeltaTime / 0.25f);
            for (int i = 0; i < vistas.Count; i++)
                vistas[i].anchoredPosition = Vector2.Lerp(inicio[i],
                    new Vector2((i - (vistas.Count - 1) / 2f) * paso, y), Mathf.SmoothStep(0, 1, t));
            yield return null;
        }

        if (vistas == cartasMano) textoMano.text = "TÚ: " + Valor(mano);
        else if (!oculta) textoBanca.text = "BANCA: " + (cartasBanca.Exists(c => c.name == "Oculta") ? "?" : Valor(banca).ToString());
        else textoBanca.text = "BANCA: ?";
    }

    // Voltea la carta oculta de la banca
    IEnumerator Destapar()
    {
        var rt = cartasBanca[1];
        yield return Girar(rt, 1, 0);
        foreach (Transform hijo in rt) Destroy(hijo.gameObject);
        rt.name = "Carta";
        Cara(rt, banca[1]);
        yield return Girar(rt, 0, 1);
        textoBanca.text = "BANCA: " + Valor(banca);
    }

    static IEnumerator Girar(RectTransform rt, float desde, float hasta)
    {
        for (float t = 0; t < 1f; )
        {
            t = Mathf.Min(1f, t + Time.unscaledDeltaTime / 0.15f);
            rt.localScale = new Vector3(Mathf.Lerp(desde, hasta, t), 1, 1);
            yield return null;
        }
    }

    static void Dorso(Transform carta)
    {
        var dentro = UIFactory.Caja(carta, Vector2.zero, new Vector2(76, 112), new Color(0.6f, 0.08f, 0.1f)).transform;
        UIFactory.Texto(dentro, "♦", Vector2.zero, new Vector2(76, 112), 48).color = new Color(1f, 0.8f, 0.3f);
    }

    static void Cara(Transform carta, int c)
    {
        string[] numeros = { "A", "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K" };
        string[] palos = { "♠", "♥", "♦", "♣" };
        int p = c / 13;
        var color = p == 1 || p == 2 ? new Color(0.8f, 0.05f, 0.1f) : Color.black;
        UIFactory.Texto(carta, numeros[c % 13], new Vector2(-24, 44), new Vector2(40, 32), 24).color = color;
        UIFactory.Texto(carta, palos[p], new Vector2(0, -4), new Vector2(80, 80), 54).color = color;
        UIFactory.Texto(carta, numeros[c % 13], new Vector2(24, -44), new Vector2(40, 32), 24).color = color;
    }

    int Robar()
    {
        int i = UnityEngine.Random.Range(0, mazo.Count);
        int carta = mazo[i];
        mazo.RemoveAt(i);
        return carta;
    }

    static int Valor(List<int> cartas)
    {
        int total = 0;
        bool hayAs = false;
        foreach (int c in cartas)
        {
            int n = c % 13 + 1;
            total += Mathf.Min(n, 10);
            if (n == 1) hayAs = true;
        }
        // Un as puede valer 11 si no te pasas
        if (hayAs && total + 10 <= 21) total += 10;
        return total;
    }
}