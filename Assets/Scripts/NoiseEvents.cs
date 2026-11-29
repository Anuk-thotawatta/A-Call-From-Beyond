using System;
using UnityEngine;

// Global "something made a noise" channel.
// Anything can call NoiseEvents.Emit(...); monsters listen via NoiseListener.
public static class NoiseEvents
{
    public static event Action<Vector3, float> OnNoise;

    public static void Emit(Vector3 position, float radius)
    {
        OnNoise?.Invoke(position, radius);
    }
}
