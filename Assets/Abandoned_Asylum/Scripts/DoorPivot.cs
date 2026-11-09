using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

public class DoorPivot : MonoBehaviour
{
    [Header("Door Settings")]
    public bool hingeOnLeft = true;
    public float openAngle = 90f;
    public float openSpeed = 100f;

    [Header("Pivot Settings")]
    public float hingeOffset = 0f;
    [Tooltip("Coloca la bisagra en el centro del grosor de la puerta, para que gire sin separarse del tabique.")]
    public bool centerHingeInDepth = true;
    [Tooltip("Ajuste fino, en metros, a lo largo del grosor de la puerta (prueba valores entre -0.05 y 0.05).")]
    public float hingeDepthOffset = 0f;
    [Tooltip("Eje local que corresponde a la anchura de la puerta.")]
    public Vector3 localWidthAxis = Vector3.right;

    [Tooltip("Eje local alrededor del que gira la puerta.")]
    public Vector3 localRotationAxis = Vector3.up;

    [Tooltip("Añade al giro las piezas hermanas cuyo nombre contenga 'window'.")]
    public bool moveWindows = true;

    [Header("NavMesh")]
    [Tooltip("Recorta el NavMesh alrededor de la hoja cuando la puerta está abierta, para que el monstruo (NavMeshAgent) no la atraviese.")]
    public bool recortarNavMeshAbierta = true;

    private bool isOpen;
    public bool IsOpen => isOpen;
    private float currentAngle;

    private Transform pivot;
    private Quaternion initialPivotRotation;
    private Vector3 worldRotationAxis;

    private NavMeshObstacle obstacle;

    private readonly List<Transform> movingParts =
        new List<Transform>();

    private void Start()
    {
        // Busca las mallas de la puerta y sus hijos.
        Renderer[] renderers =
            GetComponentsInChildren<Renderer>();

        if (renderers.Length == 0)
        {
            Debug.LogError(
                "DoorPivot: no se encuentra ninguna malla en " + name,
                this
            );

            enabled = false;
            return;
        }

        // Normaliza los ejes configurados en el Inspector.
        Vector3 widthAxis = localWidthAxis.normalized;
        Vector3 rotationAxis = localRotationAxis.normalized;

        if (widthAxis == Vector3.zero ||
            rotationAxis == Vector3.zero ||
            Mathf.Abs(Vector3.Dot(widthAxis, rotationAxis)) > 0.99f)
        {
            Debug.LogError(
                "DoorPivot: los ejes de anchura y giro no son válidos.",
                this
            );

            enabled = false;
            return;
        }

        // Calcula los límites de la puerta en sus coordenadas locales.
        Vector3 min = new Vector3(
            float.PositiveInfinity,
            float.PositiveInfinity,
            float.PositiveInfinity
        );

        Vector3 max = new Vector3(
            float.NegativeInfinity,
            float.NegativeInfinity,
            float.NegativeInfinity
        );

        foreach (Renderer rend in renderers)
        {
            Bounds localBounds = rend.localBounds;

            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = localBounds.center + Vector3.Scale(
                    localBounds.extents,
                    new Vector3(
                        (i & 1) == 0 ? -1 : 1,
                        (i & 2) == 0 ? -1 : 1,
                        (i & 4) == 0 ? -1 : 1
                    )
                );

                // Pasa la esquina de la malla al espacio local del objeto que contiene este script.
                Vector3 localPoint = transform.InverseTransformPoint(
                    rend.transform.TransformPoint(corner)
                );

                min = Vector3.Min(min, localPoint);
                max = Vector3.Max(max, localPoint);
            }
        }

        // Obstáculo de NavMesh: solo recorta cuando la puerta está abierta y quieta.
        if (recortarNavMeshAbierta)
        {
            obstacle = GetComponent<NavMeshObstacle>();
            if (obstacle == null) obstacle = gameObject.AddComponent<NavMeshObstacle>();

            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = (min + max) * 0.5f;
            obstacle.size = max - min;
            // false: recorta al instante al activar 'carving' (con true esperaría ~0.5 s quieto
            // y el monstruo reanudaría con la ruta vieja). Solo se activa al terminar de abrir.
            obstacle.carveOnlyStationary = false;
            obstacle.carving = false;
        }

        // Busca el extremo correspondiente a las bisagras.
        float minProjection = float.PositiveInfinity;
        float maxProjection = float.NegativeInfinity;

        Vector3 hingeLocalPosition = Vector3.zero;

        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = new Vector3(
                (i & 1) == 0 ? min.x : max.x,
                (i & 2) == 0 ? min.y : max.y,
                (i & 4) == 0 ? min.z : max.z
            );

            float projection = Vector3.Dot(corner, widthAxis);

            if (hingeOnLeft && projection < minProjection ||
                !hingeOnLeft && projection > maxProjection)
            {
                if (hingeOnLeft)
                    minProjection = projection;
                else
                    maxProjection = projection;

                hingeLocalPosition = corner;
            }
        }

        Vector3 depthAxis = Vector3.Cross(widthAxis, rotationAxis).normalized;
        if (centerHingeInDepth)
        {
            float mid = Vector3.Dot((min + max) * 0.5f, depthAxis);
            float cur = Vector3.Dot(hingeLocalPosition, depthAxis);
            hingeLocalPosition += depthAxis * (mid - cur);
        }
        hingeLocalPosition += depthAxis * hingeDepthOffset;
        Vector3 hingeWorldPosition =
            transform.TransformPoint(hingeLocalPosition);
        hingeWorldPosition +=
            transform.TransformDirection(localWidthAxis.normalized)
            * hingeOffset;


        // Crea un pivote auxiliar sin cambiar la jerarquía manualmente en el editor.
        GameObject pivotObject =
            new GameObject(name + "_RuntimePivot");

        pivot = pivotObject.transform;
        pivot.position = hingeWorldPosition;
        pivot.rotation = transform.rotation;

        initialPivotRotation = pivot.rotation;

        worldRotationAxis =
            transform.TransformDirection(rotationAxis).normalized;

        // La puerta debe moverse con el pivote.
        movingParts.Add(transform);

        // Incluye ventanas que sean hermanas de la puerta.
        Transform originalParent = transform.parent;

        if (moveWindows && originalParent != null)
        {
            foreach (Transform sibling in originalParent)
            {
                if (sibling != transform &&
                    sibling.name.ToLowerInvariant().Contains("window"))
                {
                    movingParts.Add(sibling);
                }
            }
        }

        // Mantiene la posición y rotación visual de cada pieza.
        foreach (Transform part in movingParts)
        {
            part.SetParent(pivot, true);
        }
    }

    public void Interact()
    {
        isOpen = !isOpen;
    }

    private void Update()
    {
        if (pivot == null)
            return;

        float direction = hingeOnLeft ? -1f : 1f;//Esto lo que hace es cambiar el sentido de apertura de la puerta

        float targetAngle = isOpen
            ? openAngle * direction
            : 0f;

        currentAngle = Mathf.MoveTowards(
            currentAngle,
            targetAngle,
            openSpeed * Time.deltaTime
        );

        pivot.rotation =
            Quaternion.AngleAxis(
                currentAngle,
                worldRotationAxis
            ) * initialPivotRotation;

        // Solo recorta el NavMesh con la puerta abierta del todo (la hoja ya está en su sitio final).
        if (obstacle != null)
        {
            bool debeRecortar = isOpen && Mathf.Approximately(currentAngle, targetAngle);
            if (obstacle.carving != debeRecortar)
                obstacle.carving = debeRecortar;
        }
    }

    private void OnDestroy()
    {
        // Elimina el pivote auxiliar cuando se destruye la puerta.
        if (pivot != null)
        {
            Destroy(pivot.gameObject);
        }
    }
}