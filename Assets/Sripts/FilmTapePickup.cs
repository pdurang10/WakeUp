using UnityEngine;

/// <summary>Ponlo en un objeto cinta del mundo. Al acercarte y pulsar E, se guarda en el inventario.</summary>
public class FilmTapePickup : MonoBehaviour
{
    public FilmTape tape;
    public float interactDistance = 2f;

    bool showing;

    void Update()
    {
        var cam = Camera.main;
        if (cam == null || tape == null) return;

        bool near = Vector3.Distance(cam.transform.position, transform.position) <= interactDistance;

        if (near)
        {
            InteractionPrompt.Show(this, $"E: Coger \"{tape.tapeName}\"");
            showing = true;
            if (GameInput.Interact())
            {
                TapeInventory.Add(tape);
                InteractionPrompt.Hide(this);
                Destroy(gameObject);
            }
        }
        else if (showing)
        {
            InteractionPrompt.Hide(this);
            showing = false;
        }
    }

    void OnDisable() { InteractionPrompt.Hide(this); }
}
