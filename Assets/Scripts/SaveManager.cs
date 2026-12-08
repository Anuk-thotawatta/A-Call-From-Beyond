using UnityEngine;

[DefaultExecutionOrder(-100)]   // runs before pickups' Start, so they see the loaded state and hide themselves
public class SaveManager : MonoBehaviour
{
    public static SaveManager Instance { get; private set; }

    [Header("References")]
    [SerializeField] Transform player;                       // the object with the CharacterController
    [SerializeField] PlayerSanity sanity;                    // used to avoid saving while dead
    [SerializeField] InsanityDeathSequence deathSequence;    // used to avoid saving while a monster is killing you

    [Header("Autosave")]
    [SerializeField] float saveDelay = 1f;                   // batches rapid changes into one write
    [Tooltip("Seconds between periodic autosaves. 0 = only save on progress events and on exit.")]
    [SerializeField] float periodicInterval = 60f;
    [Tooltip("Periodic saves are skipped while sanity is above this (0-1), so you don't save mid-scare.")]
    [SerializeField, Range(0f, 1f)] float maxSanityForPeriodic = 0.25f;

    GameState gs;
    bool dirty;
    bool locked;          // true after New Game / Restart / ending: nothing may be written
    float timer;
    float periodicTimer;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        gs = GameState.Instance;
        if (gs == null) { Debug.LogWarning("SaveManager: no GameState."); enabled = false; return; }

        if (SaveSystem.Pending != null)
        {
            Apply(SaveSystem.Pending);
            SaveSystem.Pending = null;
        }

        periodicTimer = periodicInterval;

        // Subscribe AFTER loading so the load itself doesn't trigger a save
        gs.OnItemCollected += OnItem;
        gs.OnDiskPlaced += OnItem;
        gs.OnGlyphLit += OnGlyph;
        gs.OnDoorUnlocked += OnStructure;
        gs.OnGateOpened += OnGate;
        gs.OnDocumentRead += OnDoc;
        gs.OnRadioPowered += MarkDirty;
        gs.OnMonolithAwake += MarkDirty;
        gs.OnRescueCalled += OnRescue;
    }

    // GameState survives scene loads, so we MUST unsubscribe or it will call a destroyed object
    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (gs == null) return;
        gs.OnItemCollected -= OnItem;
        gs.OnDiskPlaced -= OnItem;
        gs.OnGlyphLit -= OnGlyph;
        gs.OnDoorUnlocked -= OnStructure;
        gs.OnGateOpened -= OnGate;
        gs.OnDocumentRead -= OnDoc;
        gs.OnRadioPowered -= MarkDirty;
        gs.OnMonolithAwake -= MarkDirty;
        gs.OnRescueCalled -= OnRescue;
    }

    void OnItem(ItemId _) => MarkDirty();
    void OnGlyph(StructureId _, int __) => MarkDirty();
    void OnStructure(StructureId _) => MarkDirty();
    void OnGate(GateId _) => MarkDirty();
    void OnDoc(string _) => MarkDirty();

    // The game is won: delete the save so "Continue" doesn't drop the player back before the ending.
    // (Remove these two lines if you'd rather keep the save after the ending.)
    void OnRescue() => BlockSaving();

    void MarkDirty() { dirty = true; timer = saveDelay; }

    void Update()
    {
        if (locked) return;

        if (dirty)
        {
            timer -= Time.unscaledDeltaTime;
            if (timer <= 0f) SaveNow();
        }

        if (periodicInterval > 0f)
        {
            periodicTimer -= Time.deltaTime;          // scaled: doesn't tick while paused
            if (periodicTimer <= 0f)
            {
                bool calm = sanity == null || sanity.SanityNormalized <= maxSanityForPeriodic;
                if (calm) { SaveNow(); periodicTimer = periodicInterval; }
                else periodicTimer = 5f;              // try again soon
            }
        }
    }

    public void SaveNow()   // also call this from checkpoints, the pause menu, etc.
    {
        dirty = false;
        if (locked || gs == null) return;
        if (gs.RescueCalled) return;                                          // game is over
        if (sanity != null && sanity.IsDead) return;                          // never save a death
        if (deathSequence != null && deathSequence.SequenceStarted) return;   // nor a monster kill

        // No-save zone (boss rooms): hold the save until the player has left
        if (player != null && NoSaveZone.Contains(player.position + Vector3.up * 0.9f))
        {
            dirty = true;
            timer = 0.5f;      // check again twice a second
            return;
        }

        var data = new SaveData { state = gs.Export() };
        if (player != null)
        {
            data.hasPosition = true;
            data.position = player.position;
            data.yaw = player.eulerAngles.y;
        }
        SaveSystem.Write(data);
    }

    // Call before starting a brand-new game from inside the Game scene (Restart).
    // Deletes the save and stops any pending autosave from re-creating it.
    public void BlockSaving()
    {
        dirty = false;
        locked = true;
        SaveSystem.Delete();
    }

    // Stops autosaves without touching the save file (used when reloading from the last save)
    public void SuspendSaving()
    {
        dirty = false;
        locked = true;
    }

    void OnApplicationQuit()
    {
        if (!locked) SaveNow();
    }

    void Apply(SaveData data)
    {
        gs.LoadState(data.state);   // fires OnStateLoaded so glyphs, doors and gates refresh

        if (data.hasPosition && player != null)
        {
            // A CharacterController overrides transform changes unless it is off while you teleport
            var cc = player.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            player.SetPositionAndRotation(data.position, Quaternion.Euler(0f, data.yaw, 0f));
            if (cc) cc.enabled = true;
            Physics.SyncTransforms();
        }
    }
}