using UnityEngine;
using UnityEngine.Events;

public class ItemPickup : MonoBehaviour, IInteractable
{
    public ItemId item;
    public string prompt = "Pick up";
    public AudioClip pickupSound;
    public UnityEvent onPickedUp;     // wire extra effects here (e.g. GiveFlashlight)

    public string Prompt => prompt;

    void Start()
    {
        var gs = GameState.Instance;
        if (gs == null) return;

        // The cable is removed from the inventory when plugged in, so use the radio state instead
        if (item == ItemId.PowerCable && gs.RadioPowered)
        {
            gameObject.SetActive(false);
            return;
        }

        // Already collected (loaded save or ticked for testing): stay hidden, apply its effect
        if (gs.Has(item))
        {
            onPickedUp?.Invoke();
            gameObject.SetActive(false);
        }
    }

    public void Interact()
    {
        GameState.Instance.Give(item);
        onPickedUp?.Invoke();
        if (pickupSound != null)
            AudioSource.PlayClipAtPoint(pickupSound, transform.position);
        gameObject.SetActive(false);
    }
}