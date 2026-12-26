using UnityEngine;

/// <summary>
/// The great snake wheel of the exit mechanism: a real Rigidbody on a real HingeJoint, held with the GRIP and turned by hand.
/// Locked (hinge limits +-0.5 degrees) until the key is in the socket; then it turns freely up to +-maxAngle. It keeps the angle where the hand
/// let go, so the player can let go and take hold again without losing progress. A small torque pulls it towards the hand's angle while it is
/// held (the grab itself never moves or rotates the wheel, so it cannot fight the joint's limits).
/// While it turns: the gears turn, the emeralds light up one after the other, the exit door opens gradually, and it clicks every few degrees.
/// </summary>
public class SalazarWheel : SalazarItem
{
    public SalazarGlow[] gems;
    [Tooltip("V7: a soft green-gold halo behind the wheel. It is dark while the wheel is locked and lights up when the key is in the socket (it stays until the door is open).")]
    public SalazarGlow aura;
    float m_UnlockedAt = -100f;
    public Transform[] gears;
    public float[] gearRatio;
    public SalazarExitDoor door;
    [Tooltip("Soft glows on the four grip bars: lit while the wheel is free to turn, so the player sees where to grab.")]
    public SalazarGlow[] handleGlows;
    public float doneAngle = 120f;
    public float maxAngle = 135f;
    public string lockedMessage = "הגלגל נעול. נראה שחסר מפתח בשקע שליד המזבח.";

    public bool Unlocked { get; private set; }
    public bool Done { get; private set; }
    public event System.Action Completed;

    HingeJoint m_Joint;
    Vector3 m_AxisW, m_ZeroW;
    Quaternion m_RestRot;
    Quaternion[] m_GearRest;
    float m_Want, m_HandPrev, m_Over, m_NextMsg, m_LastTick, m_DebugUntil;
    bool m_HadHand;
    float m_GearAngle = float.NaN;
    float m_Baseline, m_HandTurn, m_LastLog, m_DebugStartAngle, m_DebugCheckAt;
    bool m_WarnedDrift;
    /// <summary>How far the wheel has been turned since it was released (degrees, measured from the angle at the moment of release).</summary>
    public float TurnedSinceRelease { get { return Mathf.Abs(Mathf.DeltaAngle(m_Baseline, Angle)); } }
    float m_GlowLevel = -1f;

    public float Angle { get { return m_Joint != null ? m_Joint.angle : 0f; } }
    public float Progress { get { return Mathf.Clamp01(Mathf.Abs(Angle) / doneAngle); } }

    protected override void Awake()
    {
        base.Awake();
        m_Joint = GetComponent<HingeJoint>();
        EnsureAxle();
        m_AxisW = transform.TransformDirection(m_Joint.axis).normalized;
        m_ZeroW = transform.up;
        m_RestRot = transform.localRotation;
        Body.useGravity = false;
        Body.linearDamping = 1f;
        Body.angularDamping = 5f;
        Body.maxAngularVelocity = 6f;
        Body.interpolation = RigidbodyInterpolation.Interpolate;
        Body.collisionDetectionMode = CollisionDetectionMode.Discrete;
        Body.sleepThreshold = 0.5f;
        SetLimits(0.5f);
        FreezeAll(true);                                    // locked: no physics at all, so it cannot tremble
        if (gears != null)
        {
            m_GearRest = new Quaternion[gears.Length];
            for (int i = 0; i < gears.Length; i++) if (gears[i] != null) m_GearRest[i] = gears[i].localRotation;
        }
    }

    protected override bool MayReturnHome() { return false; }

    Rigidbody m_Axle;

    /// <summary>
    /// V9 ROOT-CAUSE FIX (P did nothing). The hinge was "connected to the world": Unity then stores the anchor as a fixed point in WORLD space at the moment the joint is created.
    /// This room is a child of the magic corridor, which is moved (shifted down / along) after the scene starts. The wheel moved with its parent, the joint's anchor stayed behind,
    /// so the joint dragged the wheel back to the old point, and with the position frozen the wheel could not turn at all (the torque was applied, the angle did not change).
    /// Now the hinge is connected to a tiny kinematic "WheelAxle" body that is a CHILD OF THE WHEEL'S MOUNT, so the axis always moves together with the room.
    /// Still a real HingeJoint on a real Rigidbody, still fixed in the room (the axle never moves by itself).
    /// </summary>
    void EnsureAxle()
    {
        if (m_Joint == null) return;
        Transform parent = transform.parent != null ? transform.parent : transform;
        var axleT = parent.Find("WheelAxle");
        if (axleT == null)
        {
            var go = new GameObject("WheelAxle");
            go.transform.SetParent(parent, false);
            axleT = go.transform;
        }
        axleT.position = transform.position;
        axleT.rotation = transform.rotation;
        m_Axle = axleT.GetComponent<Rigidbody>();
        if (m_Axle == null) m_Axle = axleT.gameObject.AddComponent<Rigidbody>();
        m_Axle.isKinematic = true;
        m_Axle.useGravity = false;
        m_Joint.connectedBody = m_Axle;
        m_Joint.autoConfigureConnectedAnchor = false;
        m_Joint.anchor = Vector3.zero;
        m_Joint.connectedAnchor = Vector3.zero;
        m_Joint.enableCollision = false;
        Debug.Log("[Salazar] WHEEL: hinge connected to the kinematic axle '" + axleT.name + "' (moves together with the room). Axis (world) " + transform.TransformDirection(m_Joint.axis).ToString("0.00") + ".");
    }

    /// <summary>One line with everything that can stop the wheel from turning.</summary>
    public string StateLine()
    {
        string c = Body != null ? Body.constraints.ToString() : "no rigidbody";
        float off = (m_Axle != null) ? Vector3.Distance(transform.position, m_Axle.position) : -1f;
        return "unlocked=" + Unlocked + " done=" + Done + " angle=" + Angle.ToString("0.0") + " baseline=" + m_Baseline.ToString("0.0") + " want=" + m_Want.ToString("0.0")
               + " handTurn=" + m_HandTurn.ToString("0.0") + " limits=[" + m_Joint.limits.min.ToString("0") + "," + m_Joint.limits.max.ToString("0") + "] useLimits=" + m_Joint.useLimits
               + " body(kinematic=" + (Body != null && Body.isKinematic) + ", sleeping=" + (Body != null && Body.IsSleeping()) + ", constraints=" + c + ", angVel=" + (Body != null ? Body.angularVelocity.magnitude.ToString("0.00") : "-") + ")"
               + " axleOffset=" + off.ToString("0.000") + "m held=" + IsHeld + " debugActive=" + (Time.time < m_DebugUntil) + " timeScale=" + Time.timeScale.ToString("0.0");
    }

    void Start()
    {
        IgnoreNeighbours();
        Invoke(nameof(IgnoreNeighbours), 1.5f);              // objects that switch on a little later
    }

    /// <summary>The wheel's grip bars must never push against the wall, the pedestal, the door or the key (a depenetration push looks like shaking).</summary>
    void IgnoreNeighbours()
    {
        var mine = GetComponentsInChildren<Collider>(true);
        var near = Physics.OverlapSphere(transform.position, 1.8f, ~0, QueryTriggerInteraction.Ignore);
        foreach (var n in near)
        {
            if (n == null || n.transform.IsChildOf(transform)) continue;
            foreach (var m in mine)
                if (m != null && !m.isTrigger) Physics.IgnoreCollision(m, n, true);
        }
    }

    /// <summary>true: the wheel is completely still (all axes frozen). false: it may turn about the hinge axis only.</summary>
    void FreezeAll(bool all)
    {
        if (Body == null) return;
        Body.constraints = all ? RigidbodyConstraints.FreezeAll : (RigidbodyConstraints.FreezePosition);   // V9: only the position is frozen; the HingeJoint itself allows turning about its own axis only (world-axis rotation locks could block it)
        if (all) { Body.linearVelocity = Vector3.zero; Body.angularVelocity = Vector3.zero; }
    }

    void SetLimits(float lo, float hi)
    {
        m_Joint.limits = new JointLimits { min = lo, max = hi, bounciness = 0f, bounceMinVelocity = 0.2f, contactDistance = 0f };
        m_Joint.useLimits = true;
    }

    void SetLimits(float degrees) { SetLimits(-degrees, degrees); }

    public void Unlock()
    {
        if (Unlocked) return;
        Unlocked = true;
        // V5: the wheel is released but stays frozen and still until a hand grabs it (or the PC test turns it): nothing can make it drift.
        FreezeAll(true);
        m_Baseline = Angle;
        m_LastTick = m_Baseline;
        m_HandTurn = 0f;
        m_WarnedDrift = false;
        SetLimits(m_Baseline - maxAngle, m_Baseline + maxAngle);
        Debug.Log("[Salazar] WHEEL: released (key in the socket). Start angle " + m_Baseline.ToString("0.0") + " deg; the door needs a hand turn of " + doneAngle.ToString("0") + " deg from here.");
        SalazarFx.Play(transform.position, SalazarFx.Clunk(), 1f);
        SalazarFx.Play(transform.position, SalazarFx.Charge(), 0.7f);                          // V7: a soft magical chime: the wheel is awake
        if (Wand.Instance != null) Wand.Instance.Sparkle(new Color(0.55f, 1f, 0.7f), 36);
        m_UnlockedAt = Time.time;
        Buzz(0.4f, 0.15f);
    }

    public void Lock()
    {
        if (!Unlocked || Done) return;
        Unlocked = false;
        float here = Angle;
        SetLimits(here - 0.5f, here + 0.5f);
        FreezeAll(true);
        Debug.Log("[Salazar] WHEEL: locked again at " + here.ToString("0.0") + " deg.");
    }

    protected override void OnGrabbed()
    {
        m_HadHand = false;
        if (Unlocked && !Done) { FreezeAll(false); Debug.Log("[Salazar] WHEEL: a hand took hold at " + Angle.ToString("0.0") + " deg."); }
        if (Unlocked || Done) return;
        SalazarFx.Play(transform.position, SalazarFx.Denied(), 0.7f);
        Buzz(0.25f, 0.1f);
        if (Time.time >= m_NextMsg)
        {
            m_NextMsg = Time.time + 8f;
            SnakeRoomUtil.Say(lockedMessage, 5f);
        }
    }

    protected override void OnReleased() { m_HadHand = false; }

    void FixedUpdate()
    {
        if (!Unlocked || Done) return;
        bool have = false;
        if (IsHeld && grab != null && grab.firstInteractorSelecting != null)
        {
            Transform hand = grab.firstInteractorSelecting.GetAttachTransform(grab);
            if (hand != null)
            {
                Vector3 d = hand.position - transform.position;
                d -= Vector3.Project(d, m_AxisW);
                if (d.magnitude > 0.08f)
                {
                    float a = Vector3.SignedAngle(m_ZeroW, d, m_AxisW);
                    if (!m_HadHand) { m_HadHand = true; m_HandPrev = a; m_Want = Angle; }
                    float step = Mathf.DeltaAngle(m_HandPrev, a);
                    m_HandTurn += Mathf.Abs(step);
                    m_Want = Mathf.Clamp(m_Want + step, m_Baseline - maxAngle, m_Baseline + maxAngle);
                    m_HandPrev = a;
                    have = true;
                }
            }
        }
        else if (Time.time < m_DebugUntil)
        {
            float before = m_Want;
            m_Want = Mathf.MoveTowards(m_Want, m_Baseline + maxAngle, 60f * Time.fixedDeltaTime);
            m_HandTurn += Mathf.Abs(m_Want - before);                // the PC test counts as a hand turn
            have = true;
        }
        if (!have) return;
        if (Body.IsSleeping()) Body.WakeUp();
        float err = Mathf.DeltaAngle(Angle, m_Want) * Mathf.Deg2Rad;
        float w = Vector3.Dot(Body.angularVelocity, m_AxisW);
        Body.AddTorque(m_AxisW * (60f * err - 12f * w), ForceMode.Acceleration);
    }

    protected override void Update()
    {
        base.Update();
        float a = Angle;
        float p = Progress;
        // V7: the emeralds light up one after the other over about 2.5 s when the key goes in, and stay lit (the turning of the wheel does not change them)
        if (gems != null)
            for (int i = 0; i < gems.Length; i++)
                if (gems[i] != null) gems[i].Set(Unlocked || Done ? Mathf.Clamp01((Time.time - m_UnlockedAt) / 0.3f - i) : 0f);
        if (m_DebugCheckAt > 0f && Time.time >= m_DebugCheckAt)
        {
            m_DebugCheckAt = 0f;
            float moved = Mathf.Abs(Mathf.DeltaAngle(m_DebugStartAngle, Angle));
            if (moved < 3f) Debug.LogWarning("[Salazar] WHEEL: after 1.2 s of the PC test the wheel moved only " + moved.ToString("0.0") + " deg. Something blocks it. " + StateLine());
            else Debug.Log("[Salazar] WHEEL: the PC test is turning the wheel normally (" + moved.ToString("0") + " deg in 1.2 s). " + StateLine());
        }
        if (aura != null) aura.Set(Unlocked || Done ? 1f : 0f);
        if (float.IsNaN(m_GearAngle) || Mathf.Abs(a - m_GearAngle) > 0.02f)         // the gears are written only when the wheel really moved
        {
            m_GearAngle = a;
            if (gears != null)
                for (int i = 0; i < gears.Length; i++)
                    if (gears[i] != null)
                    {
                        float r = gearRatio != null && i < gearRatio.Length ? gearRatio[i] : -1f;
                        gears[i].localRotation = m_GearRest[i] * Quaternion.Euler(0f, 0f, a * r);
                    }
        }
        float glowLevel = Unlocked && !Done ? 0.55f : 0f;                          // the grip bars glow while the wheel is free
        if (!Mathf.Approximately(glowLevel, m_GlowLevel))
        {
            m_GlowLevel = glowLevel;
            if (handleGlows != null) foreach (var g in handleGlows) if (g != null) g.Set(glowLevel);
        }
        // (V4) the door does NOT follow the wheel: it opens only when the required rotation is complete
        if (Unlocked && !Done)
        {
            if (Mathf.Abs(a - m_LastTick) >= 12f)
            {
                m_LastTick = a;
                SalazarFx.Play(transform.position, SalazarFx.Clack(), 0.6f);
                if (IsHeld) Buzz(0.2f, 0.04f);
            }
            float rel = TurnedSinceRelease;
            if (Time.time - m_LastLog > 1f && rel > 5f && (IsHeld || Time.time < m_DebugUntil)) { m_LastLog = Time.time; Debug.Log("[Salazar] WHEEL: turned " + rel.ToString("0") + " of " + doneAngle.ToString("0") + " deg (by hand " + m_HandTurn.ToString("0") + " deg)."); }
            if (rel >= doneAngle)
            {
                // the door may only open because of a deliberate turn: the hand (or the PC test) must have done most of the rotation
                if (m_HandTurn >= doneAngle * 0.8f)
                {
                    m_Over += Time.deltaTime;
                    if (m_Over >= 0.25f) Complete();
                }
                else
                {
                    m_Over = 0f;
                    if (!m_WarnedDrift) { m_WarnedDrift = true; Debug.LogWarning("[Salazar] WHEEL: the angle moved " + rel.ToString("0") + " deg WITHOUT a hand turning it (hand turn " + m_HandTurn.ToString("0") + " deg). Ignored: the door stays closed."); }
                }
            }
            else m_Over = 0f;
        }
    }

    void Complete()
    {
        Done = true;
        Debug.Log("[Salazar] WHEEL: completed. Reason: a deliberate turn of " + TurnedSinceRelease.ToString("0") + " deg (hand turn " + m_HandTurn.ToString("0") + " deg) after the key was inserted. The door opens now.");
        float a = Mathf.Clamp(Angle, m_Baseline - maxAngle, m_Baseline + maxAngle);
        SetLimits(a - 1f, a + 1f);
        FreezeAll(true);                                   // finished: the wheel stays exactly where it is
        if (door != null) door.Open();                     // only now the door opens (an animation that ends and then stays still)
        SalazarFx.Play(transform.position, SalazarFx.Clunk(), 1f);
        if (Wand.Instance != null) Wand.Instance.Sparkle(new Color(0.55f, 1f, 0.7f), 26);
        Buzz(0.7f, 0.25f);
        Debug.Log("[Salazar] The wheel was turned to " + a.ToString("0") + " degrees.");
        Completed?.Invoke();
    }

    /// <summary>Back to the locked, unturned state (the room was reset).</summary>
    public void ResetWheel()
    {
        Done = false;
        Unlocked = false;
        m_Over = 0f;
        m_HandTurn = 0f;
        m_LastTick = 0f;
        m_DebugUntil = 0f;
        m_HadHand = false;
        FreezeAll(false);
        SetLimits(180f);                                   // free for a moment so the joint may go back to zero
        if (Body != null) { Body.linearVelocity = Vector3.zero; Body.angularVelocity = Vector3.zero; }
        transform.localRotation = m_RestRot;
        if (Body != null) Body.rotation = transform.rotation;
        SetLimits(0.5f);
        FreezeAll(true);
        SetGrabbable(true);
        if (door != null) door.CloseNow();
    }

    /// <summary>Editor test: the wheel turns itself, driven by the same torque a hand would use.</summary>
    public void DebugTurn()
    {
        Debug.Log("[Salazar] WHEEL: P received. State: " + StateLine());
        if (Done) { Debug.Log("[Salazar] WHEEL: P ignored: the wheel is already finished."); return; }
        if (!Unlocked) { Debug.Log("[Salazar] WHEEL: P rejected: the wheel is still locked (put the key in the socket first)."); return; }
        m_HadHand = false;
        FreezeAll(false);
        if (Body != null) Body.WakeUp();
        m_Want = Angle;
        m_DebugUntil = Time.time + 6f;
        m_DebugStartAngle = Angle;
        m_DebugCheckAt = Time.time + 1.2f;
        Debug.Log("[Salazar] WHEEL: the PC test (P) turns the wheel gradually from " + Angle.ToString("0.0") + " deg.");
    }
}
