// Guarda este archivo en Assets/Editor/.
// Uso: arrastra arcade_unit a la escena, selecciónalo y ve a Tools > Aplicar materiales Duck Hunt.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class TexturasDuckHunt
{
    const string SALIDA = "Assets/DuckHuntMateriales";
    const string P = "Material__25_";
    const bool USAR_METALLIC = true; // ponlo en false si los laterales se ven apagados

    [MenuItem("Tools/Aplicar materiales Duck Hunt")]
    static void Aplicar()
    {
        GameObject raiz = Selection.activeGameObject;
        if (raiz == null) { Debug.LogError("Selecciona la máquina en la jerarquía."); return; }
        if (!AssetDatabase.IsValidFolder(SALIDA))
            AssetDatabase.CreateFolder("Assets", "DuckHuntMateriales");

        bool urp = GraphicsSettings.currentRenderPipeline != null;
        Material opaco = Opaco(urp);
        Material cristal = Cristal(urp);
        Texture2D opacidad = Leer("opacity");

        foreach (Renderer r in raiz.GetComponentsInChildren<Renderer>(true))
        {
            var filtro = r.GetComponent<MeshFilter>();
            var skin = r as SkinnedMeshRenderer;
            Mesh malla = skin ? skin.sharedMesh : filtro ? filtro.sharedMesh : null;
            if (malla == null) continue;
            if (AssetDatabase.GetAssetPath(malla).StartsWith(SALIDA)) continue; // ya separada

            // Separa los triángulos opacos de los transparentes según el mapa de opacidad
            Vector2[] uv = malla.uv;
            var solidos = new List<int>();
            var vidrio = new List<int>();
            int[] t = malla.triangles;
            for (int i = 0; i < t.Length; i += 3)
            {
                bool transparente = false;
                if (uv.Length > 0)
                {
                    Vector2 c = (uv[t[i]] + uv[t[i + 1]] + uv[t[i + 2]]) / 3f;
                    transparente = opacidad.GetPixelBilinear(c.x, c.y).r < 0.5f;
                }
                List<int> destino = transparente ? vidrio : solidos;
                destino.Add(t[i]); destino.Add(t[i + 1]); destino.Add(t[i + 2]);
            }

            Undo.RecordObject(r, "Materiales Duck Hunt");
            if (vidrio.Count == 0) r.sharedMaterials = new[] { opaco };
            else if (solidos.Count == 0) r.sharedMaterials = new[] { cristal };
            else
            {
                Mesh nueva = Object.Instantiate(malla);
                nueva.subMeshCount = 2;
                nueva.SetTriangles(solidos, 0);
                nueva.SetTriangles(vidrio, 1);
                AssetDatabase.CreateAsset(nueva,
                    AssetDatabase.GenerateUniqueAssetPath(SALIDA + "/malla_cristal.asset"));
                if (skin) skin.sharedMesh = nueva;
                else { Undo.RecordObject(filtro, "Materiales Duck Hunt"); filtro.sharedMesh = nueva; }
                r.sharedMaterials = new[] { opaco, cristal };
                if (filtro) PrefabUtility.RecordPrefabInstancePropertyModifications(filtro);
            }
            PrefabUtility.RecordPrefabInstancePropertyModifications(r);
        }
        Object.DestroyImmediate(opacidad);
        AssetDatabase.SaveAssets();
        Debug.Log("Materiales aplicados.");
    }

    static Material Nuevo(bool urp, string nombre)
    {
        var m = new Material(Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard"));
        AssetDatabase.CreateAsset(m, AssetDatabase.GenerateUniqueAssetPath(SALIDA + "/" + nombre + ".mat"));
        return m;
    }

    static Material Opaco(bool urp)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(SALIDA + "/DuckHunt.mat");
        if (m != null) return m;

        // Unity quiere metallic en RGB y smoothness (1 - roughness) en el alfa
        Texture2D metal = Leer("metallic"), rough = Leer("roughness");
        Color32[] a = metal.GetPixels32(), b = rough.GetPixels32();
        for (int i = 0; i < a.Length; i++)
        {
            if (!USAR_METALLIC) a[i].r = a[i].g = a[i].b = 0;
            a[i].a = (byte)(255 - b[i].r);
        }
        Texture2D metalSmooth = Guardar(a, metal.width, metal.height, "metalSmooth", false);
        Object.DestroyImmediate(metal);
        Object.DestroyImmediate(rough);

        m = Nuevo(urp, "DuckHunt");
        m.SetTexture(urp ? "_BaseMap" : "_MainTex", Textura("albedo", true));
        m.SetTexture("_BumpMap", Textura("normal", false, true));
        m.EnableKeyword("_NORMALMAP");
        m.SetTexture("_OcclusionMap", Textura("AO", false));
        m.EnableKeyword("_OCCLUSIONMAP");
        m.SetTexture("_MetallicGlossMap", metalSmooth);
        m.EnableKeyword(urp ? "_METALLICSPECGLOSSMAP" : "_METALLICGLOSSMAP");
        m.SetFloat(urp ? "_Smoothness" : "_GlossMapScale", 1f);
        m.SetTexture("_EmissionMap", Textura("emissive", true));
        m.SetColor("_EmissionColor", Color.white * 1.5f);
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
        return m;
    }

    static Material Cristal(bool urp)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(SALIDA + "/DuckHuntCristal.mat");
        if (m != null) return m;

        Texture2D color = Leer("albedo"), alfa = Leer("opacity");
        Color32[] a = color.GetPixels32(), b = alfa.GetPixels32();
        for (int i = 0; i < a.Length; i++) a[i].a = b[i].r;
        Texture2D tex = Guardar(a, color.width, color.height, "cristal", true);
        Object.DestroyImmediate(color);
        Object.DestroyImmediate(alfa);

        m = Nuevo(urp, "DuckHuntCristal");
        m.SetTexture(urp ? "_BaseMap" : "_MainTex", tex);
        m.SetFloat(urp ? "_Smoothness" : "_Glossiness", 0.9f);
        m.SetFloat(urp ? "_Surface" : "_Mode", urp ? 1f : 2f);
        m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword(urp ? "_SURFACE_TYPE_TRANSPARENT" : "_ALPHABLEND_ON");
        if (urp) m.SetShaderPassEnabled("ShadowCaster", false);
        m.renderQueue = (int)RenderQueue.Transparent;
        return m;
    }

    // Busca una textura cuyo nombre contenga "25" y el tipo de mapa (ignora barras, espacios y mayúsculas)
    static string Ruta(string mapa)
    {
        string clave = mapa == "metallic" ? "metal" : mapa == "emissive" ? "emiss" : mapa.ToLowerInvariant();
        var vistas = new List<string>();
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets" }))
        {
            string ruta = AssetDatabase.GUIDToAssetPath(guid);
            if (ruta.StartsWith(SALIDA)) continue;
            string nombre = Path.GetFileNameWithoutExtension(ruta).Replace("_", "").Replace(" ", "").ToLowerInvariant();
            if (!nombre.Contains("25")) continue;
            vistas.Add(ruta);
            // se busca después del "25" para no confundir "ao" con otras partes del nombre
            if (nombre.Substring(nombre.IndexOf("25") + 2).Contains(clave)) return ruta;
        }
        throw new FileNotFoundException("Falta el mapa '" + mapa + "'. Texturas con '25' que veo en Assets:\n" +
            (vistas.Count > 0 ? string.Join("\n", vistas) : "ninguna"));
    }

    static Texture2D Leer(string mapa)
    {
        var t = new Texture2D(2, 2);
        t.LoadImage(File.ReadAllBytes(Ruta(mapa)));
        return t;
    }

    static Texture2D Textura(string mapa, bool color, bool normal = false)
    {
        string ruta = Ruta(mapa);
        var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
        imp.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        if (!normal) imp.sRGBTexture = color;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
    }

    static Texture2D Guardar(Color32[] pixeles, int ancho, int alto, string nombre, bool color)
    {
        var t = new Texture2D(ancho, alto, TextureFormat.RGBA32, false);
        t.SetPixels32(pixeles);
        string ruta = SALIDA + "/" + nombre + ".png";
        File.WriteAllBytes(ruta, t.EncodeToPNG());
        Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(ruta);
        var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
        imp.sRGBTexture = color;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
    }
}