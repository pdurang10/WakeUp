using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;

/// <summary>
/// Visor 3D: una cámara propia, muy lejos del nivel, dibuja el objeto en una
/// RenderTexture que se muestra en la interfaz.
/// Arrastrar = girar, rueda = zoom, clic derecho = reiniciar.
/// </summary>
[RequireComponent(typeof(RawImage))]
public class HorrorModelViewer : MonoBehaviour, IDragHandler, IScrollHandler, IPointerClickHandler
{
    [SerializeField] private Image flatImage;   // para objetos sin modelo 3D (notas, fotos)
    [SerializeField] private float rotationSpeed = 0.4f;
    [SerializeField] private float zoomStep = 0.15f;
    [SerializeField] private float minZoom = 0.6f;
    [SerializeField] private float maxZoom = 3f;
    [SerializeField] private float lightMultiplier = 1f;
    [SerializeField] private Color stageColor = new Color(0.028f, 0.022f, 0.026f, 1f);

    private const float BaseFov = 32f;
    private RawImage screen;
    private GameObject stage;
    private Camera cam;
    private Transform pivot;
    private RenderTexture texture;
    private HorrorItemData item;
    private float zoom = 1f;

    private void Build()
    {
        if (stage != null) return;
        screen = GetComponent<RawImage>();

        stage = new GameObject("HorrorPreviewStage");
        stage.transform.position = new Vector3(0f, -5000f, 0f);

        cam = new GameObject("PreviewCamera").AddComponent<Camera>();
        cam.transform.SetParent(stage.transform, false);
        cam.transform.localPosition = new Vector3(0f, 0f, -4.2f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = stageColor;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 20f;

        // URP usa una atenuación distinta a Built-in y necesita más intensidad.
        float power = (GraphicsSettings.currentRenderPipeline != null ? 14f : 1.3f) * lightMultiplier;
        MakeLight(new Vector3(-2f, 2f, -3f), new Color(1f, 0.92f, 0.82f), power);
        MakeLight(new Vector3(2.5f, -0.5f, -2f), new Color(0.5f, 0.55f, 0.7f), power * 0.4f);
        MakeLight(new Vector3(1.5f, 1f, 2.5f), new Color(0.9f, 0.08f, 0.08f), power * 0.9f);

        pivot = new GameObject("Pivot").transform;
        pivot.SetParent(stage.transform, false);
    }

    private void MakeLight(Vector3 position, Color color, float intensity)
    {
        Light l = new GameObject("PreviewLight").AddComponent<Light>();
        l.transform.SetParent(stage.transform, false);
        l.transform.localPosition = position;
        l.type = LightType.Point;
        l.range = 15f;
        l.color = color;
        l.intensity = intensity;
    }

    public void Show(HorrorItemData data)
    {
        Build();
        stage.SetActive(true);
        Clear();
        item = data;
        if (item == null) return;

        if (item.inspectionPrefab != null) SpawnModel();
        else if (flatImage != null && item.inventoryIcon != null)
        {
            flatImage.sprite = item.inventoryIcon;
            flatImage.preserveAspect = true;
            flatImage.gameObject.SetActive(true);
        }
        ResetView();
    }

    private void SpawnModel()
    {
        EnsureTexture();
        pivot.localRotation = Quaternion.identity;

        GameObject model = Instantiate(item.inspectionPrefab, pivot);
        model.SetActive(true);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;

        // El objeto del visor es decorativo: sin física ni lógica, salvo los efectos.
        foreach (MonoBehaviour b in model.GetComponentsInChildren<MonoBehaviour>(true))
            if (!(b is DjMusicFx)) b.enabled = false;
        foreach (Collider c in model.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        foreach (Rigidbody r in model.GetComponentsInChildren<Rigidbody>(true)) r.isKinematic = true;
        foreach (Animator a in model.GetComponentsInChildren<Animator>(true)) a.updateMode = AnimatorUpdateMode.UnscaledTime;

        // Centra y ajusta el tamaño automáticamente, sea cual sea el modelo.
        if (TryGetBounds(model, out Bounds bounds) && bounds.extents.magnitude > 0.0001f)
        {
            model.transform.localScale *= item.inspectionScale / bounds.extents.magnitude;
            TryGetBounds(model, out bounds);
            model.transform.position += pivot.position - bounds.center;
        }
        screen.texture = texture;
        screen.color = Color.white;
    }

    private static bool TryGetBounds(GameObject model, out Bounds bounds)
    {
        bounds = default;
        bool found = false;
        foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
        {
            if (r is ParticleSystemRenderer) continue;
            if (!found) { bounds = r.bounds; found = true; }
            else bounds.Encapsulate(r.bounds);
        }
        return found;
    }

    private void EnsureTexture()
    {
        if (texture == null)
        {
            Canvas.ForceUpdateCanvases();
            Rect rect = ((RectTransform)transform).rect;
            float aspect = rect.height > 1f ? rect.width / rect.height : 1.6f;
            texture = new RenderTexture(Mathf.RoundToInt(900 * aspect), 900, 24) { antiAliasing = 4 };
        }
        cam.targetTexture = texture;
        cam.enabled = true;
    }

    public void Clear()
    {
        item = null;
        if (pivot != null)
            for (int i = pivot.childCount - 1; i >= 0; i--)
            {
                GameObject child = pivot.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
        if (cam != null) cam.enabled = false;
        if (flatImage != null) flatImage.gameObject.SetActive(false);
        if (screen != null) { screen.texture = null; screen.color = stageColor; }
    }

    public void ResetView()
    {
        zoom = 1f;
        if (cam != null) cam.fieldOfView = BaseFov;
        if (pivot != null && item != null) pivot.localRotation = Quaternion.Euler(item.inspectionRotationOffset);
        if (flatImage != null)
        {
            flatImage.rectTransform.localScale = Vector3.one;
            flatImage.rectTransform.anchoredPosition = Vector2.zero;
        }
    }

    // Anima el modelo aunque el juego esté en pausa (recogida e inventario)
    private void Update()
    {
        if (pivot == null) return;
        foreach (Animation a in pivot.GetComponentsInChildren<Animation>())
        {
            if (a.clip == null || a.clip.length <= 0f) continue;
            a.enabled = false;
            a.clip.SampleAnimation(a.gameObject, Time.unscaledTime % a.clip.length);
        }
    }

    public void OnDrag(PointerEventData e)
    {
        if (item == null || e.button != PointerEventData.InputButton.Left) return;

        if (item.inspectionPrefab != null)
        {
            pivot.Rotate(Vector3.up, -e.delta.x * rotationSpeed, Space.World);
            pivot.Rotate(Vector3.right, e.delta.y * rotationSpeed, Space.World);
        }
        else if (flatImage != null)
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            flatImage.rectTransform.anchoredPosition += e.delta / canvas.scaleFactor;
        }
    }

    public void OnScroll(PointerEventData e)
    {
        if (item == null || Mathf.Approximately(e.scrollDelta.y, 0f)) return;
        // Solo el signo: la magnitud cambia según la versión del Input System.
        zoom = Mathf.Clamp(zoom * (1f + Mathf.Sign(e.scrollDelta.y) * zoomStep), minZoom, maxZoom);
        if (cam != null) cam.fieldOfView = BaseFov / zoom;
        if (flatImage != null) flatImage.rectTransform.localScale = Vector3.one * zoom;
    }

    public void OnPointerClick(PointerEventData e)
    {
        if (e.button == PointerEventData.InputButton.Right) ResetView();
    }

    private void OnDisable()
    {
        if (stage != null) stage.SetActive(false);
    }

    private void OnDestroy()
    {
        if (stage != null) Destroy(stage);
        if (texture != null) { texture.Release(); Destroy(texture); }
    }
}