using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Base of everything the player can hold in the Salazar puzzle (the stone, the key, the lever). It uses the XR Interaction Toolkit that
/// is already in the project: the hands' Near-Far interactors grab an XRGrabInteractable with the GRIP button, and the TRIGGER fires the
/// interactable's "Activated" event (that is how the stone is charged).
/// What this base adds:
///  * while any hand holds the object the wand's own trigger is off (SalazarHold), so the trigger never casts a spell by accident;
///  * a short buzz on the holding hand;
///  * a safety net: an object that falls out of the corridor (or under the floor) goes back to its starting place, so the puzzle can
///    never get stuck.
/// Events are added with lambdas, so this file does not depend on the exact names of the toolkit's event classes.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public abstract class SalazarItem : MonoBehaviour
{
    public XRGrabInteractable grab;
    [Tooltip("The corridor behind the ice (metres, world). An object outside this box goes back home.")]
    public Vector3 areaMin = new Vector3(9f, -1f, -0.5f);
    public Vector3 areaMax = new Vector3(37.2f, 6f, 8.5f);

    protected Rigidbody Body;
    protected Component Holder;
    Vector3 m_HomePos;
    Quaternion m_HomeRot;
    int m_Holders;
    float m_NextCheck;

    public bool IsHeld => m_Holders > 0;
    public Vector3 HomePosition => m_HomePos;
    public Quaternion HomeRotation => m_HomeRot;
    public float DistanceFromHome => Vector3.Distance(transform.position, m_HomePos);

    protected virtual void Awake()
    {
        Body = GetComponent<Rigidbody>();
        if (grab == null) grab = GetComponent<XRGrabInteractable>();
        m_HomePos = transform.position;
        m_HomeRot = transform.rotation;
        if (grab != null)
        {
            grab.selectEntered.AddListener(a => HandleSelectEnter(a.interactorObject as Component));
            grab.selectExited.AddListener(a => HandleSelectExit());
            grab.activated.AddListener(a => OnTrigger());
        }
        else
        {
            Debug.LogError("[Salazar] " + name + " has no XRGrabInteractable.");
        }
    }

    protected virtual void OnDisable()
    {
        if (m_Holders > 0)
        {
            m_Holders = 0;
            SalazarHold.End();
        }
    }

    void HandleSelectEnter(Component who)
    {
        Holder = who;
        m_Holders++;
        if (m_Holders == 1) SalazarHold.Begin();
        Buzz(0.3f, 0.08f);
        OnGrabbed();
    }

    void HandleSelectExit()
    {
        if (m_Holders > 0)
        {
            m_Holders--;
            if (m_Holders == 0) SalazarHold.End();
        }
        if (m_Holders == 0) Holder = null;
        OnReleased();
    }

    protected void Buzz(float amplitude, float seconds)
    {
        SalazarFx.Haptic(Holder != null ? Holder.transform.position : transform.position, amplitude, seconds);
    }

    protected virtual void OnGrabbed() { }
    protected virtual void OnReleased() { }
    /// <summary>The trigger was pressed while this object is held.</summary>
    protected virtual void OnTrigger() { }
    protected virtual void OnReturned() { }
    /// <summary>False = this object may stay wherever it is (e.g. a key that sits in its socket).</summary>
    protected virtual bool MayReturnHome() { return true; }

    /// <summary>The puzzle switches the object on and off (an object that is off cannot be grabbed).</summary>
    public void SetGrabbable(bool on)
    {
        if (grab != null) grab.enabled = on;
    }

    protected virtual void Update()
    {
        if (Time.time < m_NextCheck) return;
        m_NextCheck = Time.time + 0.5f;
        if (m_Holders > 0 || !MayReturnHome()) return;
        if (OutsideArea()) ReturnHome("left the corridor");
    }

    /// <summary>True when the object has left the place where it may be. Objects outside the corridor (the book cage) override this.</summary>
    protected virtual bool OutsideArea()
    {
        Vector3 p = SalazarPuzzle.ToCorridor(transform.position);      // the area is measured in the corridor's own coordinates (the room stands 100 m below the world's zero)
        return p.y < areaMin.y || p.y > areaMax.y || p.x < areaMin.x || p.x > areaMax.x || p.z < areaMin.z || p.z > areaMax.z;
    }

    /// <summary>Switch the physics body on or off (used while the cage rises from / sinks into the floor).</summary>
    public void SetKinematic(bool k)
    {
        var b = Body != null ? Body : GetComponent<Rigidbody>();
        if (b == null) return;
        if (k && !b.isKinematic) { b.linearVelocity = Vector3.zero; b.angularVelocity = Vector3.zero; }
        b.isKinematic = k;
    }

    RigidbodyInterpolation m_Interp = RigidbodyInterpolation.None;
    bool m_InterpSaved;
    /// <summary>
    /// V6: a body with Interpolate that is carried by a MOVING PARENT (the rising / sinking cage) keeps drawing itself at its old physics pose, so it stayed
    /// under the floor and then fell out of the world. While the parent moves, interpolation is switched off; afterwards it is restored.
    /// </summary>
    public void SetCarried(bool carried)
    {
        var b = Body != null ? Body : GetComponent<Rigidbody>();
        if (b == null) return;
        if (carried)
        {
            if (!m_InterpSaved) { m_Interp = b.interpolation; m_InterpSaved = true; }
            b.interpolation = RigidbodyInterpolation.None;
        }
        else if (m_InterpSaved)
        {
            b.interpolation = m_Interp;
            m_InterpSaved = false;
        }
    }

    /// <summary>The starting place was moved (the cage is built around the book where the room put it): remember the new place and go there.</summary>
    public void SetHome(Vector3 pos, Quaternion rot)
    {
        m_HomePos = pos;
        m_HomeRot = rot;
        if (m_Holders > 0) return;
        if (Body != null && !Body.isKinematic) { Body.linearVelocity = Vector3.zero; Body.angularVelocity = Vector3.zero; }
        transform.SetPositionAndRotation(pos, rot);
        if (Body != null) { Body.position = pos; Body.rotation = rot; }
    }

    /// <summary>Back to the starting place, at rest.</summary>
    public void ReturnHome(string why)
    {
        if (m_Holders > 0) return;
        Debug.Log("[Salazar] " + name + " goes back to its place (" + why + ").");
        if (Body != null)
        {
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
        }
        transform.SetPositionAndRotation(m_HomePos, m_HomeRot);
        if (Body != null)
        {
            Body.position = m_HomePos;
            Body.rotation = m_HomeRot;
        }
        OnReturned();
    }
}
