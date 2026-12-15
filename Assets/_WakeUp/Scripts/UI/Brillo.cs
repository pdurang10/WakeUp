using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Ponlo en el Global Volume de la escena del juego.
// Lee el brillo guardado en Opciones y lo aplica (igual que FpsController con la sensibilidad).
[RequireComponent(typeof(Volume))]
public class Brillo : MonoBehaviour
{
    public float exposicionMin = -1.5f; // slider a 0 (más oscuro)
    public float exposicionMax = 1.5f;  // slider a 1 (más claro)

    private ColorAdjustments colorAdjustments;

    private void Start()
    {
        Volume volume = GetComponent<Volume>();

        // Si el perfil no tiene Color Adjustments, se añade automáticamente
        if (!volume.profile.TryGet(out colorAdjustments))
            colorAdjustments = volume.profile.Add<ColorAdjustments>(true);

        colorAdjustments.postExposure.overrideState = true;

        float valorSlider = PlayerPrefs.GetFloat("Brillo", 0.5f);
        CambiarBrillo(valorSlider);
    }

    // Para cambiarlo en mitad de la partida (por ejemplo, desde el menú de pausa)
    public void CambiarBrillo(float valor)
    {
        colorAdjustments.postExposure.value =
            Mathf.Lerp(exposicionMin, exposicionMax, valor);
        PlayerPrefs.SetFloat("Brillo", valor);
    }
}