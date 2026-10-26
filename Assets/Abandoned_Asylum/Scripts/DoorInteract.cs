using UnityEngine;
using UnityEngine.InputSystem;

public class DoorInteract : MonoBehaviour
{
    public Camera playerCamera;
    public float interactDistance = 3f;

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

        if (Physics.Raycast(
                ray,
                out RaycastHit hit,
                interactDistance))
        {
            // Puertas normales
            Door normalDoor =
                hit.collider.GetComponentInParent<Door>();

            if (normalDoor != null)
            {
                normalDoor.Interact();//Esto permite interactuar con las puertas que tienen las "bisagras" en un lado
                return;
            }

            // Puertas con pivote central
            DoorPivot pivotDoor =
                hit.collider.GetComponentInParent<DoorPivot>();

            if (pivotDoor != null)
            {
                pivotDoor.Interact(); //Esto permite interactuar con las puertas que tienen las "bisagras" en el centro
                
            }
        }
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