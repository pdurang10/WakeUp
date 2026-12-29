using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Efecto de entrar y salir del ordenador (parte de OrdenadorSeguridad)
public partial class OrdenadorSeguridad
{
    CanvasGroup vista;
    Text arranque;
    bool enTransicion, saliendo;
    Coroutine transicion;
    Transform camara;
    Vector3 camPos;
    Quaternion camRot;

    // Fondo negro a pantalla completa que tapa el juego
    void CrearVista(Transform canvas)
    {
        var negro = UIFactory.Panel(canvas, Vector2.zero, Vector2.zero, Color.black);
        var rt = (RectTransform)negro.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        vista = negro.AddComponent<CanvasGroup>();
        escritorio.transform.SetParent(negro.transform, false);
        arranque = UIFactory.Texto(negro.transform, "", Vector2.zero, new Vector2(700, 200), 26);
        arranque.color = new Color(0.4f, 1f, 0.5f);
        negro.SetActive(false);
    }

    IEnumerator Entrar()
    {
        enTransicion = true;
        vista.gameObject.SetActive(true);
        vista.alpha = 0;
        vista.interactable = false;
        escritorio.SetActive(false);
        arranque.text = "";

        // 1. La cámara se acerca a la pantalla mientras todo se oscurece
        camara = Camera.main != null ? Camera.main.transform : null;
        Vector3 destino = Vector3.zero;
        Quaternion giro = Quaternion.identity;
        if (camara)
        {
            camPos = camara.localPosition;
            camRot = camara.localRotation;
            var r = GetComponentInChildren<Renderer>();
            Vector3 centro = r ? r.bounds.center : transform.position;
            Vector3 fuera = (camara.position - centro).normalized;
            destino = centro + fuera * 0.3f;
            giro = Quaternion.LookRotation(-fuera);
        }
        Vector3 origen = camara ? camara.position : Vector3.zero;
        Quaternion rotOrigen = camara ? camara.rotation : Quaternion.identity;

        yield return Animar(0.8f, k =>
        {
            if (camara)
            {
                camara.position = Vector3.Lerp(origen, destino, k);
                camara.rotation = Quaternion.Slerp(rotOrigen, giro, k);
            }
            vista.alpha = Mathf.Clamp01((k - 0.5f) * 2f);
        });

        // 2. Arranque del sistema
        foreach (var linea in new[] { "SEGURIDAD OS v2.1", "Cargando archivos...", "Bienvenido, guardia." })
        {
            arranque.text += linea + "\n";
            yield return new WaitForSecondsRealtime(0.3f);
        }
        arranque.text = "";

        // 3. La pantalla se enciende como un monitor antiguo
        escritorio.SetActive(true);
        var t = escritorio.transform;
        yield return Animar(0.2f, k => t.localScale = new Vector3(k, 0.01f, 1));
        yield return Animar(0.25f, k => t.localScale = new Vector3(1, Mathf.Lerp(0.01f, 1, k), 1));

        vista.interactable = true;
        enTransicion = false;
    }

    IEnumerator Salir()
    {
        enTransicion = saliendo = true;
        vista.interactable = false;
        var t = escritorio.transform;
        yield return Animar(0.2f, k => t.localScale = new Vector3(1, Mathf.Lerp(1, 0.01f, k), 1));
        yield return Animar(0.15f, k => t.localScale = new Vector3(1 - k, 0.01f, 1));
        escritorio.SetActive(false);

        Vector3 desde = camara ? camara.localPosition : Vector3.zero;
        Quaternion rotDesde = camara ? camara.localRotation : Quaternion.identity;
        yield return Animar(0.5f, k =>
        {
            if (camara)
            {
                camara.localPosition = Vector3.Lerp(desde, camPos, k);
                camara.localRotation = Quaternion.Slerp(rotDesde, camRot, k);
            }
            vista.alpha = 1 - k;
        });

        FinalizarSalida();
    }

    // El monstruo se acerca: destello rojo y fuera
    IEnumerator SalidaUrgente()
    {
        enTransicion = saliendo = true;
        vista.interactable = false;
        AudioListener.pause = audioPausadoAntes;   // vuelves a oírlo al instante

        var fondo = vista.GetComponent<Image>();
        fondo.color = new Color(0.45f, 0f, 0f);
        vista.alpha = 1;
        escritorio.SetActive(false);
        arranque.color = Color.white;
        arranque.text = "¡ALGO SE ACERCA!";
        yield return new WaitForSecondsRealtime(0.5f);

        if (camara)
        {
            camara.localPosition = camPos;
            camara.localRotation = camRot;
        }
        yield return Animar(0.25f, k => vista.alpha = 1 - k);

        fondo.color = Color.black;
        arranque.color = new Color(0.4f, 1f, 0.5f);
        arranque.text = "";
        FinalizarSalida();
    }

    void FinalizarSalida()
    {
        vista.gameObject.SetActive(false);
        abierto = enTransicion = saliendo = false;
        AudioListener.pause = audioPausadoAntes;
        Cursor.lockState = cursorAntes;
        Cursor.visible = cursorVisibleAntes;
        foreach (var s in desactivarAlUsar) if (s) s.enabled = true;
    }

    static IEnumerator Animar(float duracion, System.Action<float> paso)
    {
        for (float t = 0; t < 1f; )
        {
            t = Mathf.Min(1f, t + Time.unscaledDeltaTime / duracion);
            paso(Mathf.SmoothStep(0, 1, t));
            yield return null;
        }
    }
}