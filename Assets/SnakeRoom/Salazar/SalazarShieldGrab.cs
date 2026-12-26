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
public class SalazarShieldGrab : MonoBehaviour
{
    public ShieldTarget shield;
    public XRGrabInteractable grab;
    [Tooltip("V9: the grip bar in front of the pedestal (a hand holds it to aim the placed shield).")]
    public XRGrabInteractable aimGrab;
    public Transform gripBar;
    [Tooltip("V9.3: plain materials of the handle (made by Install All): old bronze, dark gold, muted emerald green.")]
    public Material handleBronze, handleGold, handleGreen;
    public XRSocketInteractor socket;
    public string msgGrip = "אחזו במגן בלחצן האחיזה.";
    public string msgAimGrip = "אחזו בידית המגן בלחצן האחיזה.";
    public string hintShieldVr = "המגן יכול לרחף. נסו לביוסה.";
    public string hintAimVr = "אחזו בידית והטו את המגן.";
    public float hintAfterSeconds = 4.5f;

    int m_Holders;
    SnakeRoomQuests m_Quests;
    string m_OrigHintShield;
    public string hintCarried = "הניחו את המגן על המעמד.";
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
            // V15: only real hands are counted. The pedestal's socket also "selects" the shield; it was counted as a hand, stayed in the count, and the aim handle then never started the aiming
            grab.selectEntered.AddListener(a => { if (!(a.interactorObject is XRSocketInteractor)) GripBegin(); });
            grab.selectExited.AddListener(a => { if (!(a.interactorObject is XRSocketInteractor)) HandOut(); });
            grab.enabled = false;
        }
        EnsureBarVisual();
        if (aimGrab != null)
        {
            aimGrab.selectEntered.AddListener(a => { if (shield != null && shield.IsPlaced) { Debug.Log("[Salazar] SHIELD GRIP BAR: a hand took hold; aiming starts."); GripBegin(); } });
            aimGrab.selectExited.AddListener(a => { Debug.Log("[Salazar] SHIELD GRIP BAR: the hand let go; the shield stays on the pedestal."); HandOut(); });
            aimGrab.enabled = false;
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
            if (kb.bKey.wasPressedThisFrame) ToggleMarker();
            if (kb.digit3Key.wasPressedThisFrame && shield != null && shield.IsPlaced) { shield.KeyboardAim(); Debug.Log("[Salazar] TEST: key 3 = the PC shortcut that starts aiming the shield (works even when a headset is present)."); }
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
        // V9.2: the grip bar is hidden after the Basilisk is defeated; otherwise it appears ONCE, when the shield has stopped moving, already in its final place (no sliding left and right)
        if (m_Basilisk == null) m_Basilisk = Object.FindFirstObjectByType<Basilisk>(FindObjectsInactive.Include);
        bool defeated = m_Basilisk != null && m_Basilisk.IsStone;
        bool barWanted = shield.IsPlaced && gripBar != null && !defeated;
        if (barWanted)
        {
            if (!m_HandleDone)
            {
                Vector3 sp = shield.transform.position;
                if (m_BarPlacedAt < 0f) { m_BarPlacedAt = Time.time; m_SettlePos = sp; m_SettleSince = Time.time; }
                if ((sp - m_SettlePos).sqrMagnitude > 1e-6f) { m_SettlePos = sp; m_SettleSince = Time.time; }
                if (Time.time - m_SettleSince > 0.4f || Time.time - m_BarPlacedAt > 3f)
                {
                    PlaceBar();                                   // once, from a direction fixed now
                    gripBar.gameObject.SetActive(true);
                    m_HandleDone = true;
                }
            }
        }
        else
        {
            if (gripBar != null && gripBar.gameObject.activeSelf) { gripBar.gameObject.SetActive(false); if (defeated) Debug.Log("[Salazar] SHIELD GRIP BAR: hidden (the Basilisk is defeated)."); }
            m_HandleDone = false; m_BarPlacedAt = -1f;
        }
        if (shield.IsPlaced) m_SawPlaced = true;
        if (m_Locked && m_SawPlaced && !shield.IsPlaced) { m_Locked = false; m_SawPlaced = false; }      // the room was reset
        bool carryWant = shield.IsCarried && !shield.IsPlaced && !m_Locked;
        bool aimWant = shield.IsPlaced && HandMode && !defeated;          // the handle of the placed shield (VR / simulated VR only)
        bool want = carryWant || aimWant;
        if (carryWant && m_LiftedAt < 0f) { m_LiftedAt = Time.time; m_Hinted = false; }
        if (!carryWant) m_LiftedAt = -1f;
        if (aimWant && m_PlacedAt < 0f) { m_PlacedAt = Time.time; m_AimHinted = false; }
        if (!aimWant) m_PlacedAt = -1f;
        if (aimGrab != null && aimGrab.enabled != aimWant)
        {
            if (!aimWant && m_Holders > 0 && aimGrab.isSelected) { m_Holders = 0; SalazarHold.End(); shield.ManualAim(false); }
            if (aimWant && m_Holders > 0) { m_Holders = 0; SalazarHold.End(); shield.gripHeld = false; }      // V15: nobody can hold the handle before it is there
            aimGrab.enabled = aimWant;
            Debug.Log("[Salazar] SHIELD GRIP BAR: " + (aimWant ? "ready (a hand may hold it)" : "off") + ". layers=" + (int)aimGrab.interactionLayers + " colliders=" + aimGrab.colliders.Count);
        }
        bool carryOnly = carryWant;
        if (grab.enabled != carryOnly)
        {
            if (!carryOnly && m_Holders > 0 && grab.isSelected) { m_Holders = 0; SalazarHold.End(); shield.gripHeld = false; }
            m_PlacedMode = false;
            grab.trackPosition = true;                  // carried: the hand moves the shield
            grab.trackRotation = true;
            grab.enabled = carryOnly;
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
    float m_NextBarPlace, m_SettleSince;
    Vector3 m_SettlePos;
    Basilisk m_Basilisk;

    GameObject m_BarVisual, m_Marker;
    float m_BarPlacedAt = -1f;

    /// <summary>V9.3: the visible handle is made HERE at run time as an elegant old-bronze grip with a dark-gold wrap, fine green rings and small green stones, on two little brackets.
    /// It is a child of the bar object (scale 1). Looks only: the bar's collider, place and Grip logic are unchanged.</summary>
    Transform m_Arms;      // V13: the two arms between the handle and the stand

    void EnsureBarVisual()
    {
        if (gripBar == null) return;
        var old = gripBar.Find("BarVisual");
        if (old != null) { m_BarVisual = old.gameObject; return; }
        m_BarVisual = new GameObject("BarVisual");
        m_BarVisual.transform.SetParent(gripBar, false);
        var art = SnakeRoomV13Art.I;
        if (art != null && art.M("Grip") != null)
        {
            // V13: a real handle: leather-wrapped bronze grip between two serpent heads, on two arms that reach back to the stand (stretched to fit in PlaceBar)
            art.Put(m_BarVisual.transform, "Grip", art.T("Bronze_Chamber"));
            var arms = art.Put(m_BarVisual.transform, "GripArms", art.T("Bronze_Chamber"));
            m_Arms = arms != null ? arms.transform : null;
            var bc13 = gripBar.GetComponent<BoxCollider>();
            if (bc13 != null) bc13.size = new Vector3(0.62f, 0.20f, 0.20f);
            return;
        }
        Material bronze = handleBronze != null ? handleBronze : Plain(new Color(0.36f, 0.22f, 0.10f));
        Material gold = handleGold != null ? handleGold : Plain(new Color(0.62f, 0.45f, 0.16f));
        Material green = handleGreen != null ? handleGreen : Plain(new Color(0.05f, 0.34f, 0.19f));
        Transform root = m_BarVisual.transform;
        Part(root, PrimitiveType.Cylinder, "Grip", Vector3.zero, new Vector3(0.034f, 0.22f, 0.034f), AxisX, bronze);            // the grip: 44 cm, 3.4 cm thick
        Part(root, PrimitiveType.Cylinder, "Wrap", Vector3.zero, new Vector3(0.042f, 0.09f, 0.042f), AxisX, gold);               // the dark-gold wrap in the middle (18 cm)
        foreach (float sx in new[] { -1f, 1f })
        {
            Part(root, PrimitiveType.Cylinder, "WrapRing", new Vector3(sx * 0.10f, 0f, 0f), new Vector3(0.047f, 0.006f, 0.047f), AxisX, green);      // a fine green ring at each end of the wrap
            Part(root, PrimitiveType.Cylinder, "Collar", new Vector3(sx * 0.235f, 0f, 0f), new Vector3(0.060f, 0.013f, 0.060f), AxisX, gold);
            Part(root, PrimitiveType.Sphere, "Finial", new Vector3(sx * 0.268f, 0f, 0f), new Vector3(0.062f, 0.062f, 0.062f), Quaternion.identity, bronze);
            Part(root, PrimitiveType.Sphere, "Stone", new Vector3(sx * 0.300f, 0f, 0f), new Vector3(0.030f, 0.030f, 0.030f), Quaternion.identity, green);   // a small green stone
            // a little bracket going back towards the shield, ending in a flat rosette
            Part(root, PrimitiveType.Cylinder, "Bracket", new Vector3(sx * 0.15f, 0f, -0.05f), new Vector3(0.018f, 0.05f, 0.018f), AxisZ, bronze);
            Part(root, PrimitiveType.Cylinder, "Rosette", new Vector3(sx * 0.15f, 0f, -0.102f), new Vector3(0.060f, 0.004f, 0.060f), AxisZ, gold);
            Part(root, PrimitiveType.Sphere, "RosetteStone", new Vector3(sx * 0.15f, 0f, -0.108f), new Vector3(0.020f, 0.020f, 0.020f), Quaternion.identity, green);
        }
        foreach (var r in m_BarVisual.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; }
        var bc = gripBar.GetComponent<BoxCollider>();
        if (bc != null) bc.size = new Vector3(0.76f, 0.24f, 0.24f);                // the grab area is unchanged
    }

    static readonly Quaternion AxisX = Quaternion.Euler(0f, 0f, 90f), AxisZ = Quaternion.Euler(90f, 0f, 0f);

    static Material Plain(Color c)
    {
        var sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        var m = new Material(sh);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        m.color = c;
        return m;
    }

    static void Part(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, Quaternion rot, Material mat)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        var col = go.GetComponent<Collider>();
        if (col != null) Destroy(col);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
    }

    /// <summary>
    /// V9.1: puts the grip bar beside the placed shield, where the player can see and reach it: in FRONT of the shield (towards the player, or the room's middle if no camera), outside the
    /// pedestal and outside the shield's own bounds, at the height of the shield's lower part. It is re-placed every 0.25 s for the first 4 s after the landing (the room's older scripts may still
    /// be moving the stand), then it stays. Everything it sees is logged.
    /// </summary>
    void PlaceBar()
    {
        if (gripBar == null || shield == null || shield.placePoint == null) return;
        if (m_BarPlacedAt < 0f) m_BarPlacedAt = Time.time;
        // the shield's solid parts (no glow / beam / halo / light / aim / the bar itself)
        bool any = false; Bounds sb = new Bounds(shield.placePoint.position, Vector3.zero);
        foreach (var r in GetComponentsInChildren<Renderer>(false))
        {
            if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
            string n = r.name.ToLowerInvariant();
            if (n.Contains("beam") || n.Contains("halo") || n.Contains("glow") || n.Contains("ray") || n.Contains("light") || n.Contains("aim")) continue;
            if (!any) { sb = r.bounds; any = true; } else sb.Encapsulate(r.bounds);
        }
        if (!any) sb = new Bounds(shield.placePoint.position, Vector3.one * 0.9f);
        var cam = Camera.main;
        var room = SnakeRoomController.Current;
        Vector3 target = cam != null ? cam.transform.position : (room != null ? room.transform.position : sb.center + Vector3.right);
        Vector3 toPlayer = target - sb.center; toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude < 0.04f) toPlayer = room != null ? room.transform.position - sb.center : Vector3.right;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude < 0.01f) toPlayer = Vector3.right;
        toPlayer.Normalize();
        float reach = Mathf.Max(sb.extents.x, sb.extents.z) + 0.45f;
        Vector3 pos = sb.center + toPlayer * reach;
        pos.y = Mathf.Max(sb.min.y + 0.35f, shield.placePoint.position.y - 0.35f);
        gripBar.position = pos;
        gripBar.rotation = Quaternion.LookRotation(toPlayer, Vector3.up);                 // local x = horizontal, across the line of sight
        gripBar.localScale = Vector3.one;
        if (m_Arms != null)
        {
            // V13: the handle belongs to the stand: its arms run back (local -z) and down to the stand's socket collar
            Transform stand = shield.placePoint.root != null ? FindStand() : null;
            Vector3 foot = stand != null ? new Vector3(stand.position.x, stand.position.y + 0.47f, stand.position.z) : shield.placePoint.position - Vector3.up * 0.9f;
            // comfortable: chest height, just outside the space the shield sweeps
            pos = foot + toPlayer * Mathf.Min(reach, GripReach); pos.y = foot.y + 0.68f;
            gripBar.position = pos;
            Vector3 l = gripBar.InverseTransformPoint(foot);
            m_Arms.localScale = new Vector3(1f, Mathf.Max(0.05f, -l.y), Mathf.Max(0.2f, -l.z - 0.40f));
        }
        DumpBar("placed");
    }

    const float GripReach = 0.86f;
    Transform m_Stand;
    Transform FindStand()
    {
        if (m_Stand == null)
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t.name == "ShieldPedestal") { m_Stand = t; break; }
        return m_Stand;
    }

    /// <summary>Everything about the bar that can explain "I cannot see it".</summary>
    void DumpBar(string when)
    {
        if (gripBar == null) { Debug.Log("[Salazar] SHIELD GRIP BAR (" + when + "): there is no bar object."); return; }
        var sb = new System.Text.StringBuilder();
        sb.Append("[Salazar] SHIELD GRIP BAR (" + when + "): world position " + gripBar.position.ToString("0.00") + ", lossyScale " + gripBar.lossyScale.ToString("0.00") + ", activeInHierarchy=" + gripBar.gameObject.activeInHierarchy
                  + ", layer=" + LayerMask.LayerToName(gripBar.gameObject.layer) + ", parent=" + (gripBar.parent != null ? gripBar.parent.name : "-") + ", shield at " + shield.transform.position.ToString("0.00"));
        var cam = Camera.main;
        if (cam != null) sb.Append(", distance from the camera " + Vector3.Distance(cam.transform.position, gripBar.position).ToString("0.00") + " m (camera culling mask includes the layer: " + ((cam.cullingMask & (1 << gripBar.gameObject.layer)) != 0) + ")");
        foreach (var r in gripBar.GetComponentsInChildren<Renderer>(true))
        {
            var mf = r.GetComponent<MeshFilter>();
            sb.Append("\n   renderer '" + r.name + "': enabled=" + r.enabled + ", activeInHierarchy=" + r.gameObject.activeInHierarchy + ", mesh=" + (mf != null && mf.sharedMesh != null ? mf.sharedMesh.name : "NONE")
                      + ", material=" + (r.sharedMaterial != null ? r.sharedMaterial.name + " (" + r.sharedMaterial.shader.name + ")" : "NONE") + ", world bounds centre " + r.bounds.center.ToString("0.00") + " size " + r.bounds.size.ToString("0.00") + ", isVisible=" + r.isVisible);
        }
        Debug.Log(sb.ToString());
    }

    /// <summary>Test key B: a big glowing ball at the bar's place (so it can be found), plus a full dump in the console.</summary>
    void ToggleMarker()
    {
        if (m_Marker != null) { Destroy(m_Marker); m_Marker = null; Debug.Log("[Salazar] TEST: marker ball removed."); return; }
        DumpBar("test key B");
        m_Marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        m_Marker.name = "GripBarMarkerBall";
        Destroy(m_Marker.GetComponent<Collider>());
        m_Marker.transform.position = gripBar != null ? gripBar.position : transform.position;
        m_Marker.transform.localScale = Vector3.one * 0.5f;
        var sh = Shader.Find("Universal Render Pipeline/Unlit");
        var mat = new Material(sh != null ? sh : Shader.Find("Sprites/Default"));
        mat.SetColor("_BaseColor", new Color(1f, 0.1f, 0.9f)); mat.color = new Color(1f, 0.1f, 0.9f);
        m_Marker.GetComponent<Renderer>().sharedMaterial = mat;
        Debug.Log("[Salazar] TEST: a big magenta ball (50 cm) now shows where the grip bar is: " + m_Marker.transform.position.ToString("0.00") + ". Press B again to remove it.");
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
