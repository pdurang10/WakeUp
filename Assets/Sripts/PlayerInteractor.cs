using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteractor : MonoBehaviour
{
    public float distance = 3f;

    void Update()
    {
        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (UIManager.Instance.IsOpen)
            {
                UIManager.Instance.Hide();
                return;
            }

            Ray ray = new Ray(transform.position, transform.forward);
            if (Physics.Raycast(ray, out RaycastHit hit, distance))
            {
                var obj = hit.collider.GetComponentInParent<Interactable>();
                if (obj != null) obj.Interact();
            }
        }
    }
}
