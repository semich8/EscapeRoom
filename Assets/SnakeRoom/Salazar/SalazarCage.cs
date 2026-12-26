using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The cage around the Glacius book. While the cage is closed the book cannot be opened (without changing the partner's files:
/// the room controller's "bookOpenDistance" is set to 0 and the SpellBook component is switched off while the cage is locked, and both are
/// restored when the cage opens). Three lock crystals must be neutralised by throwing the charged crystal at them (1/3, 2/3, 3/3). Then
/// the cage's Animator plays its "Open" clip. The cage never closes by itself; only a room reset (the player died / restarted) closes it.
/// The cage and its parts are shown only while the book is shown (after the basilisk has turned to stone).
/// FINAL POLISH V4: the room moves the book at run time (it stands near the exit gate), so the cage is built around the REAL book
/// (the interactive SpellBook of the room) when it is shown: <see cref="Relocate"/> puts the cage, the crystal stand and the three
/// lock posts where the book really is. The original "read the book" task waits until the cage is open (SnakeRoomQuests.BookTaskGate).
/// </summary>
public class SalazarCage : MonoBehaviour
{
    public GameObject parts;                 // everything that belongs to the cage (shown with the book)
    public Animator animator;                // parameters "Open" / "Close"
    public Transform doorL, doorR, cap;      // the animated parts (their closed pose is remembered)
    public SalazarLock[] locks;
    public SalazarCrystal crystal;
    public Transform testSpot;               // where the editor test puts the player (floor level)
    public Transform stand;                  // the crystal stand (the crystal sits on it)
    public Transform[] posts;                // the three lock posts (the lock crystals sit on them)
    public Transform padlock;                // the metal lock on the cage door (falls and disappears when the cage opens)

    [Header("Layout around the book (cage centre = the book, local -x = towards the room)")]
    public float lockRadius = 1.5f;
    public float[] standRadii = { 3.0f, 2.7f, 2.4f };
    public float[] standAngles = { 180f, 158f, 202f, 135f, 225f };
    public float torchClearance = 1.4f;

    [Header("Texts (Hebrew, short)")]
    public string msgLocked = "";
    public string msgCrystal = "יש לטעון את כדור הקסם בלחיצה על ההדק בזמן שאוחזים בו.";
    public string msgProgress1 = "";
    public string msgProgress2 = "";
    public string msgOpen = "";
    public string taskText = "פתחו את הכלוב";
    public float hintSeconds = 35f;

    public bool Unlocked { get; private set; }
    public int Count { get; private set; }
    public static SalazarCage Instance { get; private set; }

    SnakeRoomController m_Room;
    float m_OrigDistance = -1f;
    bool m_WasShown;
    bool m_TaskAdded;
    float m_ShownAt;
    float m_NextHint;
    int m_HintIndex;
    string m_ObjId = "salazar_cage";
    bool m_Subscribed;

    Quaternion m_L, m_R;
    Vector3 m_CapPos;
    Transform m_PadParent;
    Vector3 m_PadPos, m_PadScale;
    Quaternion m_PadRot;
    readonly System.Collections.Generic.List<Transform> m_Torches = new System.Collections.Generic.List<Transform>();
    bool m_TorchesFound;
    float m_RevealY;
    readonly System.Collections.Generic.List<Transform> m_Riders = new System.Collections.Generic.List<Transform>();
    readonly System.Collections.Generic.List<Vector3> m_RiderFinal = new System.Collections.Generic.List<Vector3>();
    const float RevealDepth = 2.4f;
    Vector3 m_CrystalLocalPos;
    Quaternion m_CrystalLocalRot = Quaternion.identity;
    public bool GateOpen => !isActiveAndEnabled || Unlocked;

    void Awake()
    {
        Instance = this;
        if (doorL != null) m_L = doorL.localRotation;
        if (doorR != null) m_R = doorR.localRotation;
        if (cap != null) m_CapPos = cap.localPosition;
        if (padlock != null)
        {
            m_PadParent = padlock.parent;
            m_PadPos = padlock.localPosition;
            m_PadRot = padlock.localRotation;
            m_PadScale = padlock.localScale;
        }
        SnakeRoomQuests.BookTaskGate = () => GateOpen;                 // the "read the book" task waits until the cage is open
        if (parts != null) parts.SetActive(false);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        SnakeRoomQuests.BookTaskGate = null;
    }

    void Start()
    {
        foreach (var l in locks)
            if (l != null) l.WasNeutralised += OnLock;
#if UNITY_EDITOR
        string cmd = UnityEditor.EditorPrefs.GetString("Salazar_CageCmd", "");
        if (!string.IsNullOrEmpty(cmd) && Application.isPlaying)
        {
            UnityEditor.EditorPrefs.SetString("Salazar_CageCmd", "");
            StartCoroutine(AutoRun(cmd));
        }
#endif
    }

    bool Hook()
    {
        if (m_Room == null) m_Room = SnakeRoomController.Current;
        if (m_Room == null) return false;
        if (!m_Subscribed) { m_Room.RoomReset += OnRoomReset; m_Subscribed = true; }
        if (m_OrigDistance < 0f) m_OrigDistance = m_Room.bookOpenDistance;
        return true;
    }

    /// <summary>V7: the Basilisk room's exit gate waits until the Glacius book has been read (the room asks this at the moment the basilisk turns to stone).</summary>
    bool HoldGateForBook()
    {
        var r = SnakeRoomController.Current;
        return isActiveAndEnabled && r != null && !r.BookLearned;
    }

    void OnEnable() { SnakeRoomController.GateHold = HoldGateForBook; }

    void OnDisable()
    {
        if (SnakeRoomController.GateHold == (System.Func<bool>)HoldGateForBook) SnakeRoomController.GateHold = null;
        if (m_Subscribed && m_Room != null) m_Room.RoomReset -= OnRoomReset;
        m_Subscribed = false;
        Restore();
    }

    void Update()
    {
        if (!Hook() || m_Room.book == null) return;
        CheckBook();
        if (m_Room.book.gameObject.activeSelf && !Unlocked)
        {
            Gate();
            if (Time.time - m_ShownAt > hintSeconds && Time.time >= m_NextHint && SalazarHold.Count == 0) Hint();
        }
        TestKeys();
    }

    /// <summary>V9.3: the book is also looked for after ALL Update calls and coroutines of the frame, just before drawing. If the room switched the book on later in the same frame than this
    /// script's Update, the book would be drawn once at its real place (for as long as that frame lasts) before the rise could lower it.</summary>
    void LateUpdate()
    {
        if (!Hook() || m_Room.book == null) return;
        CheckBook();
    }

    void CheckBook()
    {
        bool shown = m_Room.book.gameObject.activeSelf;
        if (!shown && !m_StandHidden) HideStand();                         // V9.3: the old stone stand is not there before the rise either
        if (shown != m_WasShown)
        {
            m_WasShown = shown;
            if (shown) { Relocate(true); ResetPadlock(); }                 // before the parts are switched on, so nothing is moved while visible
            if (parts != null) parts.SetActive(shown);
            if (shown) { OnBookShown(); ShowStand(); } else OnBookHidden();
        }
    }

    bool m_StandHidden;
    readonly System.Collections.Generic.List<Collider> m_HiddenCols = new System.Collections.Generic.List<Collider>();
    readonly System.Collections.Generic.List<Renderer> m_HiddenRenderers = new System.Collections.Generic.List<Renderer>();

    /// <summary>V9.3: before the Basilisk is stone only the empty room is seen: the old stone stand ("BookStand") is switched off (its renderers and colliders) until the rise brings it up with the book and the cage.</summary>
    void HideStand()
    {
        if (m_Room == null) return;
        m_StandHidden = true;
        foreach (var t in m_Room.GetComponentsInChildren<Transform>(true))
        {
            if (t.name != "BookStand") continue;
            foreach (var r in t.GetComponentsInChildren<Renderer>(true)) if (r.enabled) { r.enabled = false; m_HiddenRenderers.Add(r); }
            foreach (var c in t.GetComponentsInChildren<Collider>(true)) if (c.enabled) { c.enabled = false; m_HiddenCols.Add(c); }
        }
    }

    void ShowStand()
    {
        if (!m_StandHidden) return;
        m_StandHidden = false;
        foreach (var r in m_HiddenRenderers) if (r != null) r.enabled = true;
        foreach (var c in m_HiddenCols) if (c != null) c.enabled = true;
        m_HiddenRenderers.Clear();
        m_HiddenCols.Clear();
    }

    /// <summary>Puts the doors and the cap back in the closed pose (an Animator that is switched off keeps the last pose).</summary>
    void ApplyClosedPose()
    {
        if (doorL != null) doorL.localRotation = m_L;
        if (doorR != null) doorR.localRotation = m_R;
        if (cap != null) cap.localPosition = m_CapPos;
    }

    void Gate()
    {
        m_Room.bookOpenDistance = 0f;                                  // the room controller never opens the book
        if (m_Room.spellBook != null && m_Room.spellBook.enabled && !m_Room.spellBook.IsOpen)
            m_Room.spellBook.enabled = false;                          // the book's own touch / pointing opening is off too
    }

    /// <summary>V6: the book (and its lectern) travel up WITH the cage. This puts them at their real place (also if the rise was interrupted).</summary>
    SnakeRoomStage7 m_Stage7;
    bool m_HeldBook;
    /// <summary>
    /// V7 (root cause of "the book's stand sinks a little after the rise"): the room's own SnakeRoomStage7.UpdateBook slides the book's lectern up or down at 0.4 m/s towards
    /// "the player's eye height minus 20 cm" whenever the player is more than 2.2 m away. After the rise it started to slide the lectern to that height, i.e. a little down.
    /// The cage and the book are one finished piece now: while the cage stands and is locked, the room's height adjustment is paused (it comes back when the cage opens or resets).
    /// </summary>
    void HoldBookHeight(bool hold)
    {
        if (hold)
        {
            if (m_HeldBook) return;
            if (m_Stage7 == null) m_Stage7 = FindFirstObjectByType<SnakeRoomStage7>(FindObjectsInactive.Include);
            if (m_Stage7 == null) return;
            m_Stage7.fixBook = false;
            m_HeldBook = true;
            Debug.Log("[Salazar] Cage: the room's book-height adjustment is paused while the cage stands (so the book and its stand stay exactly where the rise put them).");
        }
        else if (m_HeldBook)
        {
            if (m_Stage7 != null) m_Stage7.fixBook = true;
            m_HeldBook = false;
        }
    }

    void FinishRiders()
    {
        for (int i = 0; i < m_Riders.Count; i++)
            if (m_Riders[i] != null) m_Riders[i].position = m_RiderFinal[i];
        m_Riders.Clear();
        m_RiderFinal.Clear();
    }

    void CollectRiders()
    {
        FinishRiders();
        if (m_Room == null) return;
        Transform bookT = m_Room.book;
        if (bookT != null) m_Riders.Add(bookT);
        if (m_Room.spellBook != null)
        {
            var sb = m_Room.spellBook.transform;
            if (bookT == null || (sb != bookT && !sb.IsChildOf(bookT))) m_Riders.Add(sb);
        }
        foreach (var t in m_Room.GetComponentsInChildren<Transform>(true))        // the old stone lectern of the book
            if (t.name == "BookStand" && !m_Riders.Contains(t) && (bookT == null || (!t.IsChildOf(bookT) && t != bookT))) m_Riders.Add(t);
        // a rider that is the child of another rider moves with it: keep only the top ones
        for (int i = m_Riders.Count - 1; i >= 0; i--)
            for (int j = 0; j < m_Riders.Count; j++)
                if (i != j && m_Riders[i] != null && m_Riders[j] != null && m_Riders[i].IsChildOf(m_Riders[j])) { m_Riders.RemoveAt(i); break; }
        foreach (var r in m_Riders) m_RiderFinal.Add(r.position);
    }

    void LowerRiders(float depth)
    {
        for (int i = 0; i < m_Riders.Count; i++)
            if (m_Riders[i] != null) m_Riders[i].position = m_RiderFinal[i] + Vector3.down * depth;
    }

    void Restore()
    {
        FinishRiders();
        ShowStand();
        HoldBookHeight(false);
        if (m_Room == null) return;
        if (m_OrigDistance >= 0f) m_Room.bookOpenDistance = m_OrigDistance;
        if (m_Room.spellBook != null) m_Room.spellBook.enabled = true;
    }

    void OnBookShown()
    {
        m_ShownAt = Time.time;
        m_NextHint = Time.time + hintSeconds;
        m_HintIndex = 0;
        if (Unlocked) return;
        ApplyClosedPose();
        StartCoroutine(RiseFromFloor());
        foreach (var l in locks) if (l != null) { l.Armed = true; l.SetAttention(0.5f); }
        if (crystal != null) crystal.SetHint(true);
        Gate();
        StartCoroutine(Intro());
    }

    void OnBookHidden()
    {
        if (!Unlocked) Restore();
    }

    IEnumerator Intro()
    {
        yield return new WaitForSeconds(2.5f);
        if (!m_WasShown || Unlocked) yield break;
        AddTask();
        SnakeRoomUtil.Say(msgLocked, 6f);
        yield return new WaitForSeconds(6.5f);
        if (!m_WasShown || Unlocked) yield break;
        SnakeRoomUtil.Say(msgCrystal, 8f);
    }

    void AddTask()
    {
        if (m_TaskAdded || GameHUD.Instance == null) return;
        m_TaskAdded = true;
        GameHUD.Instance.AddObjective(m_ObjId, SnakeRoomUtil.FixEnglishInHebrew(taskText), GameHUD.PriorityRoom, false);
    }

    void Hint()
    {
        m_NextHint = Time.time + hintSeconds;
        if (m_HintIndex == 0) { SnakeRoomUtil.Say(msgCrystal, 6f); m_HintIndex = 1; }
        else foreach (var l in locks) if (l != null && !l.Neutralised) l.SetAttention(1f);
    }

    /// <summary>The cage, the posts and the crystal rise slowly out of the floor (a stone sound, a little sparkle) instead of appearing suddenly.</summary>
    IEnumerator RiseFromFloor()
    {
        if (parts == null) yield break;
        var pt = parts.transform;
        if (crystal != null) { crystal.SetCarried(true); crystal.SetKinematic(true); crystal.SetGrabbable(false); }
        SalazarFx.Play(pt.position + Vector3.up * RevealDepth, SalazarFx.Clunk(), 0.9f);
        const float seconds = 2.8f;
        var riseSound = SalazarFx.PlayStoneRise(pt.position);               // V9.4: old stone rising; the built-in sound is exactly as long as the rise
        HoldBookHeight(true);
        CollectRiders();
        LowerRiders(RevealDepth);                          // the book and its lectern start under the floor, inside the cage, and rise together with it
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / seconds);
            LowerRiders(RevealDepth * (1f - k));
            Vector3 p = pt.position;
            pt.position = new Vector3(p.x, m_RevealY - RevealDepth * (1f - k), p.z);
            if (Wand.Instance != null && Random.value < 0.06f) Wand.Instance.Sparkle(new Color(0.8f, 0.75f, 0.6f), 4);       // a little stone dust
            Physics.SyncTransforms();
            yield return null;
        }
        Vector3 q = pt.position;
        pt.position = new Vector3(q.x, m_RevealY, q.z);
        FinishRiders();
        if (riseSound != null && riseSound.clip != null && riseSound.clip.length > seconds + 0.6f) StartCoroutine(FadeOutSound(riseSound, 0.5f));      // a longer clip of your own ends softly with the rise
        Debug.Log("[Salazar] Cage: the book rose together with the cage and stands at its real place.");
        if (crystal != null)
        {
            // V6: the final place comes from the stored local place, never from the transform's current (possibly stale) pose
            crystal.transform.localPosition = m_CrystalLocalPos;
            crystal.transform.localRotation = m_CrystalLocalRot;
            Physics.SyncTransforms();
            crystal.SetHome(crystal.transform.position, crystal.transform.rotation);
            crystal.SetCarried(false);
            crystal.SetKinematic(false);
            crystal.SetGrabbable(true);
            foreach (var r in crystal.GetComponentsInChildren<Renderer>(true)) if (r.name != "GlowQuad") r.enabled = true;
            Debug.Log("[Salazar] Cage: the crystal stands on its stand at " + crystal.transform.position.ToString("0.00") + " (stand at " + (stand != null ? stand.position.ToString("0.00") : "-") + ").");
        }
        SalazarFx.Play(pt.position, SalazarFx.Clack(), 0.7f);
    }

    IEnumerator FadeOutSound(AudioSource src, float seconds)
    {
        float v0 = src != null ? src.volume : 0f;
        for (float t = 0f; t < seconds && src != null; t += Time.deltaTime)
        {
            src.volume = v0 * (1f - t / seconds);
            yield return null;
        }
        if (src != null) src.Stop();
    }

    /// <summary>After the cage opened: the three posts with their burnt crystals, the crystal stand and the green crystal sink into the floor, so the way to the book is free.</summary>
    IEnumerator SinkAway()
    {
        yield return new WaitForSeconds(0.7f);
        var list = new System.Collections.Generic.List<Transform>();
        if (posts != null) foreach (var po in posts) if (po != null) list.Add(po);
        if (stand != null) list.Add(stand);
        if (crystal != null)
        {
            crystal.SetGrabbable(false);                  // a hand that still holds it lets go (the toolkit cancels the selection): no stuck grab
            crystal.SetCarried(true);
            crystal.SetKinematic(true);
            list.Add(crystal.transform);
        }
        var from = new Vector3[list.Count];
        for (int i = 0; i < list.Count; i++) from[i] = list[i].localPosition;
        SalazarFx.Play(parts.transform.position, SalazarFx.Clunk(), 0.8f);
        const float seconds = 2.2f;
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / seconds);
            for (int i = 0; i < list.Count; i++) if (list[i] != null) list[i].localPosition = from[i] + Vector3.down * (2.2f * k);
            yield return null;
        }
        foreach (var tr in list) if (tr != null) tr.gameObject.SetActive(false);        // colliders are gone with them
        Debug.Log("[Salazar] Cage: the posts, crystals and the stand sank into the floor; the way to the book is free.");
    }

    void OnLock()
    {
        int n = 0;
        foreach (var l in locks) if (l != null && l.Neutralised) n++;
        Count = n;
        Debug.Log("[Salazar] Cage: " + n + "/3 lock crystals neutralised.");
        if (n >= locks.Length) { StartCoroutine(OpenSoon()); return; }
        SnakeRoomUtil.Say(n == 1 ? msgProgress1 : msgProgress2, 5f);
    }

    IEnumerator OpenSoon()
    {
        yield return new WaitForSeconds(1.0f);
        Open();
    }

    public void Open()
    {
        if (Unlocked) return;
        Unlocked = true;
        HoldBookHeight(false);
        Restore();                                                     // the book can be opened now, exactly as before
        if (animator != null && animator.isActiveAndEnabled) animator.SetTrigger("Open");
        SalazarFx.Play(transform.position, SalazarFx.Open(), 1f);
        if (Wand.Instance != null) Wand.Instance.Sparkle(new Color(1f, 0.85f, 0.4f), 40);
        if (crystal != null) crystal.SetHint(false);
        StartCoroutine(DropPadlock());
        StartCoroutine(SinkAway());
        SnakeRoomUtil.Say(msgOpen, 6f);
        if (GameHUD.Instance != null && GameHUD.Instance.HasObjective(m_ObjId)) GameHUD.Instance.CompleteObjective(m_ObjId);
        Debug.Log("[Salazar] The cage is open; the book can be opened.");
    }

    void OnRoomReset(bool teleport)
    {
        // the basilisk room started over: the cage is locked and closed again
        StopAllCoroutines();
        FinishRiders();
        HoldBookHeight(false);
        // V14: what the player has already broken stays broken, also after being turned to stone. An opened cage stays open.
        m_TaskAdded = false;
        m_WasShown = false;
        if (locks.Length > 0 && Count >= locks.Length) Unlocked = true;      // turned to stone in the second between the last crystal and the opening
        if (Unlocked) { if (crystal != null) crystal.ResetCrystal(); if (parts != null) parts.SetActive(false); Restore(); return; }
        foreach (var l in locks) if (l != null && !l.Neutralised) l.ResetLock();
        if (crystal != null) crystal.ResetCrystal();
        if (animator != null && animator.isActiveAndEnabled) animator.SetTrigger("Close");
        ApplyClosedPose();
        if (GameHUD.Instance != null && GameHUD.Instance.HasObjective(m_ObjId)) GameHUD.Instance.CompleteObjective(m_ObjId);
        if (parts != null) parts.SetActive(false);
        ResetPadlock();
        Restore();
    }

    // ---------------------------------------------------------------- the metal lock

    IEnumerator DropPadlock()
    {
        if (padlock == null) yield break;
        yield return new WaitForSeconds(0.35f);                        // first the lock opens ...
        padlock.SetParent(parts != null ? parts.transform : transform, true);
        var rb = padlock.GetComponent<Rigidbody>();
        if (rb == null) rb = padlock.gameObject.AddComponent<Rigidbody>();
        if (padlock.GetComponent<Collider>() == null) padlock.gameObject.AddComponent<BoxCollider>().size = new Vector3(0.12f, 0.16f, 0.16f);
        rb.isKinematic = false;
        rb.useGravity = true;
        rb.mass = 0.4f;
        rb.linearVelocity = (parts != null ? parts.transform.TransformDirection(new Vector3(-0.6f, 0.5f, 0f)) : Vector3.up * 0.5f);
        rb.angularVelocity = new Vector3(2f, 1f, 3f);
        yield return new WaitForSeconds(0.45f);
        SalazarFx.Play(padlock.position, SalazarFx.Clack(), 0.8f);     // ... then it falls to the floor ...
        yield return new WaitForSeconds(3.0f);
        float t = 0f;                                                  // ... and after a short time it is gone
        Vector3 from = padlock.localScale;
        while (t < 0.4f)
        {
            t += Time.deltaTime;
            padlock.localScale = Vector3.Lerp(from, Vector3.zero, t / 0.4f);
            yield return null;
        }
        padlock.gameObject.SetActive(false);
    }

    void ResetPadlock()
    {
        if (padlock == null || m_PadParent == null) return;
        var rb = padlock.GetComponent<Rigidbody>();
        if (rb != null) { if (!rb.isKinematic) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; } rb.isKinematic = true; }
        padlock.SetParent(m_PadParent, false);
        padlock.localPosition = m_PadPos;
        padlock.localRotation = m_PadRot;
        padlock.localScale = m_PadScale;
        padlock.gameObject.SetActive(true);
    }

    // ---------------------------------------------------------------- the cage is built where the real book is

    void FindTorches()
    {
        m_TorchesFound = true;
        m_Torches.Clear();
        foreach (var t in m_Room.transform.root.GetComponentsInChildren<Transform>(true))
        {
            if (parts != null && t.IsChildOf(parts.transform)) continue;
            string n = t.name.ToLowerInvariant();
            if (n.Contains("torch") || n.Contains("sconce") || n.Contains("brazier") || n.Contains("flame") || n.Contains("fire"))
                m_Torches.Add(t);
        }
    }

    bool NearTorch(Vector3 p)
    {
        for (int i = 0; i < m_Torches.Count; i++)
        {
            if (m_Torches[i] == null) continue;
            Vector3 d = m_Torches[i].position - p;
            d.y = 0f;
            if (d.sqrMagnitude < torchClearance * torchClearance) return true;
        }
        return false;
    }

    bool Blocked(Vector3 p, float radius)
    {
        // a ball at knee-to-waist height must not touch any solid object (the cage's own parts are switched off at this moment)
        return Physics.CheckSphere(p + Vector3.up * 0.75f, radius, ~0, QueryTriggerInteraction.Ignore);
    }

    /// <summary>Puts the cage, the stand and the three lock posts around the real book, and the stand away from torches and walls.</summary>
    public void Relocate(bool sunk = false)
    {
        if (parts == null || m_Room == null) return;
        Transform bookT = m_Room.spellBook != null ? m_Room.spellBook.transform : m_Room.book;
        if (bookT == null) return;
        if (!m_TorchesFound) FindTorches();
        Transform roomT = m_Room.transform;
        Vector3 bp = bookT.position;

        // which way is "into the room": the room's own axis that points from the book to the room's middle
        Vector3 centre = roomT.position + Vector3.up * m_Room.roomCenterHeight;
        Vector3 local = roomT.InverseTransformDirection(centre - bp);
        local.y = 0f;
        Vector3 inLocal = Mathf.Abs(local.x) > Mathf.Abs(local.z) ? new Vector3(Mathf.Sign(local.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(local.z));
        Vector3 inward = roomT.TransformDirection(inLocal);
        inward.y = 0f;
        inward.Normalize();

        // the floor next to the book (a ray straight down from the book would hit its lectern)
        float floorY = roomT.position.y;
        Vector3 origin = bp + inward * 1.0f + Vector3.up * 0.6f;
        var hits = Physics.RaycastAll(origin, Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore);
        float best = float.MaxValue;
        foreach (var h in hits)
        {
            if (h.collider.transform.IsChildOf(bookT) || (m_Room.book != null && h.collider.transform.IsChildOf(m_Room.book))) continue;
            if (h.distance < best) { best = h.distance; floorY = h.point.y; }
        }

        var pt = parts.transform;
        m_RevealY = floorY;
        pt.position = new Vector3(bp.x, sunk ? floorY - RevealDepth : floorY, bp.z);          // V5: starts under the floor and rises (no sudden pop-in)
        if (stand != null) stand.gameObject.SetActive(true);
        if (posts != null) foreach (var po in posts) if (po != null) po.gameObject.SetActive(true);
        if (crystal != null) crystal.gameObject.SetActive(true);
        pt.rotation = Quaternion.FromToRotation(Vector3.left, inward);          // the cage's front (local -x) looks into the room

        // the lock posts: an arc in front of the cage, with gaps between them to walk through
        float[] pa = { 142f, 180f, 218f };
        if (posts != null)
            for (int i = 0; i < posts.Length && i < pa.Length; i++)
            {
                if (posts[i] == null) continue;
                float r = lockRadius;
                Vector3 pos = LocalRing(r, pa[i]);
                if (Blocked(pt.TransformPoint(pos), 0.25f)) { r = lockRadius * 0.85f; pos = LocalRing(r, pa[i]); }
                posts[i].localPosition = pos;
                posts[i].localRotation = Quaternion.identity;
            }

        // the crystal stand: far enough for a comfortable throw, not next to a torch, not inside anything
        Vector3 chosen = LocalRing(standRadii[0], 180f);
        bool found = false;
        foreach (float r in standRadii)
        {
            foreach (float a in standAngles)
            {
                Vector3 cand = LocalRing(r, a);
                Vector3 w = pt.TransformPoint(cand);
                if (NearTorch(w) || Blocked(w, 0.4f)) continue;
                chosen = cand; found = true; break;
            }
            if (found) break;
        }
        if (!found) Debug.LogWarning("[Salazar] Cage: no free place for the crystal stand was found; the default place is used.");
        if (stand != null) { stand.localPosition = chosen; stand.localRotation = Quaternion.identity; }
        if (crystal != null)
        {
            Transform ct = crystal.transform;
            ct.localPosition = chosen + new Vector3(0f, 1.0f, 0f);
            ct.localRotation = Quaternion.Euler(0f, 0f, 90f);
            m_CrystalLocalPos = ct.localPosition;
            m_CrystalLocalRot = ct.localRotation;
            crystal.SetHome(ct.position, ct.rotation);
        }
        if (testSpot != null) testSpot.localPosition = chosen + new Vector3(-1.4f, 0f, 0f);
        Debug.Log("[Salazar] Cage built around the real book at " + bp.ToString("0.00") + ", floor y " + floorY.ToString("0.00") + ", stand " + (found ? "free place" : "default place") + " at local " + chosen.ToString("0.00") + ".");
    }

    static Vector3 LocalRing(float r, float deg) { float a = deg * Mathf.Deg2Rad; return new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r); }

    // ---------------------------------------------------------------- test tools (editor only)

    public void ForceStage()
    {
        if (!Hook()) { Debug.Log("[Salazar] TEST: the Basilisk room is not running."); return; }
        if (m_Room.book != null && !m_Room.book.gameObject.activeSelf) m_Room.book.gameObject.SetActive(true);
        Vector3 at = m_Room.spellBook != null ? m_Room.spellBook.transform.position : (m_Room.book != null ? m_Room.book.position : transform.position);
        Vector3 spot = testSpot != null && parts != null && parts.activeInHierarchy ? testSpot.position : at + new Vector3(-2.2f, -1.2f, 0f);
        SalazarPuzzle.PlaceFacing(spot, at);
        Debug.Log("[Salazar] TEST: cage stage - the book is shown, the player stands at " + spot.ToString("0.00") + ".");
    }

    public void ThrowAt(int index)
    {
        if (crystal == null || index < 0 || index >= locks.Length) return;
        if (crystal.IsHeld) return;
        if (!crystal.Charged) Debug.Log("[Salazar] TEST: the crystal is NOT charged - the lock will not react (press F5 to charge it, like the trigger does).");
        crystal.DebugThrowAt(locks[index].AimPosition);
    }

    public void NeutraliseAllDebug()
    {
        if (crystal != null && !crystal.Charged) crystal.Charge();
        for (int i = 0; i < locks.Length; i++) StartCoroutine(DelayedThrow(i, 4.6f * i));
    }

    IEnumerator DelayedThrow(int i, float delay)
    {
        yield return new WaitForSeconds(delay);
        ThrowAt(i);
    }

#if UNITY_EDITOR
    IEnumerator AutoRun(string cmd)
    {
        yield return new WaitForSeconds(2.5f);
        ForceStage();
        if (cmd == "stage") yield break;
        yield return new WaitForSeconds(2f);
        if (cmd == "throw1") { ThrowAt(0); yield break; }
        if (cmd == "open") { Open(); yield break; }
        NeutraliseAllDebug();        // "all": the real throw physics hits the three locks one after another, the cage opens
    }
#endif

    void TestKeys()
    {
#if UNITY_EDITOR
        var kb = Keyboard.current;
        if (kb == null) return;
        if (kb.f5Key.wasPressedThisFrame && crystal != null) { crystal.Charge(); Debug.Log("[Salazar] TEST: crystal charged (F5 = the trigger press)."); }
        if (kb.f6Key.wasPressedThisFrame) ForceStage();
        if (kb.f7Key.wasPressedThisFrame)
        {
            int next = 0;
            for (int i = 0; i < locks.Length; i++) if (locks[i] != null && !locks[i].Neutralised) { next = i; break; }
            ThrowAt(next);
        }
        if (kb.f8Key.wasPressedThisFrame) Open();
#endif
    }
}
