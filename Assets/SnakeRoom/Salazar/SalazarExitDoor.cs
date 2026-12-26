using UnityEngine;

/// <summary>
/// The two leaves of the treasure room's exit door. They swing open (outwards, into the little alcove behind the door) when the lock mechanism
/// has been released, and close again if the puzzle starts over. Plain transforms moved by code (no Animator, no joints).
/// </summary>
public class SalazarExitDoor : MonoBehaviour
{
    public Transform leafLeft;
    public Transform leafRight;
    public float openAngle = 90f;               // exactly 90: an open leaf lies parallel to the alcove wall (a tilted leaf cuts into the wall and flickers)
    public float seconds = 2.4f;

    float m_T, m_Goal;
    public bool IsOpen { get { return m_Goal > 0.5f; } }

    public void Open()
    {
        if (m_Goal > 0.5f) return;
        Debug.Log("[Salazar] DOOR: opening (called from the finished wheel / puzzle step).");
        m_Goal = 1f;
        SalazarFx.Play(transform.position, SalazarFx.Open(), 1f);
    }

    /// <summary>The door follows the wheel: 0 = shut, 1 = wide open (used while the wheel turns).</summary>
    public void SetProgress(float p)
    {
        m_Goal = m_T = Mathf.Clamp01(p);
        Apply();
    }

    float m_Applied = -1f;

    public void CloseNow()
    {
        m_Goal = 0f;
        m_T = 0f;
        Apply();
    }

    void Update()
    {
        if (Mathf.Approximately(m_T, m_Goal)) return;
        m_T = Mathf.MoveTowards(m_T, m_Goal, Time.deltaTime / Mathf.Max(0.2f, seconds));
        Apply();
    }

    void Apply()
    {
        if (Mathf.Approximately(m_T, m_Applied)) return;                 // a door that is still is never written to again
        m_Applied = m_T;
        float s = Mathf.SmoothStep(0f, 1f, m_T);
        if (leafLeft != null) leafLeft.localRotation = Quaternion.Euler(0f, openAngle * s, 0f);
        if (leafRight != null) leafRight.localRotation = Quaternion.Euler(0f, -openAngle * s, 0f);
    }
}
