using System;
using UnityEngine;

[Flags]
public enum ItemId
{
    None       = 0,
    Flashlight = 1 << 0,
    PowerCable = 1 << 1,
    Disk1      = 1 << 2,
    Disk2      = 1 << 3,
    Disk3      = 1 << 4,
    Disk4      = 1 << 5,
    GateKey1   = 1 << 6,
    GateKey2   = 1 << 7,
    AllDisks   = Disk1 | Disk2 | Disk3 | Disk4
}

public class GameState : MonoBehaviour
{
    public static GameState Instance { get; private set; }

    [Header("State (read-only at runtime)")]
    [SerializeField] private ItemId items;
    [SerializeField] private bool radioPowered;
    [SerializeField] private bool monolithAwake;

    public bool RadioPowered => radioPowered;
    public bool MonolithAwake => monolithAwake;
    public bool HasAllDisks => Has(ItemId.AllDisks);

    // Subscribe to these from UI, monolith, whirlpool, radio, etc.
    public event Action<ItemId> OnItemCollected;   // fires once per newly collected item
    public event Action OnItemsChanged;            // fires on any change (give, remove, reset, load)
    public event Action OnRadioPowered;
    public event Action OnMonolithAwake;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public bool Has(ItemId item) => item != ItemId.None && (items & item) == item;

    public void Give(ItemId item)
    {
        if (item == ItemId.None || Has(item)) return;
        items |= item;
        OnItemCollected?.Invoke(item);
        OnItemsChanged?.Invoke();
    }

    public void Remove(ItemId item)   // e.g. cable used up on the radio
    {
        if (item == ItemId.None || (items & item) == ItemId.None) return;
        items &= ~item;
        OnItemsChanged?.Invoke();
    }

    public void PowerRadio()
    {
        if (radioPowered) return;
        radioPowered = true;
        OnRadioPowered?.Invoke();
    }

    // Call from the monolith when the player interacts with it.
    // Returns true if it woke up.
    public bool TryAwakenMonolith()
    {
        if (monolithAwake) return true;
        if (!HasAllDisks) return false;
        monolithAwake = true;
        OnMonolithAwake?.Invoke();
        return true;
    }

    // Use for "New Game" only. Do NOT call on checkpoint respawn:
    // respawn doesn't reload the scene, so picked-up items stay collected.
    public void ResetState()
    {
        items = ItemId.None;
        radioPowered = false;
        monolithAwake = false;
        OnItemsChanged?.Invoke();
    }

    // For the save system later: apply loaded values without firing "first time" events twice.
    public void LoadState(ItemId savedItems, bool savedRadio, bool savedMonolith)
    {
        items = savedItems;
        radioPowered = savedRadio;
        monolithAwake = savedMonolith;
        OnItemsChanged?.Invoke();
    }
}