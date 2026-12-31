using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Monedas, textos en pantalla y teclas. Se crea solo: no hay que ponerlo en ningún objeto.
public class Monedero : MonoBehaviour
{
    static Monedero instancia;
    public static Monedero Yo => instancia ? instancia : instancia = new GameObject("Monedero").AddComponent<Monedero>();

    public int monedas;
    string aviso, mensaje;
    int frameAviso;
    float finMensaje;

    public void Aviso(string texto) { aviso = texto; frameAviso = Time.frameCount; }
    public void Mensaje(string texto, float segundos = 4f) { mensaje = texto; finMensaje = Time.time + segundos; }

    // ¿Está el jugador cerca y mirando a este objeto?
    public static bool Mirando(Transform objeto, float distancia)
    {
        Camera cam = Camera.main;
        if (!cam) return false;
        var rayo = new Ray(cam.transform.position, cam.transform.forward);
        foreach (var r in objeto.GetComponentsInChildren<Renderer>())
            if (r.bounds.IntersectRay(rayo, out float d) && d <= distancia) return true;
        return false;
    }

    void OnGUI()
    {
        var estilo = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
        estilo.fontSize = Mathf.Max(16, Screen.height / 38);
        estilo.normal.textColor = Color.white;
        float w = Screen.width, h = Screen.height, f = estilo.fontSize;

        if (monedas > 0) GUI.Box(new Rect(w - f * 10f, f, f * 9f, f * 2f), "Monedas: " + monedas, estilo);
        if (Time.frameCount - frameAviso <= 1) Caja(aviso, h * 0.66f, estilo);
        if (Time.time < finMensaje) Caja(mensaje, h * 0.12f, estilo);
    }

    static void Caja(string texto, float y, GUIStyle estilo)
    {
        float ancho = Mathf.Min(Screen.width * 0.8f, estilo.fontSize * 30f);
        float alto = estilo.CalcHeight(new GUIContent(texto), ancho) + estilo.fontSize;
        GUI.Box(new Rect((Screen.width - ancho) / 2f, y, ancho, alto), texto, estilo);
    }

#if ENABLE_INPUT_SYSTEM
    public static bool TeclaE() => Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
    public static bool TeclaQ() => Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame;
    public static bool Numero(int i) => Keyboard.current != null && Keyboard.current[Key.Digit1 + i].wasPressedThisFrame;
#else
    public static bool TeclaE() => Input.GetKeyDown(KeyCode.E);
    public static bool TeclaQ() => Input.GetKeyDown(KeyCode.Q);
    public static bool Numero(int i) => Input.GetKeyDown(KeyCode.Alpha1 + i);
#endif
}
