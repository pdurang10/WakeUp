using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Random = UnityEngine.Random;

/// <summary>
/// Ambiente de orfanato abandonado: madera vieja, expediente amarillento, fotos,
/// dibujos infantiles, telarañas, caja de música, sangre y susurros. Funciona en pausa.
/// </summary>
public class HorrorInventoryAtmosphere : MonoBehaviour
{
    [SerializeField] private RawImage vignette;
    [SerializeField] private RawImage grain;
    [SerializeField] private TMP_Text title;

    [Header("Efectos")]
    [Tooltip("Quita apagones y susurros (jugadores fotosensibles).")]
    [SerializeField] private bool reducirParpadeos = false;
    [SerializeField] private bool sangre = true;
    [SerializeField, Range(0f, 1f)] private float volumenLatido = 0.5f;
    [SerializeField] private float letrasPorSegundo = 45f;
    [SerializeField] private string[] susurrosInfantiles =
        { "JUEGA CONMIGO", "MAMÁ NO VA A VOLVER", "NO APAGUES LA LUZ", "CUENTA HASTA DIEZ" };

    [Header("Orfanato")]
    [SerializeField] private string titulo = "O R F A N A T O";
    [SerializeField, Range(0f, 1f)] private float volumenCajaMusica = 0.35f;

    private const float Beat = 1.15f;
    private static readonly Color Blood = new Color(0.36f, 0.005f, 0.015f, 0.95f);

    private class Drip { public RectTransform stem, drop; public float delay, length, speed, width; }

    private readonly List<Drip> drips = new List<Drip>();
    private readonly List<UnityEngine.Object> generated = new List<UnityEngine.Object>();
    private RawImage hand;
    private Transform slots;
    private Image darkness;
    private TMP_Text whisper, lore;
    private AudioSource heart, music;
    private AudioClip heartClip;
    private Texture2D paperTexture;
    private Sprite paper, wood;
    private string originalTitle, lastLore;
    private float openedAt, nextFlicker, flickerStart, nextGlitch, glitchEnd, typed;

    private void Awake()
    {
        if (title != null) originalTitle = title.text = titulo;
        Transform l = transform.Find("Info/LoreScroll/Lore");
        if (l != null) lore = l.GetComponent<TMP_Text>();
        slots = transform.Find("ItemStrip/Slots");

        // Fuera el grano de televisión antigua.
        if (grain != null) grain.gameObject.SetActive(false);
        if (vignette != null)
        {
            vignette.texture = Radial(new Color(0.025f, 0.018f, 0.01f), 0.55f, 0.92f);
            vignette.color = Color.white;
        }

        DecorateRoom();
        BuildOverlays();
        BuildAudio();
    }

    private void BuildOverlays()
    {
        RectTransform layer = NewRect("Gore", transform, Vector2.zero, Vector2.one);
        if (vignette != null) layer.SetSiblingIndex(vignette.transform.GetSiblingIndex());

        if (sangre)
        {
            Picture("TopBlood", layer, Make(512, 64, TextureWrapMode.Clamp, (x, y) =>
            {
                float depth = 5f + Mathf.PerlinNoise(x * 0.035f, 0.3f) * 18f;
                return new Color(Blood.r, Blood.g, Blood.b, Mathf.Clamp01(depth - (63 - y)));
            }), new Vector2(0, 0.945f), Vector2.one);

            Texture2D dropTexture = Make(32, 32, TextureWrapMode.Clamp, (x, y) =>
                new Color(1, 1, 1, Mathf.Clamp01(15f - Vector2.Distance(new Vector2(x, y), new Vector2(15.5f, 15.5f)))));

            for (int i = 0; i < 9; i++)
            {
                Vector2 anchor = new Vector2((i + Random.Range(0.1f, 0.9f)) / 9f, 1f);
                float width = Random.Range(3f, 8f);

                RectTransform stem = NewRect("Drip", layer, anchor, anchor);
                stem.pivot = new Vector2(0.5f, 1f);
                Image image = stem.gameObject.AddComponent<Image>();
                image.color = Blood;
                image.raycastTarget = false;

                RawImage drop = Picture("Drop", layer, dropTexture, anchor, anchor);
                drop.color = Blood;

                drips.Add(new Drip
                {
                    stem = stem, drop = drop.rectTransform, width = width,
                    delay = Random.Range(0f, 5f), length = Random.Range(35f, 140f), speed = Random.Range(10f, 35f)
                });
            }

            Splat(layer, new Vector2(0.02f, 0.08f), 300);
            Splat(layer, new Vector2(0.66f, 0.01f), 220);

            hand = Picture("Hand", layer, HandPrint(), new Vector2(0.55f, 0.36f), new Vector2(0.55f, 0.36f));
            hand.rectTransform.sizeDelta = new Vector2(300, 300);
        }

        DecorateDetails(layer);

        RectTransform words = NewRect("Whisper", layer, new Vector2(0.1f, 0.4f), new Vector2(0.9f, 0.6f));
        whisper = words.gameObject.AddComponent<TextMeshProUGUI>();
        whisper.alignment = TextAlignmentOptions.Center;
        whisper.fontSize = 96;
        whisper.fontStyle = FontStyles.Bold;
        whisper.color = new Color(0.7f, 0.02f, 0.03f, 0.45f);
        whisper.raycastTarget = false;
        whisper.enabled = false;

        RectTransform dark = NewRect("Darkness", layer, Vector2.zero, Vector2.one);
        darkness = dark.gameObject.AddComponent<Image>();
        darkness.color = Color.clear;
        darkness.raycastTarget = false;
    }

    // ---------- Decorado del orfanato ----------

    private void DecorateRoom()
    {
        wood = ToSprite(Make(512, 512, TextureWrapMode.Clamp, (x, y) =>
        {
            float grainLine = Mathf.PerlinNoise(x * 0.012f, y * 0.16f);
            float shade = 0.65f + grainLine * 0.6f;
            if (y % 102 < 4) shade *= 0.35f; // juntas entre tablones
            return new Color(shade, shade * 0.93f, shade * 0.85f);
        }));

        paperTexture = Make(256, 256, TextureWrapMode.Clamp, (x, y) =>
        {
            float stain = Mathf.PerlinNoise(x * 0.025f + 7f, y * 0.025f + 3f);
            float fibre = Mathf.PerlinNoise(x * 0.3f, y * 0.3f);
            float edge = Mathf.Min(Mathf.Min(x, 255 - x), Mathf.Min(y, 255 - y));
            float shade = 0.9f + fibre * 0.16f - Mathf.Max(0f, stain - 0.55f) * 0.9f;
            shade *= Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(edge / 28f));
            return new Color(shade, shade * 0.94f, shade * 0.8f);
        });
        paper = ToSprite(paperTexture);

        Paint("", wood, new Color(0.11f, 0.075f, 0.045f, 1f));
        Paint("ItemStrip", wood, new Color(0.2f, 0.13f, 0.075f, 1f));
        Paint("Info", paper, new Color(0.76f, 0.69f, 0.54f, 1f));
        for (int i = 0; i < 7; i++)
        {
            Transform tab = transform.Find("Tab_" + i);
            if (tab != null) tab.GetComponent<Image>().sprite = wood;
        }
        Transform frame = transform.Find("ViewerFrame");
        if (frame != null) frame.GetComponent<Image>().color = new Color(0.24f, 0.15f, 0.08f);

        Ink("Info/ItemName", new Color(0.36f, 0.02f, 0.02f));
        Ink("Info/Description", new Color(0.12f, 0.08f, 0.05f));
        Ink("Info/LoreScroll/Lore", new Color(0.22f, 0.13f, 0.08f));
    }

    private void Paint(string path, Sprite sprite, Color color)
    {
        Transform target = path.Length == 0 ? transform : transform.Find(path);
        if (target == null || !target.TryGetComponent(out Image image)) return;
        image.sprite = sprite;
        image.color = color;
    }

    private void Ink(string path, Color color)
    {
        Transform target = transform.Find(path);
        if (target != null) target.GetComponent<TMP_Text>().color = color;
    }

    private Sprite ToSprite(Texture2D texture)
    {
        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.one * 0.5f);
        generated.Add(sprite);
        return sprite;
    }

    // Las casillas se convierten en fotografías viejas, algo torcidas.
    private void DressSlots()
    {
        if (slots == null) return;
        foreach (Transform slot in slots)
        {
            if (!slot.TryGetComponent(out Image image) || image.sprite == paper) continue;
            bool important = image.color.r > image.color.g * 2f;
            image.sprite = paper;
            image.color = important ? new Color(0.8f, 0.5f, 0.42f) : new Color(0.82f, 0.76f, 0.62f);
            slot.localRotation = Quaternion.Euler(0, 0, (slot.GetSiblingIndex() * 37 % 7 - 3) * 0.9f);
            Transform label = slot.Find("Name");
            if (label != null) label.GetComponent<TMP_Text>().color = new Color(0.14f, 0.08f, 0.05f);
            Picture("Tape", slot, paperTexture, new Vector2(0.32f, 0.94f), new Vector2(0.68f, 1.05f))
                .color = new Color(0.65f, 0.55f, 0.3f, 0.8f);
        }
    }

    private void DecorateDetails(Transform layer)
    {
        Color web = new Color(0.8f, 0.8f, 0.76f, 0.3f);
        Texture2D cobweb = Make(256, 256, TextureWrapMode.Clamp, (x, y) =>
        {
            // Telaraña anclada en la esquina superior izquierda.
            float dx = x, dy = 255 - y;
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            float spoke = Mathf.Atan2(dy, dx) / (Mathf.PI / 10f);
            float toSpoke = Mathf.Abs(spoke - Mathf.Round(spoke)) * (Mathf.PI / 10f) * r;
            float sag = Mathf.Sin(Mathf.Repeat(spoke, 1f) * Mathf.PI) * 9f;
            float toRing = Mathf.Abs(Mathf.Repeat(r + sag, 34f) - 17f);
            float a = Mathf.Max(Mathf.Clamp01(1.3f - toSpoke), Mathf.Clamp01(1.2f - toRing));
            return new Color(web.r, web.g, web.b, a * web.a * Mathf.Clamp01((250f - r) / 90f));
        });
        Picture("WebLeft", layer, cobweb, new Vector2(0, 1), new Vector2(0, 1)).rectTransform.sizeDelta = new Vector2(520, 520);
        RawImage right = Picture("WebRight", layer, cobweb, Vector2.one, Vector2.one);
        right.rectTransform.sizeDelta = new Vector2(380, 380);
        right.uvRect = new Rect(1, 0, -1, 1);

        // Dibujo infantil pegado en el visor: niños, y uno tachado.
        float[,] lines =
        {
            { 40,150,40,100 }, { 40,100,25,70 }, { 40,100,55,70 }, { 20,130,60,130 },
            { 95,125,95,90 }, { 95,90,83,65 }, { 95,90,107,65 }, { 78,112,112,112 },
            { 150,175,150,105 }, { 150,105,132,65 }, { 150,105,168,65 }, { 122,148,178,148 },
            { 138,205,164,182 }, { 138,182,166,204 }, { 135,196,168,192 }, { 140,180,160,207 },
            { 15,60,240,55 }, { 190,60,190,125 }, { 235,60,235,125 }, { 185,125,213,165 }, { 213,165,240,125 }
        };
        Vector3[] heads = { new Vector3(40, 168, 18), new Vector3(95, 140, 15), new Vector3(150, 193, 19) };

        Texture2D drawing = Make(256, 256, TextureWrapMode.Clamp, (x, y) =>
        {
            Vector2 p = new Vector2(x + Mathf.PerlinNoise(x * 0.1f, y * 0.1f) * 5f, y);
            float distance = 100f;
            for (int i = 0; i < lines.GetLength(0); i++)
            {
                Vector2 from = new Vector2(lines[i, 0], lines[i, 1]);
                Vector2 line = new Vector2(lines[i, 2], lines[i, 3]) - from;
                float t = Mathf.Clamp01(Vector2.Dot(p - from, line) / line.sqrMagnitude);
                distance = Mathf.Min(distance, Vector2.Distance(p, from + line * t));
            }
            foreach (Vector3 head in heads)
                distance = Mathf.Min(distance, Mathf.Abs(Vector2.Distance(p, new Vector2(head.x, head.y)) - head.z));

            Color baseColor = paperTexture.GetPixel(x, y) * new Color(0.78f, 0.72f, 0.58f);
            baseColor.a = 1f;
            Color crayon = x > 115 && x < 185 && y > 60 ? new Color(0.45f, 0.02f, 0.02f) : new Color(0.1f, 0.08f, 0.1f);
            return Color.Lerp(baseColor, crayon, Mathf.Clamp01(2.8f - distance));
        });
        RawImage note = Picture("Drawing", layer, drawing, new Vector2(0.075f, 0.73f), new Vector2(0.075f, 0.73f));
        note.rectTransform.sizeDelta = new Vector2(190, 170);
        note.rectTransform.localRotation = Quaternion.Euler(0, 0, 7f);

        RectTransform chalk = NewRect("Chalk", layer, new Vector2(0.46f, 0.015f), new Vector2(0.8f, 0.075f));
        TMP_Text writing = chalk.gameObject.AddComponent<TextMeshProUGUI>();
        writing.text = "||||  ||||  |||   ¿quién falta?";
        writing.fontSize = 28;
        writing.fontStyle = FontStyles.Italic;
        writing.alignment = TextAlignmentOptions.Center;
        writing.color = new Color(0.85f, 0.83f, 0.76f, 0.55f);
        writing.raycastTarget = false;
    }

    private void Splat(Transform parent, Vector2 anchor, float size)
    {
        List<Vector3> dots = new List<Vector3> { new Vector3(128, 128, 38) };
        for (int i = 0; i < 90; i++)
        {
            float distance = Random.Range(15f, 120f);
            Vector2 p = new Vector2(128, 128) + Random.insideUnitCircle.normalized * distance;
            dots.Add(new Vector3(p.x, p.y, Random.Range(1.5f, 20f) * (1f - distance / 140f)));
        }

        Texture2D texture = Make(256, 256, TextureWrapMode.Clamp, (x, y) =>
        {
            float a = 0f;
            foreach (Vector3 d in dots)
                a = Mathf.Max(a, Mathf.Clamp01(d.z - Vector2.Distance(new Vector2(x, y), new Vector2(d.x, d.y))));
            return new Color(Blood.r, Blood.g, Blood.b, a * 0.75f);
        });

        Picture("Splat", parent, texture, anchor, anchor).rectTransform.sizeDelta = new Vector2(size, size);
    }

    private Texture2D HandPrint()
    {
        // x1, y1, x2, y2, radio: palma, cuatro dedos y pulgar.
        float[,] parts =
        {
            { 125, 75, 128, 105, 48 },
            { 92, 120, 68, 190, 13 }, { 115, 130, 108, 220, 14 },
            { 140, 130, 148, 222, 14 }, { 162, 120, 185, 195, 13 },
            { 95, 70, 40, 120, 16 }
        };

        return Make(256, 256, TextureWrapMode.Clamp, (x, y) =>
        {
            Vector2 p = new Vector2(x, y);
            float a = 0f;
            for (int i = 0; i < parts.GetLength(0); i++)
            {
                Vector2 from = new Vector2(parts[i, 0], parts[i, 1]);
                Vector2 line = new Vector2(parts[i, 2], parts[i, 3]) - from;
                float t = Mathf.Clamp01(Vector2.Dot(p - from, line) / line.sqrMagnitude);
                a = Mathf.Max(a, Mathf.Clamp01((parts[i, 4] - Vector2.Distance(p, from + line * t)) / 3f));
            }
            float smear = Mathf.Clamp01(Mathf.PerlinNoise(x * 0.06f, y * 0.025f) * 2f - 0.25f);
            return new Color(Blood.r, Blood.g, Blood.b, a * smear);
        });
    }

    private void BuildAudio()
    {
        const int rate = 44100;
        heartClip = Clip("Latido", (int)(rate * Beat), i =>
        {
            float t = i / (float)rate;
            return Thump(t) + Thump(t - 0.28f) * 0.7f;
        });
        // Nana original para caja de música (0 = silencio), ligeramente desafinada.
        float[] notes = { 659, 784, 740, 659, 0, 494, 523, 494, 0, 659, 784, 988, 932, 0, 740, 659, 0, 0 };
        const float step = 0.55f;
        AudioClip lullaby = Clip("Nana", (int)(rate * step * notes.Length), i =>
        {
            float time = i / (float)rate;
            float sum = 0f;
            int current = (int)(time / step);
            for (int n = Mathf.Max(0, current - 3); n <= current && n < notes.Length; n++)
            {
                if (notes[n] <= 0f) continue;
                float t = time - n * step;
                float f = notes[n] * (n % 5 == 3 ? 0.975f : 1f);
                sum += (Mathf.Sin(2f * Mathf.PI * f * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * f * 3.01f * t))
                    * Mathf.Exp(-t * 3f) * Mathf.Min(1f, t * 300f);
            }
            return sum * 0.18f;
        });
        music = NewSource();
        music.clip = lullaby;
        music.loop = true;

        heart = NewSource();
        heart.clip = heartClip;
        heart.loop = true;
    }

    private static float Thump(float t) =>
        t < 0f ? 0f : Mathf.Sin(2f * Mathf.PI * 55f * t) * Mathf.Exp(-t * 16f);

    private AudioSource NewSource()
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.ignoreListenerPause = true;
        return source;
    }

    private AudioClip Clip(string clipName, int samples, Func<int, float> value)
    {
        float[] data = new float[samples];
        for (int i = 0; i < samples; i++) data[i] = value(i);
        AudioClip clip = AudioClip.Create(clipName, samples, 1, 44100, false);
        clip.SetData(data, 0);
        generated.Add(clip);
        return clip;
    }

    private void OnEnable()
    {
        openedAt = Time.unscaledTime;
        nextFlicker = openedAt + Random.Range(3f, 7f);
        flickerStart = -10f;
        nextGlitch = openedAt + Random.Range(5f, 10f);
        glitchEnd = 0f;
        lastLore = null;
        if (heart != null) { heart.volume = volumenLatido * 0.6f; heart.Play(); }
        if (music != null) { music.volume = volumenCajaMusica; music.Play(); }
    }

    private void OnDisable()
    {
        if (heart != null) heart.Stop();
        if (music != null) music.Stop();
        EndGlitch();
    }

    private void Update()
    {
        float now = Time.unscaledTime;
        float open = now - openedAt;
        bool effects = !reducirParpadeos;

        foreach (Drip d in drips)
        {
            float length = Mathf.Clamp((open - d.delay) * d.speed, 0f, d.length);
            d.stem.sizeDelta = new Vector2(d.width, length);
            d.drop.anchoredPosition = new Vector2(0, -length);
            d.drop.sizeDelta = length > 0f ? Vector2.one * d.width * 2f : Vector2.zero;
        }

        if (hand != null)
            hand.color = new Color(1, 1, 1, Mathf.Clamp01((open - 12f) / 8f) * 0.55f);

        // Apagón breve: dos caídas de luz, muy espaciadas.
        if (effects && now >= nextFlicker)
        {
            flickerStart = now;
            nextFlicker = now + Random.Range(7f, 15f);
        }
        float since = now - flickerStart;
        float shade = since < 0.12f ? 0.65f : since > 0.45f && since < 0.65f ? 0.8f : 0f;
        darkness.color = new Color(0, 0, 0, effects ? shade : 0f);

        if (effects && now >= nextGlitch && susurrosInfantiles.Length > 0)
        {
            string text = susurrosInfantiles[Random.Range(0, susurrosInfantiles.Length)];
            whisper.text = text;
            whisper.enabled = true;
            if (title != null) title.text = text;
            glitchEnd = now + 0.6f;
            nextGlitch = now + Random.Range(9f, 18f);
        }
        if (glitchEnd > 0f && now >= glitchEnd) EndGlitch();
    }

    // El texto de las notas aparece letra a letra.
    private void LateUpdate()
    {
        DressSlots();
        if (lore == null) return;
        if (lore.text != lastLore)
        {
            lastLore = lore.text;
            typed = 0f;
        }
        typed += Time.unscaledDeltaTime * letrasPorSegundo;
        lore.maxVisibleCharacters = (int)Mathf.Min(typed, 99999f);
    }

    private void EndGlitch()
    {
        glitchEnd = 0f;
        if (whisper != null) whisper.enabled = false;
        if (title != null && originalTitle != null) title.text = originalTitle;
    }

    private static RectTransform NewRect(string objectName, Transform parent, Vector2 min, Vector2 max)
    {
        RectTransform rt = (RectTransform)new GameObject(objectName, typeof(RectTransform)).transform;
        rt.SetParent(parent, false);
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    private static RawImage Picture(string objectName, Transform parent, Texture texture, Vector2 min, Vector2 max)
    {
        RawImage image = NewRect(objectName, parent, min, max).gameObject.AddComponent<RawImage>();
        image.texture = texture;
        image.raycastTarget = false;
        return image;
    }

    private Texture2D Radial(Color color, float start, float strength) =>
        Make(256, 256, TextureWrapMode.Clamp, (x, y) =>
        {
            float d = new Vector2(x / 127.5f - 1f, y / 127.5f - 1f).magnitude;
            return new Color(color.r, color.g, color.b, Mathf.SmoothStep(0f, strength, (d - start) / 0.8f));
        });

    private Texture2D Make(int width, int height, TextureWrapMode wrap, Func<int, int, Color> pixel)
    {
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { wrapMode = wrap };
        Color[] pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                pixels[y * width + x] = pixel(x, y);
        texture.SetPixels(pixels);
        texture.Apply();
        generated.Add(texture);
        return texture;
    }

    private void OnDestroy()
    {
        foreach (UnityEngine.Object item in generated) Destroy(item);
    }
}