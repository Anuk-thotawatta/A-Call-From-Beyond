using System;
using System.Collections.Generic;
using UnityEngine;

[Flags]
public enum ItemId
{
    None = 0,
    Flashlight = 1 << 0,
    PowerCable = 1 << 1,
    Disk1 = 1 << 2,
    Disk2 = 1 << 3,
    Disk3 = 1 << 4,
    Disk4 = 1 << 5,
    GateKey1 = 1 << 6,
    GateKey2 = 1 << 7,
    AllDisks = Disk1 | Disk2 | Disk3 | Disk4
}

public enum StructureId
{
    Structure1 = 0,   // Structure 1, Gary
    Structure2 = 1,   // Structure 2, Harry
    Structure3 = 2    // Structure 3, Larry
}

public enum GateId
{
    Gate1 = 0,   // leads to Structure 3 (Larry)
    Gate2 = 1    // leads to Structure 2 (Harry)
}

// Everything the save system needs, in one place.
[Serializable]
public class GameStateData
{
    public ItemId items;
    public ItemId disksPlaced;          // NEW
    public bool radioPowered;
    public bool monolithAwake;
    public bool rescueCalled;
    public byte[] glyphMasks;
    public bool[] gatesOpen;
    public List<string> documentsRead;
}

[DefaultExecutionOrder(-200)]
public class GameState : MonoBehaviour
{
    public static GameState Instance { get; private set; }

    public const int GlyphsPerStructure = 4;
    public const int StructureCount = 3;
    public const int GateCount = 2;
    const byte AllGlyphsMask = (1 << GlyphsPerStructure) - 1;   // 0b1111

    [Header("State (read-only at runtime)")]
    [SerializeField] private ItemId items;
    [SerializeField] private ItemId disksPlaced;                 // NEW
    [SerializeField] private bool radioPowered;
    [SerializeField] private bool monolithAwake;
    [SerializeField] private bool rescueCalled;
    [SerializeField] private byte[] glyphMasks = new byte[StructureCount];   // one bit per glyph
    [SerializeField] private bool[] gatesOpen = new bool[GateCount];
    [SerializeField] private List<string> documentsRead = new List<string>();

    [Header("Config")]
    [Tooltip("Which key opens each gate. Index 0 = Gate1, index 1 = Gate2.")]
    [SerializeField] private ItemId[] gateKeys = { ItemId.GateKey1, ItemId.GateKey2 };

    public bool RadioPowered => radioPowered;
    public bool MonolithAwake => monolithAwake;
    public bool RescueCalled => rescueCalled;
    public bool HasAllDisks => Has(ItemId.AllDisks);
    public bool HasPlacedAllDisks => (disksPlaced & ItemId.AllDisks) == ItemId.AllDisks;   // NEW
    public bool PortalOpen => monolithAwake;                    // monolith wakes -> whirlpool portal restored
    public bool CanCallForRescue => radioPowered && monolithAwake;

    // Subscribe to these from UI, monolith, whirlpool, radio, glyphs, doors, gates, etc.
    public event Action<ItemId> OnItemCollected;                // once per newly collected item
    public event Action OnItemsChanged;                         // any change (give, remove, reset, load)
    public event Action<ItemId> OnDiskPlaced;                   // NEW
    public event Action OnRadioPowered;
    public event Action OnMonolithAwake;
    public event Action OnRescueCalled;                         // ending trigger
    public event Action<StructureId, int> OnGlyphLit;           // structure, glyph index 0-3
    public event Action<StructureId> OnDoorUnlocked;            // all four glyphs lit
    public event Action<GateId> OnGateOpened;
    public event Action<string> OnDocumentRead;
    public event Action OnStateLoaded;                          // refresh visuals (glyphs, doors, gates) after load/reset

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        EnsureArrays();
    }

    void OnValidate() => EnsureArrays();

    void EnsureArrays()
    {
        if (glyphMasks == null || glyphMasks.Length != StructureCount)
            Array.Resize(ref glyphMasks, StructureCount);
        if (gatesOpen == null || gatesOpen.Length != GateCount)
            Array.Resize(ref gatesOpen, GateCount);
        if (gateKeys == null || gateKeys.Length != GateCount)
            gateKeys = new[] { ItemId.GateKey1, ItemId.GateKey2 };
        if (documentsRead == null)
            documentsRead = new List<string>();
    }

    // ---------- Items ----------

    public bool Has(ItemId item) => item != ItemId.None && (items & item) == item;

    public void Give(ItemId item)
    {
        if (item == ItemId.None || Has(item)) return;
        items |= item;
        OnItemCollected?.Invoke(item);
        OnItemsChanged?.Invoke();
    }

    public void Remove(ItemId item)
    {
        if (item == ItemId.None || (items & item) == ItemId.None) return;
        items &= ~item;
        OnItemsChanged?.Invoke();
    }

    // ---------- Rune disk placement (NEW) ----------

    public bool IsDiskPlaced(ItemId disk) => disk != ItemId.None && (disksPlaced & disk) == disk;

    // Interact with a pedestal holding the disk. The disk stays in the inventory.
    public bool TryPlaceDisk(ItemId disk)
    {
        if (IsDiskPlaced(disk)) return true;
        if (!Has(disk)) return false;
        disksPlaced |= disk;
        OnDiskPlaced?.Invoke(disk);
        return true;
    }

    // ---------- Glyphs and doors ----------

    public bool IsGlyphLit(StructureId s, int glyph)
    {
        if (glyph < 0 || glyph >= GlyphsPerStructure) return false;
        return (glyphMasks[(int)s] & (1 << glyph)) != 0;
    }

    public int LitGlyphCount(StructureId s)
    {
        int count = 0;
        for (int i = 0; i < GlyphsPerStructure; i++)
            if (IsGlyphLit(s, i)) count++;
        return count;
    }

    public bool IsDoorUnlocked(StructureId s) => glyphMasks[(int)s] == AllGlyphsMask;

    // Call when a glyph finishes its ~4 second charge. Lit glyphs stay lit forever.
    public void LightGlyph(StructureId s, int glyph)
    {
        if (glyph < 0 || glyph >= GlyphsPerStructure) return;
        if (IsGlyphLit(s, glyph)) return;

        glyphMasks[(int)s] |= (byte)(1 << glyph);
        OnGlyphLit?.Invoke(s, glyph);

        if (IsDoorUnlocked(s))
            OnDoorUnlocked?.Invoke(s);
    }

    // ---------- Gates ----------

    public bool IsGateOpen(GateId g) => gatesOpen[(int)g];
    public bool HasGateKey(GateId g) => Has(gateKeys[(int)g]);

    // Call when the player walks into a gate trigger. Returns true if it is (now) open.
    // The key is not consumed, and the gate stays open for the rest of the game.
    public bool TryOpenGate(GateId g)
    {
        int i = (int)g;
        if (gatesOpen[i]) return true;
        if (!Has(gateKeys[i])) return false;

        gatesOpen[i] = true;
        OnGateOpened?.Invoke(g);
        return true;
    }

    // ---------- Radio, monolith, ending ----------

    // Interact with the radio holding the cable: consumes it and powers the radio.
    public bool TryPowerRadio()
    {
        if (radioPowered) return true;
        if (!Has(ItemId.PowerCable)) return false;
        Remove(ItemId.PowerCable);
        PowerRadio();
        return true;
    }

    public void PowerRadio()
    {
        if (radioPowered) return;
        radioPowered = true;
        OnRadioPowered?.Invoke();
    }

    // Call from the monolith when the player interacts with it. Returns true if it woke up.
    public bool TryAwakenMonolith()
    {
        if (monolithAwake) return true;
        if (!HasAllDisks) return false;
        monolithAwake = true;
        OnMonolithAwake?.Invoke();
        return true;
    }

    // Call from the radio once it's powered and the portal is open.
    public bool TryCallForRescue()
    {
        if (rescueCalled) return true;
        if (!CanCallForRescue) return false;
        rescueCalled = true;
        OnRescueCalled?.Invoke();
        return true;
    }

    // ---------- Documents ----------
    public const int DocumentCount = 10;
    public int DocumentsReadCount => documentsRead.Count;

    public bool HasReadDocument(string id) => documentsRead.Contains(id);

    public void MarkDocumentRead(string id)
    {
        if (string.IsNullOrEmpty(id) || documentsRead.Contains(id)) return;
        documentsRead.Add(id);
        OnDocumentRead?.Invoke(id);
    }

    // ---------- Reset and save/load ----------

    // "New Game" only. Do NOT call on checkpoint respawn:
    // respawn doesn't reload the scene, so progress stays.
    public void ResetState()
    {
        items = ItemId.None;
        disksPlaced = ItemId.None;      // NEW
        radioPowered = false;
        monolithAwake = false;
        rescueCalled = false;
        Array.Clear(glyphMasks, 0, glyphMasks.Length);
        Array.Clear(gatesOpen, 0, gatesOpen.Length);
        documentsRead.Clear();
        OnItemsChanged?.Invoke();
        OnStateLoaded?.Invoke();
    }

    public GameStateData Export()
    {
        return new GameStateData
        {
            items = items,
            disksPlaced = disksPlaced,  // NEW
            radioPowered = radioPowered,
            monolithAwake = monolithAwake,
            rescueCalled = rescueCalled,
            glyphMasks = (byte[])glyphMasks.Clone(),
            gatesOpen = (bool[])gatesOpen.Clone(),
            documentsRead = new List<string>(documentsRead)
        };
    }

    // Applies saved values without firing the "first time" events.
    public void LoadState(GameStateData data)
    {
        if (data == null) return;
        items = data.items;
        disksPlaced = data.disksPlaced; // NEW
        radioPowered = data.radioPowered;
        monolithAwake = data.monolithAwake;
        rescueCalled = data.rescueCalled;

        Array.Clear(glyphMasks, 0, glyphMasks.Length);
        if (data.glyphMasks != null)
            Array.Copy(data.glyphMasks, glyphMasks, Mathf.Min(data.glyphMasks.Length, glyphMasks.Length));

        Array.Clear(gatesOpen, 0, gatesOpen.Length);
        if (data.gatesOpen != null)
            Array.Copy(data.gatesOpen, gatesOpen, Mathf.Min(data.gatesOpen.Length, gatesOpen.Length));

        documentsRead = data.documentsRead != null ? new List<string>(data.documentsRead) : new List<string>();

        OnItemsChanged?.Invoke();
        OnStateLoaded?.Invoke();
    }
}