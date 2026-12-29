
using UnityEngine;
using UnityEngine.UI;

public class PuzzleCaminos : MonoBehaviour
{
    [Header("Configuración del tablero")]
    public int filas = 5;
    public int columnas = 5;

    [Header("Referencias")]
    public GameObject prefabCasilla;
    public Transform contenedorTablero;

    private CasillaCamino[,] casillas;

    [Header("Colores de los caminos")]
    public Color[] colores = new Color[]
    {
        Color.red,
        Color.blue,
        Color.green,
        Color.yellow
    };

    // Posiciones de los puntos: fila y columna
    private int[,] posicionesPuntos =
    {
        { 0, 0, 4, 4 },
        { 0, 4, 4, 0 },
        { 2, 0, 2, 4 },
        { 4, 2, 0, 2 }
    };

    void Start()
    {
        CrearTablero();
        ColocarPuntos();
    }

    void CrearTablero()
    {
        casillas = new CasillaCamino[filas, columnas];

        for (int fila = 0; fila < filas; fila++)
        {
            for (int columna = 0; columna < columnas; columna++)
            {
                GameObject nueva = Instantiate(
                    prefabCasilla,
                    contenedorTablero
                );

                CasillaCamino casilla =
                    nueva.GetComponent<CasillaCamino>();

                if (casilla == null)
                    casilla = nueva.AddComponent<CasillaCamino>();

                casilla.fila = fila;
                casilla.columna = columna;

                casillas[fila, columna] = casilla;
            }
        }
    }

    void ColocarPuntos()
    {
        for (int i = 0; i < colores.Length; i++)
        {
            int fila1 = posicionesPuntos[i, 0];
            int columna1 = posicionesPuntos[i, 1];
            int fila2 = posicionesPuntos[i, 2];
            int columna2 = posicionesPuntos[i, 3];

            casillas[fila1, columna1].esExtremo = true;
            casillas[fila1, columna1].colorCamino = i;
            casillas[fila1, columna1].Pintar(colores[i]);

            casillas[fila2, columna2].esExtremo = true;
            casillas[fila2, columna2].colorCamino = i;
            casillas[fila2, columna2].Pintar(colores[i]);
        }
    }
}
