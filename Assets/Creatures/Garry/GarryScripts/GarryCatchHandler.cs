using System.Collections;
using UnityEngine;

public class GarryCatchHandler : MonoBehaviour
{
    [SerializeField] GarryAI monster;           // swap for HarryAI / LarryAI on their copies
    [SerializeField] PlayerSanity playerSanity; // auto-found if empty
    [Tooltip("Seconds to wait (for the capture animation) before the player dies.")]
    [SerializeField] float killDelay = 1.5f;

    void Awake()
    {
        if (!monster) monster = GetComponent<GarryAI>();
        if (!playerSanity) playerSanity = FindAnyObjectByType<PlayerSanity>();
    }

    void OnEnable()  { if (monster) monster.OnCaughtPlayer += HandleCaught; }
    void OnDisable() { if (monster) monster.OnCaughtPlayer -= HandleCaught; }

    void HandleCaught() => StartCoroutine(KillAfterDelay());

    IEnumerator KillAfterDelay()
    {
        // trigger the capture animation here if you have one
        yield return new WaitForSeconds(killDelay);
        if (playerSanity) playerSanity.Kill();
    }
}