using UnityEngine;

public class Gate : MonoBehaviour
{
    public GateId gate;
    public Animator animator;
    public string openState = "GateOpen";      // exact name of the open animation state
    public AudioClip openSound;

    static readonly int OpenParam = Animator.StringToHash("Open");

    void Start()
    {
        var gs = GameState.Instance;
        if (gs != null) gs.OnStateLoaded += Refresh;
        Refresh();
    }

    void OnDestroy()
    {
        if (GameState.Instance != null)
            GameState.Instance.OnStateLoaded -= Refresh;
    }

    // Snap to the correct state with no animation (scene start, load, reset)
    void Refresh()
    {
        var gs = GameState.Instance;
        if (gs != null && animator != null && gs.IsGateOpen(gate))
            animator.Play(openState, 0, 1f);   // jump to the end of the clip
    }

    void OnTriggerStay(Collider other)
    {
        if (GameState.Instance.IsGateOpen(gate)) return;
        if (other.GetComponentInParent<PlayerMotor>() == null) return;

        if (GameState.Instance.TryOpenGate(gate))
        {
            animator.SetTrigger(OpenParam);    // plays the animation once
            if (openSound != null)
                AudioSource.PlayClipAtPoint(openSound, transform.position);
        }
    }
}