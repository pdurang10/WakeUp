using UnityEngine;

public static class Interaccion
{
    // Mirando al objeto, cerca y sin paredes por medio
    public static bool Mira(Transform objeto, float distancia)
    {
        Camera cam = Camera.main;
        return cam && Physics.Raycast(cam.transform.position, cam.transform.forward, out RaycastHit golpe,
                   distancia, ~0, QueryTriggerInteraction.Ignore) && golpe.transform.IsChildOf(objeto);
    }

    public static Transform Jugador
    {
        get
        {
            var cuerpo = Camera.main.GetComponentInParent<CharacterController>();
            return cuerpo ? cuerpo.transform : Camera.main.transform.root;
        }
    }

    public static void Mover(Vector3 posicion, Quaternion rotacion)
    {
        Transform j = Jugador;
        var cuerpo = j.GetComponent<CharacterController>();
        if (cuerpo) cuerpo.enabled = false;
        j.SetPositionAndRotation(posicion, rotacion);
        Physics.SyncTransforms();
        if (cuerpo) cuerpo.enabled = true;
    }

    public static float Distancia(Vector3 punto) =>
        Camera.main ? Vector3.Distance(Camera.main.transform.position, punto) : float.MaxValue;

    public static void Sonar(AudioClip clip, float volumen = 1f)
    {
        if (clip && Camera.main) AudioSource.PlayClipAtPoint(clip, Camera.main.transform.position, volumen);
    }
}
