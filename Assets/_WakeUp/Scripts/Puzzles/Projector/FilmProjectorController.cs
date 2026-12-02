
using UnityEngine;
using UnityEngine.Video;

/// <summary>
/// Controla la reproducción de cintas del proyector.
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

    VideoPlayer vp;
    AudioSource audioSrc;
    RenderTexture rt;
    Material screenMat;

    FilmTape current;
    int tapeIndex;
    bool playing;
    bool promptShown;
    float baseIntensity;

    Texture origBase;
    Color origBaseColor = Color.white;
    bool origEmission;
    Color origEmissionColor = Color.black;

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
        if (playing && projectorLight != null && flicker > 0f)
        {
            projectorLight.intensity = baseIntensity *
                (1f + (Mathf.PerlinNoise(Time.time * 18f, 0f) - 0.5f)
                * 2f * flicker);
        }

        var cam = Camera.main;
        if (cam == null) return;

        bool lookingAtThis = Physics.Raycast(
            cam.transform.position,
            cam.transform.forward,
            out RaycastHit hit,
            interactDistance
        ) && hit.collider.GetComponentInParent<FilmProjectorController>() == this;

        if (!lookingAtThis)
        {
            if (promptShown)
            {
                InteractionPrompt.Hide(this);
                promptShown = false;
            }
            return;
        }

        var tapes = TapeInventory.Tapes;

        if (tapes.Count > 0)
            tapeIndex = Mathf.Clamp(tapeIndex, 0, tapes.Count - 1);

        string msg;

        if (playing)
            msg = "E: Detener proyección";
        else if (tapes.Count == 0)
            msg = "Necesitas una cinta";
        else
        {
            msg = $"E: Reproducir cinta \"{tapes[tapeIndex].tapeName}\"";

            if (tapes.Count > 1)
                msg += "   (Q: cambiar cinta)";
        }

        InteractionPrompt.Show(this, msg);
        promptShown = true;

        if (!playing && tapes.Count > 1 && GameInput.NextTape())
            tapeIndex = (tapeIndex + 1) % tapes.Count;

        if (GameInput.Interact())
        {
            if (playing)
                StopProjection();
            else if (tapes.Count > 0)
                StartProjection(tapes[tapeIndex]);
        }
    }

    void StartProjection(FilmTape tape)
    {
        if (tape == null || tape.video == null)
        {
            Debug.LogWarning("La cinta no tiene ningún vídeo asignado.", this);
            return;
        }

        current = tape;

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

        current = null;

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
        InteractionPrompt.Hide(this);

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
