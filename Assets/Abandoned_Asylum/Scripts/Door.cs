using UnityEngine;
using UnityEngine.AI;

public class Door : MonoBehaviour
{
    [Header("Door Settings")]
    public bool hingeOnLeft = true;
    public float openAngle = 90f;
    public float openSpeed = 100f;

    [Header("NavMesh")]
    [Tooltip("Recorta el NavMesh alrededor de la hoja cuando la puerta está abierta, para que el monstruo (NavMeshAgent) no la atraviese.")]
    public bool recortarNavMeshAbierta = true;

    private bool isOpen;
    public bool IsOpen => isOpen;
    private float currentAngle;
    private Vector3 hingePosition;

    private NavMeshObstacle obstacle;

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

        // Obstáculo de NavMesh: solo recorta cuando la puerta está abierta del todo.
        if (recortarNavMeshAbierta)
        {
            MeshFilter mf = GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
            {
                obstacle = GetComponent<NavMeshObstacle>();
                if (obstacle == null) obstacle = gameObject.AddComponent<NavMeshObstacle>();

                Bounds b = mf.sharedMesh.bounds; // espacio local de este objeto
                obstacle.shape = NavMeshObstacleShape.Box;
                obstacle.center = b.center;
                obstacle.size = b.size;
                // false: recorta al instante al activar 'carving' (con true esperaría ~0.5 s quieto).
                obstacle.carveOnlyStationary = false;
                obstacle.carving = false;
            }
            else
            {
                Debug.LogWarning("Door: no encuentro MeshFilter/malla para crear el NavMeshObstacle en " + name, this);
            }
        }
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

        // Solo recorta el NavMesh con la puerta abierta del todo (la hoja ya está en su sitio final).
        if (obstacle != null)
        {
            bool debeRecortar = isOpen && Mathf.Approximately(currentAngle, targetAngle);
            if (obstacle.carving != debeRecortar)
                obstacle.carving = debeRecortar;
        }
    }
}