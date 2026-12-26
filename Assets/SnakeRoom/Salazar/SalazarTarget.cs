using UnityEngine;

/// <summary>
/// The magic target on the corridor wall (a big ring, 1.3 m wide, so a throw in VR does not have to be exact).
/// A CHARGED stone that hits it makes it light up and fires <see cref="Hit"/>. An uncharged stone only gets a dull sound and a short hint.
/// The puzzle arms and disarms it.
/// </summary>
public class SalazarTarget : MonoBehaviour
{
    public SalazarGlow ringGlow;
    public SalazarGlow coreGlow;
    [Tooltip("Where a test throw aims (the middle of the ring).")]
    public Transform aimPoint;

    public string notChargedMessage = "האבן אינה טעונה. אחזו בה ולחצו על ההדק.";

    /// <summary>True once a charged stone has hit it.</summary>
    public bool Struck { get; private set; }
    public bool Armed { get; set; }
    public event System.Action Hit;

    float m_NextMessage;
    float m_Flash;

    public Vector3 AimPosition => aimPoint != null ? aimPoint.position : transform.position;

    public void OnStoneHit(SalazarStone stone, float speed)
    {
        if (Struck || !Armed || stone == null) return;
        if (!stone.Charged)
        {
            SalazarFx.Play(AimPosition, SalazarFx.Denied(), 0.7f);
            if (Time.time >= m_NextMessage)
            {
                m_NextMessage = Time.time + 8f;
                SnakeRoomUtil.Say(notChargedMessage, 5f);
            }
            Debug.Log("[Salazar] The stone hit the target but is not charged.");
            return;
        }
        Struck = true;
        m_Flash = 1f;
        SalazarFx.Play(AimPosition, SalazarFx.Hit(), 1f);
        Debug.Log("[Salazar] The charged stone hit the target (speed " + speed.ToString("0.0") + " m/s).");
        Hit?.Invoke();
    }

    /// <summary>Show the target: 0 = dark, 0.4 = quietly waiting, 1 = "throw at me".</summary>
    public void SetAttention(float level)
    {
        if (ringGlow != null) ringGlow.Set(level);
        if (coreGlow != null && !Struck) coreGlow.Set(level * 0.6f);
    }

    public void ResetTarget()
    {
        Struck = false;
        Armed = false;
        m_Flash = 0f;
        if (ringGlow != null) ringGlow.SetNow(0f);
        if (coreGlow != null) coreGlow.SetNow(0f);
    }

    void Update()
    {
        if (Struck && coreGlow != null)
        {
            m_Flash = Mathf.MoveTowards(m_Flash, 0.55f, Time.deltaTime * 0.8f);
            coreGlow.Set(m_Flash);
            if (ringGlow != null) ringGlow.Set(0.75f);
        }
    }
}
