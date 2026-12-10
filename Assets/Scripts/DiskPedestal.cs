using UnityEngine;
using UnityEngine.Events;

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
        var audioObject = new GameObject("PedestalAudio");
        audioObject.transform.SetParent(transform);

        var col = GetComponent<Collider>();
        audioObject.transform.position = col != null ? col.bounds.center : transform.position;

        source = audioObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 1f;
        source.minDistance = 2f;
        source.maxDistance = 20f;
        source.rolloffMode = AudioRolloffMode.Linear;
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