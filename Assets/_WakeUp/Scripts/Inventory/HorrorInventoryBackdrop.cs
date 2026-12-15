using UnityEngine;
using UnityEngine.UI;

// Estira el último píxel de la placa para rellenar las franjas sobrantes.
[RequireComponent(typeof(RawImage))]
public class HorrorInventoryBackdrop : MonoBehaviour
{
    [SerializeField] private RectTransform stage;
    private RawImage image;

    private void OnEnable() => Apply();
    private void OnRectTransformDimensionsChange() => Apply();

    private void Apply()
    {
        if (!isActiveAndEnabled || stage == null) return;
        if (image == null) image = GetComponent<RawImage>();
        Vector2 view = ((RectTransform)transform).rect.size;
        Vector2 size = stage.rect.size;
        if (size.x < 1f || size.y < 1f) return;
        float ex = Mathf.Max(0f, (view.x - size.x) / (2f * size.x));
        float ey = Mathf.Max(0f, (view.y - size.y) / (2f * size.y));
        image.uvRect = new Rect(-ex, -ey, 1f + 2f * ex, 1f + 2f * ey);
    }
}