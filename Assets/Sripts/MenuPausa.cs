
using UnityEngine;
using UnityEngine.InputSystem;

public class MenuPausa : MonoBehaviour
{
    public GameObject panelPausa;
    public GameObject panelInventario;

    public FpsController controladorJugador;

    private bool juegoPausado = false;
    private bool inventarioAbierto = false;

    void Start()
    {
        panelPausa.SetActive(false);
        panelInventario.SetActive(false);

        Time.timeScale = 1f;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        if (Keyboard.current == null)
            return;

        // Tecla ESC
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (juegoPausado)
            {
                Continuar();
            }
            else if (inventarioAbierto)
            {
                CerrarInventario();
            }
            else
            {
                Pausar();
            }
        }

        // Tecla I
        if (Keyboard.current.iKey.wasPressedThisFrame)
        {
            if (!juegoPausado && !inventarioAbierto)
            {
                AbrirInventario();
            }
            else if (inventarioAbierto)
            {
                CerrarInventario();
            }
        }
    }

    public void Pausar()
    {
        panelPausa.SetActive(true);

        juegoPausado = true;
        Time.timeScale = 0f;

        MostrarCursor(true);
    }

    public void Continuar()
    {
        panelPausa.SetActive(false);

        juegoPausado = false;
        Time.timeScale = 1f;

        MostrarCursor(false);
    }

    public void AbrirInventario()
    {
        panelInventario.SetActive(true);

        inventarioAbierto = true;
        Time.timeScale = 0f;

        MostrarCursor(true);
    }

    public void CerrarInventario()
    {
        panelInventario.SetActive(false);

        inventarioAbierto = false;
        Time.timeScale = 1f;

        MostrarCursor(false);
    }

    void MostrarCursor(bool mostrar)
    {
        Cursor.visible = mostrar;

        if (mostrar)
        {
            Cursor.lockState = CursorLockMode.None;
        }
        else
        {
            Cursor.lockState = CursorLockMode.Locked;
        }

        if (controladorJugador != null)
        {
            controladorJugador.enabled = !mostrar;
        }
    }
}
