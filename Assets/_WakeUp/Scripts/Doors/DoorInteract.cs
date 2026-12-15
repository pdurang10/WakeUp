
using UnityEngine;
using UnityEngine.InputSystem;

public class DoorInteract : MonoBehaviour
{
    [Header("Interaction")]
    public Camera playerCamera;
    public float interactDistance = 3f;

    [Header("Detection")]
    [Tooltip("Radio adicional para detectar puertas a través de los huecos.")]
    public float detectionRadius = 0.5f;

    private InputAction interactAction;

    private void Awake()
    {
        interactAction = new InputAction(
            "Interact",
            InputActionType.Button,
            "<Keyboard>/e"
        );
    }

    private void OnEnable()
    {
        interactAction.Enable();
    }

    private void Update()
    {
        if (!interactAction.WasPressedThisFrame())
            return;

        if (playerCamera == null)
            return;

        Ray ray = new Ray(
            playerCamera.transform.position,
            playerCamera.transform.forward
        );

        // Primero intentamos detectar con un Raycast normal.
        if (Physics.Raycast(
            ray,
            out RaycastHit hit,
            interactDistance,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Collide))
        {
            if (TryInteract(hit.collider))
                return;
        }

        // Si no encontramos una puerta, ampliamos la detección.
        // Esto permite detectar las puertas al apuntar cerca
        // de los huecos de las ventanas.

        RaycastHit[] hits = Physics.SphereCastAll(
            ray,
            detectionRadius,
            interactDistance,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Collide
        );

        foreach (RaycastHit sphereHit in hits)
        {
            if (TryInteract(sphereHit.collider))
                return;
        }
    }

    private bool TryInteract(Collider target)
    {
        if (target == null)
            return false;

        // Puertas normales
        Door normalDoor =
            target.GetComponentInParent<Door>();

        if (normalDoor != null)
        {
            normalDoor.Interact();
            return true;
        }

        // Puertas con pivote central
        DoorPivot pivotDoor =
            target.GetComponentInParent<DoorPivot>();

        if (pivotDoor != null)
        {
            pivotDoor.Interact();
            return true;
        }

        return false;
    }

    private void OnDisable()
    {
        interactAction.Disable();
    }

    private void OnDestroy()
    {
        interactAction.Dispose();
    }
}
