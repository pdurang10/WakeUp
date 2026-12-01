#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Hace que el botón Play del editor arranque siempre desde la escena del menú principal,
/// aunque tengas abierta otra escena. Va dentro de una carpeta llamada "Editor".
/// Se activa/desactiva en el menú Tools > Jugar siempre desde el menú.
/// </summary>
[InitializeOnLoad]
public static class PlayDesdeMenu
{
    const string NombreEscena = "MenuPrincipal";
    const string ClaveActivo = "PlayDesdeMenu_Activo";
    const string RutaMenu = "Tools/Jugar siempre desde el menú";

    static PlayDesdeMenu()
    {
        EditorApplication.delayCall += Aplicar;
    }

    static bool Activo
    {
        get { return EditorPrefs.GetBool(ClaveActivo, true); }
        set { EditorPrefs.SetBool(ClaveActivo, value); }
    }

    [MenuItem(RutaMenu)]
    static void Alternar()
    {
        Activo = !Activo;
        Aplicar();
    }

    [MenuItem(RutaMenu, true)]
    static bool AlternarValidar()
    {
        Menu.SetChecked(RutaMenu, Activo);
        return true;
    }

    static void Aplicar()
    {
        if (!Activo)
        {
            EditorSceneManager.playModeStartScene = null;
            return;
        }

        foreach (string guid in AssetDatabase.FindAssets("t:Scene " + NombreEscena))
        {
            string ruta = AssetDatabase.GUIDToAssetPath(guid);
            if (System.IO.Path.GetFileNameWithoutExtension(ruta) == NombreEscena)
            {
                EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ruta);
                return;
            }
        }

        Debug.LogWarning("PlayDesdeMenu: no encuentro una escena llamada '" + NombreEscena + "'. " +
                         "Cambia NombreEscena en el script.");
    }
}
#endif
