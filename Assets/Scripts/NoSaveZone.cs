using System.Collections.Generic;
using UnityEngine;

// Put on an object with a Box/Sphere/Capsule collider (Is Trigger on).
// While the player is inside, SaveManager refuses to write a save.
public class NoSaveZone : MonoBehaviour
{
    static readonly List<NoSaveZone> zones = new List<NoSaveZone>();

    Collider col;

    // True if the point is inside any active no-save zone
    public static bool Contains(Vector3 point)
    {
        for (int i = 0; i < zones.Count; i++)
            if (zones[i].Overlaps(point)) return true;
        return false;
    }

    void Awake() => col = GetComponent<Collider>();

    void Reset()
    {
        var c = GetComponent<Collider>();
        if (c) c.isTrigger = true;
    }

    void OnEnable()  { if (!zones.Contains(this)) zones.Add(this); }
    void OnDisable() { zones.Remove(this); }

    bool Overlaps(Vector3 p)
    {
        if (col == null || !col.enabled) return false;
        return col.ClosestPoint(p) == p;   // equals the point itself when the point is inside
    }
}