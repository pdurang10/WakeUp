using System.Reflection;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;

// Tools > Conectar bunker al inventario. Crea las fichas de la moneda y la llave y las asigna.
public static class ConectarInventario
{
    const string Carpeta = "Assets/_WakeUp/Resources/Bunker";

    const string Modelos = "Assets/_WakeUp/ModelosBunker";

    static readonly string[] Nombres =
    {
        "Rupia de la India", "10 francos franceses", "1 franco francés", "Franco de Charles de Gaulle",
        "200 pesos colombianos", "Rupia de Indonesia plateada", "Rupia de Indonesia dorada", "Dólar de Hong Kong",
        "Grosz polaco de 1999", "Grosz polaco de 2001", "2 eslotis polacos", "Céntimo sudafricano de 2001",
        "Céntimos sudafricanos de 1998", "Céntimos sudafricanos de 2002", "10 groschen austríacos", "Chelines austríacos",
        "1 euro finlandés", "2 euros finlandeses", "1 marco finlandés", "50 won coreanos",
        "10 won coreanos", "100 won coreanos", "500 won coreanos", "50 francos belgas",
        "Franco belga de Alberto II", "Franco belga de Balduino", "5 centavos cubanos", "10 centavos cubanos",
        "25 centavos cubanos"
    };

    static Material CrearMaterial(string nombre, Color color, Texture2D textura, float metal, float brillo)
    {
        string ruta = Carpeta + "/" + nombre + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (!m)
        {
            // el material por defecto usa el shader de tu proyecto (URP o Built-in)
            var muestra = GameObject.CreatePrimitive(PrimitiveType.Cube);
            m = new Material(muestra.GetComponent<Renderer>().sharedMaterial);
            Object.DestroyImmediate(muestra);
            AssetDatabase.CreateAsset(m, ruta);
        }
        m.color = color;
        m.mainTexture = textura;
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", textura);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        m.SetFloat("_Metallic", metal);
        m.SetFloat("_Smoothness", brillo);
        m.SetFloat("_Glossiness", brillo);
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject Modelo(string ruta, string nombre, Material material, Vector3 giro)
    {
        var origen = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        if (!origen) throw new System.IO.FileNotFoundException("Falta el modelo " + ruta);
        var raiz = new GameObject(nombre);
        var m = Object.Instantiate(origen, raiz.transform);
        m.transform.localRotation = Quaternion.Euler(giro);
        foreach (var r in m.GetComponentsInChildren<Renderer>()) r.sharedMaterial = material;
        return Prefab(raiz);
    }

    static Sprite Icono(string nombre)
    {
        string ruta = Modelos + "/Iconos/" + nombre + ".png";
        var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
        if (imp.textureType != TextureImporterType.Sprite || imp.spriteImportMode != SpriteImportMode.Single)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.alphaIsTransparency = true;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
    }

    [MenuItem("Tools/Conectar bunker al inventario")]
    static void Conectar()
    {
        var reguero = Object.FindFirstObjectByType<RegueroMonedas>();
        var llave = Object.FindFirstObjectByType<LlaveFinal>();
        var salida = Object.FindFirstObjectByType<SalidaBunker>();
        if (!reguero || !llave || !salida) { Debug.LogError("Falta el reguero o el bunker en la escena."); return; }
        Crear("Assets/_WakeUp"); Crear("Assets/_WakeUp/Resources"); Crear(Carpeta);

        if (!AssetDatabase.IsValidFolder(Modelos)) { Debug.LogError("Copia la carpeta ModelosBunker en Assets/_WakeUp."); return; }

        // las 29 monedas: material, prefab, icono y ficha
        var matMonedas = CrearMaterial("Monedas", Color.white, AssetDatabase.LoadAssetAtPath<Texture2D>(Modelos + "/monedas.png"), 0.3f, 0.45f);
        var fichas = new HorrorItemData[Nombres.Length];
        for (int i = 0; i < Nombres.Length; i++)
        {
            string id = "moneda_" + i.ToString("00");
            var prefab = Modelo(Modelos + "/Monedas/" + id + ".obj", "Moneda_" + i.ToString("00"), matMonedas, Vector3.zero);
            fichas[i] = Ficha("Moneda_" + i.ToString("00"), id, Nombres[i], HorrorItemCategory.Collectibles,
                "Moneda extranjera: " + Nombres[i] + ".", "Alguien las dejó en el suelo para que las siguieras. " + Nombres[i] + ".",
                prefab, Icono(id));
        }

        // la llave
        var oxido = CrearMaterial("Llave", new Color(0.55f, 0.38f, 0.2f), null, 0.8f, 0.4f);
        var llavePrefab = Modelo(Modelos + "/llave.obj", "LlaveVista", oxido, Vector3.zero);
        var fichaLlave = Ficha("LlaveBunker", "llave_bunker", "Llave del búnker", HorrorItemCategory.KeyItems,
            "Pesada y oxidada.", "En la etiqueta, con letra de niño: «la de salir».", llavePrefab, Icono("llave"));

        // cambia la llave provisional del despacho por tu modelo, tumbada sobre la mesa
        for (int i = llave.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(llave.transform.GetChild(i).gameObject);
        var enMesa = (GameObject)Object.Instantiate(llavePrefab, llave.transform);
        enMesa.transform.localPosition = Vector3.zero;
        enMesa.transform.localRotation = Quaternion.Euler(90f, 65f, 0f);
        enMesa.transform.localScale = Vector3.one * 0.22f;
        var caja = llave.GetComponent<BoxCollider>();
        if (!caja) caja = llave.gameObject.AddComponent<BoxCollider>();
        caja.center = Vector3.zero;
        caja.size = new Vector3(0.24f, 0.08f, 0.16f);

        // quita la moneda genérica de la versión anterior
        AssetDatabase.DeleteAsset(Carpeta + "/MonedaAntigua.asset");
        AssetDatabase.DeleteAsset(Carpeta + "/MonedaVista.prefab");

        reguero.monedas = fichas;
        reguero.monedaItem = null;
        llave.llaveItem = fichaLlave;
        salida.llaveItem = fichaLlave;

        // la compuerta acepta la llave con F
        var r = salida.GetComponent<HorrorItemReceiver>();
        if (!r)
        {
            r = salida.gameObject.AddComponent<HorrorItemReceiver>();
            var evento = new UnityEvent();
            UnityEventTools.AddPersistentListener(evento, salida.Salir);
            Poner(r, "alUsar", evento);
        }
        Poner(r, "objetoNecesario", fichaLlave);
        Poner(r, "distancia", 2.5f);
        Poner(r, "soloUnaVez", false);

        foreach (Object o in new Object[] { reguero, llave, salida, r }) EditorUtility.SetDirty(o);
        EditorSceneManager.MarkAllScenesDirty();
        AssetDatabase.SaveAssets();
        Debug.Log("Bunker conectado al inventario.");
    }

    [MenuItem("Tools/Borrar coleccionables guardados")]
    static void Borrar() => HorrorInventory.ClearPersistentCollectibles();

    static void Poner(object destino, string campo, object valor) =>
        typeof(HorrorItemReceiver).GetField(campo, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(destino, valor);

    static void Crear(string ruta)
    {
        if (AssetDatabase.IsValidFolder(ruta)) return;
        int i = ruta.LastIndexOf('/');
        AssetDatabase.CreateFolder(ruta.Substring(0, i), ruta.Substring(i + 1));
    }

    static GameObject Prefab(GameObject temporal)
    {
        var p = PrefabUtility.SaveAsPrefabAsset(temporal, Carpeta + "/" + temporal.name + ".prefab");
        Object.DestroyImmediate(temporal);
        return p;
    }

    static HorrorItemData Ficha(string archivo, string id, string nombre, HorrorItemCategory categoria,
                                string corta, string larga, GameObject modelo, Sprite icono)
    {
        string ruta = Carpeta + "/" + archivo + ".asset";
        var d = AssetDatabase.LoadAssetAtPath<HorrorItemData>(ruta);
        if (!d)
        {
            d = ScriptableObject.CreateInstance<HorrorItemData>();
            AssetDatabase.CreateAsset(d, ruta);
            d.itemId = id; d.displayName = nombre; d.category = categoria;
            d.shortDescription = corta; d.inspectionText = larga; d.loreText = larga;
        }
        d.inspectionPrefab = modelo;
        d.inventoryIcon = icono;
        EditorUtility.SetDirty(d);
        return d;
    }
}
