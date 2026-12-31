using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Tools > Construir bunker. Crea el bunker y la escotilla en la escena.
public static class ConstructorBunker
{
    const string SALIDA = "Assets/BunkerMateriales";
    static Material pared, hormigon, oxido, madera, tela, negro, blanco, rojo, amarillo, azul, verde, bombilla;
    static Transform bunker;

    [MenuItem("Tools/Construir bunker")]
    static void Construir()
    {
        if (EditorApplication.isPlaying) { Debug.LogError("Sal del modo Play."); return; }
        if (GameObject.Find("BUNKER")) { Debug.LogError("Ya hay un BUNKER. Bórralo (y la escotilla) para rehacerlo."); return; }
        if (!AssetDatabase.IsValidFolder(SALIDA)) AssetDatabase.CreateFolder("Assets", "BunkerMateriales");
        Materiales();

        bunker = new GameObject("BUNKER").transform;
        bunker.position = new Vector3(0f, -60f, 0f);

        var escotilla = CrearEscotilla();
        Estructura();
        Entrada(escotilla);
        Celdas();
        SalaJuegos(out List<Transform> peluches);
        Despacho(escotilla, peluches);

        Selection.activeGameObject = escotilla.gameObject;
        EditorSceneManager.MarkAllScenesDirty();
        AssetDatabase.SaveAssets();
        Debug.Log("Bunker construido. Coloca 'EscotillaBunker' en el suelo del laberinto.");
    }

    // ---------- Zonas ----------
    static Escotilla CrearEscotilla()
    {
        var raiz = new GameObject("EscotillaBunker").transform;
        Camera vista = SceneView.lastActiveSceneView ? SceneView.lastActiveSceneView.camera : null;
        if (vista && Physics.Raycast(vista.transform.position, vista.transform.forward, out RaycastHit h))
            raiz.position = h.point;

        foreach (float x in new[] { -0.62f, 0.62f }) Caja(raiz, "Marco", new Vector3(x, 0.04f, 0f), new Vector3(0.14f, 0.08f, 1.38f), oxido);
        foreach (float z in new[] { -0.62f, 0.62f }) Caja(raiz, "Marco", new Vector3(0f, 0.04f, z), new Vector3(1.1f, 0.08f, 0.14f), oxido);
        Caja(raiz, "Hueco", new Vector3(0f, 0.005f, 0f), new Vector3(1.1f, 0.01f, 1.1f), negro);
        var bisagra = Nodo(raiz, "Bisagra", new Vector3(0f, 0.09f, 0.55f));
        Caja(bisagra, "Tapa", new Vector3(0f, 0f, -0.55f), new Vector3(1.08f, 0.06f, 1.08f), oxido);
        Pieza(bisagra, PrimitiveType.Cylinder, new Vector3(0f, 0.07f, -0.9f), new Vector3(0.05f, 0.2f, 0.05f), negro, new Vector3(0f, 0f, 90f));

        var e = raiz.gameObject.AddComponent<Escotilla>();
        e.tapa = bisagra;
        e.chirrido = Sonido("chirrido");
        e.portazo = Sonido("portazo");
        e.ambiente = Sonido("ambiente");
        return e;
    }

    static void Estructura()
    {
        // Suelos
        Caja(bunker, "Suelo", new Vector3(0f, -0.15f, 5f), new Vector3(9.4f, 0.3f, 22f), hormigon);
        Caja(bunker, "Suelo", new Vector3(0f, -0.15f, 20f), new Vector3(10.4f, 0.3f, 8f), madera);
        Caja(bunker, "Suelo", new Vector3(0f, -0.15f, 27f), new Vector3(6.4f, 0.3f, 6f), madera);
        // Techos
        Caja(bunker, "Techo", new Vector3(0f, 3.15f, 8f), new Vector3(9.4f, 0.3f, 16f), hormigon);
        Caja(bunker, "Techo", new Vector3(0f, 3.15f, 20f), new Vector3(10.4f, 0.3f, 8f), hormigon);
        Caja(bunker, "Techo", new Vector3(0f, 3.15f, 27f), new Vector3(6.4f, 0.3f, 6f), hormigon);
        Caja(bunker, "TechoEscalera", new Vector3(0f, 6.15f, -3f), new Vector3(2.2f, 0.3f, 6.4f), hormigon);
        // Escalera (hueco)
        foreach (float x in new[] { -0.95f, 0.95f }) Pared(new Vector3(x, 3f, -3f), new Vector3(0.3f, 6f, 6f));
        Pared(new Vector3(0f, 3f, -6.15f), new Vector3(2.2f, 6f, 0.3f));
        Pared(new Vector3(0f, 4.6f, 0.1f), new Vector3(1.6f, 3.2f, 0.2f));
        foreach (float x in new[] { -2.9f, 2.9f }) Pared(new Vector3(x, 1.5f, -0.1f), new Vector3(3.6f, 3f, 0.2f));
        // Celdas y tramo final del pasillo
        foreach (float x in new[] { -4.6f, 4.6f })
            for (float z = 2f; z < 16f; z += 4f) Pared(new Vector3(x, 1.5f, z), new Vector3(0.2f, 3f, 4f));
        foreach (float x in new[] { -3f, 3f })
        {
            for (float z = 3f; z <= 12f; z += 3f) Pared(new Vector3(x, 1.5f, z), new Vector3(3f, 3f, 0.12f));
            Pared(new Vector3(x, 1.5f, 14f), new Vector3(3f, 3f, 4f));
        }
        // Sala de juegos y despacho (con puertas)
        Tabique(16f, 5.2f);
        foreach (float x in new[] { -5.1f, 5.1f }) Pared(new Vector3(x, 1.5f, 20f), new Vector3(0.2f, 3f, 8f));
        Tabique(24f, 5.2f);
        foreach (float x in new[] { -3.1f, 3.1f }) Pared(new Vector3(x, 1.5f, 27f), new Vector3(0.2f, 3f, 6f));
        Pared(new Vector3(0f, 1.5f, 30.1f), new Vector3(6.4f, 3f, 0.2f));

        foreach (float z in new[] { 2f, 7f, 12f }) Lampara(new Vector3(0f, 2.75f, z), 0.12f, z == 7f);
        Lampara(new Vector3(0f, 5.7f, -3f), 0.2f, false);
        Lampara(new Vector3(0f, 2.75f, 20f), 0.08f, true);
        Lampara(new Vector3(0f, 2.75f, 27f), 0.05f, true);
        // Tuberías
        foreach (float x in new[] { -1.25f, 1.3f })
            Pieza(bunker, PrimitiveType.Cylinder, new Vector3(x, 2.85f, 8f), new Vector3(0.12f, 8f, 0.12f), oxido, new Vector3(90f, 0f, 0f));
    }

    static void Entrada(Escotilla escotilla)
    {
        Caja(bunker, "Rellano", new Vector3(0f, 2.9f, -5f), new Vector3(1.6f, 0.2f, 2f), hormigon);
        for (int i = 0; i < 16; i++)
        {
            float alto = 3f * (15 - i) / 16f + 0.02f;
            var paso = Caja(bunker, "Escalon", new Vector3(0f, alto / 2f, -4f + 0.25f * i + 0.125f), new Vector3(1.6f, alto, 0.25f), hormigon);
            Object.DestroyImmediate(paso.GetComponent<Collider>());
        }
        // rampa invisible para caminar sin atascarse
        var rampa = Caja(bunker, "Rampa", new Vector3(0f, 1.4f, -2f), new Vector3(1.6f, 0.2f, 5f), hormigon);
        rampa.localRotation = Quaternion.Euler(36.87f, 0f, 0f);
        Object.DestroyImmediate(rampa.GetComponent<MeshRenderer>());

        escotilla.entradaBunker = Nodo(bunker, "Entrada", new Vector3(0f, 3.05f, -4.7f));

        var salida = Nodo(bunker, "Salida", new Vector3(0f, 4.1f, -5.95f));
        Caja(salida, "Compuerta", Vector3.zero, new Vector3(1.1f, 2f, 0.1f), oxido);
        Pieza(salida, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.1f), new Vector3(0.4f, 0.03f, 0.4f), negro, new Vector3(90f, 0f, 0f));
        salida.gameObject.AddComponent<SalidaBunker>().escotilla = escotilla;
        Rotulo("NO SALGAS DE NOCHE", new Vector3(-0.79f, 4.4f, -3.5f), Vector3.right, new Color(0.5f, 0.05f, 0.03f), 1.5f);
    }

    static void Celdas()
    {
        string[] nombres = { "LUCÍA", "MARCOS", "<s>DANI</s>", "SARA", "<s>HUGO</s>", "<s>NORA</s>", "PABLO", "<s>INÉS</s>" };
        int n = 0;
        var puertas = new List<PuertaCelda>();
        foreach (int lado in new[] { -1, 1 })
            for (int c = 0; c < 4; c++, n++)
            {
                float z0 = c * 3f, x = lado * 1.5f;
                // barrotes a ambos lados de la puerta
                for (float z = z0 + 0.1f; z < z0 + 3f; z += 0.16f)
                    if (z < z0 + 0.9f || z > z0 + 2.1f) Barrote(bunker, new Vector3(x, 1.5f, z), 3f);
                Caja(bunker, "Dintel", new Vector3(x, 2.3f, z0 + 1.5f), new Vector3(0.08f, 0.1f, 3f), oxido);

                var bisagra = Nodo(bunker, "PuertaCelda", new Vector3(x, 0f, z0 + 0.92f));
                for (float z = 0.05f; z <= 1.16f; z += 0.16f) Barrote(bisagra, new Vector3(0f, 1.12f, z), 2.22f);
                foreach (float y in new[] { 0.12f, 1.1f, 2.18f })
                    Caja(bisagra, "Travesaño", new Vector3(0f, y, 0.58f), new Vector3(0.07f, 0.08f, 1.16f), oxido);
                var hoja = bisagra.gameObject.AddComponent<BoxCollider>();
                hoja.center = new Vector3(0f, 1.11f, 0.58f);
                hoja.size = new Vector3(0.07f, 2.22f, 1.16f);
                var p = bisagra.gameObject.AddComponent<PuertaCelda>();
                p.anguloAbierta = lado * 100f;
                p.abierta = c == 2 || (lado > 0 && c == 0);
                p.chirrido = Sonido("chirrido");
                p.portazo = Sonido("portazo");
                puertas.Add(p);

                Caja(bunker, "Placa", new Vector3(x, 2.55f, z0 + 1.5f), new Vector3(0.08f, 0.28f, 0.9f), negro);
                Rotulo(nombres[n], new Vector3(x - lado * 0.06f, 2.55f, z0 + 1.5f), Vector3.left * lado, new Color(0.85f, 0.8f, 0.65f), 1.8f);
                Cama(new Vector3(lado * 3.9f, 0f, z0 + 1.5f));
                Pieza(bunker, PrimitiveType.Cylinder, new Vector3(lado * 2.2f, 0.17f, z0 + 2.6f), new Vector3(0.3f, 0.17f, 0.3f), oxido);
                for (int b = 0; b < 3; b++)
                    Caja(bunker, "Bloque", new Vector3(lado * (2.1f + b * 0.23f), 0.07f, z0 + 0.5f + (b % 2) * 0.18f), Vector3.one * 0.14f, b == 0 ? rojo : b == 1 ? azul : amarillo)
                        .localRotation = Quaternion.Euler(0f, b * 37f, 0f);
                if (c % 2 == 0)
                    Cuadro(c == 0 ? "dibujo1" : "dibujo2", new Vector3(lado * 4.49f, 1.6f, z0 + 1.5f), Vector3.left * lado, 0.7f, 0.52f,
                           c == 0 ? "Dibujo: el hombre de la máquina" : "Dibujo: los que quedamos",
                           c == 0 ? "«Por las noches sale de la máquina de los disparos. Si no le miras, no se enfada.»" : "Detrás pone: «Éramos ocho.»");
            }
        Cuadro("rayas", new Vector3(-4.49f, 1.5f, 10.5f), Vector3.right, 1.4f, 1.05f, "Marcas en la pared", "Alguien contó los días. Dejó de contar de golpe.");

        var susto = Nodo(bunker, "SustoPortazo", new Vector3(0f, 1.6f, 7.5f)).gameObject.AddComponent<SustoBunker>();
        susto.tipo = SustoBunker.Tipo.Portazo;
        susto.puerta = puertas[2];
        susto.radio = 2f;

        var pelota = Pieza(bunker, PrimitiveType.Sphere, new Vector3(3f, 0.16f, 13.4f - 6.4f), Vector3.one * 0.32f, rojo);
        var s2 = Nodo(bunker, "SustoPelota", new Vector3(0f, 1.6f, 4f)).gameObject.AddComponent<SustoBunker>();
        s2.tipo = SustoBunker.Tipo.Pelota;
        s2.radio = 2.6f;
        s2.objeto = pelota;
        s2.destino = new Vector3(-2.6f, 0f, 0.5f);
        s2.sonido = Sonido("pelota");
    }

    static void SalaJuegos(out List<Transform> peluches)
    {
        // Tiovivo parado
        var t = Nodo(bunker, "Tiovivo", new Vector3(-3f, 0f, 21.5f));
        Pieza(t, PrimitiveType.Cylinder, new Vector3(0f, 0.12f, 0f), new Vector3(2.4f, 0.12f, 2.4f), rojo);
        Pieza(t, PrimitiveType.Cylinder, new Vector3(0f, 1.35f, 0f), new Vector3(0.2f, 1.25f, 0.2f), oxido);
        Pieza(t, PrimitiveType.Cylinder, new Vector3(0f, 2.55f, 0f), new Vector3(2.5f, 0.08f, 2.5f), amarillo);
        Pieza(t, PrimitiveType.Sphere, new Vector3(0f, 2.68f, 0f), new Vector3(1.4f, 0.45f, 1.4f), rojo);
        for (int i = 0; i < 4; i++)
        {
            var c = Nodo(t, "Caballo", Quaternion.Euler(0f, i * 90f, 0f) * new Vector3(0.8f, 0f, 0f));
            c.localRotation = Quaternion.Euler(0f, i * 90f, 0f);
            Barrote(c, new Vector3(0f, 1.35f, 0f), 2.3f);
            Pieza(c, PrimitiveType.Capsule, new Vector3(0f, 0.85f, 0f), new Vector3(0.24f, 0.3f, 0.24f), blanco, new Vector3(90f, 0f, 0f));
            Pieza(c, PrimitiveType.Capsule, new Vector3(0f, 1.08f, 0.26f), new Vector3(0.13f, 0.18f, 0.13f), blanco, new Vector3(35f, 0f, 0f));
            Pieza(c, PrimitiveType.Capsule, new Vector3(0f, 1.22f, 0.37f), new Vector3(0.14f, 0.13f, 0.14f), blanco, new Vector3(110f, 0f, 0f));
            foreach (float x in new[] { -0.08f, 0.08f })
                foreach (float z in new[] { -0.2f, 0.2f })
                    Pieza(c, PrimitiveType.Cylinder, new Vector3(x, 0.6f, z), new Vector3(0.06f, 0.18f, 0.06f), blanco);
        }

        // Peluches en círculo, mirando hacia la puerta
        peluches = new List<Transform>();
        var centro = new Vector3(2f, 0f, 20f);
        for (int i = 0; i < 6; i++)
        {
            Vector3 p = centro + Quaternion.Euler(0f, i * 60f, 0f) * new Vector3(1.1f, 0f, 0f);
            var oso = Peluche(p);
            oso.localRotation = Quaternion.LookRotation(new Vector3(-p.x, 0f, 16f - p.z));
            peluches.Add(oso);
        }

        // Caja de música
        var caja = Nodo(bunker, "CajaMusica", centro);
        Caja(caja, "Caja", new Vector3(0f, 0.1f, 0f), new Vector3(0.35f, 0.2f, 0.25f), madera);
        Pieza(caja, PrimitiveType.Capsule, new Vector3(0f, 0.3f, 0f), new Vector3(0.05f, 0.08f, 0.05f), blanco);
        var s = caja.gameObject.AddComponent<SustoBunker>();
        s.tipo = SustoBunker.Tipo.CajaMusica;
        s.sonido = Sonido("cajamusica");

        // Foto de grupo que cambia
        var foto = Cuadro("foto_a", new Vector3(4.99f, 1.6f, 18.5f), Vector3.left, 1.1f, 0.84f, "Foto de grupo", "«Curso de verano. Todos se portaron bien.»");
        var ex = foto.GetComponent<Examinable>();
        ex.imagenSegunda = Imagen("foto_b");
        ex.cuadro = foto.GetComponent<Renderer>();
    }

    static void Despacho(Escotilla escotilla, List<Transform> peluches)
    {
        Caja(bunker, "Mesa", new Vector3(0f, 0.78f, 28f), new Vector3(1.8f, 0.08f, 0.9f), madera);
        foreach (float x in new[] { -0.8f, 0.8f })
            foreach (float z in new[] { 27.65f, 28.35f })
                Caja(bunker, "Pata", new Vector3(x, 0.37f, z), new Vector3(0.08f, 0.74f, 0.08f), madera);
        for (int i = 0; i < 3; i++)
        {
            Caja(bunker, "Archivador", new Vector3(-2.6f, 0.7f, 25.3f + i * 0.75f), new Vector3(0.6f, 1.4f, 0.65f), oxido);
            for (int c = 0; c < 3; c++)
                Caja(bunker, "Tirador", new Vector3(-2.28f, 0.35f + c * 0.42f, 25.3f + i * 0.75f), new Vector3(0.03f, 0.04f, 0.2f), negro);
        }
        Nota(new Vector3(-0.5f, 0.84f, 27.9f), "Normas del centro",
             "1. Las luces se apagan a las nueve.\n2. No se juega con la máquina después de cenar.\n3. Si oyes monedas, tápate los oídos.\n4. La escotilla solo se abre desde fuera.");
        Nota(new Vector3(0.45f, 0.84f, 28.15f), "Diario del director",
             "«Trajeron la recreativa para que se portaran bien: una moneda por cada buena acción.\n\nAhora las monedas aparecen solas. Forman un camino que acaba en la escotilla.\n\nAnoche faltaba otro.»");
        Nota(new Vector3(-2.6f, 1.42f, 26.05f), "Expediente 8",
             "Nombre: (tachado)\nObservaciones: asegura que sigue aquí abajo jugando al escondite. Pide que alguien vaya a buscarle.");

        var llave = Nodo(bunker, "Llave", new Vector3(0.1f, 0.86f, 27.75f));
        Pieza(llave, PrimitiveType.Cylinder, new Vector3(-0.09f, 0f, 0f), new Vector3(0.09f, 0.01f, 0.09f), amarillo);
        Caja(llave, "Vastago", new Vector3(0.05f, 0f, 0f), new Vector3(0.2f, 0.02f, 0.025f), amarillo);
        Caja(llave, "Diente", new Vector3(0.12f, 0f, -0.03f), new Vector3(0.03f, 0.02f, 0.05f), amarillo);
        var zona = llave.gameObject.AddComponent<BoxCollider>();
        zona.size = new Vector3(0.45f, 0.15f, 0.3f);

        var f = llave.gameObject.AddComponent<LlaveFinal>();
        f.escotilla = escotilla;
        f.peluches = peluches.ToArray();
        f.sitiosNuevos = new Transform[peluches.Count];
        for (int i = 0; i < peluches.Count; i++)
        {
            // bloquean el pasillo y miran hacia el despacho
            var sitio = Nodo(bunker, "SitioPeluche", new Vector3(-1f + i * 0.4f, 0f, 12.5f - (i % 2) * 0.6f));
            f.sitiosNuevos[i] = sitio;
        }
        f.sonidoLlave = Sonido("llave");
        f.portazo = Sonido("portazo");
        f.risas = Sonido("risas");

        Cuadro("dibujo1", new Vector3(0f, 1.8f, 29.99f), Vector3.back, 1f, 0.75f, "Dibujo del despacho", "Escrito con fuerza: «NO LA ENCHUFEIS».");
    }

    // ---------- Objetos ----------
    static Transform Peluche(Vector3 p)
    {
        var o = Nodo(bunker, "Peluche", p);
        Pieza(o, PrimitiveType.Sphere, new Vector3(0f, 0.2f, 0f), new Vector3(0.32f, 0.38f, 0.28f), tela);
        Pieza(o, PrimitiveType.Sphere, new Vector3(0f, 0.49f, 0f), Vector3.one * 0.27f, tela);
        foreach (int l in new[] { -1, 1 })
        {
            Pieza(o, PrimitiveType.Sphere, new Vector3(l * 0.11f, 0.61f, 0f), Vector3.one * 0.1f, tela);
            Pieza(o, PrimitiveType.Capsule, new Vector3(l * 0.19f, 0.25f, 0.02f), new Vector3(0.09f, 0.12f, 0.09f), tela, new Vector3(0f, 0f, l * 40f));
            Pieza(o, PrimitiveType.Capsule, new Vector3(l * 0.11f, 0.06f, 0.14f), new Vector3(0.11f, 0.13f, 0.11f), tela, new Vector3(80f, l * 20f, 0f));
        }
        Pieza(o, PrimitiveType.Sphere, new Vector3(0f, 0.46f, 0.12f), new Vector3(0.11f, 0.08f, 0.08f), blanco);
        Pieza(o, PrimitiveType.Sphere, new Vector3(-0.055f, 0.53f, 0.12f), Vector3.one * 0.035f, negro); // le falta un ojo
        // sin colisiones: así nunca bloquean al jugador
        foreach (var c in o.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        return o;
    }

    static void Cama(Vector3 p)
    {
        Caja(bunker, "Somier", p + new Vector3(0f, 0.3f, 0f), new Vector3(0.9f, 0.08f, 1.8f), oxido);
        Caja(bunker, "Colchon", p + new Vector3(0f, 0.41f, 0f), new Vector3(0.82f, 0.14f, 1.72f), blanco);
        Caja(bunker, "Almohada", p + new Vector3(0f, 0.53f, 0.65f), new Vector3(0.6f, 0.1f, 0.32f), blanco);
        Caja(bunker, "Manta", p + new Vector3(0.02f, 0.5f, -0.3f), new Vector3(0.86f, 0.05f, 1.05f), tela);
        foreach (float x in new[] { -0.43f, 0.43f })
            foreach (float z in new[] { -0.88f, 0.88f }) Barrote(bunker, p + new Vector3(x, 0.35f, z), 0.7f);
    }

    static void Nota(Vector3 p, string titulo, string texto)
    {
        var n = Caja(bunker, "Nota", p, new Vector3(0.28f, 0.012f, 0.36f), blanco);
        var e = n.gameObject.AddComponent<Examinable>();
        e.titulo = titulo;
        e.texto = texto;
        n.GetComponent<BoxCollider>().size = new Vector3(0.3f, 0.08f, 0.38f);
    }

    static Transform Cuadro(string imagen, Vector3 p, Vector3 haciaSala, float ancho, float alto, string titulo, string texto)
    {
        var q = Pieza(bunker, PrimitiveType.Quad, p + haciaSala * 0.01f, new Vector3(ancho, alto, 1f), null);
        q.localRotation = Quaternion.LookRotation(-haciaSala);
        q.GetComponent<Renderer>().sharedMaterial = Mat("m_" + imagen, imagen, null, Color.white, 0.05f);
        q.gameObject.AddComponent<BoxCollider>().size = new Vector3(1f, 1f, 0.05f);
        var e = q.gameObject.AddComponent<Examinable>();
        e.titulo = titulo;
        e.texto = texto;
        e.imagen = Imagen(imagen);
        return q;
    }

    static void Rotulo(string texto, Vector3 p, Vector3 haciaSala, Color color, float tamano)
    {
        var t = new GameObject("Rotulo").AddComponent<TextMeshPro>();
        t.transform.SetParent(bunker, false);
        t.transform.localPosition = p;
        t.transform.localRotation = Quaternion.LookRotation(-haciaSala);
        t.rectTransform.sizeDelta = new Vector2(2f, 0.4f);
        t.text = texto;
        t.fontSize = tamano;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
    }

    static void Lampara(Vector3 p, float fallo, bool sombras)
    {
        var o = Nodo(bunker, "Lampara", p);
        var b = Pieza(o, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.13f, bombilla);
        Object.DestroyImmediate(b.GetComponent<Collider>());
        b.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        var jaula = Pieza(o, PrimitiveType.Cylinder, new Vector3(0f, 0.12f, 0f), new Vector3(0.22f, 0.03f, 0.22f), oxido);
        jaula.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        var l = new GameObject("Luz").AddComponent<Light>();
        l.transform.SetParent(o, false);
        l.transform.localPosition = new Vector3(0f, -0.1f, 0f);
        l.type = LightType.Point;
        l.color = new Color(1f, 0.72f, 0.42f);
        l.range = 9f;
        l.intensity = 4f;
        l.shadows = sombras ? LightShadows.Soft : LightShadows.None;
        var par = o.gameObject.AddComponent<Parpadeo>();
        par.luz = l;
        par.bombilla = b.GetComponent<Renderer>();
        par.probabilidad = fallo;
    }

    // ---------- Básicos ----------
    static void Pared(Vector3 p, Vector3 s) => Caja(bunker, "Pared", p, s, pared);

    static void Tabique(float z, float medio)
    {
        float ancho = medio - 0.8f;
        foreach (int l in new[] { -1, 1 }) Pared(new Vector3(l * (0.8f + ancho / 2f), 1.5f, z), new Vector3(ancho, 3f, 0.2f));
        Pared(new Vector3(0f, 2.7f, z), new Vector3(1.6f, 0.6f, 0.2f));
    }

    static void Barrote(Transform padre, Vector3 p, float alto) =>
        Pieza(padre, PrimitiveType.Cylinder, p, new Vector3(0.045f, alto / 2f, 0.045f), oxido);

    static Transform Nodo(Transform padre, string nombre, Vector3 p)
    {
        var t = new GameObject(nombre).transform;
        t.SetParent(padre, false);
        t.localPosition = p;
        return t;
    }

    static Transform Pieza(Transform padre, PrimitiveType tipo, Vector3 p, Vector3 s, Material m, Vector3 giro = default)
    {
        var g = GameObject.CreatePrimitive(tipo);
        if (tipo == PrimitiveType.Quad) Object.DestroyImmediate(g.GetComponent<Collider>());
        g.transform.SetParent(padre, false);
        g.transform.localPosition = p;
        g.transform.localRotation = Quaternion.Euler(giro);
        g.transform.localScale = s;
        if (m) g.GetComponent<Renderer>().sharedMaterial = m;
        return g.transform;
    }

    // Caja con la textura a escala real (no se estira)
    static Transform Caja(Transform padre, string nombre, Vector3 p, Vector3 s, Material m)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = nombre;
        g.transform.SetParent(padre, false);
        g.transform.localPosition = p;
        var malla = Object.Instantiate(g.GetComponent<MeshFilter>().sharedMesh);
        Vector3[] v = malla.vertices, n = malla.normals;
        var uv = new Vector2[v.Length];
        for (int i = 0; i < v.Length; i++)
        {
            v[i] = Vector3.Scale(v[i], s);
            Vector3 w = v[i] + p;
            uv[i] = (Mathf.Abs(n[i].x) > 0.5f ? new Vector2(w.z, w.y) : Mathf.Abs(n[i].y) > 0.5f ? new Vector2(w.x, w.z) : new Vector2(w.x, w.y)) / 2.5f;
        }
        malla.vertices = v;
        malla.uv = uv;
        malla.RecalculateBounds();
        malla.RecalculateTangents();
        g.GetComponent<MeshFilter>().sharedMesh = malla;
        g.GetComponent<BoxCollider>().size = s;
        g.GetComponent<Renderer>().sharedMaterial = m;
        return g.transform;
    }

    // ---------- Recursos ----------
    static void Materiales()
    {
        pared = Mat("pared", "pared", "pared_n", Color.white, 0.12f);
        hormigon = Mat("hormigon", "hormigon", "hormigon_n", Color.white, 0.15f);
        oxido = Mat("oxido", "oxido", "oxido_n", Color.white, 0.35f);
        madera = Mat("madera", "madera", "madera_n", Color.white, 0.25f);
        tela = Mat("tela", "tela", "tela_n", Color.white, 0.02f);
        negro = Mat("negro", null, null, new Color(0.02f, 0.02f, 0.02f), 0.3f);
        blanco = Mat("blanco", "hormigon", null, new Color(1.5f, 1.4f, 1.2f), 0.05f);
        rojo = Mat("rojo", "oxido", null, new Color(1.6f, 0.35f, 0.3f), 0.3f);
        amarillo = Mat("amarillo", null, null, new Color(0.65f, 0.48f, 0.1f), 0.55f);
        azul = Mat("azul", null, null, new Color(0.12f, 0.22f, 0.4f), 0.2f);
        verde = Mat("verde", null, null, new Color(0.15f, 0.3f, 0.15f), 0.2f);
        bombilla = Mat("bombilla", null, null, new Color(1f, 0.8f, 0.5f), 0.5f);
        bombilla.EnableKeyword("_EMISSION");
        bombilla.SetColor("_EmissionColor", new Color(1f, 0.75f, 0.45f) * 3f);
    }

    static Material Mat(string nombre, string textura, string normal, Color color, float brillo)
    {
        string ruta = SALIDA + "/" + nombre + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m) return m;
        bool urp = GraphicsSettings.currentRenderPipeline != null;
        m = new Material(Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard"));
        m.SetColor(urp ? "_BaseColor" : "_Color", color);
        m.SetFloat(urp ? "_Smoothness" : "_Glossiness", brillo);
        if (textura != null) m.SetTexture(urp ? "_BaseMap" : "_MainTex", Imagen(textura));
        if (normal != null)
        {
            m.SetTexture("_BumpMap", Imagen(normal, true));
            m.EnableKeyword("_NORMALMAP");
        }
        AssetDatabase.CreateAsset(m, ruta);
        return m;
    }

    static string Buscar(string nombre, string tipo)
    {
        foreach (string guid in AssetDatabase.FindAssets("bk_" + nombre + " t:" + tipo))
        {
            string ruta = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(ruta) == "bk_" + nombre) return ruta;
        }
        throw new FileNotFoundException("Falta en Assets el archivo bk_" + nombre);
    }

    static Texture2D Imagen(string nombre, bool normal = false)
    {
        string ruta = Buscar(nombre, "Texture2D");
        var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
        if (normal && imp.textureType != TextureImporterType.NormalMap)
        {
            imp.textureType = TextureImporterType.NormalMap;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
    }

    static AudioClip Sonido(string nombre) => AssetDatabase.LoadAssetAtPath<AudioClip>(Buscar(nombre, "AudioClip"));
}
