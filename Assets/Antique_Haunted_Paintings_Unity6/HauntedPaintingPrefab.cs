using UnityEngine;

[DisallowMultipleComponent]
public class HauntedPaintingPrefab : MonoBehaviour
{
    [Header("Portraits")]
    public Texture normalPortrait;
    public Texture horrorPortrait;
    public Renderer portraitRenderer;

    [Header("Behaviour")]
    public Transform player;
    [Min(0.1f)] public float triggerDistance = 5f;
    [Range(0f, 1f)] public float lookAwayDot = 0.35f;
    [Min(0.1f)] public float transitionSpeed = 5f;
    public bool returnToNormalWhenFar = true;

    Material runtimeMaterial;
    bool horror;
    float blend;

    void Awake()
    {
        if (!portraitRenderer) portraitRenderer = GetComponentInChildren<Renderer>();
        if (portraitRenderer)
        {
            runtimeMaterial = portraitRenderer.material;
            if (normalPortrait) runtimeMaterial.mainTexture = normalPortrait;
        }
        if (!player)
        {
            var cam = Camera.main;
            if (cam) player = cam.transform;
        }
    }

    void Update()
    {
        if (!player || !portraitRenderer || !normalPortrait || !horrorPortrait) return;

        float distance = Vector3.Distance(player.position, transform.position);
        Vector3 toPainting = (transform.position - player.position).normalized;
        float facing = Vector3.Dot(player.forward, toPainting);
        bool close = distance <= triggerDistance;
        bool lookingAway = facing < lookAwayDot;

        if (close && lookingAway) horror = true;
        else if (returnToNormalWhenFar && !close) horror = false;

        float target = horror ? 1f : 0f;
        blend = Mathf.MoveTowards(blend, target, Time.deltaTime * transitionSpeed);
        runtimeMaterial.mainTexture = blend >= 0.5f ? horrorPortrait : normalPortrait;
    }

    void OnDestroy()
    {
        if (runtimeMaterial) Destroy(runtimeMaterial);
    }
}
