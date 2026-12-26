using System.Collections;
using UnityEngine;

/// <summary>
/// The ancient key. It lies inside the magic chamber. While the chamber is shut the key is locked in place (not grabbable, not
/// affected by gravity); once the chamber has opened it can be taken with the GRIP.
/// Its interaction layers are "Default" + "SalazarKey": the hands (Default) can take it, and only the altar's socket (SalazarKey only)
/// accepts it. The stone is on "Default" only, so it can never go into the socket.
/// </summary>
public class SalazarKey : SalazarItem
{
    public SalazarGlow glow;
    /// <summary>True while the key sits in the altar's socket (then it may stay there; it is never sent home).</summary>
    public bool InSocket { get; set; }

    bool m_Free;

    [Tooltip("When the ice has melted the key rises out of the chest and floats this high above its place, turning slowly and glowing, so nobody can miss it.")]
    public float hoverHeight = 0.34f;
    bool m_Hovering;
    float m_HoverStart;
    Vector3 m_HoverFrom;

    protected override void Awake()
    {
        base.Awake();
        LockInChamber();
    }

    protected override bool MayReturnHome() { return !InSocket; }

    /// <summary>Held in place inside the closed chamber.</summary>
    public void LockInChamber()
    {
        m_Free = false;
        m_Hovering = false;
        InSocket = false;
        if (Body != null)
        {
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            Body.isKinematic = true;
        }
        SetGrabbable(false);
        if (glow != null) glow.SetNow(0f);
    }

    /// <summary>The chamber is open: the key may be taken.</summary>
    public void Free()
    {
        m_Free = true;
        if (Body != null) { if (!Body.isKinematic) { Body.linearVelocity = Vector3.zero; Body.angularVelocity = Vector3.zero; } Body.isKinematic = true; }
        m_Hovering = true;
        m_HoverStart = Time.time;
        m_HoverFrom = transform.position;
        SetGrabbable(true);
        if (glow != null) glow.Set(0.7f);
    }

    public bool IsFree => m_Free;

    protected override void OnGrabbed()
    {
        m_Hovering = false;
        if (glow != null) glow.Set(0.3f);
    }

    protected override void OnReleased()
    {
        StartCoroutine(FallAfterRelease());
    }

    // after a release the key falls like any object (the grab system may have put it back to "kinematic" in the same frame, so wait a moment)
    IEnumerator FallAfterRelease()
    {
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        if (!IsHeld && !InSocket && m_Free && Body != null && !m_Hovering) Body.isKinematic = false;
    }

    protected override void Update()
    {
        base.Update();
        if (!m_Hovering || IsHeld) return;
        float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Time.time - m_HoverStart) / 1.2f));
        Vector3 to = HomePosition + Vector3.up * hoverHeight;
        float bob = k >= 1f ? 0.015f * Mathf.Sin((Time.time - m_HoverStart) * 2f) : 0f;
        transform.position = Vector3.Lerp(m_HoverFrom, to, k) + Vector3.up * bob;
        transform.rotation = Quaternion.Euler(0f, 90f + (Time.time - m_HoverStart) * 40f, 0f);
    }

    protected override void OnReturned()
    {
        if (!m_Free && Body != null) Body.isKinematic = true;
        if (m_Free && m_Hovering && Body != null) Body.isKinematic = true;
    }

    /// <summary>Back in the chamber, locked (the room was reset).</summary>
    public void ResetKey()
    {
        InSocket = false;
        if (!IsHeld) ReturnHome("reset");
        LockInChamber();
    }

    /// <summary>Editor test only: drop the key just above a point (the socket picks it up by itself).</summary>
    public void DebugDropAt(Vector3 point)
    {
        if (IsHeld || !m_Free) return;
        m_Hovering = false;
        Body.isKinematic = false;
        Body.linearVelocity = Vector3.zero;
        Body.angularVelocity = Vector3.zero;
        transform.position = point;
        Body.position = point;
    }
}
