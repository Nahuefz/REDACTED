using UnityEngine;

public class PajaroPuzzle : MonoBehaviour, IInteractable
{
    public void Interact(GameObject interactor)
    {
        if (DialogueManager.Instance != null && DialogueManager.Instance.EstaHablando()) return;

        if (PuzzleManager.Instance != null)
        {
            PuzzleManager.Instance.IniciarCinematicaPajaro();
        }
    }
}