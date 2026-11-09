using UnityEngine;

public class Door : MonoBehaviour
{
    [Header("Door Settings")]
    public bool hingeOnLeft = true;
    public float openAngle = 90f;
    public float openSpeed = 100f;

    private bool isOpen;
    public bool IsOpen => isOpen;
    private float currentAngle;
    private Vector3 hingePosition;

    private void Start()
    {
        Renderer doorRenderer = GetComponent<Renderer>();

        if (doorRenderer == null)
        {
            Debug.LogError(
                "Door necesita un Renderer en " + name);
            enabled = false;
            return;
        }

        Bounds bounds = doorRenderer.bounds;

        // Punto de giro en el borde exterior de la hoja.
        float hingeX = hingeOnLeft
            ? bounds.min.x
            : bounds.max.x;

        hingePosition = new Vector3(
            hingeX,
            bounds.center.y,
            bounds.center.z
        );
    }

    public void Interact()
    {
        isOpen = !isOpen;
    }

    private void Update()
    {
        float targetAngle = isOpen ? openAngle : 0f;

        float nextAngle = Mathf.MoveTowards(
            currentAngle,
            targetAngle,
            openSpeed * Time.deltaTime
        );

        float angleDelta = nextAngle - currentAngle;

        if (Mathf.Abs(angleDelta) > 0.001f)
        {
            transform.RotateAround(
                hingePosition,
                Vector3.up,
                angleDelta
            );
        }

        currentAngle = nextAngle;
    }
}
