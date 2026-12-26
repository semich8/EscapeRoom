using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The cage around the Glacius book. While the cage is closed the book cannot be opened (without changing the partner's files:
/// the room controller's "bookOpenDistance" is set to 0 and the SpellBook component is switched off while the cage is locked, and both are
/// restored when the cage opens). Three lock crystals must be neutralised by throwing the charged crystal at them (1/3, 2/3, 3/3). Then
/// the cage's Animator plays its "Open" clip. The cage never closes by itself; only a room reset (the player died / restarted) closes it.
/// The cage and its parts are shown only while the book is shown (after the basilisk has turned to stone).
/// </summary>
public class SalazarCage : MonoBehaviour
{
    public GameObject parts;                 // everything that belongs to the cage (shown with the book)
    public Animator animator;                // parameters "Open" / "Close"
    public Transform doorL, doorR, cap;      // the animated parts (their closed pose is remembered)
    public SalazarLock[] locks;
    public SalazarCrystal crystal;
    public Transform testSpot;               // where the editor test puts the player (floor level)

    [Header("Texts (Hebrew, short)")]
    public string msgLocked = "הספר סגור בתוך כלוב קסום. שלושה גבישי נעילה שומרים עליו.";
    public string msgCrystal = "אחזו בגביש שעל הבסיס, לחצו על ההדק כדי לטעון אותו, וזרקו אותו אל גביש נעילה.";
    public string msgProgress1 = "גביש נעילה אחד נוטרל. נותרו עוד שניים.";
    public string msgProgress2 = "שני גבישים נוטרלו. נותר עוד אחד.";
    public string msgOpen = "הכלוב נפתח! אפשר לגשת אל הספר.";
    public string taskText = "נטרלו את שלושת גבישי הנעילה של הכלוב";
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

    void Awake()
    {
        Instance = this;
        if (doorL != null) m_L = doorL.localRotation;
        if (doorR != null) m_R = doorR.localRotation;
        if (cap != null) m_CapPos = cap.localPosition;
        if (parts != null) parts.SetActive(false);
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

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

    void OnEnable() { }

    void OnDisable()
    {
        if (m_Subscribed && m_Room != null) m_Room.RoomReset -= OnRoomReset;
        m_Subscribed = false;
        Restore();
    }

    void Update()
    {
        if (!Hook() || m_Room.book == null) return;
        bool shown = m_Room.book.gameObject.activeSelf;
        if (shown != m_WasShown)
        {
            m_WasShown = shown;
            if (parts != null) parts.SetActive(shown);
            if (shown) OnBookShown(); else OnBookHidden();
        }
        if (shown && !Unlocked)
        {
            Gate();
            if (Time.time - m_ShownAt > hintSeconds && Time.time >= m_NextHint && SalazarHold.Count == 0) Hint();
        }
        TestKeys();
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

    void Restore()
    {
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
        SnakeRoomUtil.Say(msgLocked, 6f);
        yield return new WaitForSeconds(6.5f);
        if (!m_WasShown || Unlocked) yield break;
        SnakeRoomUtil.Say(msgCrystal, 7f);
        AddTask();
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
        Restore();                                                     // the book can be opened now, exactly as before
        if (animator != null && animator.isActiveAndEnabled) animator.SetTrigger("Open");
        SalazarFx.Play(transform.position, SalazarFx.Open(), 1f);
        if (Wand.Instance != null) Wand.Instance.Sparkle(new Color(1f, 0.85f, 0.4f), 40);
        if (crystal != null) crystal.SetHint(false);
        SnakeRoomUtil.Say(msgOpen, 6f);
        if (GameHUD.Instance != null && GameHUD.Instance.HasObjective(m_ObjId)) GameHUD.Instance.CompleteObjective(m_ObjId);
        Debug.Log("[Salazar] The cage is open; the book can be opened.");
    }

    void OnRoomReset(bool teleport)
    {
        // the basilisk room started over: the cage is locked and closed again
        StopAllCoroutines();
        Unlocked = false;
        Count = 0;
        m_TaskAdded = false;
        m_WasShown = false;
        foreach (var l in locks) if (l != null) l.ResetLock();
        if (crystal != null) crystal.ResetCrystal();
        if (animator != null && animator.isActiveAndEnabled) animator.SetTrigger("Close");
        ApplyClosedPose();
        if (GameHUD.Instance != null && GameHUD.Instance.HasObjective(m_ObjId)) GameHUD.Instance.CompleteObjective(m_ObjId);
        if (parts != null) parts.SetActive(false);
        Restore();
    }

    // ---------------------------------------------------------------- test tools (editor only)

    public void ForceStage()
    {
        if (!Hook()) { Debug.Log("[Salazar] TEST: the Basilisk room is not running."); return; }
        if (m_Room.book != null && !m_Room.book.gameObject.activeSelf) m_Room.book.gameObject.SetActive(true);
        Vector3 at = m_Room.book != null ? m_Room.book.position : transform.position;
        Vector3 spot = testSpot != null ? testSpot.position : at + new Vector3(-2.2f, -1.2f, 0f);
        SalazarPuzzle.PlaceFacing(spot, at);
        Debug.Log("[Salazar] TEST: cage stage - the book is shown, the player stands at " + spot.ToString("0.00") + ".");
    }

    public void ThrowAt(int index)
    {
        if (crystal == null || index < 0 || index >= locks.Length) return;
        if (crystal.IsHeld) return;
        if (!crystal.Charged) crystal.Charge();
        crystal.DebugThrowAt(locks[index].AimPosition);
    }

    public void NeutraliseAllDebug()
    {
        if (crystal != null && !crystal.Charged) crystal.Charge();
        for (int i = 0; i < locks.Length; i++) StartCoroutine(DelayedThrow(i, 2.6f * i));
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
