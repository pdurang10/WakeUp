
using UnityEngine;
using UnityEngine.Events;

public class PuzzleTablero : MonoBehaviour
{
    [Header("Puzzle")]
    public Casilla[] casillas;
    public int[] solucion;
    public UnityEvent alResolver;

    public Color colorOk = new Color(0.21f, 0.33f, 0.23f);
    public Color colorMal = new Color(0.36f, 0.2f, 0.19f);

    [Header("Control")]
    public GameObject panelPuzzle;
    public MonoBehaviour movimientoJugador;

    private bool resuelto = false;
    private bool puzzleAbierto = false;

    public bool PuzzleAbierto => puzzleAbierto;

    public void AbrirPuzzle()
    {
        if (resuelto || puzzleAbierto) return;

        puzzleAbierto = true;
        panelPuzzle.SetActive(true);

        if (movimientoJugador != null)
            movimientoJugador.enabled = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void CerrarPuzzle()
    {
        if (!puzzleAbierto) return;

        puzzleAbierto = false;
        panelPuzzle.SetActive(false);

        if (movimientoJugador != null)
            movimientoJugador.enabled = true;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void Comprobar()
    {
        if (resuelto) return;

        foreach (var c in casillas)
        {
            if (c == null) return;

            if (c.ValorActual == -1)
            {
                foreach (var x in casillas)
                    x.Restaurar();

                return;
            }
        }

        if (solucion == null ||
            solucion.Length != casillas.Length)
        {
            Debug.LogError("La solución no coincide con las casillas.");
            return;
        }

        bool correcto = true;

        for (int i = 0; i < casillas.Length; i++)
        {
            if (casillas[i].ValorActual != solucion[i])
                correcto = false;
        }

        foreach (var c in casillas)
            c.Pintar(correcto ? colorOk : colorMal);

        if (correcto)
        {
            resuelto = true;

            Debug.Log("Puzzle resuelto correctamente");

            alResolver?.Invoke();

            CerrarPuzzle();
        }
    }
}
