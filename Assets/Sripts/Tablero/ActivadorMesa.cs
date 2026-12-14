using UnityEngine;

public class ActivadorMesa : MonoBehaviour
{
    public MesaPuzzle mesa;
    public GameObject aviso;      // el texto "Pulsa E para examinar" (opcional)
    bool dentro;

    void Start()
    {
        if (aviso != null) aviso.SetActive(false);
    }

    void OnTriggerEnter(Collider o)
    {
        if (!o.CompareTag("Player")) return;
        dentro = true;
        Debug.Log("ZonaMesa: jugador dentro");
        if (aviso != null) aviso.SetActive(true);
    }

    void OnTriggerExit(Collider o)
    {
        if (!o.CompareTag("Player")) return;
        dentro = false;
        Debug.Log("ZonaMesa: jugador fuera");
        if (aviso != null) aviso.SetActive(false);
    }

    void Update()
    {
        if (!dentro || !PulsadoE()) return;
        Debug.Log("ZonaMesa: pulsada la E");
        if (aviso != null) aviso.SetActive(false);
        mesa.Abrir();
    }

    public void Desactivar()      // para llamarlo al resolver el puzzle
    {
        dentro = false;
        if (aviso != null) aviso.SetActive(false);
        enabled = false;
    }

    bool PulsadoE()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        return UnityEngine.InputSystem.Keyboard.current != null
            && UnityEngine.InputSystem.Keyboard.current.eKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.E);
#endif
    }
}