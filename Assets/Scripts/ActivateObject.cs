using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Collider))]
public class ActivateObject : MonoBehaviour
{
    [Header("On Enter")]
    [Tooltip("Objects to SetActive(true) when the player enters (spawn).")]
    public GameObject[] activateOnEnter;
    [Tooltip("Objects to SetActive(false) when the player enters (despawn).")]
    public GameObject[] deactivateOnEnter;

    [Header("On Exit (optional)")]
    public bool applyOnExit = false;
    [Tooltip("Objects to SetActive(true) when the player leaves.")]
    public GameObject[] activateOnExit;
    [Tooltip("Objects to SetActive(false) when the player leaves.")]
    public GameObject[] deactivateOnExit;

    [Header("Options")]
    [Tooltip("ON = fires once, then the trigger disables itself.")]
    public bool triggerOnce = true;
    public UnityEvent onEntered;     // extra effects: music, door lock, etc.

    bool used;

    void Reset()
    {
        // Auto-set the collider to a trigger when the script is first added
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (used && triggerOnce) return;
        if (other.GetComponentInParent<PlayerSanity>() == null) return;

        used = true;
        SetAll(activateOnEnter, true);
        SetAll(deactivateOnEnter, false);
        onEntered?.Invoke();

        if (triggerOnce && !applyOnExit) gameObject.SetActive(false);
    }

    void OnTriggerExit(Collider other)
    {
        if (!applyOnExit) return;
        if (other.GetComponentInParent<PlayerSanity>() == null) return;

        SetAll(activateOnExit, true);
        SetAll(deactivateOnExit, false);

        if (triggerOnce) gameObject.SetActive(false);
    }

    static void SetAll(GameObject[] list, bool active)
    {
        if (list == null) return;
        foreach (var go in list)
            if (go != null) go.SetActive(active);
    }
}