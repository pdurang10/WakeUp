using UnityEngine;

public enum HorrorItemCategory
{
    All,
    Objects,
    Clues,
    Documents,
    Tapes,
    KeyItems,
    Collectibles
}

[CreateAssetMenu(fileName = "NewHorrorItem", menuName = "Horror Escape Room/Inventory Item")]
public class HorrorItemData : ScriptableObject
{
    [Header("Identity")]
    public string itemId = "item_id";
    public string displayName = "Nombre del objeto";
    public HorrorItemCategory category = HorrorItemCategory.Objects;

    [Header("Inventory appearance")]
    [TextArea(2, 4)] public string shortDescription = "Breve descripción.";
    public Sprite inventoryIcon;

    [Header("Inspection")]
    [TextArea(3, 8)] public string inspectionText = "Descripción al inspeccionar.";
    [TextArea(5, 14)] public string loreText = "Texto de historia, pista o transcripción.";
    public GameObject inspectionPrefab;
    [Min(0.1f)] public float inspectionScale = 1f;
    public Vector3 inspectionRotationOffset;

    [Header("Optional")]
    public AudioClip tapeAudio;
    public bool isImportant;
    [Tooltip("Solo para piedras y similares: prefab que se lanza al pulsar F.")]
    public GameObject throwPrefab;
}