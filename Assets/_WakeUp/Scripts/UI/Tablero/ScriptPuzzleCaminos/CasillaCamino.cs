using UnityEngine;
using UnityEngine.UI;

public class CasillaCamino : MonoBehaviour
{
    public int fila;
    public int columna;

    public Image imagen;

    public int colorCamino = -1;
    public bool esExtremo = false;

    private Color colorOriginal;

    private void Awake()
    {
        if (imagen == null)
            imagen = GetComponent<Image>();

        colorOriginal = imagen.color;
    }

    public void Pintar(Color color)
    {
        imagen.color = color;
    }

    public void Restaurar()
    {
        imagen.color = colorOriginal;
        colorCamino = -1;
        esExtremo = false;
    }
}