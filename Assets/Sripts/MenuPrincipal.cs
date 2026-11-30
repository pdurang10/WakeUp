using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuPrincipal : MonoBehaviour
{
    public GameObject panelOpciones;

    public string escenaJuego = "Juego";

    public void NuevaPartida()
    {
        PlayerPrefs.DeleteKey("PartidaGuardada");
        SceneManager.LoadScene(escenaJuego);
    }

    public void ContinuarPartida()
    {
        if (PlayerPrefs.GetInt("PartidaGuardada", 0) == 1)
        {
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