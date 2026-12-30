using UnityEngine;

// Añade este script a la sala: enciende los neones y crea las luces al dar a Play.
public class AmbienteArcade : MonoBehaviour
{
    public float brilloNeon = 2.5f;
    public float intensidadLuz = 4f;

    void Start()
    {
        var renderers = GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;

        Bounds sala = renderers[0].bounds;
        foreach (var r in renderers)
        {
            sala.Encapsulate(r.bounds);
            foreach (var m in r.materials)
            {
                string n = m.name;
                if (!n.StartsWith("Neon") && !n.StartsWith("Screen_Green") && !n.StartsWith("Light")) continue;
                Color color = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color;
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", color * brilloNeon);
            }
        }

        // Cuatro luces de colores cerca del techo
        for (int i = 0; i < 4; i++)
        {
            var luz = new GameObject("LuzArcade").AddComponent<Light>();
            luz.transform.SetParent(transform, true);
            luz.transform.position = sala.center + new Vector3(
                sala.extents.x * (i % 2 == 0 ? -0.5f : 0.5f), sala.extents.y * 0.5f,
                sala.extents.z * (i < 2 ? -0.5f : 0.5f));
            luz.color = (i == 0 || i == 3) ? new Color(1f, 0.25f, 0.8f) : new Color(0.2f, 0.8f, 1f);
            luz.range = Mathf.Max(sala.extents.x, sala.extents.z) * 1.4f;
            luz.intensity = intensidadLuz;
        }
    }
}
