using UnityEngine;

/// <summary>
/// A soft, always-readable highlight (a glowing disc or ring that faces the player) used by the Salazar puzzle to show what to look at
/// next. It uses the project's own additive "EscapeRoom/Glow" shader and the wand's glow texture, so it is cheap on the headset.
/// It can also drive a SnakeRoomFireSource (the room's own way of lighting things - Unity point lights are off on Quest), so the
/// object it belongs to is lit while it glows.
/// Set(0..1) fades it in and out; the pulse is gentle.
/// </summary>
public class SalazarGlow : MonoBehaviour
{
    [Tooltip("Material with the EscapeRoom/Glow shader (a copy is made, so every glow has its own colour).")]
    public Material template;
    public Color color = new Color(0.25f, 1f, 0.45f, 1f);
    [Tooltip("Width of the glow in metres.")]
    public float size = 0.6f;
    [Tooltip("A thin ring instead of a soft disc.")]
    public bool ring;
    [Tooltip("Always turns towards the player's eyes. Off = it stays flat (e.g. on a wall).")]
    public bool billboard = true;
    [Range(0f, 1f)] public float pulse = 0.25f;
    public float pulseSpeed = 3f;
    public float fadeSpeed = 3f;
    public float maxIntensity = 1f;
    [Tooltip("Level at the start (0 = off). A torch halo uses a steady level, the puzzle objects start at 0.")]
    [Range(0f, 1f)] public float startLevel = 0f;
    [Header("Optional: also light the nearby surfaces")]
    public SnakeRoomFireSource fire;

    float m_Level, m_Target, m_Seed;
    MeshRenderer m_Quad;
    Material m_Mat;
    static readonly int ColorId = Shader.PropertyToID("_Color");
    static readonly int MainTexId = Shader.PropertyToID("_MainTex");

    public float Level => m_Level;

    void Awake()
    {
        m_Seed = Random.value * 10f;
        Build();
        if (fire != null) fire.enabled = false;
        if (startLevel > 0f) { m_Target = m_Level = startLevel; }
    }

    void Build()
    {
        if (m_Quad != null) return;
        Material src = template;
        if (src == null)
        {
            var sh = Shader.Find("EscapeRoom/Glow");
            if (sh == null) { Debug.LogWarning("[Salazar] The glow shader EscapeRoom/Glow was not found; " + name + " will not glow."); return; }
            src = new Material(sh);
        }
        m_Mat = new Material(src);
        m_Mat.SetTexture(MainTexId, ring ? GameHUD.RingTexture(0.12f) : Wand.GlowTexture());
        m_Quad = Wand.CreateQuad("GlowQuad", transform, m_Mat);
        m_Quad.transform.localScale = Vector3.one * size;
        m_Quad.enabled = false;
    }

    /// <summary>0 = off, 1 = full (fades smoothly).</summary>
    public void Set(float level) { m_Target = Mathf.Clamp01(level); }

    /// <summary>Jump straight to a level (no fade).</summary>
    public void SetNow(float level) { m_Target = m_Level = Mathf.Clamp01(level); }

    void LateUpdate()
    {
        m_Level = Mathf.MoveTowards(m_Level, m_Target, Time.deltaTime * fadeSpeed);
        bool on = m_Level > 0.01f;
        float p = 1f - pulse + pulse * (0.5f + 0.5f * Mathf.Sin(Time.time * pulseSpeed + m_Seed));
        if (m_Quad != null)
        {
            m_Quad.enabled = on;
            if (on)
            {
                Color c = color * (m_Level * p * maxIntensity);
                c.a = 1f;
                m_Mat.SetColor(ColorId, c);
                m_Quad.transform.localScale = Vector3.one * size;
                if (billboard)
                {
                    var cam = Camera.main;
                    if (cam != null) m_Quad.transform.rotation = Quaternion.LookRotation(m_Quad.transform.position - cam.transform.position);
                }
                else
                {
                    m_Quad.transform.localRotation = Quaternion.identity;
                }
            }
        }
        if (fire != null)
        {
            fire.extra = m_Level * p;
            fire.enabled = on;
        }
    }

    void OnDestroy()
    {
        if (m_Mat != null) Destroy(m_Mat);
    }
}
