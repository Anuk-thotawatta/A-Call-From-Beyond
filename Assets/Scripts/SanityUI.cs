using UnityEngine;
using UnityEngine.UI;

public class SanityUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerSanity playerSanity;

    [SerializeField] private Image sanityFill;

    [Header("Eye Images")]
    [SerializeField] private Image eye0;
    [SerializeField] private Image eye1;
    [SerializeField] private Image eye2;
    [SerializeField] private Image eye3;

    private void Start()
    {
        playerSanity.OnSanityChanged += UpdateUI;

        UpdateUI(playerSanity.CurrentSanity, playerSanity.MaxSanity);
    }

    private void OnDestroy()
    {
        if (playerSanity != null)
            playerSanity.OnSanityChanged -= UpdateUI;
    }

    private void UpdateUI(float current, float max)
    {
        float percent = current / max;

        // Fill from bottom to top
        sanityFill.fillAmount = percent;

        eye0.gameObject.SetActive(percent < 0.25f);

        eye1.gameObject.SetActive(percent >= 0.25f &&
                                  percent < 0.50f);

        eye2.gameObject.SetActive(percent >= 0.50f &&
                                  percent < 0.75f);

        eye3.gameObject.SetActive(percent >= 0.75f);
    }
}