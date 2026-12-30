// Guarda este archivo en Assets/_WakeUp/Scripts/Editor/.
// Uso: selecciona la máquina en la jerarquía y ve a Tools > Preparar animación arcade.
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class PrepararAnimacionArcade
{
    [MenuItem("Tools/Preparar animación arcade")]
    static void Preparar()
    {
        GameObject raiz = Selection.activeGameObject;
        MeshFilter f = raiz ? raiz.GetComponentInChildren<MeshFilter>(true) : null;
        SkinnedMeshRenderer s = raiz ? raiz.GetComponentInChildren<SkinnedMeshRenderer>(true) : null;
        Mesh malla = f ? f.sharedMesh : s ? s.sharedMesh : null;
        if (!malla || EditorApplication.isPlaying)
        {
            Debug.LogError("Sal del modo Play y selecciona la máquina.");
            return;
        }

        string fbx = AssetDatabase.GetAssetPath(malla);
        var imp = AssetImporter.GetAtPath(fbx) as ModelImporter;
        if (imp == null) { Debug.LogError("No encuentro el FBX."); return; }

        imp.animationType = ModelImporterAnimationType.Generic;
        imp.importAnimation = true;
        imp.animationCompression = ModelImporterAnimationCompression.Off;
        ModelImporterClipAnimation[] clips = imp.defaultClipAnimations;
        foreach (var c in clips) c.loopTime = true;
        imp.clipAnimations = clips;
        imp.SaveAndReimport();

        AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>()
            .FirstOrDefault(c => !c.name.StartsWith("__preview__"));
        if (!clip) { Debug.LogError("El FBX no tiene animación."); return; }

        string ruta = "Assets/ArcadeZombi.controller";
        var control = AssetDatabase.LoadAssetAtPath<AnimatorController>(ruta);
        if (!control) control = AnimatorController.CreateAnimatorControllerAtPathWithClip(ruta, clip);

        Animator anim = raiz.GetComponent<Animator>();
        if (!anim) anim = Undo.AddComponent<Animator>(raiz);
        anim.runtimeAnimatorController = control;
        anim.applyRootMotion = false;
        PrefabUtility.RecordPrefabInstancePropertyModifications(anim);

        foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);

        Debug.Log("Animación lista: " + clip.name);
    }
}
