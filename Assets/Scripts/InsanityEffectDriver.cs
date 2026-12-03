using UnityEngine;

public class InsanityEffectDriver : MonoBehaviour
{
    [SerializeField] private PlayerSanity sanity;
    [SerializeField] private Material insanityMaterial;   // InsanityFullscreenMat

    [Header("Shape")]
    [SerializeField] private float maxIntensity = 1.5f;
    [SerializeField] private AnimationCurve response = AnimationCurve.EaseInOut(0, 0, 1, 1);
    [SerializeField] private float smoothing = 4f;

    private static readonly int IntensityId = Shader.PropertyToID("_Intensity");
    private float current;

    private void Reset() => sanity = GetComponent<PlayerSanity>();

    private void Update()
    {
        if (sanity == null || insanityMaterial == null) return;

        float target = response.Evaluate(sanity.SanityNormalized) * maxIntensity;
        current = Mathf.Lerp(current, target, 1f - Mathf.Exp(-smoothing * Time.deltaTime));
        insanityMaterial.SetFloat(IntensityId, current);
    }

    private void OnDisable()
    {
        if (insanityMaterial != null) insanityMaterial.SetFloat(IntensityId, 0f);
    }
}