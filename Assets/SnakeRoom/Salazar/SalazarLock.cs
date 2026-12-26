using UnityEngine;

/// <summary>
/// One of the three magic lock crystals around the book cage. A CHARGED crystal thrown at it neutralises it: it flashes, rings,
/// throws sparkles and turns from a pulsing red-violet to a calm, dark and quiet crystal.
/// It has a small solid collider and a bigger invisible zone (trigger) so that a throw does not have to be exact.
/// </summary>
public class SalazarLock : MonoBehaviour
{
    public Renderer body;
    public SalazarGlow glow;
    [Tooltip("Where a test throw aims.")]
    public Transform aimPoint;
    public Color activeColor = new Color(0.85f, 0.25f, 0.55f, 1f);
    public Color calmColor = new Color(0.10f, 0.10f, 0.14f, 1f);
    public string notChargedMessage = "הגביש אינו טעון. אחזו בו ולחצו על ההדק.";
    public float minSpeed = 0.8f;

    public bool Neutralised { get; private set; }
    public bool Armed { get; set; }
    public event System.Action WasNeutralised;

    Material m_Mat;
    float m_Flash;
    float m_Phase;     // each lock pulses a little out of step with the others
    static readonly int SelfLightId = Shader.PropertyToID("_SelfLight");
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    public Vector3 AimPosition => aimPoint != null ? aimPoint.position : transform.position;

    void Awake()
    {
        m_Phase = Random.value * 6.28f;
        if (body != null) m_Mat = body.material;
        ApplyLook(1f);
    }

    public void OnCrystalHit(SalazarCrystal crystal, float speed)
    {
        if (Neutralised || !Armed || crystal == null || speed < minSpeed) return;
        if (!crystal.Charged)
        {
            SalazarFx.Play(AimPosition, SalazarFx.Denied(), 0.6f);
            if (crystal.NotChargedHint()) SnakeRoomUtil.Say(notChargedMessage, 5f);
            crystal.AttemptDone(1.0f);
            return;
        }
        Neutralised = true;
        m_Flash = 1f;
        SalazarFx.Play(AimPosition, SalazarFx.Hit(), 1f);
        SalazarFx.Play(AimPosition, SalazarFx.Charge(), 0.7f);
        if (Wand.Instance != null) Wand.Instance.Sparkle(new Color(0.6f, 1f, 0.8f), 40);
        crystal.AttemptDone(1.2f);
        Debug.Log("[Salazar] Lock crystal " + name + " neutralised (speed " + speed.ToString("0.0") + ").");
        WasNeutralised?.Invoke();
    }

    public void SetAttention(float level)
    {
        if (glow != null && !Neutralised) glow.Set(level);
    }

    public void ResetLock()
    {
        Neutralised = false;
        Armed = false;
        m_Flash = 0f;
        if (glow != null) glow.SetNow(0f);
        ApplyLook(1f);
    }

    void Update()
    {
        if (!Neutralised) { ApplyLook(Armed ? 0.8f + 0.2f * Mathf.Sin(Time.time * 3f + m_Phase) : 0.6f); return; }
        m_Flash = Mathf.MoveTowards(m_Flash, 0f, Time.deltaTime * 0.7f);
        ApplyLook(m_Flash * 0.9f);
        if (glow != null) glow.Set(m_Flash * 0.8f);
    }

    // level 1 = pulsing active, 0 = calm
    void ApplyLook(float level)
    {
        if (m_Mat == null) return;
        if (m_Mat.HasProperty(SelfLightId)) m_Mat.SetColor(SelfLightId, Color.Lerp(Color.black, activeColor, Mathf.Clamp01(level)) * 0.9f);
        if (m_Mat.HasProperty(BaseColorId)) m_Mat.SetColor(BaseColorId, Color.Lerp(calmColor, activeColor * 0.7f, Neutralised ? m_Flash : Mathf.Clamp01(level)));
    }
}
