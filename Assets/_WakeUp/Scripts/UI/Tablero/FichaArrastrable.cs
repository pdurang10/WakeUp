using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

[RequireComponent(typeof(CanvasGroup))]
public class FichaArrastrable : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public int valor;

    Canvas canvas;
    CanvasGroup cg;
    PuzzleTablero tablero;
    Transform padreOriginal;

    void Awake()
    {
        canvas = GetComponentInParent<Canvas>();
        cg = GetComponent<CanvasGroup>();
        tablero = GetComponentInParent<PuzzleTablero>();
        GetComponentInChildren<TMP_Text>().text = valor.ToString();
    }

    public void OnBeginDrag(PointerEventData e)
    {
        padreOriginal = transform.parent;
        transform.SetParent(canvas.transform);
        transform.SetAsLastSibling();
        cg.blocksRaycasts = false;
        if (tablero != null) tablero.Comprobar();
    }

    public void OnDrag(PointerEventData e)
    {
        var rt = (RectTransform)canvas.transform;
        if (RectTransformUtility.ScreenPointToWorldPointInRectangle(
                rt, e.position, e.pressEventCamera, out Vector3 p))
            transform.position = p;
    }

    public void OnEndDrag(PointerEventData e)
    {
        cg.blocksRaycasts = true;
        if (transform.parent == canvas.transform)
        {
            transform.SetParent(padreOriginal);
            transform.localScale = Vector3.one;
            transform.localRotation = Quaternion.identity;
        }
    }
}