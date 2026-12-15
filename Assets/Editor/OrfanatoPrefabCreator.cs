#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// COLOCAR EN: Assets/Editor/OrfanatoPrefabCreator.cs
///
/// Menu Orfanato:
///  - Crear prefabs de cuadros terrorificos: genera 3 cuadros procedurales y sus 3 versiones "reveal".
///  - Cuadro desde imagen...: ventana para crear un prefab con TU pintura. Alinea los dos circulos
///    rojos con los ojos de la imagen; en el prefab, esa zona se recorta y los ojos 3D quedan
///    hundidos en la cuenca (no puestos por encima) y siguen al jugador.
/// Todo se guarda en Assets/Orfanato/Prefabs.
/// </summary>
public static class OrfanatoPrefabCreator
{
    private const string Root = "Assets/Orfanato";
    private const string Folder = "Assets/Orfanato/Prefabs";

    private static readonly string[] Names = { "Nina", "Monja", "Figura" };

    [MenuItem("Orfanato/Crear prefabs de cuadros terrorificos")]
    public static void CreateAll()
    {
        EnsureFolder(Root);
        EnsureFolder(Folder);

        GameObject temp = new GameObject("__OrfanatoPrefabTemp");
        List<GameObject> normal = new List<GameObject>();
        List<GameObject> reveal = new List<GameObject>();

        try
        {
            MazePathBuilder_Orfanato builder = temp.AddComponent<MazePathBuilder_Orfanato>();
            for (int v = 0; v < 3; v++)
                normal.Add(MakePrefab(builder, v, false, null, Vector3.zero, "Cuadro_" + Names[v]));
            for (int v = 0; v < 3; v++)
                reveal.Add(MakePrefab(builder, v, true, null, Vector3.zero, "CuadroReveal_" + Names[v]));
        }
        finally
        {
            Object.DestroyImmediate(temp);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        bool assigned = AssignToSelected(normal.ToArray(), reveal.ToArray());
        EditorUtility.DisplayDialog("Orfanato",
            "Prefabs creados en " + Folder + ".\n\n" +
            (assigned
                ? "Se han asignado a Wall Decorations y Portrait Reveal Prefabs del MazePathBuilder seleccionado."
                : "Arrastra los Cuadro_* a Wall Decorations y los CuadroReveal_* a Portrait Reveal Prefabs " +
                  "(en el mismo orden) del MazePathBuilder_Orfanato."),
            "OK");
    }

    /// <summary>Crea el prefab de un cuadro con una pintura propia. Devuelve el prefab.</summary>
    public static GameObject CreateFromTexture(Texture2D tex, Vector3 eyes, float canvasHeight, bool reveal)
    {
        EnsureFolder(Root);
        EnsureFolder(Folder);

        GameObject temp = new GameObject("__OrfanatoPrefabTemp");
        GameObject prefab = null;
        try
        {
            MazePathBuilder_Orfanato builder = temp.AddComponent<MazePathBuilder_Orfanato>();
            float aspect = tex.height > 0 ? (float)tex.width / tex.height : 0.77f;
            builder.generatedPortraitSize = new Vector2(canvasHeight * aspect, canvasHeight);
            prefab = MakePrefab(builder, 0, reveal, tex, eyes,
                                (reveal ? "CuadroReveal_" : "Cuadro_") + tex.name);
        }
        finally
        {
            Object.DestroyImmediate(temp);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return prefab;
    }

    // ------------------------------------------------------------------

    private static GameObject MakePrefab(MazePathBuilder_Orfanato builder, int variant,
                                         bool reveal, Texture2D tex, Vector3 eyes, string prefabName)
    {
        GameObject go = builder.GeneratePortraitForPrefab(variant, reveal, tex, eyes);
        go.name = prefabName;

        // Los assets generados (mallas, materiales, texturas) se guardan junto al prefab.
        string assetFolder = Folder + "/" + prefabName + "_Assets";
        if (AssetDatabase.IsValidFolder(assetFolder)) AssetDatabase.DeleteAsset(assetFolder);
        AssetDatabase.CreateFolder(Folder, prefabName + "_Assets");
        PersistAssets(go, assetFolder, prefabName);

        string path = Folder + "/" + prefabName + ".prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    private static void PersistAssets(GameObject go, string folder, string prefix)
    {
        HashSet<Object> done = new HashSet<Object>();
        int n = 0;

        foreach (MeshFilter mf in go.GetComponentsInChildren<MeshFilter>(true))
        {
            Mesh m = mf.sharedMesh;
            if (m == null || done.Contains(m)) continue;
            if (!string.IsNullOrEmpty(AssetDatabase.GetAssetPath(m))) continue; // mallas integradas de Unity
            done.Add(m);
            AssetDatabase.CreateAsset(m, folder + "/" + prefix + "_mesh" + (n++) + ".asset");
        }

        foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
        {
            foreach (Material mat in r.sharedMaterials)
            {
                if (mat == null || done.Contains(mat)) continue;
                if (!string.IsNullOrEmpty(AssetDatabase.GetAssetPath(mat))) continue;
                done.Add(mat);

                foreach (string prop in mat.GetTexturePropertyNames())
                {
                    Texture t = mat.GetTexture(prop);
                    if (t == null || done.Contains(t)) continue;
                    if (!(t is Texture2D)) continue;
                    if (!string.IsNullOrEmpty(AssetDatabase.GetAssetPath(t))) continue;
                    done.Add(t);
                    AssetDatabase.CreateAsset(t, folder + "/" + prefix + "_tex" + (n++) + ".asset");
                }

                AssetDatabase.CreateAsset(mat, folder + "/" + prefix + "_mat" + (n++) + ".mat");
            }
        }
    }

    private static bool AssignToSelected(GameObject[] normal, GameObject[] reveal)
    {
        GameObject sel = Selection.activeGameObject;
        if (sel == null) return false;
        MazePathBuilder_Orfanato b = sel.GetComponent<MazePathBuilder_Orfanato>();
        if (b == null) return false;

        Undo.RecordObject(b, "Asignar prefabs de cuadros");
        b.wallDecorations = normal;
        b.portraitRevealPrefabs = reveal;
        EditorUtility.SetDirty(b);
        return true;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        string leaf = System.IO.Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, leaf);
    }
}

/// <summary>
/// Ventana para crear un cuadro con tu propia imagen: alinea los circulos rojos con los ojos
/// pintados y pulsa "Crear prefab".
/// </summary>
public class OrfanatoPortraitWindow : EditorWindow
{
    private Texture2D tex;
    private float eyeX = 0.07f;          // separacion de cada ojo desde el centro (fraccion del ancho)
    private float eyeY = 0.60f;          // altura (0 abajo, 1 arriba)
    private float eyeDiameter = 0.085f;  // metros
    private float canvasHeight = 1.3f;   // metros
    private bool revealVersion = false;

    [MenuItem("Orfanato/Cuadro desde imagen...")]
    public static void Open()
    {
        OrfanatoPortraitWindow w = GetWindow<OrfanatoPortraitWindow>("Cuadro desde imagen");
        w.minSize = new Vector2(380f, 620f);
        if (Selection.activeObject is Texture2D t) w.tex = t;
    }

    private void OnGUI()
    {
        EditorGUILayout.Space(4f);
        tex = (Texture2D)EditorGUILayout.ObjectField("Imagen (pintura)", tex, typeof(Texture2D), false);
        eyeX = EditorGUILayout.Slider("Separacion de ojos (x)", eyeX, 0.01f, 0.45f);
        eyeY = EditorGUILayout.Slider("Altura de ojos (y)", eyeY, 0.05f, 0.95f);
        eyeDiameter = EditorGUILayout.Slider("Diametro del ojo (m)", eyeDiameter, 0.02f, 0.25f);
        canvasHeight = EditorGUILayout.Slider("Altura del cuadro (m)", canvasHeight, 0.5f, 2.5f);
        revealVersion = EditorGUILayout.Toggle("Version 'reveal' (ojos rojos)", revealVersion);

        if (tex != null)
        {
            float aspect = tex.height > 0 ? (float)tex.width / tex.height : 0.77f;
            float maxW = position.width - 20f;
            float maxH = Mathf.Max(120f, position.height - 270f);
            float drawH = Mathf.Min(maxH, maxW / aspect);
            float drawW = drawH * aspect;

            Rect r = GUILayoutUtility.GetRect(drawW, drawH, GUILayout.ExpandWidth(false));
            GUI.DrawTexture(r, tex, ScaleMode.StretchToFill);

            float canvasW = canvasHeight * aspect;
            float radius = (eyeDiameter / canvasW) * r.width * 0.5f;
            float cy = r.yMax - eyeY * r.height;
            Vector3 c1 = new Vector3(r.center.x - eyeX * r.width, cy, 0f);
            Vector3 c2 = new Vector3(r.center.x + eyeX * r.width, cy, 0f);

            Handles.BeginGUI();
            Handles.color = Color.red;
            Handles.DrawWireDisc(c1, Vector3.forward, radius);
            Handles.DrawWireDisc(c2, Vector3.forward, radius);
            Handles.DrawLine(c1 + Vector3.left * 3f, c1 + Vector3.right * 3f);
            Handles.DrawLine(c2 + Vector3.left * 3f, c2 + Vector3.right * 3f);
            Handles.EndGUI();
        }

        EditorGUILayout.HelpBox(
            "Mueve los sliders hasta que los dos circulos rojos queden sobre los ojos de la imagen. " +
            "En el cuadro, esa zona se recorta y los ojos 3D quedan hundidos en la cuenca.",
            MessageType.Info);

        using (new EditorGUI.DisabledScope(tex == null))
        {
            if (GUILayout.Button("Crear prefab", GUILayout.Height(28f)))
            {
                GameObject prefab = OrfanatoPrefabCreator.CreateFromTexture(
                    tex, new Vector3(eyeX, eyeY, eyeDiameter), canvasHeight, revealVersion);
                Selection.activeObject = prefab;
                EditorGUIUtility.PingObject(prefab);
            }

            if (GUILayout.Button("Copiar valores de ojos (x, y, diametro)"))
            {
                EditorGUIUtility.systemCopyBuffer =
                    eyeX.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) + ", " +
                    eyeY.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) + ", " +
                    eyeDiameter.ToString("F3", System.Globalization.CultureInfo.InvariantCulture);
            }
        }
    }
}
#endif