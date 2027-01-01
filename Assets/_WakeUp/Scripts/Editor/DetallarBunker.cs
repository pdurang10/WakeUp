using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tools > Detallar bunker. Añade desorden, cables, telarañas, muebles y ambiente. Se puede repetir.
public static class DetallarBunker
{
    static Transform raiz;
    static Material oxido, madera, hormigon, tela, negro, blanco, rojo, amarillo, azul;

    [MenuItem("Tools/Detallar bunker")]
    static void Detallar()
    {
        var bunker = GameObject.Find("BUNKER");
        if (!bunker) { Debug.LogError("Primero usa Tools > Construir bunker."); return; }
        var viejo = bunker.transform.Find("DETALLES");
        if (viejo) Object.DestroyImmediate(viejo.gameObject);
        raiz = new GameObject("DETALLES").transform;
        raiz.SetParent(bunker.transform, false);

        oxido = M("oxido"); madera = M("madera"); hormigon = M("hormigon"); tela = M("tela");
        negro = M("negro"); blanco = M("blanco"); rojo = M("rojo"); amarillo = M("amarillo"); azul = M("azul");
        Random.InitState(7);

        // escombros junto a las paredes y papeles por el suelo
        for (int i = 0; i < 220; i++)
        {
            float z = Random.Range(0.3f, 29.7f);
            float borde = Mathf.Min(Medio(z) - 0.1f, 4.4f);
            float x = (Random.value < 0.5f ? -1f : 1f) * (borde - Random.value * Random.value * 1.2f);
            float t = Random.Range(0.02f, 0.09f);
            Pieza(PrimitiveType.Cube, new Vector3(x, t * 0.3f, z), new Vector3(t * 1.4f, t * 0.7f, t), hormigon, Random.rotation.eulerAngles);
        }
        for (int i = 0; i < 70; i++)
        {
            float z = Random.Range(0.3f, 29.7f), x = Random.Range(-1f, 1f) * (Medio(z) - 0.3f);
            Pieza(PrimitiveType.Cube, new Vector3(x, 0.004f + i * 0.0001f, z), new Vector3(0.21f, 0.002f, 0.29f), blanco, new Vector3(0f, Random.Range(0f, 360f), 0f));
        }
        // ceras de colores
        var ceras = new[] { rojo, azul, amarillo };
        for (int i = 0; i < 40; i++)
            Pieza(PrimitiveType.Cylinder, new Vector3(Random.Range(-2f, 3f), 0.012f, Random.Range(17f, 23f)),
                  new Vector3(0.018f, 0.05f, 0.018f), ceras[i % 3], new Vector3(90f, Random.Range(0f, 360f), 0f));
        // charcos
        foreach (var p in new[] { new Vector3(-1f, 0.003f, 3f), new Vector3(1.1f, 0.003f, 11f), new Vector3(-3.5f, 0.003f, 19f) })
        {
            Pieza(PrimitiveType.Cylinder, p, new Vector3(0.7f, 0.001f, 0.5f), negro, Vector3.zero);
            Pieza(PrimitiveType.Cylinder, p + new Vector3(0.25f, 0.001f, 0.15f), new Vector3(0.4f, 0.001f, 0.45f), negro, Vector3.zero);
        }
        // cables colgando y vigas
        for (float z = 1f; z < 15f; z += 2.3f)
        {
            Vector3 a = new Vector3(-1.45f, 2.98f, z), b = new Vector3(Random.Range(-0.3f, 0.5f), Random.Range(2.35f, 2.65f), z + 0.5f), c = new Vector3(1.45f, 2.98f, z + 1f);
            Hilo(a, b, 0.018f, negro);
            Hilo(b, c, 0.018f, negro);
        }
        for (float z = 2f; z < 30f; z += 4f)
            Pieza(PrimitiveType.Cube, new Vector3(0f, 2.93f, z), new Vector3(Medio(z) * 2f, 0.14f, 0.2f), oxido, Vector3.zero);
        // telarañas en las esquinas
        foreach (float z in new[] { 16.15f, 23.85f, 24.15f, 29.85f })
            foreach (int l in new[] { -1, 1 })
                Telarana(new Vector3(l * (Medio(z) - 0.02f), 2.98f, z), -l, z < 17f || (z > 24f && z < 25f) ? 1 : -1);
        // estanterías con botes en la sala y el despacho
        Estanteria(new Vector3(-4.75f, 0f, 17.5f), 1);
        Estanteria(new Vector3(4.75f, 0f, 22.5f), -1);
        Estanteria(new Vector3(2.75f, 0f, 27f), -1);
        // sillas pequeñas, una volcada
        Silla(new Vector3(-0.7f, 0f, 22.7f), new Vector3(0f, 160f, 0f));
        Silla(new Vector3(3.8f, 0f, 17.3f), new Vector3(0f, -40f, 0f));
        Silla(new Vector3(-2f, 0.2f, 18f), new Vector3(0f, 30f, 90f));
        // zócalo y manchas de humedad en el techo
        for (int i = 0; i < 25; i++)
        {
            float z = Random.Range(0.5f, 29.5f), t = Random.Range(0.15f, 0.6f);
            Pieza(PrimitiveType.Cylinder, new Vector3(Random.Range(-1f, 1f) * (Medio(z) - 0.4f), 2.995f - i * 0.0001f, z), new Vector3(t, 0.001f, t * 0.7f), negro, Vector3.zero);
        }

        if (!bunker.GetComponent<AmbienteBunker>()) bunker.AddComponent<AmbienteBunker>();
        EditorSceneManager.MarkSceneDirty(bunker.scene);
        Debug.Log("Bunker detallado.");
    }

    static float Medio(float z) => z < 16f ? 1.4f : z < 24f ? 5f : 3f;

    static Material M(string nombre) => AssetDatabase.LoadAssetAtPath<Material>("Assets/BunkerMateriales/" + nombre + ".mat");

    // sin colisiones, para no estorbar al jugador
    static Transform Pieza(PrimitiveType tipo, Vector3 p, Vector3 s, Material m, Vector3 giro, Transform padre = null)
    {
        var g = GameObject.CreatePrimitive(tipo);
        Object.DestroyImmediate(g.GetComponent<Collider>());
        g.transform.SetParent(padre ? padre : raiz, false);
        g.transform.localPosition = p;
        g.transform.localRotation = Quaternion.Euler(giro);
        g.transform.localScale = s;
        if (m) g.GetComponent<Renderer>().sharedMaterial = m;
        return g.transform;
    }

    static void Hilo(Vector3 a, Vector3 b, float grosor, Material m)
    {
        var t = Pieza(PrimitiveType.Cylinder, (a + b) / 2f, new Vector3(grosor, Vector3.Distance(a, b) / 2f, grosor), m, Vector3.zero);
        t.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
    }

    static void Telarana(Vector3 esquina, int x, int z)
    {
        Vector3[] ejes = { new Vector3(x, 0f, 0f), new Vector3(x * 0.6f, -0.6f, z * 0.5f), Vector3.down, new Vector3(0f, -0.2f, z) };
        for (int i = 0; i < ejes.Length; i++)
        {
            Hilo(esquina, esquina + ejes[i].normalized * 0.8f, 0.003f, blanco);
            if (i == 0) continue;
            for (float d = 0.25f; d < 0.8f; d += 0.17f)
                Hilo(esquina + ejes[i - 1].normalized * d, esquina + ejes[i].normalized * d, 0.002f, blanco);
        }
    }

    static void Estanteria(Vector3 p, int frente)
    {
        foreach (float z in new[] { -0.7f, 0.7f })
            Pieza(PrimitiveType.Cube, p + new Vector3(0f, 0.9f, z), new Vector3(0.35f, 1.8f, 0.05f), madera, Vector3.zero);
        for (int b = 0; b < 4; b++)
        {
            float y = 0.2f + b * 0.5f;
            Pieza(PrimitiveType.Cube, p + new Vector3(0f, y, 0f), new Vector3(0.36f, 0.04f, 1.4f), madera, Vector3.zero);
            for (float z = -0.55f; z < 0.6f; z += Random.Range(0.2f, 0.4f))
            {
                float alto = Random.Range(0.06f, 0.14f);
                bool bote = Random.value < 0.5f;
                Pieza(bote ? PrimitiveType.Cylinder : PrimitiveType.Cube, p + new Vector3(frente * 0.03f, y + 0.02f + alto, z),
                      new Vector3(0.14f, bote ? alto : alto * 2f, 0.12f), bote ? oxido : tela, Vector3.zero);
            }
        }
    }

    static void Silla(Vector3 p, Vector3 giro)
    {
        var s = new GameObject("Silla").transform;
        s.SetParent(raiz, false);
        s.localPosition = p;
        s.localRotation = Quaternion.Euler(giro);
        Pieza(PrimitiveType.Cube, new Vector3(0f, 0.32f, 0f), new Vector3(0.36f, 0.04f, 0.36f), madera, Vector3.zero, s);
        Pieza(PrimitiveType.Cube, new Vector3(0f, 0.55f, -0.17f), new Vector3(0.36f, 0.22f, 0.03f), madera, Vector3.zero, s);
        foreach (float x in new[] { -0.15f, 0.15f })
        {
            Pieza(PrimitiveType.Cylinder, new Vector3(x, 0.16f, 0.15f), new Vector3(0.035f, 0.16f, 0.035f), oxido, Vector3.zero, s);
            Pieza(PrimitiveType.Cylinder, new Vector3(x, 0.33f, -0.16f), new Vector3(0.035f, 0.33f, 0.035f), oxido, Vector3.zero, s);
        }
    }
}
