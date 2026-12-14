using UnityEngine;

/// <summary>
/// Datos de una cinta. Tu UI de inspección puede leer estos campos
/// (tapeName = título, description = texto inferior).
/// </summary>
public class TapeItem : MonoBehaviour
{
    public string tapeId;
    public string tapeName;
    [TextArea(2, 6)] public string description;
    public Color labelColor = Color.white;
}
