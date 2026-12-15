using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class MesaPuzzle : MonoBehaviour
{
    public Transform puntoCamara;
    public GraphicRaycaster raycaster;
    public GameObject jugador;
    public MonoBehaviour[] bloquear;
    public float duracion = 0.8f;

    Camera cam;
    Vector3 posOriginal;
    Quaternion rotOriginal;
    bool abierto, moviendo, resuelto;

    void Start()
    {
        cam = Camera.main;
        raycaster.enabled = false;

        if ((bloquear == null || bloquear.Length == 0) && jugador != null)
            bloquear = jugador.GetComponents<MonoBehaviour>();
    }

    public void Abrir()
    {
        if (abierto || moviendo || resuelto) return;
        posOriginal = cam.transform.position;
        rotOriginal = cam.transform.rotation;
        foreach (var b in bloquear) b.enabled = false;
        StartCoroutine(Mover(puntoCamara.position, puntoCamara.rotation, true));
    }

    public void Cerrar()
    {
        if (!abierto || moviendo) return;
        raycaster.enabled = false;
        StartCoroutine(Mover(posOriginal, rotOriginal, false));
    }

    public void MarcarResuelto() { resuelto = true; }

    void Update()
    {
        if (abierto && PulsadoEscape()) Cerrar();
    }

    public bool PulsadoEscape()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        return UnityEngine.InputSystem.Keyboard.current != null
            && UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    IEnumerator Mover(Vector3 pos, Quaternion rot, bool abriendo)
    {
        moviendo = true;
        Vector3 p0 = cam.transform.position;
        Quaternion r0 = cam.transform.rotation;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / duracion;
            float k = Mathf.SmoothStep(0f, 1f, t);
            cam.transform.SetPositionAndRotation(
                Vector3.Lerp(p0, pos, k), Quaternion.Slerp(r0, rot, k));
            yield return null;
        }
        moviendo = false;
        abierto = abriendo;

        if (abriendo)
        {
            raycaster.enabled = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            foreach (var b in bloquear) b.enabled = true;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }
}