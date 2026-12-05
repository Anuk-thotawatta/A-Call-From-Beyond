using UnityEngine;
using UnityEngine.Events;

public class DocumentPickup : MonoBehaviour, IInteractable
{
    [Tooltip("Unique per folder, e.g. doc_01 ... doc_10. Used for saving, so don't rename after shipping.")]
    public string documentId;
    [Tooltip("The image shown on screen when picked up.")]
    public Sprite page;
    public string prompt = "Pick up folder";
    public AudioClip pickupSound;
    public UnityEvent onPickedUp;     // wire extra effects here

    public string Prompt => prompt;

    void Start()
    {
        // Already collected (e.g. loaded save): stay hidden, same as ItemPickup
        if (GameState.Instance != null && GameState.Instance.HasReadDocument(documentId))
        {
            onPickedUp?.Invoke();
            gameObject.SetActive(false);
        }
    }

    void Awake()
{
    // Runs before Start hides the folder, so the page is always available to the journal
    DocumentLibrary.Register(documentId, page);
}

    public void Interact()
{
    GameState.Instance.MarkDocumentRead(documentId);   // must come before Open
    onPickedUp?.Invoke();
    if (pickupSound != null)
        AudioSource.PlayClipAtPoint(pickupSound, transform.position);

    if (DocumentViewer.Instance != null)
        DocumentViewer.Instance.Open(documentId);

    gameObject.SetActive(false);
}

    void OnValidate()
    {
        if (string.IsNullOrEmpty(documentId))
            Debug.LogWarning($"{name}: documentId is empty. Every folder needs a unique id.", this);
    }
}