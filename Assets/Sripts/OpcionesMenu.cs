using UnityEngine;
using UnityEngine.UI;

// Ponlo en el propio PanelOpciones (para que viaje con el prefab).
// Funciona igual en el menú principal y en el menú de pausa del juego.
public class OpcionesMenu : MonoBehaviour
{
    public Slider sliderVolumen;
    public Slider sliderSensibilidad;
    public Slider sliderBrillo;

    const string KEY_VOLUMEN = "Volumen";
    const string KEY_SENSIBILIDAD = "Sensibilidad";
    const string KEY_BRILLO = "Brillo";

    const float VALOR_POR_DEFECTO = 0.5f;

    void Start()
    {
        // Cargar valores guardados (0.5 si es la primera vez)
        float vol = PlayerPrefs.GetFloat(KEY_VOLUMEN, VALOR_POR_DEFECTO);
        float sens = PlayerPrefs.GetFloat(KEY_SENSIBILIDAD, VALOR_POR_DEFECTO);
        float brillo = PlayerPrefs.GetFloat(KEY_BRILLO, VALOR_POR_DEFECTO);

        sliderVolumen.SetValueWithoutNotify(vol);
        sliderSensibilidad.SetValueWithoutNotify(sens);
        sliderBrillo.SetValueWithoutNotify(brillo);

        AudioListener.volume = vol;

        // Guardar (y aplicar) cada vez que se muevan
        sliderVolumen.onValueChanged.AddListener(CambiarVolumen);
        sliderSensibilidad.onValueChanged.AddListener(CambiarSensibilidad);
        sliderBrillo.onValueChanged.AddListener(CambiarBrillo);
    }

    void CambiarVolumen(float valor)
    {
        AudioListener.volume = valor;
        PlayerPrefs.SetFloat(KEY_VOLUMEN, valor);
        PlayerPrefs.Save();
    }

    void CambiarSensibilidad(float valor)
    {
        PlayerPrefs.SetFloat(KEY_SENSIBILIDAD, valor);
        PlayerPrefs.Save();

        // Si estamos en el juego, aplicarlo ya (en el menú principal no hay jugador y solo se guarda)
        FpsController jugador = FindFirstObjectByType<FpsController>();
        if (jugador != null) jugador.CambiarSensibilidad(valor);
    }

    void CambiarBrillo(float valor)
    {
        PlayerPrefs.SetFloat(KEY_BRILLO, valor);
        PlayerPrefs.Save();

        // Si estamos en el juego, aplicarlo ya (en el menú principal no hay Brillo y solo se guarda)
        Brillo brillo = FindFirstObjectByType<Brillo>();
        if (brillo != null) brillo.CambiarBrillo(valor);
    }

    // Botón "Por defecto"
    public void RestablecerAjustes()
    {
        sliderVolumen.value = VALOR_POR_DEFECTO;
        sliderSensibilidad.value = VALOR_POR_DEFECTO;
        sliderBrillo.value = VALOR_POR_DEFECTO;
    }
}