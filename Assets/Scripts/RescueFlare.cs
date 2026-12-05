using System.Collections;
using UnityEngine;

public class RescueFlare : MonoBehaviour
{
    [Header("Flight")]
    public float riseHeight = 120f;       // how high it goes above its start position
    public float riseTime = 3.5f;         // seconds to reach the top
    public float sideDrift = 4f;          // slight sideways wobble while rising
    public float hangTime = 12f;          // how long it burns at the top before fading
    public float fadeTime = 3f;

    [Header("Look")]
    public Light flareLight;              // optional point light on the flare
    public float lightIntensity = 40f;
    public float flicker = 0.25f;         // 0 = steady, 0.25 = noticeable flicker
    public TrailRenderer trail;           // optional
    public ParticleSystem sparks;         // optional

    [Header("Audio (optional)")]
    public AudioSource launchAudio;       // put a separate AudioSource on the flare, not the radio's

    Vector3 startPos;

    void OnEnable()
    {
        startPos = transform.position;
        if (flareLight != null) flareLight.intensity = lightIntensity;
        if (trail != null) trail.Clear();
        if (sparks != null) sparks.Play();
        if (launchAudio != null) launchAudio.Play();
        StartCoroutine(Fly());
    }

    IEnumerator Fly()
    {
        // 1. Rise: fast at first, slowing near the top (ease-out)
        float t = 0f;
        Vector3 driftDir = transform.right;
        while (t < riseTime)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / riseTime);
            float eased = 1f - (1f - k) * (1f - k);          // ease-out
            Vector3 pos = startPos
                        + Vector3.up * (riseHeight * eased)
                        + driftDir * (Mathf.Sin(k * 6f) * sideDrift * k);
            transform.position = pos;
            Flicker();
            yield return null;
        }

        // 2. Hang at the top, drifting slowly down like a parachute flare
        Vector3 topPos = transform.position;
        t = 0f;
        while (t < hangTime)
        {
            t += Time.deltaTime;
            transform.position = topPos + Vector3.down * (t * 0.6f)
                                        + driftDir * Mathf.Sin(t * 0.7f) * 1.5f;
            Flicker();
            yield return null;
        }

        // 3. Fade out
        t = 0f;
        while (t < fadeTime)
        {
            t += Time.deltaTime;
            if (flareLight != null)
                flareLight.intensity = Mathf.Lerp(lightIntensity, 0f, t / fadeTime);
            yield return null;
        }

        if (sparks != null) sparks.Stop();
        gameObject.SetActive(false);
    }

    void Flicker()
    {
        if (flareLight == null) return;
        float n = Mathf.PerlinNoise(Time.time * 18f, 0f);     // 0..1
        flareLight.intensity = lightIntensity * (1f - flicker + n * flicker * 2f);
    }
}