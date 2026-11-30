using System;
using UnityEngine;

public class GameState : MonoBehaviour
{
    public static GameState Instance { get; private set; }

    [Header("Config")]
    [SerializeField] private int keysRequired = 4;

    [Header("State (read-only at runtime)")]
    [SerializeField] private bool radioPowered;
    [SerializeField] private bool monolithAwake;
    [SerializeField] private int keys;

    public bool RadioPowered => radioPowered;
    public bool MonolithAwake => monolithAwake;
    public int Keys => keys;
    public int KeysRequired => keysRequired;
    public bool HasAllKeys => keys >= keysRequired;

    // Subscribe to these from UI, monolith, whirlpool, radio, etc.
    public event Action<int> OnKeysChanged;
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

    public void AddKey()
    {
        if (keys >= keysRequired) return;
        keys++;
        OnKeysChanged?.Invoke(keys);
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
        if (!HasAllKeys) return false;
        monolithAwake = true;
        OnMonolithAwake?.Invoke();
        return true;
    }

    public void ResetState()
    {
        radioPowered = false;
        monolithAwake = false;
        keys = 0;
        OnKeysChanged?.Invoke(keys);
    }

    // For the save system later: apply loaded values without firing "first time" events twice.
    public void LoadState(int savedKeys, bool savedRadio, bool savedMonolith)
    {
        keys = Mathf.Clamp(savedKeys, 0, keysRequired);
        radioPowered = savedRadio;
        monolithAwake = savedMonolith;
        OnKeysChanged?.Invoke(keys);
    }
}