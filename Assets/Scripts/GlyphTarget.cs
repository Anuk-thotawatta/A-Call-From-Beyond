using UnityEngine;

public class GlyphTarget : MonoBehaviour
{
    [Header("Puzzle")]
    public StructureId structure;
    [Tooltip("0-3. Must match the symbol above the door that this glyph lights.")]
    [Range(0, 3)] public int glyphIndex;
    public float chargeTime = 4f;
    [Tooltip("Seconds of progress lost per second once the beam leaves. 0 = never lose progress.")]
    public float decayRate = 0.5f;

    [Header("Visuals")]
    [Tooltip("The glowing 2D glyph on the wall.")]
    public SpriteRenderer wallGlyph;
    [Tooltip("The matching symbol above the door.")]
    public SpriteRenderer doorGlyph;
    public Color glowColor = new Color(0.3f, 0.9f, 1f, 1f);
    [Range(0f, 1f)] public float wallIdleAlpha = 0.1f;    // faint hint so glyphs can be spotted
    [Range(0f, 1f)] public float doorIdleAlpha = 0.05f;
    [Tooltip("Optional small point light next to the glyph.")]
    public Light glowLight;
    public float litLightIntensity = 2f;

    [Header("Audio")]
    public AudioClip litSound;

    float progress;
    float lastChargeTime = -10f;
    bool lit;

    public bool IsLit => lit;

    void Start()
    {
        var gs = GameState.Instance;
        if (gs != null)
        {
            gs.OnGlyphLit += HandleGlyphLit;
            gs.OnStateLoaded += Refresh;
        }
        Refresh();
    }

    void OnDestroy()
    {
        var gs = GameState.Instance;
        if (gs != null)
        {
            gs.OnGlyphLit -= HandleGlyphLit;
            gs.OnStateLoaded -= Refresh;
        }
    }

    // Snap to the saved state with no sound (scene start, load, reset)
    void Refresh()
    {
        var gs = GameState.Instance;
        lit = gs != null && gs.IsGlyphLit(structure, glyphIndex);
        progress = lit ? chargeTime : 0f;
        Apply();
    }

    void HandleGlyphLit(StructureId s, int g)
    {
        if (s != structure || g != glyphIndex) return;
        lit = true;
        progress = chargeTime;
        Apply();
        if (litSound != null)
            AudioSource.PlayClipAtPoint(litSound, transform.position);
    }

    // Called by GlyphCharger every frame the beam is on this glyph
    public void Charge(float dt)
    {
        if (lit) return;
        lastChargeTime = Time.time;
        progress += dt;
        if (progress >= chargeTime)
        {
            progress = chargeTime;
            GameState.Instance.LightGlyph(structure, glyphIndex);   // fires OnGlyphLit
        }
    }

    void Update()
    {
        if (lit) return;
        // Lose progress slowly once the beam has left
        if (progress > 0f && Time.time - lastChargeTime > 0.15f)
            progress = Mathf.Max(0f, progress - decayRate * Time.deltaTime);
        Apply();
    }

    void Apply()
    {
        float p = chargeTime > 0f ? progress / chargeTime : 1f;

        if (wallGlyph != null)
        {
            Color c = glowColor;
            c.a = lit ? 1f : Mathf.Lerp(wallIdleAlpha, 1f, p);
            wallGlyph.color = c;
        }
        if (doorGlyph != null)
        {
            Color c = glowColor;
            c.a = lit ? 1f : doorIdleAlpha;
            doorGlyph.color = c;
        }
        if (glowLight != null)
        {
            glowLight.enabled = lit || p > 0f;
            glowLight.intensity = (lit ? 1f : p) * litLightIntensity;
        }
    }

    void OnValidate()
    {
        //if (wallGlyph == null) Debug.LogWarning($"{name}: wallGlyph is empty.", this);
        //if (doorGlyph == null) Debug.LogWarning($"{name}: doorGlyph is empty, so no door symbol will light.", this);
    }
}