using System.Collections.Generic;
using UnityEngine;

// Ponlo en el objeto raíz del cartel. NO va en la carpeta Editor.
public class CartelNeon : MonoBehaviour
{
    public enum Modo { Fijo, Parpadeo, Pulso, CambioDeColor, Arcoiris }

    [Header("Aspecto")]
    public Modo modo = Modo.Parpadeo;
    public Color[] colores = { new Color(0f, 0.35f, 1f), new Color(1f, 0.1f, 0.6f) };
    [Range(0f, 10f)] public float brillo = 3f;
    public float velocidad = 1f;

    [Header("Iluminación")]
    public bool crearLuz = true;
    public float intensidadLuz = 3f;
    public float alcanceLuz = 4f;
    public float separacionLuz = 0.3f;
    public bool invertirLado = false;  // márcalo si la bola amarilla sale detrás de la pared

    readonly List<Material> materiales = new List<Material>();
    Light luz;
    float nivel = 1f, proximoCambio;

    void Start()
    {
        Renderer[] piezas = GetComponentsInChildren<Renderer>();
        if (piezas.Length == 0 || colores.Length == 0)
        {
            Debug.LogError("El cartel no tiene mallas o no hay colores.", this);
            enabled = false;
            return;
        }

        foreach (var r in piezas)
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach (var m in r.materials) // copias: no cambia tus materiales originales
            {
                m.EnableKeyword("_EMISSION");
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.black);
                else if (m.HasProperty("_Color")) m.SetColor("_Color", Color.black);
                materiales.Add(m);
            }
        }

        if (!crearLuz) return;

        luz = new GameObject("LuzNeon").AddComponent<Light>();
        luz.type = LightType.Point;
        luz.shadows = LightShadows.Soft; // así no atraviesa la pared
        luz.transform.position = PosicionLuz();
        luz.transform.SetParent(transform, true);
    }

    // Delante de la cara plana del cartel (su eje horizontal más fino)
    Vector3 PosicionLuz()
    {
        Renderer[] piezas = GetComponentsInChildren<Renderer>();
        if (piezas.Length == 0) return transform.position;
        Bounds b = piezas[0].bounds;
        foreach (var r in piezas) b.Encapsulate(r.bounds);
        Vector3 frente = b.size.x < b.size.z ? Vector3.right : Vector3.forward;
        return b.center + frente * (invertirLado ? -separacionLuz : separacionLuz);
    }

    // Vista previa en la ventana Scene, sin necesidad de Play
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawSphere(PosicionLuz(), 0.08f);
    }

    void Update()
    {
        float t = Time.time * velocidad;
        nivel = 1f;

        if (modo == Modo.Pulso)
            nivel = Mathf.Lerp(0.35f, 1f, (Mathf.Sin(t * 3f) + 1f) / 2f);

        if (modo == Modo.Parpadeo && Time.time >= proximoCambio)
        {
            bool fallo = Random.value < 0.2f;
            proximoCambio = Time.time + (fallo ? Random.Range(0.03f, 0.15f)
                                               : Random.Range(0.1f, 1.5f)) / Mathf.Max(0.1f, velocidad);
            parpadeo = fallo ? Random.Range(0f, 0.25f) : 1f;
        }
        if (modo == Modo.Parpadeo) nivel = parpadeo;

        Color principal = Color.black;
        for (int i = 0; i < materiales.Count; i++)
        {
            // cada material usa un color distinto de la lista
            Color c = colores[i % colores.Length];
            if (modo == Modo.CambioDeColor)
            {
                int paso = Mathf.FloorToInt(t);
                c = Color.Lerp(colores[(paso + i) % colores.Length],
                               colores[(paso + i + 1) % colores.Length],
                               Mathf.SmoothStep(0f, 1f, t - paso));
            }
            else if (modo == Modo.Arcoiris)
                c = Color.HSVToRGB(Mathf.Repeat(t * 0.1f + i * 0.33f, 1f), 1f, 1f);

            materiales[i].SetColor("_EmissionColor", c * brillo * nivel);
            if (i == 0) principal = c;
        }

        if (luz)
        {
            luz.transform.position = PosicionLuz();
            luz.color = principal;
            luz.intensity = intensidadLuz * nivel;
            luz.range = alcanceLuz;
        }
    }

    float parpadeo = 1f;

    void OnDestroy()
    {
        foreach (var m in materiales) Destroy(m);
    }
}