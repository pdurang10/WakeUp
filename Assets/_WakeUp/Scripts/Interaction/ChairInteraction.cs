using UnityEngine;

public class ChairInteraction : MonoBehaviour
{
    public Transform seatPoint;
    public float interactDistance = 2.5f;

    private FpsController player;
    private bool occupied;

    void Update()
    {
        if (occupied)
        {
            InteractionPrompt.Show(this, "E: Levantarse");

            if (GameInput.Interact())
            {
                InteractionPrompt.Hide(this);
                StandUp();
            }

            return;
        }

        var cam = Camera.main;
        if (cam == null || seatPoint == null) return;

        bool lookingAtChair = Physics.Raycast(
            cam.transform.position,
            cam.transform.forward,
            out RaycastHit hit,
            interactDistance
        ) && hit.collider.GetComponentInParent<ChairInteraction>() == this;

        if (lookingAtChair)
        {
            InteractionPrompt.Show(this, "E: Sentarse");

            if (GameInput.Interact())
            {
                player = cam.GetComponentInParent<FpsController>();

                if (player != null)
                {
                    player.transform.position = seatPoint.position;
                    player.transform.rotation = seatPoint.rotation;
                    player.SetSitting(true);
                    occupied = true;
                    InteractionPrompt.Hide(this);
                }
            }
        }
        else
        {
            InteractionPrompt.Hide(this);
        }
    }

    public void StandUp()
    {
        if (player == null) return;

        player.SetSitting(false);
        occupied = false;
        player = null;
    }
}