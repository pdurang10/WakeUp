using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Objeto vacío con hijos vacíos (los puntos del camino, en orden).
public class RegueroMonedas : MonoBehaviour
{
    public GameObject modeloMoneda;          // vacío = moneda provisional
    public AudioClip sonidoMoneda;
    public HorrorItemData[] monedas;        // las asigna Tools > Conectar bunker al inventario
    public HorrorItemData monedaItem;        // la asigna Tools > Conectar bunker al inventario
    public float separacion = 1.5f;
    public float altura = 1f;                // sobre cada punto del camino
    public float escala = 1f;
    public Vector3 rotacionModelo;           // por si el modelo sale tumbado

    public int monedasOxidadas = 5;          // las últimas del camino

    public bool seguirPasillos = true;       // busca el camino con el NavMesh
    public int maximoMonedas = 60;           // 0 = sin límite
    public string agente = "MoneyPath";        // Agent Type del NavMesh
    public float margenPared = 0.6f;         // separa las monedas de los setos

    List<Vector3> cacheGizmo;
    float proximoCalculo;

    void Start()
    {
        float resto = 0f;
        creadas.Clear();
        var camino = Camino();
        if (seguirPasillos && RutaNavMesh() == null)
            Debug.LogWarning("Reguero: no hay camino en el NavMesh entre los puntos; uso la curva simple.");
        float paso = Mathf.Max(0.3f, separacion), total = 0f;
        for (int i = 0; i + 1 < camino.Count; i++) total += Vector3.Distance(camino[i], camino[i + 1]);
        if (maximoMonedas > 0) paso = Mathf.Max(paso, total / maximoMonedas);
        for (int i = 0; i + 1 < camino.Count; i++)
        {
            Vector3 a = camino[i], b = camino[i + 1];
            float largo = Vector3.Distance(a, b);
            float d = resto;
            for (; d <= largo; d += paso)
                Crear(Vector3.Lerp(a, b, largo > 0f ? d / largo : 0f) + Vector3.up * altura);
            resto = d - largo;
        }
        for (int i = Mathf.Max(0, creadas.Count - monedasOxidadas); i < creadas.Count; i++)
            Oxidar(creadas[i]);
    }

    readonly System.Collections.Generic.List<GameObject> creadas = new System.Collections.Generic.List<GameObject>();

    void Oxidar(GameObject moneda)
    {
        var color = new Color(0.35f, 0.16f, 0.07f);
        foreach (var r in moneda.GetComponentsInChildren<Renderer>())
            foreach (var m in r.materials)
            {
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
                if (m.HasProperty("_Color")) m.SetColor("_Color", color);
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black);
            }
    }

    readonly List<HorrorItemData> bolsa = new List<HorrorItemData>();

    // Al azar sin repetir hasta que hayan salido todas
    HorrorItemData Sortear()
    {
        if (monedas == null || monedas.Length == 0) return monedaItem;
        if (bolsa.Count == 0) bolsa.AddRange(monedas);
        int i = Random.Range(0, bolsa.Count);
        var elegida = bolsa[i];
        bolsa.RemoveAt(i);
        return elegida;
    }

    void Crear(Vector3 posicion)
    {
        var ficha = Sortear();
        var raiz = new GameObject("Moneda");
        raiz.transform.position = posicion;

        GameObject visual;
        if (ficha && ficha.inspectionPrefab)
        {
            visual = Instantiate(ficha.inspectionPrefab, raiz.transform);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localScale = Vector3.one * (0.3f * escala);
        }
        else if (modeloMoneda)
        {
            visual = Instantiate(modeloMoneda, raiz.transform);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.Euler(rotacionModelo) * modeloMoneda.transform.rotation;
            visual.transform.localScale = modeloMoneda.transform.localScale * escala;
        }
        else
        {
            visual = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(visual.GetComponent<Collider>());
            visual.transform.SetParent(raiz.transform, false);
            visual.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            visual.transform.localScale = new Vector3(0.3f, 0.025f, 0.3f) * escala;
            Material m = visual.GetComponent<Renderer>().material;
            var oro = new Color(1f, 0.75f, 0.1f);
            m.color = oro;
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", oro * 0.8f);
        }
        var moneda = raiz.AddComponent<Moneda>();
        moneda.sonido = sonidoMoneda;
        moneda.item = ficha;
        creadas.Add(raiz);
    }

    // Curva suave (Catmull-Rom) que pasa por todos los puntos, troceada en tramos cortos
    List<Vector3> Camino()
    {
        if (seguirPasillos && transform.childCount > 1)
        {
            var ruta = RutaNavMesh();
            if (ruta != null) return ruta;
        }
        return Curva();
    }

    // Camino por el NavMesh entre cada pareja de puntos, pegado al suelo (rampas y puentes incluidos)
    List<Vector3> RutaNavMesh()
    {
        var ruta = new List<Vector3>();
        var path = new NavMeshPath();
        var filtro = new NavMeshQueryFilter { areaMask = NavMesh.AllAreas, agentTypeID = 0 };
        for (int i = 0; i < NavMesh.GetSettingsCount(); i++)
        {
            int id = NavMesh.GetSettingsByIndex(i).agentTypeID;
            if (NavMesh.GetSettingsNameFromID(id) == agente) filtro.agentTypeID = id;
        }
        for (int i = 0; i + 1 < transform.childCount; i++)
        {
            if (!NavMesh.SamplePosition(Punto(i), out NavMeshHit a, 3f, filtro) ||
                !NavMesh.SamplePosition(Punto(i + 1), out NavMeshHit b, 3f, filtro) ||
                !NavMesh.CalculatePath(a.position, b.position, filtro, path) ||
                path.status != NavMeshPathStatus.PathComplete)
                return null;

            var esquinas = path.corners;
            Vector3 actual = esquinas[0];
            ruta.Add(actual);
            for (int e = 1; e < esquinas.Length; e++)
            {
                Vector3 desde = esquinas[e - 1], hasta = esquinas[e];
                int pasos = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(desde, hasta) / 0.3f));
                for (int k = 1; k <= pasos; k++)
                {
                    Vector3 p = Vector3.Lerp(desde, hasta, (float)k / pasos);
                    p.y = actual.y;      // se mantiene en el mismo nivel (no salta al puente de arriba)
                    if (NavMesh.SamplePosition(p, out NavMeshHit suelo, 1.5f, filtro)) p.y = suelo.position.y;
                    actual = p;

                    // aparta del borde sin cambiar de nivel
                    if (NavMesh.FindClosestEdge(p, out NavMeshHit borde, filtro) && borde.distance < margenPared &&
                        NavMesh.SamplePosition(p + borde.normal * (margenPared - borde.distance), out NavMeshHit centro, 0.5f, filtro))
                        ruta.Add(centro.position);
                    else ruta.Add(p);
                }
            }
        }
        return ruta;
    }

    List<Vector3> Curva()
    {
        var camino = new List<Vector3>();
        int n = transform.childCount;
        if (n == 0) return camino;
        for (int i = 0; i + 1 < n; i++)
        {
            Vector3 p0 = Punto(i - 1), p1 = Punto(i), p2 = Punto(i + 1), p3 = Punto(i + 2);
            for (int k = 0; k < 20; k++)
            {
                float t = k / 20f;
                camino.Add(0.5f * (2f * p1 + (p2 - p0) * t
                    + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t
                    + (3f * p1 - p0 - 3f * p2 + p3) * t * t * t));
            }
        }
        camino.Add(Punto(n - 1));
        return camino;
    }

    Vector3 Punto(int i) => transform.GetChild(Mathf.Clamp(i, 0, transform.childCount - 1)).position;

    void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;
        for (int i = 0; i < transform.childCount; i++)
            Gizmos.DrawSphere(Punto(i) + Vector3.up * altura, 0.12f);
        if (cacheGizmo == null || Time.realtimeSinceStartup > proximoCalculo)
        {
            cacheGizmo = Camino();
            proximoCalculo = Time.realtimeSinceStartup + 1f;
        }
        var camino = cacheGizmo;
        for (int i = 0; i + 1 < camino.Count; i++)
            Gizmos.DrawLine(camino[i] + Vector3.up * altura, camino[i + 1] + Vector3.up * altura);
    }
}
