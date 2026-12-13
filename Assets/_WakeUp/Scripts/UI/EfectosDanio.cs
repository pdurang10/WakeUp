using UnityEngine;
using UnityEngine.UI;

public class EfectosDanio : MonoBehaviour
{
    public SaludJugador saludJugador;
    public Image vinetaDanio;

    [Header("Intensidad de la vineta")]
    [Range(0f, 1f)] public float opacidadModerada = 0.2f;
    [Range(0f, 1f)] public float opacidadCriticaMin = 0.3f;
    [Range(0f, 1f)] public float opacidadCriticaMax = 0.5f;
    [Min(0f)] public float frecuenciaPulso = 1.2f;

    [Header("Destello al recibir dano")]
    [Range(0f, 1f)] public float opacidadGolpe = 0.75f;
    [Min(0.01f)] public float duracionGolpe = 0.5f;

    private int saludAnterior;
    private float tiempoGolpe;
    private float fase;

    private void Start()
    {
        if (saludJugador == null || vinetaDanio == null)
        {
            Debug.LogWarning("EfectosDanio: asigna Salud Jugador y Vineta Danio.", this);
            if (vinetaDanio != null) AplicarOpacidad(0f);
            enabled = false;
            return;
        }
        saludAnterior = saludJugador.SaludActual;
        ActualizarVineta(0f);
    }

    private void LateUpdate()
    {
        int salud = saludJugador.SaludActual;
        if (salud < saludAnterior) tiempoGolpe = Mathf.Max(0.01f, duracionGolpe);
        else if (salud > saludAnterior) tiempoGolpe = 0f;
        saludAnterior = salud;
        ActualizarVineta(Time.deltaTime);
        tiempoGolpe = Mathf.Max(0f, tiempoGolpe - Time.deltaTime);
    }

    private void ActualizarVineta(float delta)
    {
        float proporcion = (float)saludJugador.SaludActual / Mathf.Max(1, saludJugador.saludMaxima);
        float baseAlpha = 0f;
        if (proporcion <= 0.3f)
        {
            fase += delta * frecuenciaPulso * 2f * Mathf.PI;
            baseAlpha = Mathf.Lerp(opacidadCriticaMin, opacidadCriticaMax, (Mathf.Sin(fase) + 1f) * 0.5f);
        }
        else if (proporcion <= 0.7f) baseAlpha = opacidadModerada;

        float destello = Mathf.Lerp(baseAlpha, Mathf.Max(baseAlpha, opacidadGolpe),
            Mathf.Clamp01(tiempoGolpe / Mathf.Max(0.01f, duracionGolpe)));
        AplicarOpacidad(destello);
    }

    private void AplicarOpacidad(float alpha)
    {
        Color color = vinetaDanio.color;
        color.a = Mathf.Clamp01(alpha);
        vinetaDanio.color = color;
    }
}
