using UnityEngine;

[RequireComponent(typeof(Collider))]
public class MazeFogZone : MonoBehaviour
{
    public Color fogColor = new Color(0.08f, 0.1f, 0.14f);
    public float fogDensity = 0.04f;
    public float fadeTime = 1.5f;

    float target;      // densidad objetivo
    float current;

    void Reset() { GetComponent<Collider>().isTrigger = true; }

    void Start()
    {
        RenderSettings.fog = false;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = fogColor;
        RenderSettings.fogDensity = 0f;
    }

    void OnTriggerEnter(Collider other) { if (other.CompareTag("Player")) target = fogDensity; }
    void OnTriggerExit(Collider other)  { if (other.CompareTag("Player")) target = 0f; }

    void Update()
    {
        if (Mathf.Approximately(current, target)) return;
        current = Mathf.MoveTowards(current, target, fogDensity / Mathf.Max(0.1f, fadeTime) * Time.deltaTime);
        RenderSettings.fog = current > 0.0001f;
        RenderSettings.fogDensity = current;
        RenderSettings.fogColor = fogColor;
    }
}