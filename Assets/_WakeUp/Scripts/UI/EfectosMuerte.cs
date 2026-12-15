using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class EfectosMuerte : MonoBehaviour
{
    [Header("Fundido a negro")]
    public Image fondoNegro;
    [Min(0f)] public float duracionFundido = 2f;

    [Header("Pantalla de muerte")]
    public GameObject panelMuerte;
    public Button botonCargarUltimaPartida;

    private bool iniciado;

    private void Awake()
    {
        if (fondoNegro != null)
        {
            fondoNegro.color = new Color(0f, 0f, 0f, 0f);
            fondoNegro.raycastTarget = false;
        }
        if (panelMuerte != null)
            panelMuerte.SetActive(false);
    }

    public void IniciarMuerte()
    {
        if (iniciado || fondoNegro == null) return;
        iniciado = true;
        StartCoroutine(Fundido());
    }

    private IEnumerator Fundido()
    {
        float tiempo = 0f;
        fondoNegro.raycastTarget = true;
        while (tiempo < duracionFundido)
        {
            tiempo += Time.unscaledDeltaTime;
            fondoNegro.color = new Color(0f, 0f, 0f,
                Mathf.Clamp01(tiempo / duracionFundido));
            yield return null;
        }
        fondoNegro.color = Color.black;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (botonCargarUltimaPartida != null)
            botonCargarUltimaPartida.interactable =
                PlayerPrefs.GetInt(MenuPausa.ClaveGuardada, 0) == 1;

        if (panelMuerte != null)
            panelMuerte.SetActive(true);
    }
}
