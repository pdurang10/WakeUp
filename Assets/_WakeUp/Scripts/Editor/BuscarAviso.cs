using System.IO;
using UnityEditor;
using UnityEngine;

// Herramienta temporal del editor. Va en una carpeta llamada Editor.
public static class BuscarAviso
{
    [MenuItem("Tools/Buscar aviso Interactuar")]
    static void Buscar()
    {
        int encontrados = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:MonoScript", new[] { "Assets" }))
        {
            string ruta = AssetDatabase.GUIDToAssetPath(guid);
            if (ruta.EndsWith("BuscarAviso.cs") || !File.ReadAllText(ruta).Contains("Interactuar")) continue;
            Debug.Log("AVISO en: " + ruta, AssetDatabase.LoadAssetAtPath<MonoScript>(ruta));
            encontrados++;
        }
        Debug.Log("Búsqueda terminada. Scripts encontrados: " + encontrados);
    }
}
