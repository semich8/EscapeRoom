using UnityEngine;

/// <summary>
/// The ancient lever, with a snake's head for a handle. It is a real physical lever: a Rigidbody on a HingeJoint (anchored in the wall,
/// swinging in the plane of the wall). Locked = the joint's limits are almost closed, so it will not move. Unlocked = the limits open
/// to +-75 degrees. Grab the snake's head with the GRIP and move your hand: while it is held, a small torque turns the lever towards
/// the hand (the joint still enforces the limits), so it moves like a heavy lever. Let go and it stays where it is.
/// Pulling it past 55 degrees (to either side) and holding it there for a moment completes the puzzle.
/// The lever has no Animator on it, so animation and physics never fight.
/// </summary>
[RequireComponent(typeof(HingeJoint))]
public class SalazarLever : SalazarItem
{
    public SalazarGlow knobGlow;
    public float maxAngle = 75f;
    public float doneAngle = 55f;
    public float holdSeconds = 0.3f;
    public string lockedMessage = "הידית נעולה. אולי חסר משהו בשקע שעל המזבח.";

    public bool Unlocked { get; private set; }
    public bool Done { get; private set; }
    public event System.Action Pulled;

    HingeJoint m_Joint;
    Vector3 m_AxisW, m_RestUpW;
    Quaternion m_RestLocalRot;
    float m_Over, m_NextLockedMsg, m_DebugUntil, m_DebugTarget;

    protected override void Awake()
    {
        base.Awake();
        m_Joint = GetComponent<HingeJoint>();
        m_AxisW = transform.TransformDirection(m_Joint.axis).normalized;
        m_RestUpW = transform.up;
        m_RestLocalRot = transform.localRotation;
        Body.useGravity = false;
        Body.linearDamping = 1f;
        Body.angularDamping = 2.5f;
        Body.maxAngularVelocity = 7f;
        SetLimits(0.5f);
    }

    protected override bool MayReturnHome() { return false; }

    /// <summary>The lever's angle in degrees (0 = upright).</summary>
    public float Angle { get { return Vector3.SignedAngle(m_RestUpW, transform.up, m_AxisW); } }

    void SetLimits(float degrees)
    {
        var l = new JointLimits { min = -degrees, max = degrees, bounciness = 0f, bounceMinVelocity = 0.2f, contactDistance = 0f };
        m_Joint.limits = l;
        m_Joint.useLimits = true;
    }

    public void Unlock()
    {
        if (Unlocked) return;
        Unlocked = true;
        SetLimits(maxAngle);
        SalazarFx.Play(transform.position, SalazarFx.Clunk(), 0.9f);
        if (knobGlow != null) knobGlow.Set(1f);
    }

    public void Lock()
    {
        if (!Unlocked || Done) return;
        Unlocked = false;
        SetLimits(0.5f);
        if (knobGlow != null) knobGlow.Set(0f);
    }

    /// <summary>Back to the upright, locked state (the room was reset).</summary>
    public void ResetLever()
    {
        Done = false;
        Unlocked = false;
        m_Over = 0f;
        m_DebugUntil = 0f;
        if (Body != null)
        {
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
        }
        transform.localRotation = m_RestLocalRot;
        SetLimits(0.5f);
        SetGrabbable(true);
        if (knobGlow != null) knobGlow.SetNow(0f);
    }

    protected override void OnGrabbed()
    {
        if (Unlocked || Done) return;
        SalazarFx.Play(transform.position, SalazarFx.Denied(), 0.7f);
        Buzz(0.25f, 0.1f);
        if (Time.time >= m_NextLockedMsg)
        {
            m_NextLockedMsg = Time.time + 8f;
            SnakeRoomUtil.Say(lockedMessage, 5f);
        }
    }

    protected override void Update()
    {
        base.Update();
        if (!Unlocked || Done) return;
        if (Mathf.Abs(Angle) >= doneAngle)
        {
            m_Over += Time.deltaTime;
            if (m_Over >= holdSeconds) Complete();
        }
        else
        {
            m_Over = 0f;
        }
    }

    void FixedUpdate()
    {
        if (!Unlocked || Done) return;
        float want;
        bool have = false;
        want = 0f;
        if (IsHeld && grab != null && grab.firstInteractorSelecting != null)
        {
            Transform hand = grab.firstInteractorSelecting.GetAttachTransform(grab);
            if (hand != null)
            {
                Vector3 d = hand.position - transform.position;
                d -= Vector3.Project(d, m_AxisW);
                if (d.magnitude > 0.04f)
                {
                    want = Mathf.Clamp(Vector3.SignedAngle(m_RestUpW, d, m_AxisW), -maxAngle, maxAngle);
                    have = true;
                }
            }
        }
        else if (Time.time < m_DebugUntil)
        {
            want = m_DebugTarget;
            have = true;
        }
        if (!have) return;
        float err = Mathf.DeltaAngle(Angle, want) * Mathf.Deg2Rad;
        float w = Vector3.Dot(Body.angularVelocity, m_AxisW);
        Body.AddTorque(m_AxisW * (70f * err - 14f * w), ForceMode.Acceleration);
    }

    void Complete()
    {
        Done = true;
        float a = Mathf.Clamp(Angle, -maxAngle, maxAngle);
        var l = m_Joint.limits;                       // hold it where it is (+-1 degree around the current angle)
        l.min = a - 1f;
        l.max = a + 1f;
        m_Joint.limits = l;
        SalazarFx.Play(transform.position, SalazarFx.Clunk(), 1f);
        Buzz(0.7f, 0.25f);
        Debug.Log("[Salazar] The lever was pulled to " + Angle.ToString("0") + " degrees.");
        Pulled?.Invoke();
    }

    /// <summary>Editor test only: the lever turns itself to one side for a few seconds, driven by the same torque as a hand.</summary>
    public void DebugPull()
    {
        if (!Unlocked) { Debug.Log("[Salazar] test: the lever is still locked (put the key in the socket first)."); return; }
        m_DebugTarget = maxAngle;
        m_DebugUntil = Time.time + 3f;
    }
}
