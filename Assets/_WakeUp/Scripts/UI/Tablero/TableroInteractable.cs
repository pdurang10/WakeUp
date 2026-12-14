
using UnityEngine;

public class TableroInteractable : Interactable
{
    public PuzzleTablero puzzle;

    public override void Interact()
    {
        if (puzzle != null)
            puzzle.AbrirPuzzle();
    }
}
