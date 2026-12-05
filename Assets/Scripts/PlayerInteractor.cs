using UnityEngine;
using TMPro;

public class PlayerInteractor : MonoBehaviour
{
    [Header("References")]
    public Camera cam;
    public GameObject promptRoot;     // HUD > InteractionPrompt
    public TMP_Text promptText;       // HUD > InteractionPrompt > Text (TMP)

    [Header("Settings")]
    public LayerMask interactMask;
    public float range = 2.5f;
    [Tooltip("How forgiving the aim is. 0.2 = strict, 0.4 = generous.")]
    public float aimRadius = 0.3f;
    [Tooltip("Items resting on a surface sit slightly behind the surface hit.")]
    public float surfaceSlack = 0.3f;
    Outline currentOutline;

    IInteractable current;
    string shownPrompt;
    readonly RaycastHit[] hits = new RaycastHit[16];

    void Start()
    {
        HidePrompt();
    }

    void Update()
    {
        current = FindTarget();

        string prompt = current != null ? current.Prompt : null;
        if (string.IsNullOrEmpty(prompt))
        {
            current = null; 
            HidePrompt();
            SetOutline(null);
            return;
        }

        SetOutline(GetOutline(current));

        if (prompt != shownPrompt)
        {
            shownPrompt = prompt;
            promptText.text = $"E - {prompt}";
        }
        if (!promptRoot.activeSelf) promptRoot.SetActive(true);
    }

    IInteractable FindTarget()
    {
        Vector3 origin = cam.transform.position;
        Vector3 dir = cam.transform.forward;

        // 1. Solid surfaces block interaction, so find how far we can actually reach.
        float reach = range;
        if (Physics.Raycast(origin, dir, out RaycastHit wall, range, ~0, QueryTriggerInteraction.Ignore))
            reach = Mathf.Min(range, wall.distance + surfaceSlack);

        // 2. Fat aim: find interactables near the crosshair within that reach.
        int count = Physics.SphereCastNonAlloc(origin, aimRadius, dir, hits, reach, ~0, QueryTriggerInteraction.Collide);

        IInteractable best = null;
        float bestDistance = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            IInteractable candidate = hits[i].collider.GetComponentInParent<IInteractable>();
            if (candidate != null && hits[i].distance < bestDistance)
            {
                best = candidate;
                bestDistance = hits[i].distance;
            }
        }
        return best;
    }

    void HidePrompt()
    {
        shownPrompt = null;
        if (promptRoot != null && promptRoot.activeSelf) promptRoot.SetActive(false);
    }

    public void TryInteract()
    {
        if (current != null) current.Interact();
    }

    void SetOutline(Outline next)
    {
        if (next == currentOutline) return;

        if (currentOutline != null) currentOutline.enabled = false;
        currentOutline = next;
        if (currentOutline != null) currentOutline.enabled = true;
    }

    Outline GetOutline(IInteractable target)
    {
        if (target is Component c)
        {
            Outline o = c.GetComponentInParent<Outline>();
            if (o == null) o = c.GetComponentInChildren<Outline>();
            return o;
        }
        return null;
    }

    void OnDisable()
    {
        SetOutline(null);
    }
}