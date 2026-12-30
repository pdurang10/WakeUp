
using UnityEngine;

public class JumpscareArcade : MonoBehaviour
{
    public GameObject monstruo;
    public AudioClip grito;
    public Light luz;

    public Transform jugador;

    public float distanciaSusto = 1.8f;
    public float duracion = 2f;
    public float embestida = 0.4f;

    public bool soloUnaVez = true;

    Animator animador;
    Vector3 posInicial, direccion;

    float inicio = -1f;
    bool hecho, armado = true;

    void Start()
    {
        if (!monstruo || monstruo == gameObject)
        {
            Debug.LogError(
                "Arrastra el zombie al campo Monstruo.", this);
            enabled = false;
            return;
        }

        if (!jugador && Camera.main)
            jugador = Camera.main.transform;

        if (!jugador)
        {
            Debug.LogError("No se ha encontrado al jugador.", this);
            enabled = false;
            return;
        }

        animador = monstruo.GetComponentInChildren<Animator>();

        posInicial = monstruo.transform.localPosition;

        Apagar();
    }

    void Update()
    {
        if (inicio >= 0f)
        {
            if (Time.time - inicio > duracion)
                Apagar();

            return;
        }

        Vector3 d = jugador.position - transform.position;
        d.y = 0f;

        if (d.magnitude > distanciaSusto + 1f)
            armado = true;

        if (armado && !(soloUnaVez && hecho)
            && d.magnitude < distanciaSusto)
        {
            Asustar();
        }
    }

    void Asustar()
    {
        hecho = true;
        armado = false;
        inicio = Time.time;

        monstruo.SetActive(true);

        if (animador)
        {
            animador.enabled = true;
            animador.Rebind();
            animador.Update(0f);
        }

        if (luz)
            luz.enabled = true;

        var cam = Camera.main;

        if (cam)
        {
            direccion = (cam.transform.position -
                         transform.position).normalized;

            if (grito)
                AudioSource.PlayClipAtPoint(
                    grito, cam.transform.position);
        }
        else
        {
            direccion = (jugador.position -
                         transform.position).normalized;
        }
    }

    void LateUpdate()
    {
        if (inicio < 0f) return;

        float t = Mathf.Clamp01(
            (Time.time - inicio) / 0.15f);

        var m = monstruo.transform;

        Vector3 salto = m.parent
            ? m.parent.InverseTransformVector(
                direccion * embestida)
            : direccion * embestida;

        m.localPosition = posInicial + salto * t;
    }

    void Apagar()
    {
        inicio = -1f;

        monstruo.transform.localPosition = posInicial;
        monstruo.SetActive(false);

        if (luz)
            luz.enabled = false;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(
            transform.position, distanciaSusto);
    }
}
