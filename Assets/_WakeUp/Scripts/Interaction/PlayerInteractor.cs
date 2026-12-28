using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteractor : MonoBehaviour
{
    public float distance = 3f;

    private PuzzleTablero puzzleActual;

    void Update()
    {
        if (Keyboard.current == null ||
            !Keyboard.current.eKey.wasPressedThisFrame)
            return;

        // Si hay un puzzle abierto, cerrarlo.
        if (puzzleActual != null && puzzleActual.PuzzleAbierto)
        {
            puzzleActual.CerrarPuzzle();
            puzzleActual = null;
            return;
        }

        // Buscar un objeto interactuable delante del jugador.
        Ray ray = new Ray(transform.position, transform.forward);

        if (Physics.Raycast(ray, out RaycastHit hit, distance))
        {
            // Los coleccionables se inspeccionan antes que el resto de interactuables.
            HorrorCollectiblePickup collectible =
                hit.collider.GetComponentInParent<HorrorCollectiblePickup>();

            if (collectible != null)
            {
                collectible.Interact();
                return;
            }

            TableroInteractable tablero =
                hit.collider.GetComponentInParent<TableroInteractable>();

            if (tablero != null && tablero.puzzle != null)
            {
                puzzleActual = tablero.puzzle;
                puzzleActual.AbrirPuzzle();
                return;
            }

            Interactable obj =
                hit.collider.GetComponentInParent<Interactable>();

            if (obj != null)
                obj.Interact();
        }
    }
}