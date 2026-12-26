using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.InputSystem;

/// <summary>
/// An EXTRA way to put the silver shield on its pedestal, next to the wand's way (which is not touched):
///   1. Leviosa lifts the shield (the room's own ShieldTarget does that, exactly as before);
///   2. while it hangs in the air, the player may take it in a hand with the GRIP (a real XRGrabInteractable);
///   3. letting go of it near the pedestal drops it into a real XRSocketInteractor (own interaction layer "SalazarShield");
///      the shield then lands with the room's own landing (glow, message, aiming, reflection - all unchanged).
/// Letting go anywhere else gives the shield back to the wand (Leviosa keeps carrying it; a second Leviosa sends it home, as before).
/// FINAL POLISH V4:
///  * in a headset (or with Numpad6 on a PC) the lifted shield floats within arm's reach and does NOT land by itself: the player must put it into the socket by hand;
///  * once it stands in the socket it is locked there: a hand can still take its HANDLE with the GRIP (the grab never moves the shield, so it cannot be pulled out)
///    and, while the grip is held, the shield aims (the snake's own light logic turns it towards where the controller points). No second Leviosa is needed.
/// While a hand holds it the wand's trigger is off (SalazarHold). The grab is on only while the shield is lifted, or while it stands in the socket.
/// </summary>
/// <summary>Keeps this object's world scale at 1 whatever its parent's scale is (used by the shield's handle).</summary>
public class SalazarCounterScale : MonoBehaviour
{
    void LateUpdate()
    {
        var p = transform.parent;
        if (p == null) return;
        Vector3 ls = p.lossyScale;
        transform.localScale = new Vector3(1f / Mathf.Max(0.0001f, Mathf.Abs(ls.x)), 1f / Mathf.Max(0.0001f, Mathf.Abs(ls.y)), 1f / Mathf.Max(0.0001f, Mathf.Abs(ls.z)));
    }
}

public class SalazarShieldGrab : MonoBehaviour
{
    public ShieldTarget shield;
    public XRGrabInteractable grab;
    public XRSocketInteractor socket;
    public string msgGrip = "אחזו במגן בלחצן האחיזה והניחו אותו על המעמד המואר.";
    public string msgAimGrip = "אחזו בידית המגן בלחצן האחיזה והזיזו את היד כדי לכוון את האור אל עיני הבסיליסק.";
    public string hintShieldVr = "הרימו את המגן בלחש לביוסה, אחזו בו בלחצן האחיזה והניחו אותו על המעמד המואר";
    public string hintAimVr = "אחזו בידית המגן בלחצן האחיזה והזיזו את היד כדי לכוון אותו";
    public float hintAfterSeconds = 4.5f;

    int m_Holders;
    SnakeRoomQuests m_Quests;
    string m_OrigHintShield;
    public string hintCarried = "אחזו במגן והניחו אותו על המעמד המואר.";
    bool m_Locked, m_SawPlaced, m_SimVr, m_TextsSet, m_AimHinted;
    bool m_PlacedMode;
    float m_PlacedAt = -1f;
    static bool HeadsetOn => UnityEngine.XR.XRSettings.isDeviceActive;
    /// <summary>True in a headset (or when a PC test pretends so with Numpad6): the shield is placed by hand.</summary>
    public bool HandMode => HeadsetOn || m_SimVr;
    float m_LiftedAt = -1f;
    bool m_Hinted;
    public bool HeldByHand => m_Holders > 0;

    void Awake()
    {
        if (grab == null) grab = GetComponent<XRGrabInteractable>();
        if (shield == null) shield = GetComponent<ShieldTarget>();
        if (grab != null)
        {
            grab.selectEntered.AddListener(a => GripBegin());
            grab.selectExited.AddListener(a => HandOut());
            grab.enabled = false;
        }
        if (socket != null)
        {
            socket.selectEntered.AddListener(a => OnSocketTook());
            socket.socketActive = false;
        }
    }

    void Start()
    {
#if UNITY_EDITOR
        string cmd = UnityEditor.EditorPrefs.GetString("Salazar_ShieldCmd", "");
        if (!string.IsNullOrEmpty(cmd) && Application.isPlaying)
        {
            UnityEditor.EditorPrefs.SetString("Salazar_ShieldCmd", "");
            StartCoroutine(AutoRun(cmd));
        }
#endif
    }

#if UNITY_EDITOR
    IEnumerator AutoRun(string cmd)
    {
        yield return new WaitForSeconds(2.5f);
        yield return DebugStage();
        if (cmd == "dock") { yield return new WaitForSeconds(3f); DebugDock(); }
    }
#endif

    void OnDisable()
    {
        if (m_Holders > 0) { m_Holders = 0; SalazarHold.End(); }
    }

    /// <summary>A hand took hold (the Grip in VR, or the PC test key H): the ONE logic path for both.</summary>
    public void GripBegin()
    {
        m_Holders++;
        if (m_Holders == 1)
        {
            SalazarHold.Begin();
            if (shield != null)
            {
                if (shield.IsPlaced) shield.ManualAim(true);          // the handle of the placed shield: aiming (no Leviosa needed)
                else shield.gripHeld = true;                          // the lifted shield: carried by the hand
            }
        }
        SalazarFx.Haptic(transform.position, 0.4f, 0.1f);
    }

    /// <summary>The hand let go (Grip released in VR, or H again on the PC).</summary>
    public void GripEnd() { HandOut(); }

    void HandOut()
    {
        if (m_Holders > 0)
        {
            m_Holders--;
            if (m_Holders == 0) SalazarHold.End();
        }
        if (m_Holders == 0 && shield != null)
        {
            if (shield.IsPlaced) shield.ManualAim(false);
            else if (!m_Locked) shield.GripReleased();
        }
    }

    void Update()
    {
#if UNITY_EDITOR
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.numpad4Key.wasPressedThisFrame) StartCoroutine(DebugStage());
            if (kb.numpad5Key.wasPressedThisFrame) DebugDock();
            if (kb.hKey.wasPressedThisFrame && shield != null && shield.IsPlaced)
            {
                if (m_Holders == 0) { GripBegin(); Debug.Log("[Salazar] TEST: H = the hand took the shield's handle (same path as the Grip in VR). The shield aims now. Press H again to let go."); }
                else { GripEnd(); Debug.Log("[Salazar] TEST: H = the hand let go of the handle."); }
            }
            if (kb.numpad6Key.wasPressedThisFrame)
            {
                m_SimVr = !m_SimVr;
                Debug.Log("[Salazar] TEST: the PC now behaves " + (m_SimVr ? "like VR (the lifted shield stays in the air; Numpad5 puts it in the socket)" : "like the original PC game (the shield lands by itself near the pedestal)") + ".");
            }
        }
#endif
        if (shield == null || grab == null) return;
        shield.handPlacement = HandMode;
        if (!m_TextsSet) SetVrTexts();
        SyncHints();
        // V7: the handle appears on the rim only when the shield stands on the pedestal (after its landing); before that it is hidden
        // V8 root cause: the old condition also asked for m_Locked (set only when the shield was put into the socket BY HAND in a headset) and for the landing hint to be done.
        // On the PC (and whenever the shield lands without the hand socket) m_Locked was never true, so the handle stayed hidden for ever. Now: visible as soon as the shield stands on the pedestal.
        bool handleWanted = shield.IsPlaced;
        var handleT = transform.Find("SalazarShieldHandle");
        if (handleT != null && handleT.gameObject.activeSelf != handleWanted) handleT.gameObject.SetActive(handleWanted);
        if (handleWanted) { if (!m_HandleDone) PlaceHandle(); } else m_HandleDone = false;
        if (shield.IsPlaced) m_SawPlaced = true;
        if (m_Locked && m_SawPlaced && !shield.IsPlaced) { m_Locked = false; m_SawPlaced = false; }      // the room was reset
        bool carryWant = shield.IsCarried && !shield.IsPlaced && !m_Locked;
        bool aimWant = shield.IsPlaced && HandMode;          // the handle of the placed shield (VR / simulated VR only)
        bool want = carryWant || aimWant;
        if (carryWant && m_LiftedAt < 0f) { m_LiftedAt = Time.time; m_Hinted = false; }
        if (!carryWant) m_LiftedAt = -1f;
        if (aimWant && m_PlacedAt < 0f) { m_PlacedAt = Time.time; m_AimHinted = false; }
        if (!aimWant) m_PlacedAt = -1f;
        if (grab.enabled != want || m_PlacedMode != aimWant)
        {
            if (!want && m_Holders > 0) { m_Holders = 0; SalazarHold.End(); shield.gripHeld = false; shield.ManualAim(false); }
            m_PlacedMode = aimWant;
            // carried: the hand moves the shield.  placed: the grab never moves it (it stays in the socket; the snake's light logic turns it)
            grab.trackPosition = !aimWant;
            grab.trackRotation = !aimWant;
            grab.enabled = want;
        }
        if (socket != null) socket.socketActive = carryWant;
        if (carryWant && !m_Hinted && m_Holders == 0 && Time.time - m_LiftedAt > hintAfterSeconds)
        {
            m_Hinted = true;
            SnakeRoomUtil.Say(msgGrip, 5f);
        }
        if (aimWant && !m_AimHinted && m_Holders == 0 && shield.LandingHintDone && Time.time - m_PlacedAt > 3.5f)
        {
            m_AimHinted = true;
            SnakeRoomUtil.Say(msgAimGrip, 6f);
        }
    }

    /// <summary>VR wording of the room's own task hints (set once, at run time; the partner's files are not changed).</summary>
    void SetVrTexts()
    {
        m_TextsSet = true;
        m_Quests = Object.FindFirstObjectByType<SnakeRoomQuests>();
        if (m_Quests != null) m_OrigHintShield = m_Quests.hintShield;
    }

    /// <summary>
    /// The room's own task hints follow the shield's state, so two systems never say contradicting things: before the lift the original hint (Leviosa);
    /// while the shield hangs in the air "grab it and put it on the glowing pedestal"; once it stands on the pedestal no shield hint at all.
    /// </summary>
    void SyncHints()
    {
        if (m_Quests == null) return;
        if (shield.IsPlaced) m_Quests.hintShield = "";
        else if (shield.IsCarried) m_Quests.hintShield = hintCarried;
        else m_Quests.hintShield = m_OrigHintShield;
        m_Quests.hintAim = hintAimVr;
    }

    bool m_HandleDone;

    /// <summary>
    /// V7: puts the U handle on the TRUE outer rim of the PLACED shield: its right narrow side as the player sees the shield, a little above the middle (the shield narrows
    /// towards the bottom). Everything comes from the shield's real mesh (oriented bounds in its own space, so rotation and scale count). The thinnest axis is the face
    /// normal; of the two other axes the one that is horizontal in the world is the side axis; the sign is chosen with the viewer's right hand
    /// (the viewer stands on the face side, i.e. towards the middle of the room). The U lies in the face plane and sticks out beyond the rim.
    /// </summary>
    void PlaceHandle()
    {
        var handle = transform.Find("SalazarShieldHandle");
        if (handle == null || shield == null) return;
        // 1. the shield's own solid parts in its local space (no beam, halo, glow, particles, or the handle itself)
        bool any = false;
        Bounds lb = new Bounds(Vector3.zero, Vector3.zero);
        foreach (var mf in GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null || mf.transform.IsChildOf(handle)) continue;
            var mr = mf.GetComponent<MeshRenderer>();
            if (mr == null || !mr.enabled) continue;
            string n = mf.name.ToLowerInvariant();
            if (n.Contains("beam") || n.Contains("halo") || n.Contains("glow") || n.Contains("ray") || n.Contains("light") || n.Contains("aim")) continue;
            Bounds mb = mf.sharedMesh.bounds;
            for (int c = 0; c < 8; c++)
            {
                Vector3 corner = mb.center + Vector3.Scale(mb.extents, new Vector3((c & 1) == 0 ? -1f : 1f, (c & 2) == 0 ? -1f : 1f, (c & 4) == 0 ? -1f : 1f));
                Vector3 lp = transform.InverseTransformPoint(mf.transform.TransformPoint(corner));
                if (!any) { lb = new Bounds(lp, Vector3.zero); any = true; } else lb.Encapsulate(lp);
            }
        }
        if (!any) { Debug.LogWarning("[Salazar] SHIELD HANDLE: no shield mesh found; the handle stays where it is."); m_HandleDone = true; return; }
        Vector3 ext = lb.extents;
        int nAxis = 0;                                                            // the face normal = the thinnest local axis
        float scaleX = Mathf.Abs(transform.lossyScale.x), scaleY = Mathf.Abs(transform.lossyScale.y), scaleZ = Mathf.Abs(transform.lossyScale.z);
        float[] worldExt = { ext.x * scaleX, ext.y * scaleY, ext.z * scaleZ };
        for (int k = 1; k < 3; k++) if (worldExt[k] < worldExt[nAxis]) nAxis = k;
        Vector3[] axes = { Vector3.right, Vector3.up, Vector3.forward };
        int a1 = (nAxis + 1) % 3, a2 = (nAxis + 2) % 3;
        Vector3 w1 = transform.TransformDirection(axes[a1]).normalized, w2 = transform.TransformDirection(axes[a2]).normalized;
        int vAxis = Mathf.Abs(Vector3.Dot(w1, Vector3.up)) >= Mathf.Abs(Vector3.Dot(w2, Vector3.up)) ? a1 : a2;     // vertical in the world
        int hAxis = vAxis == a1 ? a2 : a1;                                                                         // horizontal in the world
        // 2. which way is the viewer: from the shield towards the middle of the room
        var room = SnakeRoomController.Current;
        Vector3 target = room != null ? room.transform.position + Vector3.up * room.roomCenterHeight : (Camera.main != null ? Camera.main.transform.position : transform.position + Vector3.forward);
        Vector3 nWorld = transform.TransformDirection(axes[nAxis]).normalized;
        if (Vector3.Dot(nWorld, target - transform.position) < 0f) nWorld = -nWorld;
        Vector3 right = Vector3.Cross(Vector3.up, -nWorld).normalized;                  // the viewer looks along -nWorld; his right hand
        Vector3 hWorld = transform.TransformDirection(axes[hAxis]).normalized;
        Vector3 dWorld = hWorld * (Vector3.Dot(hWorld, right) >= 0f ? 1f : -1f);                                                // from the middle towards the right rim
        // 3. the rim point in the shield's own space: the middle, out to the right rim, a little above the middle
        Vector3 local = lb.center;
        local[hAxis] += SignOf(dWorld, transform.TransformDirection(axes[hAxis])) * ext[hAxis] * 0.97f;       // out to the right rim (in the shield's own units)
        local[vAxis] += SignOf(Vector3.up, transform.TransformDirection(axes[vAxis])) * ext[vAxis] * 0.12f;    // a little above the middle
        Vector3 rimPoint = transform.TransformPoint(local);
        handle.position = rimPoint;
        Vector3 fwd = Vector3.Cross(dWorld, nWorld).normalized;
        handle.rotation = Quaternion.LookRotation(fwd, nWorld);                        // handle +x = dWorld (away from the rim), +y = face normal
        m_HandleDone = true;
        Debug.Log("[Salazar] SHIELD HANDLE placed on the outer rim at " + rimPoint.ToString("0.00") + ": normal axis " + nAxis + ", side axis " + hAxis + ", outwards " + dWorld.ToString("0.00") + ", shield extents (world) " + worldExt[0].ToString("0.00") + "/" + worldExt[1].ToString("0.00") + "/" + worldExt[2].ToString("0.00") + ".");
    }

    static float SignOf(Vector3 wanted, Vector3 axisWorld) { return Vector3.Dot(wanted, axisWorld) >= 0f ? 1f : -1f; }

    void OnSocketTook()
    {
        if (shield == null || m_Locked) return;
        if (shield.PlaceFromSocket())
        {
            m_Locked = true;                           // from now on the room's own landing owns the shield's pose
            m_SawPlaced = false;
            m_PlacedMode = false;
            grab.enabled = false;                      // the toolkit lets the shield go from the socket (selection cancelled); Update switches the handle grab on next frame
            if (socket != null) socket.socketActive = false;
            SalazarFx.Play(transform.position, SalazarFx.Key(), 0.7f);
            SalazarFx.Haptic(transform.position, 0.5f, 0.15f);
            Debug.Log("[Salazar] The shield was put into the pedestal's socket by hand.");
        }
    }

    // ---------------------------------------------------------------- test tools (editor)

    /// <summary>Test only: the same hand-over that the real socket triggers (the real hand interaction needs a headset).</summary>
    public void DebugDock()
    {
        if (shield == null || !shield.IsCarried) { Debug.Log("[Salazar] TEST: lift the shield with Leviosa first (key 3 on the PC)."); return; }
        OnSocketTook();
    }

    /// <summary>Test only: flames out, player near the shield, shield lifted.</summary>
    public IEnumerator DebugStage()
    {
        var room = SnakeRoomController.Current;
        if (room == null || shield == null) { Debug.Log("[Salazar] TEST: the Basilisk room is not running."); yield break; }
        if (room.fireBowl != null && !room.fireBowl.WasLit) room.fireBowl.OnSpell("incendio");
        if (shield.flames != null && !shield.flames.Extinguished) shield.flames.OnSpell("aguamenti");
        Vector3 at = shield.transform.position;
        Vector3 from = shield.placePoint != null ? shield.placePoint.position + new Vector3(-2.2f, 0f, 0f) : at + Vector3.left * 2f;
        from.y = room.transform.position.y;
        SalazarPuzzle.PlaceFacing(from, shield.placePoint != null ? shield.placePoint.position : at);
        yield return new WaitForSeconds(0.6f);
        shield.OnSpell("leviosa");
        Debug.Log("[Salazar] TEST: shield stage - flames out, the shield is lifted (carried=" + shield.IsCarried + ").");
    }
}
