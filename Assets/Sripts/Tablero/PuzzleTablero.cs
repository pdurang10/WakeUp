using UnityEngine;
using UnityEngine.Events;

public class PuzzleTablero : MonoBehaviour
{
    public Casilla[] casillas;
    public int[] solucion;
    public UnityEvent alResolver;
    public Color colorOk = new Color(0.21f, 0.33f, 0.23f);
    public Color colorMal = new Color(0.36f, 0.2f, 0.19f);

    bool resuelto;

    public void Comprobar()
    {
        if (resuelto) return;

        foreach (var c in casillas)
            if (c.ValorActual == -1)
            {
                foreach (var x in casillas) x.Restaurar();
                return;
            }

        bool correcto = true;
        for (int i = 0; i < casillas.Length; i++)
            if (casillas[i].ValorActual != solucion[i]) correcto = false;

        foreach (var c in casillas) c.Pintar(correcto ? colorOk : colorMal);

        if (correcto)
        {
            resuelto = true;
            alResolver.Invoke();
        }
    }
}
