using UnityEngine;

/// <summary>
/// The magic crystal that stands on the stand in front of the book cage (it replaces the old egg-shaped stone).
/// Grab it with the GRIP. While you hold it, the TRIGGER charges it (it glows, rings like a small bell and the hand buzzes).
/// Let go of the grip while the hand moves and it flies (the XR toolkit gives it the hand's speed). A CHARGED crystal that touches a
/// lock crystal (<see cref="SalazarLock"/>) neutralises it.
/// After EVERY attempt (a hit, a miss, or just letting go) the crystal goes back to its stand by magic after a short delay, so the player
/// never has to walk after it. It keeps its charge, so nobody has to charge it twice.
/// While it is held the wand is off (SalazarHold), so the trigger can never cast a spell by accident.
/// </summary>
public class SalazarCrystal : SalazarItem
{
    [Header("Parts")]
    public SalazarGlow glow;
    public Renderer body;
    [Tooltip("V5: plain unlit materials (the same brightness from every side): dim when idle, bright when charged. Cheap on Quest 2.")]
    public Material idleMat, chargedMat;
    bool m_ShowCharged;

    [Header("Look")]
    public Color idleSelfLight = new Color(0.02f, 0.12f, 0.06f, 1f);
    public Color chargedSelfLight = new Color(0.25f, 0.95f, 0.55f, 1f);
    public float chargeSeconds = 0.8f;

    [Header("Return")]
    [Tooltip("Seconds after the player lets go (or after a hit) until the crystal flies back to its stand.")]
    public float returnDelay = 2.0f;
    [Tooltip("The crystal may be anywhere closer than this to its stand (metres).")]
    public float maxDistanceFromHome = 14f;

    public bool Charged { get; private set; }
    public event System.Action BecameCharged;

    Material m_BodyMat;
    float m_Power, m_ChargeStart = -1f;
    float m_ReturnAt = -1f;
    float m_NextClack;
    float m_NextHint;
    bool m_Hint;
    AudioSource m_Hum;
    static readonly int SelfLightId = Shader.PropertyToID("_SelfLight");

    protected override void Awake()
    {
        base.Awake();
        if (body != null && (idleMat == null || chargedMat == null)) m_BodyMat = body.material;
        m_Hum = SalazarFx.MakeLoop(transform, "Hum", SalazarFx.Hum(), 0.12f);
        ApplyLook(0f);
    }

    /// <summary>A quiet glow while the crystal waits to be picked up.</summary>
    public void SetHint(bool on)
    {
        m_Hint = on;
        if (!Charged && glow != null) glow.Set(on ? 0.45f : 0f);
    }

    protected override void OnGrabbed() { m_ReturnAt = -1f; }

    protected override void OnReleased()
    {
        // one attempt is over: it flies back after a short delay (not if it was only put back on its stand)
        if (DistanceFromHome > 0.12f) m_ReturnAt = Time.time + returnDelay;
    }

    protected override void OnTrigger()
    {
        if (Charged) { Buzz(0.1f, 0.03f); return; }
        Charge();
    }

    public void Charge()
    {
        if (Charged) return;
        Charged = true;
        m_ChargeStart = Time.time;
        SalazarFx.Play(transform.position, SalazarFx.Charge(), 0.9f);
        Buzz(0.6f, 0.35f);
        if (glow != null) glow.Set(1f);
        Debug.Log("[Salazar] The cage crystal is charged.");
        BecameCharged?.Invoke();
    }

    public void ResetCrystal()
    {
        Charged = false;
        m_ChargeStart = -1f;
        m_ReturnAt = -1f;
        m_Power = 0f;
        if (m_Hum != null) m_Hum.Stop();
        if (glow != null) glow.SetNow(0f);
        ApplyLook(0f);
        if (!IsHeld) ReturnHome("reset");
    }

    /// <summary>Called by a lock crystal when it was hit, so the crystal flies home soon after.</summary>
    public void AttemptDone(float after)
    {
        if (!IsHeld) m_ReturnAt = Time.time + after;
    }

    protected override void Update()
    {
        base.Update();
        if (Charged)
        {
            m_Power = m_ChargeStart < 0f ? 1f : Mathf.Clamp01((Time.time - m_ChargeStart) / Mathf.Max(0.05f, chargeSeconds));
            ApplyLook(m_Power);
        }
        if (m_ReturnAt > 0f && !IsHeld && Time.time >= m_ReturnAt)
        {
            m_ReturnAt = -1f;
            SalazarFx.Play(transform.position, SalazarFx.Close(), 0.5f);
            if (Wand.Instance != null) Wand.Instance.Sparkle(new Color(0.5f, 1f, 0.7f), 14);
            ReturnHome("attempt over");
            SalazarFx.Play(transform.position, SalazarFx.Key(), 0.6f);
        }
    }

    protected override bool OutsideArea()
    {
        return transform.position.y < HomePosition.y - 4f || DistanceFromHome > maxDistanceFromHome;
    }

    void ApplyLook(float power)
    {
        if (body != null && idleMat != null && chargedMat != null)
        {
            bool on = Charged;
            if (on != m_ShowCharged || body.sharedMaterial == null || (body.sharedMaterial != idleMat && body.sharedMaterial != chargedMat))
            {
                m_ShowCharged = on;
                body.sharedMaterial = on ? chargedMat : idleMat;
            }
            return;
        }
        if (m_BodyMat != null && m_BodyMat.HasProperty(SelfLightId))
            m_BodyMat.SetColor(SelfLightId, Color.Lerp(idleSelfLight, chargedSelfLight, power));
    }

    protected override void OnReturned()
    {
        if (glow != null) glow.Set(Charged ? 1f : (m_Hint ? 0.45f : 0f));
    }

    void OnCollisionEnter(Collision c)
    {
        if (IsHeld) return;
        float speed = c.relativeVelocity.magnitude;
        var l = c.collider.GetComponentInParent<SalazarLock>();
        if (l != null) { l.OnCrystalHit(this, speed); return; }
        if (speed > 1.5f && Time.time >= m_NextClack)
        {
            m_NextClack = Time.time + 0.15f;
            SalazarFx.Play(transform.position, SalazarFx.Clack(), Mathf.Clamp01(speed / 6f));
        }
    }

    // the lock crystals also have a larger invisible "forgiving" zone: touching it counts as a hit
    void OnTriggerEnter(Collider other)
    {
        if (IsHeld) return;
        var l = other.GetComponentInParent<SalazarLock>();
        if (l != null) l.OnCrystalHit(this, Body != null ? Body.linearVelocity.magnitude : 0f);
    }

    public bool NotChargedHint()
    {
        if (Time.time < m_NextHint) return false;
        m_NextHint = Time.time + 8f;
        return true;
    }

    /// <summary>Editor test: throw the crystal so that it flies to a point (the real physics still decides the hit).</summary>
    public void DebugThrowAt(Vector3 destination)
    {
        if (IsHeld) return;
        const float t = 0.7f;
        Vector3 v = (destination - transform.position) / t - 0.5f * Physics.gravity * t;
        Body.isKinematic = false;
        Body.linearVelocity = v;
        Body.angularVelocity = Random.insideUnitSphere * 3f;
        m_ReturnAt = Time.time + returnDelay;
    }
}
