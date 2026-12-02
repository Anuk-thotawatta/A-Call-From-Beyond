using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class SanityEffects : MonoBehaviour
{
    [Header("References")]
    public PlayerSanity sanity;
    public Volume volume;


    private FilmGrain grain;
    private ChromaticAberration chromatic;
    private LensDistortion distortion;
    private ColorAdjustments colorAdjust;


    private float sanityPercent;

    private float baseFilmGrain;


    private void Start()
    {
        volume.profile.TryGet(out grain);
        volume.profile.TryGet(out chromatic);
        volume.profile.TryGet(out distortion);
        volume.profile.TryGet(out colorAdjust);


        // Store your original gloomy film grain value
        if (grain != null)
        {
            baseFilmGrain = grain.intensity.value;
        }


        sanity.OnSanityChanged += UpdateSanity;


        // Apply starting sanity value
        UpdateSanity(
            sanity.CurrentSanity,
            sanity.MaxSanity
        );
    }


    private void OnDestroy()
    {
        if (sanity != null)
        {
            sanity.OnSanityChanged -= UpdateSanity;
        }
    }


    private void UpdateSanity(float current, float max)
    {
        sanityPercent = max > 0f ? current / max : 0f;
    }


    private void Update()
    {
        float sanityEffect = Mathf.Clamp01(sanityPercent);

        Debug.Log("Sanity: " + sanityPercent);
        // Stronger film grain
        if (grain != null)
        {
            grain.intensity.value = Mathf.Lerp(
                baseFilmGrain,
                1f,
                sanityEffect
            );
        }


        // Strong color splitting
        if (chromatic != null)
        {
            chromatic.intensity.value = Mathf.Lerp(
                0f,
                1f,
                sanityEffect
            );
        }


        // Stronger reality warping
        if (distortion != null)
        {
            distortion.intensity.value = Mathf.Lerp(
                0f,
                -0.35f,
                sanityEffect
            );
        }


        // Lose color as insanity rises
        if (colorAdjust != null)
        {
            colorAdjust.saturation.value = Mathf.Lerp(
                0f,
                -80f,
                sanityEffect
            );
        }
    }
}