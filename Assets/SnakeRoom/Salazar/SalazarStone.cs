using UnityEngine;

/// <summary>
/// Salazar's magic stone. Grab it with the GRIP; while you hold it, press the TRIGGER and it charges: it starts to glow green, hums, and
/// the hand buzzes. A charged stone that is THROWN (let go of the grip while the hand is moving - the toolkit gives it the hand's speed)
/// and hits the target opens the puzzle's next part. An uncharged stone does nothing to the target.
/// If the stone falls out of the corridor it goes back to its pedestal (still charged, so nobody has to charge it twice).
/// </summary>
public class SalazarStone : SalazarItem
{
    [Header("Parts")]
    public SalazarGlow glow;
    [Tooltip("The crystal's renderer (its own material copy is lit up while charged).")]
    public Renderer body;

    [Header("Look")]
    public Color idleSelfLight = new Color(0.02f, 0.10f, 0.04f, 1f);
    public Color chargedSelfLight = new Color(0.15f, 0.95f, 0.40f, 1f);
    public float chargeSeconds = 0.9f;

    public bool Charged { get; private set; }
    /// <summary>Raised once, when the stone has just been charged.</summary>
    public event System.Action BecameCharged;

    Material m_BodyMat;
    float m_Power;                        // 0..1, how bright the charge is
    float m_ChargeStart = -1f;
    AudioSource m_Hum;
    float m_NextClack;
    bool m_Hint;
    static readonly int SelfLightId = Shader.PropertyToID("_SelfLight");

    protected override void Awake()
    {
        base.Awake();
        if (body != null) m_BodyMat = body.material;           // own copy
        m_Hum = SalazarFx.MakeLoop(transform, "Hum", SalazarFx.Hum(), 0.22f);
        ApplyLook(0f);
    }

    /// <summary>Soft attention glow on the stone while it waits to be picked up (off once charged).</summary>
    public void SetHint(bool on)
    {
        m_Hint = on;
        if (!Charged && glow != null) glow.Set(on ? 0.45f : 0f);
    }

    protected override void OnTrigger()
    {
        if (Charged) { Buzz(0.1f, 0.03f); return; }
        Charge();
    }

    /// <summary>Charge the stone (the trigger does this; the editor test key too).</summary>
    public void Charge()
    {
        if (Charged) return;
        Charged = true;
        m_ChargeStart = Time.time;
        SalazarFx.Play(transform.position, SalazarFx.Charge(), 0.9f);
        Buzz(0.6f, 0.35f);
        if (glow != null) glow.Set(1f);
        if (m_Hum != null) { m_Hum.Play(); }
        Debug.Log("[Salazar] The stone is charged.");
        BecameCharged?.Invoke();
    }

    /// <summary>Back to a plain, uncharged stone on its pedestal (the room was reset).</summary>
    public void ResetStone()
    {
        Charged = false;
        m_ChargeStart = -1f;
        m_Power = 0f;
        if (m_Hum != null) m_Hum.Stop();
        if (glow != null) glow.SetNow(0f);
        ApplyLook(0f);
        if (!IsHeld) ReturnHome("reset");
    }

    protected override void Update()
    {
        base.Update();
        if (Charged)
        {
            m_Power = m_ChargeStart < 0f ? 1f : Mathf.Clamp01((Time.time - m_ChargeStart) / Mathf.Max(0.05f, chargeSeconds));
            ApplyLook(m_Power);
        }
    }

    void ApplyLook(float power)
    {
        if (m_BodyMat != null && m_BodyMat.HasProperty(SelfLightId))
            m_BodyMat.SetColor(SelfLightId, Color.Lerp(idleSelfLight, chargedSelfLight, power));
    }

    void OnCollisionEnter(Collision c)
    {
        if (IsHeld) return;
        float speed = c.relativeVelocity.magnitude;
        var target = c.collider.GetComponentInParent<SalazarTarget>();
        if (target != null && speed > 1.2f)
        {
            target.OnStoneHit(this, speed);
            return;
        }
        if (speed > 1.5f && Time.time >= m_NextClack)
        {
            m_NextClack = Time.time + 0.15f;
            SalazarFx.Play(transform.position, SalazarFx.Clack(), Mathf.Clamp01(speed / 6f));
        }
    }

    protected override void OnReturned()
    {
        // stays charged: the player never has to repeat the charging
        if (glow != null) glow.Set(Charged ? 1f : (m_Hint ? 0.45f : 0f));
    }

    /// <summary>Editor test only: throw the stone so that it flies to a point (the real physics still decides the hit).</summary>
    public void DebugThrowAt(Vector3 destination)
    {
        if (IsHeld) return;
        const float t = 0.9f;
        Vector3 v = (destination - transform.position) / t - 0.5f * Physics.gravity * t;
        Body.isKinematic = false;
        Body.linearVelocity = v;
        Body.angularVelocity = Random.insideUnitSphere * 3f;
    }
}
