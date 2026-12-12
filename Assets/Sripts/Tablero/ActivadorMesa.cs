using UnityEngine;

public class ActivadorMesa : MonoBehaviour
{
    public MesaPuzzle mesa;
    bool dentro;

    void OnTriggerEnter(Collider o) { if (o.CompareTag("Player")) dentro = true; }
    void OnTriggerExit(Collider o)  { if (o.CompareTag("Player")) dentro = false; }

    void Update()
    {
        if (dentro && PulsadoE()) mesa.Abrir();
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
