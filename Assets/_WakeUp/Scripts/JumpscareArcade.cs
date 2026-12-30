using System.Collections.Generic;
using UnityEngine;

public class JumpscareArcade : MonoBehaviour
{
    public GameObject monstruo;
    public AudioClip grito;
    public Light luz;                 // opcional
    public Light[] lucesExtra;        // otras luces de la máquina (opcional)
    public Transform jugador;

    public float distanciaSusto = 1.8f;
    public float duracion = 2f;       // lo que dura el susto
    public float embestida = 0.4f;
    public float velocidadSusto = 2f; // animación acelerada durante el susto

    enum Estado { Apagada, Susto, Funcionando }
    Estado estado;

    Animator animador;
    readonly List<Renderer> zombi = new List<Renderer>();
    Renderer[] todos;
    Vector3 posInicial, salto;
    float inicio;

    void Start()
    {
        if (!jugador && Camera.main) jugador = Camera.main.transform;
        animador = GetComponentInChildren<Animator>();
        todos = GetComponentsInChildren<Renderer>(true);

        if (monstruo && monstruo != gameObject)
        {
            monstruo.SetActive(true);
            zombi.AddRange(monstruo.GetComponentsInChildren<Renderer>(true));
        }
        if (zombi.Count == 0) // si no, se buscan por el nombre del material
            foreach (var r in todos)
                if (r.sharedMaterial && r.sharedMaterial.name.ToLower().Contains("zombie"))
                    zombi.Add(r);

        if (!jugador || !animador || zombi.Count == 0)
        {
            Debug.LogError("Falta algo: jugador=" + jugador + ", animator=" + animador +
                           ", piezas del zombi=" + zombi.Count, this);
            enabled = false;
            return;
        }

        // Apagada: sin zombi, sin luces, sin emisión y con la animación parada
        estado = Estado.Apagada;
        Zombi(false);
        Encender(false);
        animador.Play(0, 0, 0f);
        animador.Update(0f);
        animador.speed = 0f;
    }

    void Update()
    {
        if (estado == Estado.Apagada)
        {
            Vector3 d = jugador.position - transform.position;
            d.y = 0f;
            if (d.magnitude < distanciaSusto) Asustar();
        }
        else if (estado == Estado.Susto)
        {
            if (luz) luz.enabled = Random.value > 0.3f; // parpadeo
            if (Time.time - inicio >= duracion) Funcionar();
        }
    }

    void Asustar()
    {
        estado = Estado.Susto;
        inicio = Time.time;
        Zombi(true);
        Encender(true);
        animador.speed = velocidadSusto;

        if (monstruo && monstruo != gameObject)
        {
            var m = monstruo.transform;
            posInicial = m.localPosition;
            Vector3 dir = (jugador.position - transform.position).normalized * embestida;
            salto = m.parent ? m.parent.InverseTransformVector(dir) : dir;
        }
        if (grito) AudioSource.PlayClipAtPoint(grito, jugador.position);
    }

    // Después del susto se queda encendida y animada para siempre
    void Funcionar()
    {
        estado = Estado.Funcionando;
        animador.speed = 1f;
        if (luz) luz.enabled = true;
        if (monstruo && monstruo != gameObject)
            monstruo.transform.localPosition = posInicial;
    }

    void LateUpdate()
    {
        if (estado != Estado.Susto || !monstruo || monstruo == gameObject) return;
        float t = (Time.time - inicio) / duracion;
        float fuerza = Mathf.Clamp01(t * 12f) * Mathf.Clamp01((1f - t) * 3f); // sale rápido y vuelve
        monstruo.transform.localPosition = posInicial + salto * fuerza;
    }

    void Zombi(bool visible)
    {
        foreach (var r in zombi) r.enabled = visible;
    }

    void Encender(bool on)
    {
        if (luz) luz.enabled = on;
        if (lucesExtra != null)
            foreach (var l in lucesExtra)
                if (l) l.enabled = on;

        var apagado = new MaterialPropertyBlock();
        apagado.SetColor("_EmissionColor", Color.black);
        foreach (var r in todos) r.SetPropertyBlock(on ? null : apagado);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, distanciaSusto);
    }
}