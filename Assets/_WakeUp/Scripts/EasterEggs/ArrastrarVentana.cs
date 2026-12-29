using UnityEngine;
using UnityEngine.EventSystems;

// Permite arrastrar una ventana por su barra de título. Se añade solo.
public class ArrastrarVentana : MonoBehaviour, IDragHandler, IPointerDownHandler
{
    public void OnPointerDown(PointerEventData e)
    {
        transform.parent.SetAsLastSibling();
    }

    public void OnDrag(PointerEventData e)
    {
        var ventana = (RectTransform)transform.parent;
        var canvas = GetComponentInParent<Canvas>();
        var pos = ventana.anchoredPosition + e.delta / canvas.scaleFactor;
        // Que no se pierda fuera de la pantalla
        pos.x = Mathf.Clamp(pos.x, -450, 450);
        pos.y = Mathf.Clamp(pos.y, -250, 320 - ventana.sizeDelta.y / 2);
        ventana.anchoredPosition = pos;
    }
}
