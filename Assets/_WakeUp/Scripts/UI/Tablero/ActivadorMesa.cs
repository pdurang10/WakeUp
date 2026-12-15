
using UnityEngine;
using UnityEngine.InputSystem;

public class ActivadorMesa : MonoBehaviour
{
    public MesaPuzzle mesa;
    public GameObject aviso;

    private bool dentro;
    private bool puzzleAbierto;

    void Start()
    {
        if (aviso != null)
            aviso.SetActive(false);
    }

    void OnTriggerEnter(Collider o)
    {
        if (!o.CompareTag("Player")) return;

        dentro = true;

        if (aviso != null && !puzzleAbierto)
            aviso.SetActive(true);
    }

    void OnTriggerExit(Collider o)
    {
        if (!o.CompareTag("Player")) return;

        dentro = false;

        if (aviso != null)
            aviso.SetActive(false);
    }

    void Update()
    {
        if (!dentro || Keyboard.current == null ||
            !Keyboard.current.eKey.wasPressedThisFrame)
            return;

        if (puzzleAbierto)
        {
            mesa.Cerrar();
            puzzleAbierto = false;

            if (aviso != null)
                aviso.SetActive(true);

            return;
        }

        mesa.Abrir();
        puzzleAbierto = true;

        if (aviso != null)
            aviso.SetActive(false);
    }

    public void Desactivar()
    {
        dentro = false;
        puzzleAbierto = false;

        if (aviso != null)
            aviso.SetActive(false);

        enabled = false;
    }
}
