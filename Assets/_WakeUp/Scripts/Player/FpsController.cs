using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class FpsController : MonoBehaviour
{
    //Esto es declaración de propiedades
    [Header("Camera")]
    public Transform playerCamera;

    [Header("Movement")]
    public float walkSpeed = 4f;
    public float runSpeed = 7f;
    public float crouchSpeed = 2f;
    public float jumpHeight = 1.4f;
    public float gravity = -20f;

    [Header("Mouse")]
    public float mouseSensitivity = 0.08f;
    public float sensibilidadMin = 0.02f; // sensibilidad con el slider a 0
    public float sensibilidadMax = 0.14f; // sensibilidad con el slider a 1

    [Header("Crouch")]
    public float standingHeight = 2f;
    public float crouchHeight = 1.2f;
    public float standingCameraY = 1.65f;
    public float crouchCameraY = 1f;
    public float crouchTransition = 10f;

    private CharacterController controller;

    private InputAction move;
    private InputAction look;
    private InputAction jump;
    private InputAction run;
    private InputAction crouch;
    private InputAction unlockCursor;
    private InputAction lockCursor;

    private float verticalVelocity;
    private float pitch;
    private float cameraY;
    
    public bool IsSitting { get; private set; }

    public void SetSitting(bool sitting)
    {
        IsSitting = sitting;
    }

    private void Awake() //Aquí asignas las teclas que vayas a usar para moverte
    {
        controller = GetComponent<CharacterController>();

        move = new InputAction("Move", InputActionType.Value);
        move.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");

        look = new InputAction(
            "Look", InputActionType.Value, "<Mouse>/delta");

        jump = new InputAction(
            "Jump", InputActionType.Button, "<Keyboard>/space");

        run = new InputAction(
            "Run", InputActionType.Button, "<Keyboard>/leftShift");

        crouch = new InputAction(
            "Crouch", InputActionType.Button, "<Keyboard>/leftCtrl");

        unlockCursor = new InputAction(
            "Unlock", InputActionType.Button, "<Keyboard>/escape");

        lockCursor = new InputAction(
            "Lock", InputActionType.Button, "<Mouse>/leftButton");
    }

    private void OnEnable() //Aquí las activas para poder usarlas
    {
        move.Enable();
        look.Enable();
        jump.Enable();
        run.Enable();
        crouch.Enable();
        unlockCursor.Enable();
        lockCursor.Enable();
    }

    private void Start()
    {
        //Cargar la sensibilidad guardada desde el menú de opciones (0.5 si es la primera vez)
        float valorSlider = PlayerPrefs.GetFloat("Sensibilidad", 0.5f);
        mouseSensitivity = Mathf.Lerp(sensibilidadMin, sensibilidadMax, valorSlider);

        controller.height = standingHeight;
        controller.center = Vector3.up * (standingHeight / 2f);

        if (playerCamera != null)
            cameraY = playerCamera.localPosition.y;

        SetCursor(true);
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return; // en pausa o en menús no toques el ratón
        if (unlockCursor.WasPressedThisFrame())
            SetCursor(false);

        if (lockCursor.WasPressedThisFrame())
            SetCursor(true);

        Look();
        if (!IsSitting)
        {
            MovePlayer();
            CrouchPlayer();
        }
    }

    //Para cambiar la sensibilidad en mitad de la partida (por ejemplo, desde un slider del menú de pausa)
    public void CambiarSensibilidad(float valor)
    {
        mouseSensitivity = Mathf.Lerp(sensibilidadMin, sensibilidadMax, valor);
        PlayerPrefs.SetFloat("Sensibilidad", valor);
        PlayerPrefs.Save();
    }

    private void SetCursor(bool locked)//Esto es para poder bloquear el cursor y que no aparezca en pantalla
    {
        Cursor.lockState = locked
            ? CursorLockMode.Locked
            : CursorLockMode.None;

        Cursor.visible = !locked;
    }

    private void Look()//Esto es para mirar con el ratón
    {
        if (playerCamera == null ||
            Cursor.lockState != CursorLockMode.Locked)
            return;

        Vector2 mouse = look.ReadValue<Vector2>();

        transform.Rotate(
            Vector3.up * mouse.x * mouseSensitivity);

        pitch -= mouse.y * mouseSensitivity;
        pitch = Mathf.Clamp(pitch, -85f, 85f);

        playerCamera.localRotation =
            Quaternion.Euler(pitch, 0f, 0f);
    }

    private void MovePlayer() //Esto para mover al personaje
    {
        bool grounded = controller.isGrounded;
        bool isCrouching = crouch.IsPressed();

        if (grounded && verticalVelocity < 0f)
            verticalVelocity = -2f;

        Vector2 input = move.ReadValue<Vector2>();

        Vector3 direction =
            transform.right * input.x +
            transform.forward * input.y;

        direction = Vector3.ClampMagnitude(direction, 1f);

        float speed = isCrouching
            ? crouchSpeed
            : run.IsPressed() ? runSpeed : walkSpeed;

        if (grounded && jump.WasPressedThisFrame()
            && !isCrouching)
        {
            verticalVelocity =
                Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = direction * speed;
        velocity.y = verticalVelocity;

        controller.Move(velocity * Time.deltaTime);
    }

    private void CrouchPlayer()//Esto para que el personaje pueda agacharse (también se mueve agachado)
    {
        bool isCrouching = crouch.IsPressed();

        float targetHeight =
            isCrouching ? crouchHeight : standingHeight;

        if (!isCrouching &&
            controller.height < standingHeight - 0.01f)
        {
            float radius = controller.radius * 0.95f;

            Vector3 top = transform.TransformPoint(
                controller.center +
                Vector3.up * (controller.height / 2f));

            float extra = standingHeight - controller.height;

            if (Physics.SphereCast(
                top, radius, Vector3.up, out _, extra))
            {
                targetHeight = controller.height;
            }
        }

        controller.height = Mathf.Lerp(
            controller.height,
            targetHeight,
            crouchTransition * Time.deltaTime);

        controller.center =
            Vector3.up * (controller.height / 2f);

        if (playerCamera != null)
        {
            float targetY = isCrouching
                ? crouchCameraY
                : standingCameraY;

            cameraY = Mathf.Lerp(
                cameraY, targetY,
                crouchTransition * Time.deltaTime);

            Vector3 position = playerCamera.localPosition;
            position.y = cameraY;
            playerCamera.localPosition = position;
        }
    }

    private void OnDisable()
    {
        move.Disable();
        look.Disable();
        jump.Disable();
        run.Disable();
        crouch.Disable();
        unlockCursor.Disable();
        lockCursor.Disable();
    }

    private void OnDestroy()
    {
        move.Dispose();
        look.Dispose();
        jump.Dispose();
        run.Dispose();
        crouch.Dispose();
        unlockCursor.Dispose();
        lockCursor.Dispose();
    }
}