using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Video;

/// <summary>
/// Controla la reproducción de cintas del proyector.
/// Se usa la cinta seleccionada en el inventario: F reproduce o detiene.
/// Utiliza el ProjectorBeam existente.
/// Ponlo en FilmProjector.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class FilmProjectorController : MonoBehaviour
{
    [Header("Referencias")]
    public Light projectorLight;
    public Transform lensPoint;
    public Renderer screenRenderer;
    public ProjectorBeam projectorBeam;

    [Header("Interacción")]
    public float interactDistance = 2.5f;

    [Header("Efectos")]
    public float screenEmission = 1.5f;
    [Range(0f, 0.2f)]
    public float flicker = 0.06f;

    static FilmProjectorController lookedAt;
    static int usedFrame = -1;

    VideoPlayer vp;
    AudioSource audioSrc;
    RenderTexture rt;
    Material screenMat;

    bool playing;
    bool pausedByGame;
    bool promptShown;
    float baseIntensity;

    Texture origBase;
    Color origBaseColor = Color.white;
    bool origEmission;
    Color origEmissionColor = Color.black;

    /// <summary>True si ahora mismo la tecla F le corresponde al proyector.</summary>
    public static bool Handles(HorrorItemData selected) =>
        usedFrame == Time.frameCount ||
        (lookedAt != null && (lookedAt.playing || FindTape(selected) != null));

    // La cinta recogida cuya ficha es el objeto seleccionado.
    static FilmTape FindTape(HorrorItemData selected)
    {
        if (selected == null) return null;
        foreach (FilmTape tape in TapeInventory.Tapes)
            if (tape.ficha == selected) return tape;
        return null;
    }

    void Awake()
    {
        audioSrc = GetComponent<AudioSource>();
        audioSrc.playOnAwake = false;
        audioSrc.spatialBlend = 1f;

        if (screenRenderer == null)
        {
            Debug.LogError("FilmProjectorController: falta Screen Renderer.", this);
            enabled = false;
            return;
        }

        vp = gameObject.AddComponent<VideoPlayer>();
        vp.playOnAwake = false;
        vp.isLooping = false;
        vp.renderMode = VideoRenderMode.RenderTexture;
        vp.aspectRatio = VideoAspectRatio.FitInside;
        vp.audioOutputMode = VideoAudioOutputMode.AudioSource;
        vp.SetTargetAudioSource(0, audioSrc);
        vp.loopPointReached += _ => StopProjection();

        screenMat = screenRenderer.material;

        origBase = screenMat.HasProperty("_BaseMap")
            ? screenMat.GetTexture("_BaseMap")
            : null;

        if (screenMat.HasProperty("_MainTex"))
            origBase = screenMat.GetTexture("_MainTex");

        if (screenMat.HasProperty("_BaseColor"))
            origBaseColor = screenMat.GetColor("_BaseColor");

        origEmission = screenMat.IsKeywordEnabled("_EMISSION");

        if (screenMat.HasProperty("_EmissionColor"))
            origEmissionColor = screenMat.GetColor("_EmissionColor");

        if (projectorLight != null)
        {
            baseIntensity = projectorLight.intensity;
        }

        if (projectorBeam != null)
        {
            projectorBeam.beamOn = false;
            projectorBeam.enabled = true;
        }

        if (projectorLight != null)
            projectorLight.enabled = false;
    }

    void Update()
    {
        // El vídeo no obedece a Time.timeScale: se pausa a mano con el inventario o cualquier pausa.
        if (playing)
        {
            bool gamePaused = Time.timeScale == 0f;

            if (gamePaused && !pausedByGame)
            {
                vp.Pause();
                pausedByGame = true;
            }
            else if (!gamePaused && pausedByGame)
            {
                vp.Play();
                pausedByGame = false;
            }
        }

        if (playing && projectorLight != null && flicker > 0f)
        {
            projectorLight.intensity = baseIntensity *
                (1f + (Mathf.PerlinNoise(Time.time * 18f, 0f) - 0.5f)
                * 2f * flicker);
        }

        var cam = Camera.main;

        // Con el juego en pausa (inventario abierto) no se interactúa.
        bool lookingAtThis = Time.timeScale > 0f && cam != null && Physics.Raycast(
            cam.transform.position,
            cam.transform.forward,
            out RaycastHit hit,
            interactDistance
        ) && hit.collider.GetComponentInParent<FilmProjectorController>() == this;

        if (!lookingAtThis)
        {
            ClearPrompt();
            return;
        }

        lookedAt = this;
        FilmTape selected = FindTape(HorrorEquippedHUD.Selected);

        string msg;

        if (playing)
            msg = "F: Detener proyección";
        else if (selected != null)
            msg = $"F: Reproducir cinta \"{selected.tapeName}\"";
        else if (TapeInventory.Tapes.Count == 0)
            msg = "Necesitas una cinta";
        else
            msg = "Selecciona una cinta en el inventario";

        InteractionPrompt.Show(this, msg);
        promptShown = true;

        if (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
        {
            if (playing)
            {
                usedFrame = Time.frameCount;
                StopProjection();
            }
            else if (selected != null)
            {
                usedFrame = Time.frameCount;
                StartProjection(selected);
            }
        }
    }

    void ClearPrompt()
    {
        if (lookedAt == this) lookedAt = null;

        if (promptShown)
        {
            InteractionPrompt.Hide(this);
            promptShown = false;
        }
    }

    void StartProjection(FilmTape tape)
    {
        if (tape == null || tape.video == null)
        {
            Debug.LogWarning("La cinta no tiene ningún vídeo asignado.", this);
            return;
        }

        if (rt != null)
            rt.Release();

        int videoWidth = (int)tape.video.width;
        int videoHeight = (int)tape.video.height;

        rt = new RenderTexture(videoWidth, videoHeight, 0);

        rt.Create();

        float videoAspect = (float)videoWidth / videoHeight;
        float screenAspect = 5.453f / 3.766f;

        float scaleX = 1f;
        float scaleY = 1f;

        if (videoAspect > screenAspect)
            scaleX = screenAspect / videoAspect;
        else
            scaleY = videoAspect / screenAspect;

        Vector2 textureScale = new Vector2(scaleX, scaleY);
        Vector2 textureOffset = new Vector2(
            (1f - scaleX) / 2f,
            (1f - scaleY) / 2f
        );

        screenMat.SetTextureScale("_BaseMap", textureScale);
        screenMat.SetTextureOffset("_BaseMap", textureOffset);

        vp.targetTexture = rt;
        vp.clip = tape.video;
        audioSrc.volume = tape.volume;

        SetTex("_BaseMap", rt);
        SetTex("_MainTex", rt);
        SetTex("_EmissionMap", rt);

        if (screenMat.HasProperty("_BaseColor"))
            screenMat.SetColor("_BaseColor", Color.white);

        screenMat.EnableKeyword("_EMISSION");

        if (screenMat.HasProperty("_EmissionColor"))
            screenMat.SetColor(
                "_EmissionColor",
                Color.white * screenEmission
            );

        if (projectorLight != null)
        {
            projectorLight.intensity = baseIntensity;
            projectorLight.enabled = true;
        }

        if (projectorBeam != null)
        {
            projectorBeam.beamOn = true;
        }

        playing = true;
        vp.Play();
    }

    void StopProjection()
    {
        if (!playing) return;

        playing = false;
        pausedByGame = false;
        vp.Stop();

        SetTex("_BaseMap", origBase);
        SetTex("_MainTex", origBase);
        SetTex("_EmissionMap", null);

        if (screenMat.HasProperty("_BaseColor"))
            screenMat.SetColor("_BaseColor", origBaseColor);

        if (!origEmission)
            screenMat.DisableKeyword("_EMISSION");

        if (screenMat.HasProperty("_EmissionColor"))
            screenMat.SetColor("_EmissionColor", origEmissionColor);

        if (projectorLight != null)
        {
            projectorLight.enabled = false;
            projectorLight.intensity = baseIntensity;
        }

        if (projectorBeam != null)
            projectorBeam.beamOn = false;

        if (rt != null)
        {
            rt.Release();
            Destroy(rt);
            rt = null;
        }
    }

    void SetTex(string prop, Texture tex)
    {
        if (screenMat.HasProperty(prop))
            screenMat.SetTexture(prop, tex);
    }

    void OnDisable()
    {
        ClearPrompt();

        if (playing)
            StopProjection();
    }

    void OnDestroy()
    {
        if (rt != null)
        {
            rt.Release();
            Destroy(rt);
        }

        if (screenMat != null)
            Destroy(screenMat);
    }
}