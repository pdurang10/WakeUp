using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Wingo como en la escena: nitro verde con nucleo turquesa, aleron que se
/// despliega, neones verdes y pilotos naranjas.
/// </summary>
public class WingoNeonFx : DjMusicFx
{
    private const float SpoilerBase = 1.02f;
    private readonly List<Transform> rungs = new List<Transform>();
    private readonly float[] rungHeights = { 1.44f, 1.67f, 1.90f, 2.14f, 2.36f };
    private readonly List<Material> neon = new List<Material>();
    private Mesh mesh;
    private Vector3[] original, current;

    protected override void Build()
    {
        foreach (float y in rungHeights)
        {
            Material m = Box(new Vector3(0f, y, -1.72f), new Vector3(0.85f, 0.035f, 0.03f));
            neon.Add(m);
        }
        foreach (Transform child in body)
            if (child.name == "Cube") rungs.Add(child);

        foreach (float side in new[] { -1f, 1f })
        {
            // Pilotos: dos filas de puntos naranjas
            for (int i = 0; i < 4; i++)
                for (int row = 0; row < 2; row++)
                {
                    Ring(new Vector3(side * (0.55f + i * 0.085f), 0.77f + row * 0.07f, -1.72f),
                        0f, 0.032f, 0f, 360f, Quaternion.identity, out Material m);
                    m.color = new Color(1f, 0.3f, 0.02f);
                }
            // Luces del techo, bajos y aros de rueda
            Ring(new Vector3(side * 0.4f, 1.45f, 0.35f), 0f, 0.045f, 0f, 360f, Quaternion.identity, out Material roof);
            neon.Add(roof);
            Underglow(new Vector3(side * 1.05f, 0.14f, 0f), new Vector3(0.03f, 0.05f, 1.5f), Green);
            foreach (float z in new[] { 1.09f, -1.09f })
            {
                neon.Add(WheelRing(new Vector3(side * 0.99f, 0.39f, z), 0.25f, 0.3f));
            }
        }
        Glow(new Vector3(0f, 0.15f, 0f), Green);

        // El tubo de escape esta a un lado
        Vector3 nozzle = new Vector3(-0.58f, 0.37f, -2.12f);
        Flame(nozzle, new Color(0.15f, 1f, 0.2f, 0.7f), 0.45f, 2.6f, 90f);
        Flame(nozzle, new Color(0.2f, 0.95f, 1f, 0.95f), 0.25f, 1.2f, 60f);

        if (skin.sharedMesh.isReadable)
        {
            mesh = Instantiate(skin.sharedMesh);
            skin.sharedMesh = mesh;
            original = mesh.vertices;
            current = mesh.vertices;
            Track(mesh);
        }
        else Debug.LogWarning("Wingo: la malla no tiene Read/Write, el aleron no se movera", this);
    }

    protected override void Animate(float time)
    {
        // Aleron: plegado, sube, se queda arriba y baja
        float t = Mathf.Repeat(time, 8f);
        float open = t < 1f ? 0f
            : t < 2.5f ? Mathf.SmoothStep(0f, 1f, (t - 1f) / 1.5f)
            : t < 6.5f ? 1f
            : Mathf.SmoothStep(1f, 0f, (t - 6.5f) / 1.5f);
        float height = Mathf.Lerp(0.3f, 1f, mesh != null ? open : 1f);

        if (mesh != null)
        {
            for (int i = 0; i < original.Length; i++)
            {
                Vector3 v = original[i];
                if (v.y > SpoilerBase && v.z < -1.15f) v.y = SpoilerBase + (v.y - SpoilerBase) * height;
                current[i] = v;
            }
            mesh.vertices = current;
        }

        for (int i = 0; i < rungs.Count && i < rungHeights.Length; i++)
        {
            float y = SpoilerBase + (rungHeights[i] - SpoilerBase) * height;
            rungs[i].localPosition = ToBone(new Vector3(0f, y, -1.72f));
        }

        float pulse = 0.8f + 0.2f * Mathf.Sin(time * bpm / 60f * Mathf.PI * 2f);
        foreach (Material m in neon) m.color = Green * new Color(pulse, pulse, pulse, 1f);
    }
}