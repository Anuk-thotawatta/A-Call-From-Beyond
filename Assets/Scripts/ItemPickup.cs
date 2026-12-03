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
        // Already collected (e.g. ticked in GameState for testing): stay hidden,
        // and still apply its effect so the two systems agree.
        if (GameState.Instance != null && GameState.Instance.Has(item))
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