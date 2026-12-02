using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class Casilla : MonoBehaviour, IDropHandler
{
    public PuzzleTablero tablero;

    Image img;
    Color colorBase;

    void Awake()
    {
        img = GetComponent<Image>();
        colorBase = img.color;
    }

    public int ValorActual
    {
        get
        {
            if (transform.childCount == 0) return -1;
            return transform.GetChild(0).GetComponent<FichaArrastrable>().valor;
        }
    }

    public void Pintar(Color c) { img.color = c; }
    public void Restaurar() { img.color = colorBase; }

    public void OnDrop(PointerEventData e)
    {
        if (transform.childCount > 0) return;

        var ficha = e.pointerDrag.GetComponent<FichaArrastrable>();
        if (ficha == null) return;

        ficha.transform.SetParent(transform);
        ficha.transform.localPosition = Vector3.zero;
        ficha.transform.localScale = Vector3.one;
        ficha.transform.localRotation = Quaternion.identity;
        tablero.Comprobar();
    }
}
