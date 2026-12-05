using UnityEngine;

[RequireComponent(typeof(Collider))]
public class FlareTrigger : MonoBehaviour
{
    public enum Mode { Launch, Hide }

    public Mode mode = Mode.Launch;
    public GameObject flare;                 // the inactive Flare object

    [Tooltip("Launch mode only: these are activated together with the flare (e.g. RescueBoat).")]
    public GameObject[] alsoActivate;

    static bool launched;
    static bool hidden;

    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void Awake()
    {
        launched = false;
        hidden = false;
    }

    void OnTriggerStay(Collider other)
    {
        var gs = GameState.Instance;
        if (gs == null || !gs.RescueCalled) return;
        if (other.GetComponentInParent<PlayerInteractor>() == null) return;

        if (mode == Mode.Launch && !launched)
        {
            launched = true;
            flare.SetActive(true);                       // RescueFlare launches itself in OnEnable
            foreach (var go in alsoActivate)
                if (go != null) go.SetActive(true);
        }
        else if (mode == Mode.Hide && launched && !hidden)
        {
            hidden = true;
            flare.SetActive(false);
        }
    }
}