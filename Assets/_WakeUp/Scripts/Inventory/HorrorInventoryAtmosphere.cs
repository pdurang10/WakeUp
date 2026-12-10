using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>Viñeta, grano de película y parpadeo del título. Funciona en pausa.</summary>
public class HorrorInventoryAtmosphere : MonoBehaviour
{
    [SerializeField] private RawImage vignette;
    [SerializeField] private RawImage grain;
    [SerializeField] private TMP_Text title;
    [SerializeField, Range(0f, 0.2f)] private float grainStrength = 0.06f;

    private float nextGrain;
    private float nextFlicker;

    private void Awake()
    {
        if (vignette != null)
        {
            Texture2D v = MakeTexture(256, (x, y) =>
            {
                float d = new Vector2(x / 127.5f - 1f, y / 127.5f - 1f).magnitude;
                return new Color(0.03f, 0f, 0f, Mathf.SmoothStep(0f, 0.9f, (d - 0.55f) / 0.8f));
            });
            v.wrapMode = TextureWrapMode.Clamp;
            vignette.texture = v;
            vignette.color = Color.white;
        }

        if (grain != null)
        {
            grain.texture = MakeTexture(256, (x, y) => new Color(1f, 1f, 1f, Random.value));
            grain.color = new Color(1f, 1f, 1f, grainStrength);
        }
    }

    private static Texture2D MakeTexture(int size, System.Func<int, int, Color> pixel)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                t.SetPixel(x, y, pixel(x, y));
        t.Apply();
        return t;
    }

    private void Update()
    {
        float now = Time.unscaledTime;
        if (grain != null && now >= nextGrain)
        {
            nextGrain = now + 0.07f;
            grain.uvRect = new Rect(Random.value, Random.value, 7.5f, 4.2f);
        }
        if (title != null && now >= nextFlicker)
        {
            bool dim = title.alpha > 0.9f && Random.value < 0.25f;
            title.alpha = dim ? 0.45f : 1f;
            nextFlicker = now + (dim ? 0.07f : Random.Range(0.1f, 1.2f));
        }
    }
}
