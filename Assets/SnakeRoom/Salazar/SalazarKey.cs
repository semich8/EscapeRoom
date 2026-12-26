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
        if (Body != null) Body.isKinematic = false;
        SetGrabbable(true);
        if (glow != null) glow.Set(0.7f);
    }

    public bool IsFree => m_Free;

    protected override void OnGrabbed()
    {
        if (glow != null) glow.Set(0.3f);
    }

    protected override void OnReturned()
    {
        if (!m_Free && Body != null) Body.isKinematic = true;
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
        Body.linearVelocity = Vector3.zero;
        Body.angularVelocity = Vector3.zero;
        transform.position = point;
        Body.position = point;
    }
}
