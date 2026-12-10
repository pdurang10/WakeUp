using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HorrorInventoryAtmosphere : MonoBehaviour
{
    [SerializeField] private Image darkness;
    [SerializeField] private TMP_Text lore;
    [SerializeField] private bool reducirParpadeos = false;
    [SerializeField] private float letrasPorSegundo = 45f;

    private float nextFlicker, flickerStart = -10f, typed;
    private string lastLore;

    private void OnEnable()
    {
        nextFlicker = Time.unscaledTime + Random.Range(5f, 10f);
        flickerStart = -10f;
        lastLore = null;
    }

    private void OnDisable()
    {
        if (darkness != null) darkness.color = Color.clear;
    }

    private void Update()
    {
        if (darkness == null) return;
        float now = Time.unscaledTime;
        if (!reducirParpadeos && now >= nextFlicker)
        {
            flickerStart = now;
            nextFlicker = now + Random.Range(7f, 15f);
        }
        float since = now - flickerStart;
        float shade = reducirParpadeos ? 0f
            : since < 0.12f ? 0.65f
            : since > 0.45f && since < 0.65f ? 0.8f : 0f;
        darkness.color = new Color(0, 0, 0, shade);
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