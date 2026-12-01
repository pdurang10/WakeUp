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
        if (doorRenderer == null) { Debug.LogError("Door necesita un Renderer en " + name); enabled = false; return; }
        Bounds bounds = doorRenderer.bounds;
        float hingeX = hingeOnLeft ? bounds.min.x : bounds.max.x;
        hingePosition = new Vector3(hingeX, bounds.center.y, bounds.center.z);
        if (recortarNavMeshAbierta)
        {
            MeshFilter mf = GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
            {
                obstacle = GetComponent<NavMeshObstacle>();
                if (obstacle == null) obstacle = gameObject.AddComponent<NavMeshObstacle>();
                Bounds b = mf.sharedMesh.bounds;
                obstacle.shape = NavMeshObstacleShape.Box;
                obstacle.center = b.center;
                obstacle.size = b.size;
                obstacle.carveOnlyStationary = false;
                obstacle.carving = false;
            }
            else Debug.LogWarning("Door: no encuentro MeshFilter/malla para crear el NavMeshObstacle en " + name, this);
        }
        InicializarAudio();
    }
    public void Interact() { isOpen = !isOpen; }
    private void Update()
    {
        float targetAngle = isOpen ? openAngle : 0f;
        float nextAngle = Mathf.MoveTowards(currentAngle, targetAngle, openSpeed * Time.deltaTime);
        float angleDelta = nextAngle - currentAngle;
        if (Mathf.Abs(angleDelta) > 0.001f) transform.RotateAround(hingePosition, Vector3.up, angleDelta);
        ActualizarAudio(currentAngle, nextAngle, targetAngle);
        currentAngle = nextAngle;
        if (obstacle != null)
        {
            bool debeRecortar = isOpen && Mathf.Approximately(currentAngle, targetAngle);
            if (obstacle.carving != debeRecortar) obstacle.carving = debeRecortar;
        }
    }

    [Header("Door Audio")]
    public AudioSource fuenteAudio;
    public AudioClip sonidoApertura;
    public AudioClip sonidoCierre;
    public AudioClip sonidoCierreFinal;
    [Range(0f, 1f)] public float volumenMovimiento = 0.7f;
    [Range(0f, 1f)] public float volumenCierreFinal = 0.85f;
    private int direccionAudio;

    private void InicializarAudio()
    {
        if (fuenteAudio == null) fuenteAudio = GetComponent<AudioSource>();
        if (fuenteAudio == null) return;
        fuenteAudio.playOnAwake = false;
        fuenteAudio.loop = false;
        fuenteAudio.ignoreListenerPause = false;
    }

    private void ActualizarAudio(float anterior, float siguiente, float objetivo)
    {
        if (fuenteAudio == null || Time.deltaTime <= 0f || AudioListener.pause) return;
        bool movimiento = anterior != siguiente;
        if (movimiento)
        {
            int direccion = isOpen ? 1 : -1;
            if (direccionAudio != direccion)
            {
                fuenteAudio.Stop();
                AudioClip clip = isOpen ? sonidoApertura : sonidoCierre;
                if (clip != null) fuenteAudio.PlayOneShot(clip, volumenMovimiento);
                direccionAudio = direccion;
            }
        }
        if (siguiente == objetivo && direccionAudio != 0)
        {
            fuenteAudio.Stop();
            direccionAudio = 0;
            if (!isOpen && sonidoCierreFinal != null)
                fuenteAudio.PlayOneShot(sonidoCierreFinal, volumenCierreFinal);
        }
    }

    private void OnDisable()
    {
        if (fuenteAudio != null) fuenteAudio.Stop();
        direccionAudio = 0;
    }
}
