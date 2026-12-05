using System;
using UnityEngine;

public enum NoiseType { Footstep, Rock }

// Global "something made a noise" channel.
public static class NoiseEvents
{
    public static event Action<Vector3, float, NoiseType> OnNoise;

    public static void Emit(Vector3 position, float radius, NoiseType type = NoiseType.Footstep)
    {
        OnNoise?.Invoke(position, radius, type);
    }
}