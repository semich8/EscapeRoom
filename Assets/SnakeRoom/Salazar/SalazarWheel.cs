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

    public float Progress { get { return Mathf.Clamp01(Mathf.Abs(Angle) / doneAngle); } }

    protected override void Awake()
    {
        base.Awake();
        m_Joint = GetComponent<HingeJoint>();
        EnsureAxle();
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
    Vector3 m_RestLocalPos;
    Quaternion m_RestLocalRot;
    float m_LastGoodAngle, m_NextNanLog;

    /// <summary>
    /// V9 / V9.1: the hinge is connected to a tiny kinematic "WheelAxle" body (see the earlier explanation: a hinge "connected to the world" keeps a fixed WORLD anchor, but this room is moved
    /// after the game starts). V9.1: the axle is NOT a child of the room any more (a child of a scaled / rotated parent gave a NaN hinge angle). It is a root object of the same scene that
    /// FOLLOWS the wheel's rest pose in the room every physics step, so it moves with the room and has scale 1.
    /// </summary>
    void EnsureAxle()
    {
        if (m_Joint == null) return;
        m_RestLocalPos = transform.localPosition;
        m_RestLocalRot = transform.localRotation;
        var old = GameObject.Find("WheelAxle_" + GetInstanceIdString());
        var go = old != null ? old : new GameObject("WheelAxle_" + GetInstanceIdString());
        go.transform.SetParent(null, false);
        if (go.scene != gameObject.scene) UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, gameObject.scene);
        go.transform.localScale = Vector3.one;
        m_Axle = go.GetComponent<Rigidbody>();
        if (m_Axle == null) m_Axle = go.AddComponent<Rigidbody>();
        m_Axle.isKinematic = true;
        m_Axle.useGravity = false;
        FollowRest(true);
        m_Joint.connectedBody = m_Axle;
        m_Joint.autoConfigureConnectedAnchor = false;
        m_Joint.anchor = Vector3.zero;
        m_Joint.connectedAnchor = Vector3.zero;
        m_Joint.enableCollision = false;
        Debug.Log("[Salazar] WHEEL: hinge connected to the kinematic axle '" + go.name + "' (a scene root with scale 1 that follows the wheel's rest pose in the room). Axis (world) " + AxisW.ToString("0.00") + ".");
    }

    string GetInstanceIdString() { return name + "_" + transform.GetSiblingIndex() + "_" + gameObject.scene.name; }

    /// <summary>The wheel's rest pose in the room, in world space (the room may have been moved since the game started).</summary>
    void RestPose(out Vector3 pos, out Quaternion rot)
    {
        var par = transform.parent;
        if (par == null) { pos = m_RestLocalPos; rot = m_RestLocalRot; return; }
        pos = par.TransformPoint(m_RestLocalPos);
        rot = par.rotation * m_RestLocalRot;
    }

    void FollowRest(bool force)
    {
        if (m_Axle == null) return;
        RestPose(out Vector3 p, out Quaternion r);
        if (force || (m_Axle.position - p).sqrMagnitude > 1e-8f || Quaternion.Angle(m_Axle.rotation, r) > 0.01f)
        {
            m_Axle.transform.SetPositionAndRotation(p, r);
            m_Axle.position = p; m_Axle.rotation = r;
        }
    }

    Vector3 AxisW { get { return m_Axle != null ? m_Axle.transform.TransformDirection(m_Joint.axis).normalized : transform.TransformDirection(m_Joint.axis).normalized; } }

    /// <summary>
    /// V9.1: the wheel's angle is MEASURED from the two transforms (the wheel's "up" against the axle's "up", about the hinge axis), not read from HingeJoint.angle, which gave NaN.
    /// It never returns NaN: the last good value is kept (and logged once a second).
    /// </summary>
    public float Angle
    {
        get
        {
            if (m_Joint == null) return 0f;
            float v;
            if (m_Axle != null)
            {
                Vector3 axis = AxisW;
                Vector3 zero = m_Axle.transform.up;
                v = Vector3.SignedAngle(zero, transform.up, axis);
            }
            else v = m_Joint.angle;
            if (float.IsNaN(v) || float.IsInfinity(v))
            {
                if (Time.time >= m_NextNanLog) { m_NextNanLog = Time.time + 1f; Debug.LogWarning("[Salazar] WHEEL: the measured angle is NaN (wheel rotation " + transform.rotation.ToString("0.000") + ", axle rotation " + (m_Axle != null ? m_Axle.rotation.ToString("0.000") : "none") + "). The last good angle " + m_LastGoodAngle.ToString("0.0") + " is used."); }
                return m_LastGoodAngle;
            }
            m_LastGoodAngle = v;
            return v;
        }
    }

    /// <summary>One line with everything that can stop the wheel from turning.</summary>
    public string StateLine()
    {
        string c = Body != null ? Body.constraints.ToString() : "no rigidbody";
        float off = (m_Axle != null) ? Vector3.Distance(transform.position, m_Axle.position) : -1f;
        return "unlocked=" + Unlocked + " done=" + Done + " angle=" + Angle.ToString("0.0") + " baseline=" + m_Baseline.ToString("0.0") + " want=" + m_Want.ToString("0.0")
               + " handTurn=" + m_HandTurn.ToString("0.0") + " limits=[" + m_Joint.limits.min.ToString("0") + "," + m_Joint.limits.max.ToString("0") + "] useLimits=" + m_Joint.useLimits
               + " body(kinematic=" + (Body != null && Body.isKinematic) + ", sleeping=" + (Body != null && Body.IsSleeping()) + ", constraints=" + c + ", angVel=" + (Body != null ? Body.angularVelocity.magnitude.ToString("0.00") : "-") + ")"
               + " rawJointAngle=" + m_Joint.angle.ToString("0.0") + " axleOffset=" + off.ToString("0.000") + "m held=" + IsHeld + " debugActive=" + (Time.time < m_DebugUntil) + " timeScale=" + Time.timeScale.ToString("0.0");
    }

    void Start()
    {
        IgnoreNeighbours();
        Invoke(nameof(IgnoreNeighbours), 1.5f);
        Invoke(nameof(SelfCheck), 1.0f);              // objects that switch on a little later
    }

    /// <summary>One line, one second after the start: is the raw joint angle a number? (the first NaN report came from here)</summary>
    void SelfCheck()
    {
        float raw = m_Joint != null ? m_Joint.angle : float.NaN;
        Debug.Log("[Salazar] WHEEL self-check: raw HingeJoint.angle=" + raw.ToString("0.00") + (float.IsNaN(raw) ? "  <-- NaN (the measured angle is used instead)" : "") + ", measured angle=" + Angle.ToString("0.00")
                  + ", wheel pos " + transform.position.ToString("0.00") + ", rot " + transform.rotation.ToString("0.000") + ", parent scale " + (transform.parent != null ? transform.parent.lossyScale.ToString("0.00") : "-") + ". " + StateLine());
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
        StopMotor();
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

    int m_MotorSign = 1;
    float m_MotorCheckAt, m_MotorCheckAngle;
    int m_LastPFrame = -1;

    void StopMotor()
    {
        if (m_Joint != null && m_Joint.useMotor) m_Joint.useMotor = false;
    }

    void FixedUpdate()
    {
        FollowRest(false);
        if (!Unlocked || Done) { StopMotor(); return; }
        bool have = false;
        if (IsHeld && m_Joint.useMotor) StopMotor();
        if (IsHeld && grab != null && grab.firstInteractorSelecting != null)
        {
            Transform hand = grab.firstInteractorSelecting.GetAttachTransform(grab);
            if (hand != null)
            {
                Vector3 d = hand.position - transform.position;
                d -= Vector3.Project(d, AxisW);
                if (d.magnitude > 0.08f)
                {
                    float a = Vector3.SignedAngle(m_Axle != null ? m_Axle.transform.up : transform.up, d, AxisW);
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
            // V9.1: the PC test turns the wheel with the HingeJoint's own MOTOR (a real joint motor: reliable, no hand-made torque). It aims at m_Want.
            float errDeg = Mathf.DeltaAngle(Angle, m_Want);
            var mo = m_Joint.motor;
            mo.force = 80f;
            mo.freeSpin = false;
            mo.targetVelocity = m_MotorSign * Mathf.Clamp(errDeg * 4f, -70f, 70f);
            m_Joint.motor = mo;
            if (!m_Joint.useMotor) m_Joint.useMotor = true;
            if (Time.time >= m_MotorCheckAt)
            {
                // the motor's turning direction is checked against the measured angle once: if it turns the wrong way, the sign is flipped
                if (m_MotorCheckAt > 0f && Mathf.Abs(errDeg) > 8f)
                {
                    float moved = Mathf.DeltaAngle(m_MotorCheckAngle, Angle);
                    float want = Mathf.Sign(errDeg);
                    if (Mathf.Abs(moved) > 0.5f && Mathf.Sign(moved) != want) { m_MotorSign = -m_MotorSign; Debug.Log("[Salazar] WHEEL: the motor turned the wrong way; its direction was flipped."); }
                }
                m_MotorCheckAt = Time.time + 0.35f;
                m_MotorCheckAngle = Angle;
            }
            return;                                                  // (the motor does the turning; no extra torque)
        }
        else StopMotor();
        if (!have) return;
        if (Body.IsSleeping()) Body.WakeUp();
        float err = Mathf.DeltaAngle(Angle, m_Want) * Mathf.Deg2Rad;
        float w = Vector3.Dot(Body.angularVelocity, AxisW);
        Body.AddTorque(AxisW * (60f * err - 12f * w), ForceMode.Acceleration);
    }

    protected override void Update()
    {
        base.Update();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // V9.1: the wheel listens to P ITSELF (it does not depend on the puzzle's test-key code), and always says what it saw
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb != null && kb.pKey.wasPressedThisFrame)
        {
            Debug.Log("[Salazar] WHEEL: the P key was pressed (seen by the wheel itself). Unlocked=" + Unlocked + ", Done=" + Done + ".");
            DebugTurn();
        }
#endif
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
                        var rest = m_GearRest[i]; if (rest.w == 0f && rest.x == 0f && rest.y == 0f && rest.z == 0f) rest = Quaternion.identity;
                        var q = rest * Quaternion.Euler(0f, 0f, a * r);
                        if (!float.IsNaN(q.x + q.y + q.z + q.w)) gears[i].localRotation = q;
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
        StopMotor();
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
        if (m_LastPFrame == Time.frameCount) return;              // (the puzzle's test key and the wheel's own listener may both fire in one frame)
        m_LastPFrame = Time.frameCount;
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
