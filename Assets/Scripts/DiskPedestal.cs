using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(AudioSource))]
public class DiskPedestal : MonoBehaviour, IInteractable
{
    public ItemId disk = ItemId.Disk1;   // ONE disk only, never AllDisks
    public GameObject insertedDisk;      // e.g. runeDisk2_inserted, disabled in the scene
    public AudioClip placeSound;
    public AudioClip missingSound;       // optional
    public UnityEvent onPlaced;

    AudioSource source;

    public string Prompt
    {
        get
        {
            var gs = GameState.Instance;
            if (gs == null || gs.IsDiskPlaced(disk)) return null;   // hides prompt and outline
            return gs.Has(disk) ? "Insert rune disk" : "Missing item required";
        }
    }

    void Awake()
    {
        source = GetComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 1f;
    }

    void Start()
    {
        if (GameState.Instance != null) GameState.Instance.OnStateLoaded += Refresh;
        Refresh();
    }

    void OnDestroy()
    {
        if (GameState.Instance != null) GameState.Instance.OnStateLoaded -= Refresh;
    }

    void Refresh()
    {
        if (insertedDisk != null && GameState.Instance != null)
            insertedDisk.SetActive(GameState.Instance.IsDiskPlaced(disk));
    }

    public void Interact()
    {
        var gs = GameState.Instance;
        if (gs == null || gs.IsDiskPlaced(disk)) return;

        if (gs.TryPlaceDisk(disk))
        {
            Refresh();
            Play(placeSound, true);
            onPlaced?.Invoke();
        }
        else
        {
            Play(missingSound, false);
        }
    }

    // interrupt = true replaces whatever is playing; false is ignored while a clip is playing (no stacking)
    void Play(AudioClip clip, bool interrupt)
    {
        if (clip == null) return;
        if (source.isPlaying && !interrupt) return;
        source.Stop();
        source.clip = clip;
        source.Play();
    }
}