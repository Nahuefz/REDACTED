using UnityEngine;

public class QuesoPuzzleItem : MonoBehaviour, IInteractable
{
    [Tooltip("ItemData del queso para agregarlo al inventario del jugador.")]
    public ItemData data;

    public void Interact(GameObject interactor)
    {
        if (DialogueManager.Instance != null && DialogueManager.Instance.EstaHablando()) return;

        if (data != null)
        {
            Inventory inventory = interactor.GetComponent<Inventory>();
            if (inventory != null && !inventory.TryAddItem(data))
            {
                Debug.LogWarning("[QuesoPuzzleItem] Inventario lleno.");
                return;
            }
        }

        if (PuzzleManager.Instance != null)
        {
            PuzzleManager.Instance.AlAgarrarQueso();
        }

        Destroy(gameObject);
    }
}