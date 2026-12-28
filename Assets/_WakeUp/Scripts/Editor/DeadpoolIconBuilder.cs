#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

public static class DeadpoolIconBuilder
{
    private const string Folder = "Assets/_WakeUp/Prefabs/Collectibles";
    private const int Size = 512;

    [MenuItem("Tools/Horror Escape Room/Create Deadpool Icon")]
    public static void CreateIcon()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/Deadpool_Collectible.prefab");
        if (prefab == null)
        {
            EditorUtility.DisplayDialog("Error", "Crea primero el prefab en " + Folder, "Aceptar");
            return;
        }

        // Se fotografia lejos de la escena para que no salga nada mas
        Vector3 origin = new Vector3(5000, 5000, 5000);
        GameObject model = Object.Instantiate(prefab, origin, Quaternion.identity);

        Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
        Bounds b = renderers[0].bounds;
        foreach (Renderer r in renderers) b.Encapsulate(r.bounds);

        Camera cam = new GameObject("IconCamera").AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = Mathf.Max(b.extents.x, b.extents.y) * 1.05f;
        cam.transform.position = b.center + Vector3.forward * 10f;
        cam.transform.LookAt(b.center);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.magenta; // color que luego se hace transparente
        cam.allowMSAA = false;
        cam.allowHDR = false;

        Light light = new GameObject("IconLight").AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(25, 160, 0);

        int big = Size * 2;
        RenderTexture rt = new RenderTexture(big, big, 24);
        cam.targetTexture = rt;
        cam.Render();

        RenderTexture.active = rt;
        Texture2D shot = new Texture2D(big, big, TextureFormat.RGBA32, false);
        shot.ReadPixels(new Rect(0, 0, big, big), 0, 0);
        RenderTexture.active = null;

        // Quita el fondo y reduce a la mitad para suavizar los bordes
        Color32[] src = shot.GetPixels32();
        Color32[] dst = new Color32[Size * Size];
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            int red = 0, green = 0, blue = 0, count = 0;
            for (int i = 0; i < 4; i++)
            {
                Color32 c = src[(y * 2 + i / 2) * big + x * 2 + i % 2];
                if (c.r > 250 && c.g < 5 && c.b > 250) continue;
                red += c.r; green += c.g; blue += c.b; count++;
            }
            if (count > 0)
                dst[y * Size + x] = new Color32((byte)(red / count), (byte)(green / count),
                    (byte)(blue / count), (byte)(count * 255 / 4));
        }

        Texture2D icon = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        icon.SetPixels32(dst);
        string path = Folder + "/Deadpool_Icon.png";
        File.WriteAllBytes(path, icon.EncodeToPNG());

        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(shot);
        Object.DestroyImmediate(icon);
        Object.DestroyImmediate(cam.gameObject);
        Object.DestroyImmediate(light.gameObject);
        Object.DestroyImmediate(model);

        AssetDatabase.ImportAsset(path);
        TextureImporter ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.alphaIsTransparency = true;
        ti.SaveAndReimport();

        EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<Sprite>(path));
    }
}
#endif
