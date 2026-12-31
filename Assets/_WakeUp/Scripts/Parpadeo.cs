using UnityEngine;

public class Parpadeo : MonoBehaviour
{
    public Light luz;
    public Renderer bombilla;
    public float probabilidad = 0.1f;
    [HideInInspector] public bool apagada;

    float baseIntensidad, proximo, nivel = 1f;

    void Start() => baseIntensidad = luz.intensity;

    void Update()
    {
        if (Time.time >= proximo)
        {
            bool fallo = Random.value < probabilidad;
            nivel = fallo ? Random.Range(0f, 0.3f) : Random.Range(0.85f, 1f);
            proximo = Time.time + (fallo ? Random.Range(0.04f, 0.15f) : Random.Range(0.1f, 0.6f));
        }
        float n = apagada ? 0f : nivel;
        luz.intensity = baseIntensidad * n;
        if (bombilla) bombilla.material.SetColor("_EmissionColor", new Color(1f, 0.75f, 0.45f) * (3f * n));
    }
}
