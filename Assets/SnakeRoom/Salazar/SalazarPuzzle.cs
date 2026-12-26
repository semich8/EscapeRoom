using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Salazar's treasure room - the last puzzle of the Basilisk room (the room beyond the corridor's end door). SnakeRoomIceCrossing opens it
/// (the player has crossed the ice); when the puzzle is solved this script calls GameFlow.CompleteCurrentRoom() (so the game flow for the next
/// room works exactly as before).
///
/// The chain (every step opens only the next one):
///   1 Ice ...... the ancient key lies in an open treasure chest (Animator, clip "Open") but is locked in magic ice. INCENDIO (a spell the player
///                already knows) melts the ice (SalazarIce is a SpellTarget, like the fire bowl).
///   2 Key ...... take the key with the GRIP
///   3 Socket ... put it in the altar's socket (XRSocketInteractor; only the key's interaction layer fits)
///   4 Wheel .... the snake wheel (HingeJoint) is released; turn it with the GRIP about 120 degrees: gears turn, emeralds light up, the exit door opens
///   5 Done ..... the room is complete (when the player walks through the door, or after a few seconds)
/// HUD: each step shows its task in the HUD list (the room's own list), story lines use the room's bottom message line, and a soft hint
/// comes after 30 s without progress (and again later). Nothing is announced in big letters.
///
/// Editor only (play mode in the Unity editor, no headset): Y = jump to the room, N = do the next step by itself, U = melt the ice,
/// O = drop the key on the socket, P = turn the wheel, T = print the state. Also in the menu Tools > Basilisk > Final Polish > Test.
/// None of this is compiled into a headset build, and a keyboard test does not prove that the VR hands work.
/// </summary>
public class SalazarPuzzle : MonoBehaviour
{
    public enum Step { Dormant = 0, Ice = 1, Key = 2, Socket = 3, Wheel = 4, Done = 5 }

    public static SalazarPuzzle Instance { get; private set; }
    /// <summary>True when this puzzle is part of the scene (then IceCrossing leaves the finishing of the room to it).</summary>
    public static bool Present { get { return Instance != null; } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Instance = null; }

    /// <summary>A world point in the corridor's own coordinates (the puzzle is a child of the corridor; the whole room stands 100 m below the world's zero).</summary>
    public static Vector3 ToCorridor(Vector3 world)
    {
        var frame = Instance != null ? Instance.transform.parent : null;
        return frame != null ? frame.InverseTransformPoint(world) : world;
    }

    [Header("Parts")]
    public SalazarIce ice;
    public SalazarChest chest;
    public SalazarKey key;
    public XRSocketInteractor socket;
    public SalazarWheel wheel;
    public SalazarGlow socketGlow;
    [Tooltip("Where the editor test puts the player (just inside the treasure room).")]
    public Transform testSpot;
    [Tooltip("The exit door of the treasure room (opens with the wheel).")]
    public SalazarExitDoor exitDoor;
    [Tooltip("The corridor's end door and its dark backdrop are switched off when the scene starts, so the corridor opens into the treasure room.")]
    public bool openCorridorEnd = true;

    [Header("When it starts / ends")]
    [Tooltip("The puzzle starts when the ice was crossed AND the player's head is inside the treasure room: past this x (corridor coordinates, metres).")]
    public float farSideX = 28.9f;
    [Tooltip("The room is completed when the player walks into the alcove behind the opened door (x past this), or after this many seconds at the latest.")]
    public float alcoveX = 35.9f;
    public float finishMaxSeconds = 14f;
    [Tooltip("Seconds without progress before the hint line is shown (the same time the room's own hints use).")]
    public float hintSeconds = 30f;
    [Tooltip("OFF (default): a new task just appears in the task list and the bottom line tells the story. ON: new tasks are also announced big in the middle.")]
    public bool announceTasks = false;

    [Header("Story lines (Hebrew)")]
    public string msgEnter = "";
    public string msgStart = "";
    public string msgMelted = "";
    public string msgKeyIn = "";
    public string msgKeyOut = "";
    public string msgDone = "";

    [Header("Tasks (the HUD list)")]
    public string taskIce = "פתחו את השער";
    public string taskKey = "פתחו את השער";
    public string taskSocket = "פתחו את השער";
    public string taskWheel = "פתחו את השער";

    [Header("Hints (after 30 s without progress)")]
    public string hintIce = "משהו קפוא בתוך התיבה. אולי אש תעזור.";
    public string hintKey = "אחזו במפתח בלחצן האחיזה.";
    public string hintSocket = "יש שקע במזבח שליד הדלת.";
    public string hintWheel = "אחזו בידית של הגלגל וסובבו.";

    public Step CurrentStep { get { return m_Step; } }
    public bool Solved { get { return m_Step == Step.Done; } }

    Step m_Step = Step.Dormant;
    float m_StepAt, m_AnnounceUntil, m_MsgGapUntil, m_PendingAt, m_KeyFreeAt = -1f, m_DoneAt = -1f;
    bool m_Hint1, m_Hint2, m_Forced, m_Finished, m_Melted, m_WheelDone, m_KeyInSocket, m_RoomHooked;
    string m_ObjId, m_PendingText;
    int m_ObjGen;
    SnakeRoomController m_Room;
    struct Msg { public string text; public bool hint; public Step step; }
    readonly Queue<Msg> m_Messages = new Queue<Msg>();
    string m_HintOnHud; float m_HintOnHudUntil;

    void Awake()
    {
        Instance = this;
        if (msgEnter != null && msgEnter.Contains("מאחורי הדלת")) msgEnter = "החפצים כאן מפעילים מנגנון נעילה עתיק.";      // V9.2: the scene may still hold the old, longer text
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (m_Room != null && m_RoomHooked) m_Room.RoomReset -= OnRoomReset;
    }

    void Start()
    {
        bool ok = ice != null && chest != null && key != null && socket != null && wheel != null;
        if (!ok)
        {
            Debug.LogError("[Salazar] The puzzle is missing a part (ice / chest / key / socket / wheel). Run Tools > Basilisk > Final Polish > Install All again.");
            if (Instance == this) Instance = null;        // so the room is still completed by the ice crossing, as before
            enabled = false;
            return;
        }
        ice.MeltedEvent += () => m_Melted = true;
        wheel.Completed += () => m_WheelDone = true;
        socket.selectEntered.AddListener(a => OnSocketEntered(a.interactableObject as Component));
        socket.selectExited.AddListener(a => OnSocketExited(a.interactableObject as Component));
        SetDormant();
        if (openCorridorEnd) OpenCorridorEnd();
        Debug.Log("[Salazar] The treasure room is ready. It starts when the player has crossed the ice and entered the room."
#if UNITY_EDITOR
                  + " Editor test keys: Y jump to the room, N next step, U melt, O key to the socket, P turn the wheel, T state."
#endif
        );
#if UNITY_EDITOR
        string cmd = UnityEditor.EditorPrefs.GetString("Salazar_AutoCmd", "");
        if (!string.IsNullOrEmpty(cmd))
        {
            UnityEditor.EditorPrefs.SetString("Salazar_AutoCmd", "");
            StartCoroutine(AutoRun(cmd));
        }
#endif
    }

    // ---------------------------------------------------------------- the player's state

    bool PlayerInRoom()
    {
        var cam = Camera.main;
        if (cam == null) return false;
        Vector3 p = ToCorridor(cam.transform.position);
        return p.x >= farSideX && p.z > -0.2f && p.z < 8.2f;
    }

    bool Busy()
    {
        var room = SnakeRoomController.Current;
        return room != null && (room.IsDead || room.BeamDanger > 0.15f);
    }

    void HookRoom()
    {
        if (m_RoomHooked) return;
        m_Room = SnakeRoomController.Current;
        if (m_Room == null) return;
        m_Room.RoomReset += OnRoomReset;
        m_RoomHooked = true;
    }

    /// <summary>The corridor's closed end door ("Room5Door") and its dark backdrop stood in front of nothing; they are switched off so the corridor leads into the treasure room.</summary>
    void OpenCorridorEnd()
    {
        var frame = transform.parent;
        if (frame == null) return;
        foreach (var n in new[] { "Room5Door", "DoorBackdrop" })
        {
            var t = FindDeep(frame, n);
            if (t != null && t.gameObject.activeSelf)
            {
                t.gameObject.SetActive(false);
                Debug.Log("[Salazar] The corridor's end \"" + n + "\" was switched off (the corridor now opens into the treasure room).");
            }
        }
    }

    static Transform FindDeep(Transform t, string name)
    {
        if (t.name == name) return t;
        for (int i = 0; i < t.childCount; i++)
        {
            var f = FindDeep(t.GetChild(i), name);
            if (f != null) return f;
        }
        return null;
    }

    // ---------------------------------------------------------------- the steps

    void SetDormant()
    {
        m_Step = Step.Dormant;
        ice.Armed = false;
        ice.ResetIce();
        if (socketGlow != null) socketGlow.Set(0f);
    }

    void Enter(Step s)
    {
        m_Step = s;
        m_StepAt = Time.time;
        m_Hint1 = m_Hint2 = false;
        CancelHint("the step changed");          // V7: a hint (queued or already on the HUD) of the old step is removed
        m_Messages.Clear();                       // V5: a hint that was waiting for the old step must never appear in the next one
        if (s == Step.Ice || s == Step.Done) CompleteObjective();       // V13: one task for the whole room ("open the gate"), ticked once, at the end
        Debug.Log("[Salazar] step: " + s);
        switch (s)
        {
            case Step.Ice:
                ClearEarlierTasks();
                chest.Open();
                ice.Armed = true;
                Say(msgEnter);
                Say(msgStart);
                NewObjective(taskIce);
                break;
            case Step.Key:
                key.Free();
                Say(msgMelted);
                NewObjective(taskKey);
                break;
            case Step.Socket:
                if (socketGlow != null) socketGlow.Set(1f);
                NewObjective(taskSocket);
                break;
            case Step.Wheel:
                if (socketGlow != null) socketGlow.Set(0.3f);
                wheel.Unlock();
                Say(msgKeyIn);
                NewObjective(taskWheel);
                break;
            case Step.Done:
                if (socketGlow != null) socketGlow.Set(0f);
                SalazarFx.Play(wheel.transform.position, SalazarFx.Done(), 1f);
                if (exitDoor != null) exitDoor.Open();
                Say(msgDone);
                m_DoneAt = Time.time;
                break;
        }
    }

    void Update()
    {
        HookRoom();
        TestKeys();

        if (m_Step == Step.Dormant)
        {
            if (m_Forced || (SnakeRoomIceCrossing.Completed && PlayerInRoom()))
                Enter(Step.Ice);
        }
        else
        {
            switch (m_Step)
            {
                case Step.Ice:
                    if (m_Melted) { m_KeyFreeAt = Time.time + 0.2f; Enter(Step.Key); }
                    break;
                case Step.Key:
                    if (key.IsFree && (key.IsHeld || key.DistanceFromHome > 0.4f)) Enter(Step.Socket);
                    break;
                case Step.Socket:
                    if (m_KeyInSocket) Enter(Step.Wheel);
                    break;
                case Step.Wheel:
                    if (!m_KeyInSocket)
                    {
                        wheel.Lock();
                        Say(msgKeyOut);
                        Enter(Step.Socket);
                    }
                    else if (m_WheelDone) Enter(Step.Done);
                    break;
                case Step.Done:
                    if (!m_Finished)
                    {
                        var cam = Camera.main;
                        bool inAlcove = cam != null && ToCorridor(cam.transform.position).x >= alcoveX;
                        if ((inAlcove && Time.time - m_DoneAt > 1.5f) || Time.time - m_DoneAt > finishMaxSeconds)
                        {
                            m_Finished = true;
                            Debug.Log("[Salazar] The puzzle is solved: completing the room.");
                            GameFlow.CompleteCurrentRoom();
                        }
                    }
                    break;
            }
            Hints();
        }
        TickObjective();
        Flush();
    }

    void Hints()
    {
        if (m_Step == Step.Dormant || m_Step == Step.Done || !PlayerInRoom()) return;
        if (m_Step == Step.Ice && (m_Melted || (ice != null && (ice.IsMelting || ice.Melted)))) { CancelHint("the ice is melting"); return; }    // V7: no Incendio hint once the fire has hit
        float waited = Time.time - m_StepAt;
        string text = null;
        switch (m_Step)
        {
            case Step.Ice: text = hintIce; break;
            case Step.Key: text = hintKey; break;
            case Step.Socket: text = hintSocket; break;
            case Step.Wheel: text = hintWheel; break;
        }
        if (text == null) return;
        if (!m_Hint1 && waited >= hintSeconds) { m_Hint1 = true; SayHint(text); }
        else if (m_Hint1 && !m_Hint2 && waited >= hintSeconds * 2.5f) { m_Hint2 = true; SayHint(text); }
    }

    // ---------------------------------------------------------------- the socket

    void OnSocketEntered(Component who)
    {
        if (who == null) return;
        var k = who.GetComponentInParent<SalazarKey>();
        if (k == null) return;
        k.InSocket = true;
        m_KeyInSocket = true;
        SalazarFx.Play(socket.transform.position, SalazarFx.Key(), 1f);
        SalazarFx.Haptic(socket.transform.position, 0.5f, 0.2f);
        Debug.Log("[Salazar] The key is in the socket.");
    }

    void OnSocketExited(Component who)
    {
        if (who == null) return;
        var k = who.GetComponentInParent<SalazarKey>();
        if (k == null) return;
        k.InSocket = false;
        m_KeyInSocket = false;
        Debug.Log("[Salazar] The key left the socket.");
    }

    // ---------------------------------------------------------------- reset (the player was petrified, the room starts over)

    void OnRoomReset(bool teleported)
    {
        if (m_Step == Step.Dormant && !m_Forced) return;
        if (m_Finished) return;
        Debug.Log("[Salazar] The room was reset: the puzzle starts over.");
        ResetAll();
    }

    void ResetAll()
    {
        CompleteObjective();
        m_PendingText = null;
        m_Messages.Clear();
        m_Melted = m_WheelDone = m_KeyInSocket = false;
        m_KeyFreeAt = m_DoneAt = -1f;
        StartCoroutine(PulseSocket());
        key.ResetKey();
        chest.ResetClosed();
        wheel.ResetWheel();
        if (exitDoor != null) exitDoor.CloseNow();
        SetDormant();
    }

    IEnumerator PulseSocket()
    {
        socket.socketActive = false;
        yield return null;
        yield return null;
        socket.socketActive = true;
    }

    // ---------------------------------------------------------------- HUD: tasks and story lines (same style as the room's own)

    void Say(string text)
    {
        if (!string.IsNullOrEmpty(text)) m_Messages.Enqueue(new Msg { text = text, hint = false, step = m_Step });
    }

    void SayHint(string text)
    {
        if (!string.IsNullOrEmpty(text)) m_Messages.Enqueue(new Msg { text = text, hint = true, step = m_Step });
    }

    /// <summary>
    /// V7 (root cause of the late Incendio hint): the ice needs 2.4 s to melt and the puzzle stayed in the "Ice" step for that whole time, so the 30-second hint could
    /// start right in the middle of the melting; and a hint that was already handed to the HUD stayed there after the step had changed. Now a hint is checked
    /// again at the very moment it would be shown, it is removed from our queue when the situation changes, and one that is already on the HUD is closed.
    /// </summary>
    void CancelHint(string why)
    {
        int removed = 0;
        if (m_Messages.Count > 0)
        {
            var keep = new Queue<Msg>();
            foreach (var m in m_Messages) { if (m.hint) removed++; else keep.Enqueue(m); }
            m_Messages.Clear();
            foreach (var m in keep) m_Messages.Enqueue(m);
        }
        var hud = GameHUD.Instance;
        if (hud != null && m_HintOnHud != null && Time.time < m_HintOnHudUntil)
        {
            hud.DismissMessage(m_HintOnHud);
            removed++;
        }
        m_HintOnHud = null;
        if (removed > 0) Debug.Log("[Salazar] A hint was cancelled (" + why + ").");
    }

    bool StillValid(Msg m)
    {
        if (!m.hint) return true;
        if (m.step != m_Step) return false;                                              // the step has changed
        if (m.step == Step.Ice && (m_Melted || (ice != null && (ice.IsMelting || ice.Melted)))) return false;
        return PlayerInRoom();
    }

    void Flush()
    {
        if (m_Messages.Count == 0) return;
        var hud = GameHUD.Instance;
        if (hud == null || hud.IsShowingMessage || Time.time < m_AnnounceUntil || Time.time < m_MsgGapUntil || Busy()) return;
        var next = m_Messages.Dequeue();
        if (!StillValid(next)) { Debug.Log("[Salazar] A queued hint was dropped just before it would be shown (it no longer applies)."); return; }     // the second check, at the last moment
        SnakeRoomUtil.Say(next.text, 6f);
        if (next.hint) { m_HintOnHud = SnakeRoomUtil.FixEnglishInHebrew(next.text); m_HintOnHudUntil = Time.time + 7f; }
        m_MsgGapUntil = Time.time + 0.8f;
    }

    void NewObjective(string text)
    {
        if (m_PendingText == text || (!string.IsNullOrEmpty(m_ObjId) && GameHUD.Instance != null && GameHUD.Instance.HasObjective(m_ObjId))) return;     // V13: it is already there
        m_PendingText = text;
        m_PendingAt = Time.time + 1.5f;
    }

    void CompleteObjective()
    {
        var hud = GameHUD.Instance;
        if (hud != null && !string.IsNullOrEmpty(m_ObjId) && hud.HasObjective(m_ObjId))
            hud.CompleteObjective(m_ObjId);
        m_ObjId = null;
    }

    void TickObjective()
    {
        if (m_PendingText == null || Time.time < m_PendingAt) return;
        var hud = GameHUD.Instance;
        if (hud == null || hud.IsShowingMessage || m_Messages.Count > 0 || Time.time < m_AnnounceUntil || Busy()) return;
        m_ObjId = "salazar_" + (m_ObjGen++);
        hud.AddObjective(m_ObjId, SnakeRoomUtil.FixEnglishInHebrew(m_PendingText), GameHUD.PriorityRoom, announceTasks);
        m_PendingText = null;
        if (announceTasks) m_AnnounceUntil = Time.time + 4.2f;
    }

    // ---------------------------------------------------------------- test tools (not in a headset build)

    /// <summary>
    /// Puts the player on the floor at "from", facing "lookAt", with the room's own SnakeRoomLobby.PlaceAt (which switches the rig's
    /// CharacterController off while it moves; moving the rig with the controller on is silently undone).
    /// </summary>
    public static void PlaceFacing(Vector3 from, Vector3 lookAt)
    {
        Vector3 dir = lookAt - from;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) dir = Vector3.right;
        var go = new GameObject("SalazarTestSpot");
        go.transform.SetPositionAndRotation(from, Quaternion.LookRotation(dir.normalized, Vector3.up));
        SnakeRoomLobby.PlaceAt(go.transform);
        Destroy(go);
    }

    /// <summary>Jump to the treasure room as a real player would arrive: the water is frozen (without its task or messages), the puzzle starts.</summary>
    public void ForceStart()
    {
        m_Forced = true;
        SimulateEarlierRoom();
        Vector3 at = chest.transform.position;
        float floorY = testSpot != null ? testSpot.position.y : at.y - 0.55f;
        Vector3 from = new Vector3(at.x - 1.8f, floorY, at.z - 1.6f);
        PlaceFacing(from, at);
        Debug.Log("[Salazar] TEST: the puzzle was started by hand; the player was placed at " + from.ToString("0.00") + " facing the chest.");
        Invoke(nameof(Diagnose), 0.8f);
    }

    /// <summary>Test only: the water is already frozen; its own task and messages are switched off first.</summary>
    void SimulateEarlierRoom()
    {
        foreach (var f in SnakeRoomFreezable.All)
        {
            if (f == null || f.IsFrozen) continue;
            f.taskText = "";
            f.blockedMessage = "";
            f.hintMessage = "";
            if (f.water != null) f.Freeze(f.water.bounds.center);
        }
        ClearEarlierTasks();
    }

    /// <summary>
    /// V4: when the treasure room starts (also after a test jump) no task of the earlier rooms may stay in the HUD: the water-freezing task, the
    /// original room's steps (ids "sr6e_...") and the cage / abyss tasks are completed (green, struck through, then they leave the list).
    /// </summary>
    void ClearEarlierTasks()
    {
        var h = GameHUD.Instance;
        if (h == null) return;
        int n = 0;
        foreach (var id in new[] { "salazar_cage", "salazar_abyss" })
            if (h.HasObjective(id)) { h.CompleteObjective(id); n++; }
        for (int i = 0; i < 20; i++)
            for (int g = 0; g < 8; g++)
            {
                string id = "sr6e_" + i + "_" + g;
                if (h.HasObjective(id)) { h.CompleteObjective(id); n++; }
            }
        if (n > 0) Debug.Log("[Salazar] " + n + " task(s) of the earlier rooms were completed in the HUD.");
    }

    /// <summary>Writes to the Console where the player is and where every part of the puzzle is, and whether the camera really sees it.</summary>
    public void Diagnose()
    {
        var cam = Camera.main;
        if (cam == null) { Debug.Log("[Salazar] DIAG: no main camera."); return; }
        Debug.Log("[Salazar] DIAG: player head at " + cam.transform.position.ToString("0.00") + ", looking along " + cam.transform.forward.ToString("0.00"));
        DiagOne("ice", ice != null ? ice.transform : null);
        DiagOne("chest", chest != null ? chest.transform : null);
        DiagOne("key", key != null ? key.transform : null);
        DiagOne("socket", socket != null ? socket.transform : null);
        DiagOne("wheel", wheel != null ? wheel.transform : null);
    }

    void DiagOne(string label, Transform t)
    {
        if (t == null) { Debug.Log("[Salazar] DIAG: " + label + " is missing."); return; }
        var cam = Camera.main;
        Vector3 vp = cam.WorldToViewportPoint(t.position);
        bool onFloor = Physics.Raycast(t.position + Vector3.up * 0.5f, Vector3.down, 3f);
        Debug.Log("[Salazar] DIAG: " + label + " at " + t.position.ToString("0.00") + ", distance " + Vector3.Distance(cam.transform.position, t.position).ToString("0.0")
                  + " m, active=" + t.gameObject.activeInHierarchy + ", inView=" + (vp.z > 0f && vp.x > 0f && vp.x < 1f && vp.y > 0f && vp.y < 1f)
                  + ", something below=" + onFloor);
    }

    /// <summary>Test only: do the next step with the real game logic (the spell target, the socket, the wheel's own torque).</summary>
    public void DoNextStep()
    {
        switch (m_Step)
        {
            case Step.Dormant: ForceStart(); break;
            case Step.Ice: ice.DebugMelt(); break;
            case Step.Key:
                if (!key.IsFree) Debug.Log("[Salazar] TEST: the key is not free yet (the ice is still melting).");
                else Debug.Log("[Salazar] TEST: the key waits in the chest. Take it by hand; the desktop key O puts it into the lock.");      // V15: "next step" never moves the key by itself
                break;
            case Step.Socket: Debug.Log("[Salazar] TEST: bring the key to the lock by hand (desktop: O)."); break;
            case Step.Wheel: wheel.DebugTurn(); break;
            default: Debug.Log("[Salazar] TEST: nothing more to do."); break;
        }
    }

#if UNITY_EDITOR
    /// <summary>Menu tests: "jump", "ice", "key", "socket", "wheel", "all".</summary>
    IEnumerator AutoRun(string upTo)
    {
        yield return new WaitForSeconds(2.5f);
        ForceStart();
        if (upTo == "jump") yield break;
        yield return new WaitForSeconds(2f);
        if (upTo == "ice") yield break;
        ice.DebugMelt();
        yield return new WaitForSeconds(ice.meltSeconds + 1.5f);
        if (upTo == "melt") yield break;
        key.DebugDropAt(socket.transform.position + Vector3.up * 0.1f);
        yield return new WaitForSeconds(2.5f);
        if (upTo == "socket") yield break;
        wheel.DebugTurn();
    }
#endif

    void TestKeys()
    {
#if UNITY_EDITOR
        if (UnityEngine.XR.XRSettings.isDeviceActive) return;      // V15: the desktop shortcuts are dead while a headset runs, also in the editor
        var kb = Keyboard.current;
        if (kb == null) return;
        if (kb.yKey.wasPressedThisFrame) ForceStart();
        if (kb.nKey.wasPressedThisFrame) DoNextStep();
        if (kb.uKey.wasPressedThisFrame) { if (m_Step == Step.Ice) ice.DebugMelt(); else Debug.Log("[Salazar] TEST: U melts the ice; the ice step is not active (press Y first)."); }
        if (kb.oKey.wasPressedThisFrame)
        {
            if (!key.IsFree) Debug.Log("[Salazar] TEST: the key is not free yet (melt the ice first: U).");
            else key.DebugDropAt(socket.transform.position + Vector3.up * 0.1f);
        }
        if (kb.pKey.wasPressedThisFrame)
        {
            Debug.Log("[Salazar] TEST: P pressed (seen by the puzzle). step=" + m_Step + ", keyInSocket=" + m_KeyInSocket + ", wheel unlocked=" + (wheel != null && wheel.Unlocked) + (m_Step != Step.Wheel ? ". NOTE: the puzzle is not in the wheel step, so the wheel will refuse (the key must be in the socket first)." : "."));
            wheel.DebugTurn();
        }
        if (kb.tKey.wasPressedThisFrame)
        {
            Diagnose();
            Debug.Log("[Salazar] state: step=" + m_Step + " melted=" + m_Melted + " chestOpen=" + chest.IsOpen + " keyFree=" + key.IsFree
                      + " keyInSocket=" + m_KeyInSocket + " wheel=" + wheel.Angle.ToString("0") + "deg unlocked=" + wheel.Unlocked);
        }
#endif
    }
}
