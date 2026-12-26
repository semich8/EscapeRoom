using System.Collections;
using UnityEngine;

/// <summary>
/// The iron gate at the entrance of the teleport corridor (the doorway at the end of the original corridor, x 28.2 .. 28.5). It is CLOSED and really blocks
/// the way (a collider on each leaf) until the water channel has been frozen with Glacius; then it swings open with an animation and stays open.
/// This is NOT the treasure room's exit door (that one opens with the key and the wheel).
/// </summary>
public class SalazarGate : MonoBehaviour
{
    public Transform leafL, leafR;
    public float openAngle = 100f;
    public float seconds = 2.2f;
    public bool IsOpen { get; private set; }
    bool m_Moving;

    public void Open()
    {
        if (IsOpen || m_Moving) return;
        StartCoroutine(Swing(true));
    }

    public void CloseNow()
    {
        StopAllCoroutines();
        m_Moving = false;
        IsOpen = false;
        Apply(0f);
        SetColliders(true);
    }

    IEnumerator Swing(bool open)
    {
        m_Moving = true;
        SalazarFx.Play(transform.position, SalazarFx.Clunk(), 1f);
        SetColliders(false);                                   // nothing blocks the leaves' path while they move
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            Apply(Mathf.SmoothStep(0f, 1f, t / seconds));
            yield return null;
        }
        Apply(1f);
        IsOpen = open;
        m_Moving = false;
        SalazarFx.Play(transform.position, SalazarFx.Open(), 0.9f);
        Debug.Log("[Salazar] GATE: the entrance of the teleport corridor is open.");
    }

    void Apply(float k)
    {
        if (leafL != null) leafL.localRotation = Quaternion.Euler(0f, openAngle * k, 0f);
        if (leafR != null) leafR.localRotation = Quaternion.Euler(0f, -openAngle * k, 0f);
    }

    void SetColliders(bool on)
    {
        foreach (var c in GetComponentsInChildren<Collider>(true)) c.enabled = on;
    }
}
