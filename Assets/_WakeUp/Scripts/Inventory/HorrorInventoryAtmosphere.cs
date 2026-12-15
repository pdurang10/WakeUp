using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>Nana de caja de música, apagones breves y texto que se escribe solo.</summary>
public class HorrorInventoryAtmosphere : MonoBehaviour
{
    [SerializeField] private Image darkness;
    [SerializeField] private TMP_Text lore;
    [SerializeField] private bool reducirParpadeos = false;
    [SerializeField, Range(0f, 1f)] private float volumenCajaMusica = 0.3f;
    [SerializeField] private float letrasPorSegundo = 150f;

    private AudioSource music;
    private string lastLore;
    private float nextFlicker, flickerStart, typed;

    private void Awake()
    {
        const int rate = 44100;
        const float step = 0.55f;
        float[] notes = { 659, 784, 740, 659, 0, 494, 523, 494, 0, 659, 784, 988, 932, 0, 740, 659, 0, 0 };
        float[] data = new float[(int)(rate * step * notes.Length)];

        for (int i = 0; i < data.Length; i++)
        {
            float time = i / (float)rate;
            int current = (int)(time / step);
            for (int n = Mathf.Max(0, current - 3); n <= current && n < notes.Length; n++)
            {
                if (notes[n] <= 0f) continue;
                float t = time - n * step;
                data[i] += Mathf.Sin(2f * Mathf.PI * notes[n] * t) * Mathf.Exp(-t * 3f)
                    * Mathf.Min(1f, t * 300f) * 0.18f;
            }
        }

        AudioClip clip = AudioClip.Create("Nana", data.Length, 1, rate, false);
        clip.SetData(data, 0);
        music = gameObject.AddComponent<AudioSource>();
        music.clip = clip;
        music.loop = true;
        music.playOnAwake = false;
        music.ignoreListenerPause = true;
    }

    private void OnEnable()
    {
        nextFlicker = Time.unscaledTime + Random.Range(4f, 9f);
        flickerStart = -10f;
        lastLore = null;
        music.volume = volumenCajaMusica;
        music.Play();
    }

    private void OnDisable()
    {
        if (music != null) music.Stop();
    }

    private void Update()
    {
        float now = Time.unscaledTime;
        if (now >= nextFlicker)
        {
            flickerStart = now;
            nextFlicker = now + Random.Range(8f, 16f);
        }
        float since = now - flickerStart;
        float shade = since < 0.12f ? 0.55f : since > 0.45f && since < 0.65f ? 0.7f : 0f;
        if (darkness != null) darkness.color = new Color(0f, 0f, 0f, reducirParpadeos ? 0f : shade);
    }

    private void LateUpdate()
    {
        if (lore == null) return;
        if (lore.text != lastLore)
        {
            lastLore = lore.text;
            typed = 0f;
        }
        typed += Time.unscaledDeltaTime * letrasPorSegundo;
        lore.maxVisibleCharacters = (int)Mathf.Min(typed, 99999f);
    }
}