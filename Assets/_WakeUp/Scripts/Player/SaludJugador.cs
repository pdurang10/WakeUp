using UnityEngine;
using UnityEngine.Events;

public class SaludJugador : MonoBehaviour
{
    [Min(1)] public int saludMaxima = 100;
    [SerializeField] private int saludActual;
    public int SaludActual => saludActual;
    public bool EstaMuerto => saludActual <= 0;
    public UnityEvent alMorir;

    private void Awake()
    {
        saludActual = Mathf.Max(1, saludMaxima);
    }

    public void RecibirDano(int cantidad)
    {
        if (EstaMuerto || cantidad <= 0) return;
        saludActual = Mathf.Max(0, saludActual - cantidad);
        Debug.Log($"Jugador: {saludActual}/{saludMaxima} de salud (daño: {cantidad})", this);
        if (EstaMuerto)
        {
            Debug.Log("El jugador ha muerto.", this);
            alMorir?.Invoke();
        }
    }
}
