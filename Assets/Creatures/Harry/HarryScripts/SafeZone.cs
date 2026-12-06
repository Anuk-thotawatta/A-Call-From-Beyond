using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class SafeZone : MonoBehaviour
{
    static readonly List<SafeZone> zones = new List<SafeZone>();
    Collider col;

    void Awake()
    {
        col = GetComponent<Collider>();
        col.isTrigger = true;
    }

    void OnEnable()  => zones.Add(this);
    void OnDisable() => zones.Remove(this);

    public static bool IsSafe(Vector3 point)
    {
        foreach (var z in zones)
            if (z.col != null && (z.col.ClosestPoint(point) - point).sqrMagnitude < 0.0001f)
                return true;
        return false;
    }
}