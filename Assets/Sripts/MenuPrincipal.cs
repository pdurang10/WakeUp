using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MenuPrincipal : MonoBehaviour
{
    public GameObject panelOpciones;

    public string escenaJuego = "Juego";

    [Tooltip("Botón de continuar: se desactiva (y se ve en gris) si no hay partida guardada.")]
    public Button botonContinuar;

    void Start()
    {
        if (botonContinuar != null)
        {
            botonContinuar.interactable = PlayerPrefs.GetInt(MenuPausa.ClaveGuardada, 0) == 1;
        }
    }

    public void NuevaPartida()
    {
        MenuPausa.BorrarGuardado();
        SceneManager.LoadScene(escenaJuego);
    }

    public void ContinuarPartida()
    {
        if (PlayerPrefs.GetInt(MenuPausa.ClaveGuardada, 0) == 1)
        {
            // La escena del juego lee esta marca al empezar y coloca al jugador donde guardó.
            PlayerPrefs.SetInt(MenuPausa.ClaveCargar, 1);
            SceneManager.LoadScene(escenaJuego);
        }
        else
        {
            Debug.Log("No hay ninguna partida guardada.");
        }
    }

    public void AbrirOpciones()
    {
        panelOpciones.SetActive(true);
    }

    public void CerrarOpciones()
    {
        panelOpciones.SetActive(false);
    }

    public void Salir()
    {
        Application.Quit();
    }
}