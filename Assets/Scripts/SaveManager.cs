using UnityEngine;

[DefaultExecutionOrder(-100)]   // runs before pickups' Start, so they see the loaded state and hide themselves
public class SaveManager : MonoBehaviour
{
    [SerializeField] Transform player;
    [SerializeField] PlayerSanity sanity;       // used to avoid saving while dead
    [SerializeField] float saveDelay = 1f;      // batches rapid changes into one write

    GameState gs;
    bool dirty;
    float timer;

    void Start()
    {
        gs = GameState.Instance;
        if (gs == null) { Debug.LogWarning("SaveManager: no GameState."); enabled = false; return; }

        if (SaveSystem.Pending != null)
        {
            Apply(SaveSystem.Pending);
            SaveSystem.Pending = null;
        }

        // Subscribe AFTER loading so the load itself doesn't trigger a save
        gs.OnItemCollected += OnItem;
        gs.OnDiskPlaced += OnItem;
        gs.OnGlyphLit += OnGlyph;
        gs.OnDoorUnlocked += OnStructure;
        gs.OnGateOpened += OnGate;
        gs.OnDocumentRead += OnDoc;
        gs.OnRadioPowered += MarkDirty;
        gs.OnMonolithAwake += MarkDirty;
    }

    // GameState survives scene loads, so we MUST unsubscribe or it will call a destroyed object
    void OnDestroy()
    {
        if (gs == null) return;
        gs.OnItemCollected -= OnItem;
        gs.OnDiskPlaced -= OnItem;
        gs.OnGlyphLit -= OnGlyph;
        gs.OnDoorUnlocked -= OnStructure;
        gs.OnGateOpened -= OnGate;
        gs.OnDocumentRead -= OnDoc;
        gs.OnRadioPowered -= MarkDirty;
        gs.OnMonolithAwake -= MarkDirty;
    }

    void OnItem(ItemId _) => MarkDirty();
    void OnGlyph(StructureId _, int __) => MarkDirty();
    void OnStructure(StructureId _) => MarkDirty();
    void OnGate(GateId _) => MarkDirty();
    void OnDoc(string _) => MarkDirty();

    void MarkDirty() { dirty = true; timer = saveDelay; }

    void Update()
    {
        if (!dirty) return;
        timer -= Time.unscaledDeltaTime;
        if (timer <= 0f) SaveNow();
    }

    public void SaveNow()   // also call this from checkpoints
    {
        dirty = false;
        if (gs.RescueCalled) return;                       // game is over
        if (sanity != null && sanity.IsDead) return;       // never save a death

        var data = new SaveData { state = gs.Export() };
        if (player != null)
        {
            data.hasPosition = true;
            data.position = player.position;
            data.yaw = player.eulerAngles.y;
        }
        SaveSystem.Write(data);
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