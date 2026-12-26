using UnityEngine;

/// <summary>
/// The small magic chamber that holds the key. A REAL Animator (controller "Salazar_Chamber") with two real clips:
///   "Open"  - the lid swings up and the light inside grows,
///   "Close" - the lid comes down and the light goes out.
/// The Animator moves only the lid and the inner light (children of this object) - the lid has no Rigidbody and no Joint, so physics
/// and animation never fight. Every change of the Animator's state is written to the Console ("[Salazar] chamber animator: Open"),
/// so you can SEE that both clips really play.
/// The chamber closes by itself once the key has been taken out and the player has walked away.
/// </summary>
public class SalazarChest : MonoBehaviour
{
    public Animator animator;
    public SalazarKey key;
    [Tooltip("The light inside (a child that the Animator also scales).")]
    public SalazarGlow innerGlow;
    [Tooltip("The player must be at least this far (metres) from the chamber for it to close.")]
    public float closeDistance = 3.2f;
    [Tooltip("The key must be this far (metres) from its starting place before the chamber may close.")]
    public float keyTakenDistance = 0.55f;
    [Tooltip("OFF (default): the chest stays open once it has opened. ON: it closes by itself after the key was taken and the player walked away.")]
    public bool autoClose = false;

    public bool IsOpen { get; private set; }

    static readonly int OpenId = Animator.StringToHash("Open");
    static readonly int CloseId = Animator.StringToHash("Close");
    int m_LastState;
    float m_KeyTakenAt = -1f;

    void Awake()
    {
        if (animator == null) animator = GetComponent<Animator>();
        if (animator == null) Debug.LogError("[Salazar] The chamber has no Animator.");
    }

    public void Open()
    {
        if (IsOpen || animator == null) return;
        IsOpen = true;
        m_KeyTakenAt = -1f;
        animator.ResetTrigger(CloseId);
        animator.SetTrigger(OpenId);
        SalazarFx.Play(transform.position, SalazarFx.Open(), 0.9f);
        if (innerGlow != null) innerGlow.Set(0.8f);
    }

    public void Close()
    {
        if (!IsOpen || animator == null) return;
        IsOpen = false;
        animator.ResetTrigger(OpenId);
        animator.SetTrigger(CloseId);
        SalazarFx.Play(transform.position, SalazarFx.Close(), 0.8f);
        if (innerGlow != null) innerGlow.Set(0f);
    }

    /// <summary>Shut at once, without a sound (the room was reset).</summary>
    public void ResetClosed()
    {
        IsOpen = false;
        m_KeyTakenAt = -1f;
        if (animator != null)
        {
            animator.ResetTrigger(OpenId);
            animator.ResetTrigger(CloseId);
            animator.Rebind();
            animator.Update(0f);
        }
        if (innerGlow != null) innerGlow.SetNow(0f);
    }

    void Update()
    {
        if (animator == null) return;
        var info = animator.GetCurrentAnimatorStateInfo(0);
        if (info.shortNameHash != m_LastState)
        {
            m_LastState = info.shortNameHash;
            string n = info.IsName("Open") ? "Open" : info.IsName("Close") ? "Close" : info.IsName("Idle") ? "Idle" : "other";
            Debug.Log("[Salazar] chamber animator: " + n);
        }
        if (!autoClose || !IsOpen || key == null) return;
        bool taken = key.DistanceFromHome > keyTakenDistance;
        if (taken && m_KeyTakenAt < 0f) m_KeyTakenAt = Time.time;
        if (!taken) m_KeyTakenAt = -1f;
        if (m_KeyTakenAt >= 0f && Time.time - m_KeyTakenAt > 3f)
        {
            var cam = Camera.main;
            if (cam != null && Vector3.Distance(cam.transform.position, transform.position) > closeDistance)
                Close();
        }
    }
}
