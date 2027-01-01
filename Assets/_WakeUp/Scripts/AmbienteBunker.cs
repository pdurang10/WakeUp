using UnityEngine;

// Sonidos, goteras y niebla del bunker. Lo añade Tools > Detallar bunker.
public class AmbienteBunker : MonoBehaviour
{
    public float volumen = 0.7f;
    public float volumenGeneral = 0.3f;      // todo lo que suena dentro del bunker
    float volumenAntes = 1f;
    public Color colorNiebla = new Color(0.03f, 0.028f, 0.025f);
    public float densidadNiebla = 0.055f;

    static readonly Vector3[] goteras = { new Vector3(-1f, 3f, 3f), new Vector3(1.1f, 3f, 11f), new Vector3(-3.5f, 3f, 19f) };

    AudioClip gota, golpe, crujido, susurro;
    Transform[] gotas;
    float[] velocidad, espera;
    float proximoRuido;
    AudioSource zumbido;

    bool dentro, nieblaAntes;
    Color colorAntes;
    float densidadAntes;
    FogMode modoAntes;

    void Start()
    {
        gota = Clip("gota", 0.25f, (t, r) => Mathf.Sin(6.283f * (900f * t + 1800f * t * t)) * Mathf.Exp(-t * 28f) * 0.6f);
        golpe = Clip("golpe", 1.2f, (t, r) => (Mathf.Sin(6.283f * 55f * t) + r * 0.25f) * Mathf.Exp(-t * 6f) * 0.8f);
        crujido = Clip("crujido", 1.6f, (t, r) => Mathf.Sin(6.283f * 180f * t + 6f * Mathf.Sin(6.283f * 7f * t))
                                                 * Mathf.Sin(3.1416f * t / 1.6f) * (0.6f + 0.4f * r) * 0.25f);
        float suave = 0f;
        susurro = Clip("susurro", 2.5f, (t, r) =>
        {
            suave = Mathf.Lerp(suave, r, 0.35f);
            return suave * Mathf.Sin(3.1416f * t / 2.5f) * Mathf.Abs(Mathf.Sin(6.283f * 2.3f * t)) * 0.5f;
        });

        var z = new GameObject("Zumbido").AddComponent<AudioSource>();
        z.transform.SetParent(transform, false);
        z.clip = Clip("zumbido", 1f, (t, r) => Mathf.Sin(6.283f * 50f * t) * 0.12f + Mathf.Sin(6.283f * 100f * t) * 0.05f + r * 0.008f);
        z.loop = true;
        z.volume = volumen * 0.5f;
        zumbido = z;

        gotas = new Transform[goteras.Length];
        velocidad = new float[goteras.Length];
        espera = new float[goteras.Length];
        for (int i = 0; i < goteras.Length; i++)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(transform, false);
            g.transform.localScale = new Vector3(0.025f, 0.06f, 0.025f);
            g.transform.localPosition = goteras[i];
            gotas[i] = g.transform;
            espera[i] = Random.Range(0.5f, 3f);
        }
    }

    static AudioClip Clip(string nombre, float segundos, System.Func<float, float, float> onda)
    {
        const int f = 22050;
        var datos = new float[(int)(f * segundos)];
        for (int i = 0; i < datos.Length; i++) datos[i] = onda((float)i / f, Random.Range(-1f, 1f));
        var clip = AudioClip.Create(nombre, datos.Length, 1, f, false);
        clip.SetData(datos, 0);
        return clip;
    }

    void Update()
    {
        if (!Camera.main) return;
        Vector3 p = transform.InverseTransformPoint(Camera.main.transform.position);
        bool ahora = Mathf.Abs(p.x) < 6f && p.y > -1f && p.y < 7f && p.z > -7f && p.z < 31f;
        if (ahora != dentro) Cambiar(ahora);
        if (!dentro) return;

        for (int i = 0; i < gotas.Length; i++)
        {
            if (espera[i] > 0f) { espera[i] -= Time.deltaTime; continue; }
            velocidad[i] += 9.8f * Time.deltaTime;
            gotas[i].localPosition += Vector3.down * velocidad[i] * Time.deltaTime;
            if (gotas[i].localPosition.y > 0.02f) continue;
            AudioSource.PlayClipAtPoint(gota, transform.TransformPoint(new Vector3(goteras[i].x, 0f, goteras[i].z)), volumen);
            gotas[i].localPosition = goteras[i];
            velocidad[i] = 0f;
            espera[i] = Random.Range(1f, 4f);
        }

        if (Time.time < proximoRuido) return;
        proximoRuido = Time.time + Random.Range(7f, 18f);
        var ruidos = new[] { golpe, crujido, susurro };
        Vector2 lado = Random.insideUnitCircle.normalized * 4f;    // suena alrededor del jugador
        AudioSource.PlayClipAtPoint(ruidos[Random.Range(0, ruidos.Length)],
            Camera.main.transform.position + new Vector3(lado.x, 0f, lado.y), volumen);
    }

    void Cambiar(bool entrar)
    {
        dentro = entrar;
        if (entrar)
        {
            nieblaAntes = RenderSettings.fog;
            colorAntes = RenderSettings.fogColor;
            densidadAntes = RenderSettings.fogDensity;
            modoAntes = RenderSettings.fogMode;
            RenderSettings.fog = true;
            RenderSettings.fogColor = colorNiebla;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = densidadNiebla;
            proximoRuido = Time.time + 5f;
            volumenAntes = AudioListener.volume;
            AudioListener.volume = volumenAntes * volumenGeneral;
            zumbido.Play();
        }
        else
        {
            RenderSettings.fog = nieblaAntes;
            RenderSettings.fogColor = colorAntes;
            RenderSettings.fogDensity = densidadAntes;
            RenderSettings.fogMode = modoAntes;
            zumbido.Stop();
            AudioListener.volume = volumenAntes;
        }
    }
}