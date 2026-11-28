using UnityEngine;

public class Nota : Interactable
{
    [TextArea] public string text;

    public override void Interact()
    {
        UIManager.Instance.Show(text);
    }
}
