using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class SonidosMonstruo : MonoBehaviour
{
    [Header("Sonidos de pisadas")]
    public AudioClip[] pisadas;
    [Range(0f, 1f)] public float volumenCaminar = 0.65f;
    [Range(0f, 1f)] public float volumenCorrer = 1f;
    public float tonoMinimo = 0.85f;
    public float tonoMaximo = 1.05f;

    [Header("Referencias")]
    public AudioSource fuentePisadas;
    public AudioSource fuenteRespiracion;
    public Deambular deambular;

    [Header("Respiracion dinamica")]
    [Range(0f, 1f)] public float volumenQuieto = 0.35f;
    public float tonoQuieto = 0.85f;
    [Range(0f, 1f)] public float volumenRespirarCaminar = 0.40f;
    public float tonoRespirarCaminar = 0.95f;
    [Range(0f, 1f)] public float volumenAlerta = 0.55f;
    public float tonoAlerta = 1.05f;
    [Range(0f, 1f)] public float volumenPersecucion = 0.80f;
    public float tonoPersecucion = 1.25f;
    [Min(0.1f)] public float suavizadoRespiracion = 3f;

    [Header("Grunidos de alerta")]
    public AudioSource fuenteGrunidos;
    public AudioClip[] grunidosAlerta;
    [Range(0f, 1f)] public float volumenGrunidoAlerta = 0.8f;
    [Range(0.1f, 2f)] public float tonoGrunidoAlerta = 1f;

    [Header("Grunidos de persecucion")]
    public AudioClip[] grunidosPersecucion;
    [Range(0f, 1f)] public float volumenGrunidoPersecucion = 1f;
    [Range(0.1f, 2f)] public float tonoGrunidoPersecucion = 0.7f;
    [Min(0.1f)] public float intervaloMinimo = 4f;
    [Min(0.1f)] public float intervaloMaximo = 8f;

    [Header("Grunidos de ataque normal")]
    public AudioClip[] grunidosAtaqueNormal;
    [Range(0f, 1f)] public float volumenAtaqueNormal = 0.85f;
    [Range(0.1f, 2f)] public float tonoAtaqueNormal = 1f;

    [Header("Grunidos de ataque critico")]
    public AudioClip[] grunidosAtaqueCritico;
    [Range(0f, 1f)] public float volumenAtaqueCritico = 1f;
    [Range(0.1f, 2f)] public float tonoAtaqueCritico = 0.9f;

    [Header("Sonidos de impacto")]
    public AudioSource fuenteImpactos;
    public AudioClip[] impactosNormales;
    public AudioClip[] impactosCriticos;
    [Range(0f, 1f)] public float volumenImpactoNormal = 0.85f;
    [Range(0f, 1f)] public float volumenImpactoCritico = 1f;
    private int ultimoImpactoNormal = -1;
    private int ultimoImpactoCritico = -1;

    private int ultimoAtaqueNormal = -1;
    private int ultimoAtaqueCritico = -1;
    private int ultimoGrunido = -1;
    private int ultimoGrunidoPersecucion = -1;
    private bool sospechaAnterior;
    private bool persecucionAnterior;
    private bool ataqueAnterior;
    private float siguienteRugido;
    private int ultimaPisada = -1;

    private void Awake()
    {
        if (deambular == null) deambular = GetComponentInParent<Deambular>();
        if (fuentePisadas == null)
        {
            foreach (AudioSource fuente in GetComponents<AudioSource>())
            {
                if (fuente != fuenteRespiracion && fuente != fuenteGrunidos && fuente != fuenteImpactos && !fuente.loop)
                {
                    fuentePisadas = fuente;
                    break;
                }
            }
        }
        if (fuentePisadas == fuenteRespiracion) fuentePisadas = null;
    }

    private void LateUpdate()
    {
        if (deambular == null) return;
        if (deambular.EstaCalibrando || AudioListener.pause || Time.timeScale == 0f) return;
        bool sospechaActual = deambular.EstaSospechando;
        bool ataqueActual = deambular.EstaAtacando;
        bool persecucionActual = deambular.EstaPersiguiendo && !ataqueActual;
        if (persecucionActual)
        {
            if (!persecucionAnterior && !ataqueAnterior)
            {
                ReproducirGrunido(grunidosPersecucion, volumenGrunidoPersecucion, tonoGrunidoPersecucion, ref ultimoGrunidoPersecucion, true);
                ProgramarRugido();
            }
            else if (!persecucionAnterior)
            {
                ProgramarRugido();
            }
            else if (Time.time >= siguienteRugido && FuenteGrunidosValida() && !fuenteGrunidos.isPlaying)
            {
                ReproducirGrunido(grunidosPersecucion, volumenGrunidoPersecucion, tonoGrunidoPersecucion, ref ultimoGrunidoPersecucion, false);
                ProgramarRugido();
            }
        }
        else if (!ataqueActual && sospechaActual && !sospechaAnterior)
        {
            ReproducirGrunidoAlerta();
        }
        sospechaAnterior = sospechaActual;
        persecucionAnterior = persecucionActual;
        ataqueAnterior = ataqueActual;
        if (fuenteRespiracion == null) return;
        float volumen = volumenQuieto;
        float tono = tonoQuieto;
        if (deambular.EstaAtacando || deambular.EstaPersiguiendo)
        {
            volumen = volumenPersecucion;
            tono = tonoPersecucion;
        }
        else if (deambular.EstaEnAlerta)
        {
            volumen = volumenAlerta;
            tono = tonoAlerta;
        }
        else if (deambular.EstaCaminando)
        {
            volumen = volumenRespirarCaminar;
            tono = tonoRespirarCaminar;
        }
        float t = 1f - Mathf.Exp(-suavizadoRespiracion * Time.deltaTime);
        fuenteRespiracion.volume = Mathf.Lerp(fuenteRespiracion.volume, volumen, t);
        fuenteRespiracion.pitch = Mathf.Lerp(fuenteRespiracion.pitch, tono, t);
    }

    private void ProgramarRugido()
    {
        float minimo = Mathf.Max(0.1f, intervaloMinimo);
        siguienteRugido = Time.time + Random.Range(minimo, Mathf.Max(minimo, intervaloMaximo));
    }

    private bool FuenteGrunidosValida()
    {
        return fuenteGrunidos != null && fuenteGrunidos != fuentePisadas && fuenteGrunidos != fuenteRespiracion;
    }

    private void ReproducirGrunidoAlerta()
    {
        ReproducirGrunido(grunidosAlerta, volumenGrunidoAlerta, tonoGrunidoAlerta, ref ultimoGrunido, false);
    }

    private void ReproducirGrunido(AudioClip[] clips, float volumen, float tono, ref int ultimo, bool interrumpir)
    {
        if (!FuenteGrunidosValida() || clips == null) return;
        if (!interrumpir && fuenteGrunidos.isPlaying) return;
        int elegido = -1;
        int candidatos = 0;
        for (int i = 0; i < clips.Length; i++)
        {
            if (clips[i] == null || i == ultimo) continue;
            if (Random.Range(0, ++candidatos) == 0) elegido = i;
        }
        if (elegido < 0 && ultimo >= 0 && ultimo < clips.Length && clips[ultimo] != null) elegido = ultimo;
        if (elegido < 0) return;
        ultimo = elegido;
        if (interrumpir) fuenteGrunidos.Stop();
        fuenteGrunidos.pitch = Mathf.Clamp(tono, 0.1f, 2f);
        fuenteGrunidos.PlayOneShot(clips[elegido], volumen);
    }

    public void GrunidoAtaqueNormal()
    {
        if (!PuedeSonarAtaque()) return;
        ReproducirGrunido(grunidosAtaqueNormal, volumenAtaqueNormal, tonoAtaqueNormal, ref ultimoAtaqueNormal, true);
    }

    public void GrunidoAtaqueCritico()
    {
        if (!PuedeSonarAtaque()) return;
        ReproducirGrunido(grunidosAtaqueCritico, volumenAtaqueCritico, tonoAtaqueCritico, ref ultimoAtaqueCritico, true);
    }

    private bool PuedeSonarAtaque()
    {
        return !AudioListener.pause && Time.timeScale > 0f &&
            deambular != null && !deambular.EstaCalibrando && deambular.EstaAtacando;
    }

    public void ReproducirImpacto(bool critico)
    {
        if (!PuedeSonarAtaque() || fuenteImpactos == null ||
            fuenteImpactos == fuentePisadas || fuenteImpactos == fuenteRespiracion ||
            fuenteImpactos == fuenteGrunidos) return;
        if (critico) SonarImpacto(impactosCriticos, volumenImpactoCritico, ref ultimoImpactoCritico);
        else SonarImpacto(impactosNormales, volumenImpactoNormal, ref ultimoImpactoNormal);
    }

    private void SonarImpacto(AudioClip[] clips, float volumen, ref int ultimo)
    {
        if (clips == null) return;
        int elegido = -1, candidatos = 0;
        for (int i = 0; i < clips.Length; i++)
        {
            if (clips[i] == null || i == ultimo) continue;
            if (Random.Range(0, ++candidatos) == 0) elegido = i;
        }
        if (elegido < 0 && ultimo >= 0 && ultimo < clips.Length && clips[ultimo] != null) elegido = ultimo;
        if (elegido < 0) return;
        ultimo = elegido;
        fuenteImpactos.PlayOneShot(clips[elegido], volumen);
    }

    public void PisadaCaminar() => ReproducirPisada(volumenCaminar);
    public void PisadaCorrer() => ReproducirPisada(volumenCorrer);

    private void ReproducirPisada(float volumen)
    {
        if (fuentePisadas == null || pisadas == null || pisadas.Length == 0) return;
        if (deambular != null && deambular.EstaCalibrando) return;
        int indice;
        do { indice = Random.Range(0, pisadas.Length); }
        while (indice == ultimaPisada && pisadas.Length > 1);
        if (pisadas[indice] == null) return;
        ultimaPisada = indice;
        fuentePisadas.pitch = Random.Range(tonoMinimo, tonoMaximo);
        fuentePisadas.PlayOneShot(pisadas[indice], volumen);
    }
}
