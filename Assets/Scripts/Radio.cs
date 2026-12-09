using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(AudioSource))]
public class Radio : MonoBehaviour, IInteractable
{
    public AudioClip connectSound;       // cable plugged in
    public AudioClip noPowerSound;       // pressed E with no cable (leave empty for silence)
    public AudioClip staticSound;        // powered, but portal still closed
    public AudioClip RescueSound;        // powered, but portal still closed
    public UnityEvent onPowered;         // e.g. show PowerCable_Connected
    public UnityEvent onRescueCalled;    // e.g. start the ending sequence

    AudioSource source;

    public string Prompt
    {
        get
        {
            var gs = GameState.Instance;
            if (gs == null) return null;
            if (gs.RescueCalled) return "Rescue called";     // still shows "E - Rescue called" + outline
            if (!gs.RadioPowered)
                return gs.Has(ItemId.PowerCable) ? "Connect power cable" : "Radio (Power Cable Missing)";
            return gs.CanCallForRescue ? "Call for rescue" : "Radio (no signal)";
        }
    }

    void Awake()
    {
        source = GetComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 1f;        // 3D sound
    }

    public void Interact()
    {
        var gs = GameState.Instance;

        // 1. Not powered yet
        if (!gs.RadioPowered)
        {
            if (gs.TryPowerRadio())
            {
                Play(connectSound);
                onPowered?.Invoke();
            }
            else Play(noPowerSound);
            return;
        }

        // 2. Rescue already called: E does nothing
        if (gs.RescueCalled) return;

        // 3. Powered: call for rescue if the monolith is awake, otherwise static
        if (gs.TryCallForRescue())
        {
            Play(RescueSound);
            onRescueCalled?.Invoke();
        }
        else
        {
            Play(staticSound);
        }
    }

    void Play(AudioClip clip)
    {
        if (clip == null) return;
        if (source.isPlaying && source.clip == clip) return;

        source.clip = clip;
        source.Play();
    }

    void Start()
    {
        var gs = GameState.Instance;
        if (gs != null && gs.RadioPowered) onPowered?.Invoke();   // restore visuals after a load
    }
}