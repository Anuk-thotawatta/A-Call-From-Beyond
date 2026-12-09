using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Plays ONLY when the Game scene is entered from the Intro scene (New Game).
// Continue, Restart and pressing Play directly in the Game scene never trigger it.
// Move and look are locked for the whole effect, then released.
public class WakeUpEffect : MonoBehaviour
{
    [Header("Blur")]
    public float blurFarStart = 30f;   // gaussian start distance when barely blurred
    public float blurCurve = 0.5f;     // lower = blur lingers longer as the eyes open

    Volume blurVolume;
    VolumeProfile blurProfile;
    DepthOfField dof;
    public float totalTime = 7f;

    NewMonoBehaviourScript playerInput;   // the player's InputManager script

    void Awake()
    {
        // Read the flag once and reset it so it can never leak into a later load
        bool shouldPlay = IntroText.PlayWakeUp;
        IntroText.PlayWakeUp = false;

        // Awake runs before SaveManager.Start consumes Pending
        if (!shouldPlay || SaveSystem.Pending != null) { Destroy(gameObject); return; }

        Build();
    }

    Image overlay, lidTop, lidBottom;
    GameObject canvasObj;

    void Build()
    {
        canvasObj = new GameObject("WakeUpCanvas");
        var canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;

        overlay = MakeImage("Overlay");
        lidTop = MakeImage("LidTop");
        lidBottom = MakeImage("LidBottom");

        // Runtime blur volume
        blurProfile = ScriptableObject.CreateInstance<VolumeProfile>();
        dof = blurProfile.Add<DepthOfField>(true);
        dof.mode.Override(DepthOfFieldMode.Gaussian);
        dof.gaussianStart.Override(0f);
        dof.gaussianEnd.Override(0.1f);
        dof.gaussianMaxRadius.Override(1.5f);
        dof.highQualitySampling.Override(true);

        var vgo = new GameObject("WakeUpBlurVolume");
        blurVolume = vgo.AddComponent<Volume>();
        blurVolume.isGlobal = true;
        blurVolume.priority = 100;
        blurVolume.weight = 1f;
        blurVolume.sharedProfile = blurProfile;

        SetOpen(0f);
        StartCoroutine(Run());
    }
    Image MakeImage(string n)
    {
        var go = new GameObject(n);
        go.transform.SetParent(canvasObj.transform, false);
        var img = go.AddComponent<Image>();
        img.color = Color.black;
        img.raycastTarget = false;
        return img;
    }

    // open: 0 = eyes shut, 1 = fully open
    void SetOpen(float open)
    {
        float c = 1f - open;         // closed amount

        var top = lidTop.rectTransform;
        top.anchorMin = new Vector2(0f, 1f - c * 0.5f);
        top.anchorMax = new Vector2(1f, 1f);
        top.offsetMin = top.offsetMax = Vector2.zero;

        var bot = lidBottom.rectTransform;
        bot.anchorMin = new Vector2(0f, 0f);
        bot.anchorMax = new Vector2(1f, c * 0.5f);
        bot.offsetMin = bot.offsetMax = Vector2.zero;

        var full = overlay.rectTransform;
        full.anchorMin = Vector2.zero; full.anchorMax = Vector2.one;
        full.offsetMin = full.offsetMax = Vector2.zero;
        overlay.color = new Color(0, 0, 0, Mathf.Clamp01(c * 0.75f)); // dim, blurry feel

        if (dof != null)
        {
            float blur = Mathf.Pow(c, blurCurve);
            float start = Mathf.Lerp(blurFarStart, 0f, blur);
            dof.gaussianStart.value = start;
            dof.gaussianEnd.value = start + 0.1f;
        }
    }

    IEnumerator Run()
    {
        // Wait one frame so the player's input script has finished its own Awake/OnEnable
        yield return null;
        playerInput = FindAnyObjectByType<NewMonoBehaviourScript>();
        if (playerInput != null) playerInput.LockControls();

        // eyes crack open, fall shut, open a bit more, droop, then open fully
        var curve = new AnimationCurve(
            new Keyframe(0.0f, 0.00f),
            new Keyframe(1.0f, 0.00f),
            new Keyframe(2.2f, 0.30f),
            new Keyframe(3.0f, 0.05f),
            new Keyframe(4.2f, 0.55f),
            new Keyframe(4.8f, 0.35f),
            new Keyframe(totalTime, 1.00f));
        for (int i = 0; i < curve.length; i++) curve.SmoothTangents(i, 0f);

        float t = 0f;
        while (t < totalTime)
        {
            t += Time.unscaledDeltaTime;
            SetOpen(curve.Evaluate(t));

            // Keep it locked: pausing and resuming would otherwise re-enable the controls
            if (playerInput != null) playerInput.LockControls();

            yield return null;
        }

        if (playerInput != null) playerInput.UnlockControls();

        Destroy(canvasObj);
        Destroy(gameObject);
        if (playerInput != null) playerInput.UnlockControls();

        if (blurVolume != null) Destroy(blurVolume.gameObject);
        if (blurProfile != null) Destroy(blurProfile);
        Destroy(canvasObj);
        Destroy(gameObject);
    }
}