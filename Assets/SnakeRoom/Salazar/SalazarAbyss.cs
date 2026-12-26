using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Inputs;

/// <summary>
/// The collapsed part of the corridor, between the end door of the corridor and the treasure room: the floor is gone, three safe stone
/// platforms are left, and the player crosses with the toolkit's REAL teleportation (a TeleportationAnchor on every platform and on the
/// landing; the rig's own TeleportationProvider and teleport ray do the rest: push the RIGHT stick forward, aim at a glowing platform, let go).
/// Falling: the camera dropping below the floor level inside the segment fades the view out for a moment and puts the player back on the
/// last safe platform. The timer, the spells and the basilisk's progress are not touched (this script only moves the player).
/// Nothing is skipped: the teleport anchors exist only here, and the treasure room's puzzle starts when the player is beyond the abyss.
/// </summary>
public class SalazarAbyss : MonoBehaviour
{
    public Transform corridor;                       // "MagicCorridor": all numbers below are in its coordinates
    [Tooltip("The segment's x range (corridor coordinates).")]
    public float segmentStartX = 28.5f;
    public float segmentEndX = 42.4f;
    [Tooltip("Safe floor centres, in order: entry platform, A, B, C, landing in the treasure room.")]
    public Transform[] safeSpots;
    [Tooltip("Half of each safe floor's length (x).")]
    public float[] safeHalfLength;
    public TeleportationAnchor[] anchors;            // the real toolkit anchors (A, B, C, landing)
    public SalazarGate gate;                         // V5: closed until the water channel is frozen
    public SalazarGlow[] ringGlows;                  // the green rings of the anchors (same order)
    [Tooltip("Camera height (corridor coordinates) below which the player counts as falling.")]
    public float fallCameraY = 0.3f;

    [Header("Texts (Hebrew)")]
    public string msgHint = "הרצפה קרסה! דחפו את הג'ויסטיק הימני קדימה, כוונו אל משטח האבן הזוהר ושחררו כדי לעבור.";
    public string msgHint2 = "החזיקו את הג'ויסטיק הימני קדימה, כוונו את הקרן אל המשטח הזוהר הבא, ושחררו.";
    public string msgBlocked = "כל עוד המים בתעלה זורמים, קסם הטלפורטציה לא יפעל.";
    public string msgFrozen = "זרימת המים נעצרה. קסם הטלפורטציה זמין כעת!";
    public string msgExplain = "אבני המעבר הקסומות מאפשרות להשתגר מאבן לאבן.";
    public string msgFall = "נפלתם! חזרתם למשטח הבטוח האחרון.";
    public string taskText = "חצו את התהום בעזרת טלפורט";
    public float hint2Seconds = 25f;

    public bool Crossed { get; private set; }
    public int FallCount { get; private set; }
    public static SalazarAbyss Instance { get; private set; }

    public bool TeleportEnabled { get; private set; }
    bool m_Opened, m_FrozenSaid;
    float m_RingLevel;
    SnakeRoomFreezable m_Water;
    string m_OrigTask, m_OrigHint;
    int m_Last;                                      // index of the last safe spot
    bool m_Recovering, m_Hinted, m_TaskAdded;
    float m_StandSince = -1f, m_NextHint2;
    const string ObjId = "salazar_abyss";

    void Awake() { Instance = this; }
    void OnDestroy() { if (Instance == this) Instance = null; }

    static bool WaterFrozen { get { return SnakeRoomFreezable.All.Count > 0 && SnakeRoomFreezable.All[0].IsFrozen; } }

    /// <summary>The magic of teleportation works only after the channel's water has stopped flowing; until then the rings are dark and the anchors do not accept the teleport ray.</summary>
    void UpdateMagic()
    {
        if (m_Water == null && SnakeRoomFreezable.All.Count > 0)
        {
            m_Water = SnakeRoomFreezable.All[0];
            m_OrigTask = m_Water.taskText;
            m_OrigHint = m_Water.hintMessage;
            Debug.Log("[Salazar] ABYSS: the water channel was found; teleportation stays off until it is frozen.");
        }
        if (m_Water != null && !m_Water.IsFrozen)
        {
            // the channel's task and its Glacius hint belong AFTER the book was read (the HUD must not show future tasks)
            var room = SnakeRoomController.Current;
            bool learned = room != null && room.BookLearned;
            m_Water.taskText = learned ? m_OrigTask : "";
            m_Water.hintMessage = learned ? m_OrigHint : "";
        }
        if (!m_Opened && WaterFrozen)
        {
            m_Opened = true;
            TeleportEnabled = true;
            if (gate != null) gate.Open();
            SnakeRoomUtil.Say(msgFrozen, 6f);
            Debug.Log("[Salazar] ABYSS: the water is frozen -> the gate opens, the teleport stones wake up.");
        }
        PollTeleportAttempt();
        // the rings light up gradually (after the freeze); before it they are dark
        float want = TeleportEnabled ? 1f : 0f;
        m_RingLevel = Mathf.MoveTowards(m_RingLevel, want, Time.deltaTime / 3f);
        // only the NEXT stone ahead accepts the teleport ray (no free teleporting, no skipping stones)
        int next = -1;
        var cam = Camera.main;
        if (cam != null && anchors != null)
        {
            float x = Local(cam.transform.position).x;
            for (int i = 0; i < anchors.Length; i++)
                if (anchors[i] != null && Local(anchors[i].transform.position).x > x + 0.8f) { next = i; break; }
        }
        if (anchors != null)
            for (int i = 0; i < anchors.Length; i++)
            {
                if (anchors[i] == null) continue;
                bool ok = TeleportEnabled && i == next;
                if (anchors[i].enabled != ok) anchors[i].enabled = ok;
                if (ringGlows != null && i < ringGlows.Length && ringGlows[i] != null)
                    ringGlows[i].SetNow(m_RingLevel * (i == next ? 1f : 0.35f));
            }
    }

    InputAction m_TeleStick;
    bool m_TeleLooked, m_StickWasUp;
    float m_NextBlockedSay;

    /// <summary>
    /// V6: the explanation "the teleport magic does not work while the water flows" appears only when the player TRIES to teleport (right stick pushed forward) in the corridor
    /// while the water still flows. The attempt is read from the stick itself, so it is seen even though the teleport is blocked. Once per push, and not more often than every 15 s.
    /// </summary>
    void PollTeleportAttempt()
    {
        if (TeleportEnabled) return;
        if (!m_TeleLooked)
        {
            m_TeleLooked = true;
            var mgr = FindAnyObjectByType<InputActionManager>();
            if (mgr != null)
                foreach (var asset in mgr.actionAssets)
                {
                    if (asset == null) continue;
                    var a = asset.FindAction("XRI Right Locomotion/Teleport Mode");
                    if (a != null) { m_TeleStick = a; break; }
                }
            if (m_TeleStick == null) Debug.LogWarning("[Salazar] ABYSS: the right stick's teleport action was not found; the 'teleport blocked' message cannot be triggered by the stick.");
        }
        var cam = Camera.main;
        if (cam == null) return;
        Vector3 lp = Local(cam.transform.position);
        if (lp.x < 5f || lp.x > 43f || lp.z < 0f || lp.z > 8f) { m_StickWasUp = false; return; }
        bool up = false;
        if (m_TeleStick != null && m_TeleStick.enabled) up = m_TeleStick.ReadValue<Vector2>().y > 0.6f;
        if (up && !m_StickWasUp && Time.time >= m_NextBlockedSay)
        {
            m_NextBlockedSay = Time.time + 15f;
            SnakeRoomUtil.Say(msgBlocked, 5f);
            Debug.Log("[Salazar] ABYSS: the player tried to teleport while the water flows -> message shown.");
        }
        m_StickWasUp = up;
    }

    static bool s_AreasOff;
    void DisableOtherTeleportTargets()
    {
        if (s_AreasOff) return;
        s_AreasOff = true;
        var mine = new HashSet<Object>();
        if (anchors != null) foreach (var a in anchors) mine.Add(a);
        int n = 0;
        foreach (var t in FindObjectsByType<TeleportationArea>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (!mine.Contains(t) && t.enabled) { t.enabled = false; n++; }
        foreach (var t in FindObjectsByType<TeleportationAnchor>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (!mine.Contains(t) && t.enabled) { t.enabled = false; n++; }
        Debug.Log("[Salazar] ABYSS: " + n + " other teleport target(s) in the scene were switched off. Teleportation works only on the magic stones.");
    }

    void Start()
    {
        DisableOtherTeleportTargets();
        if (anchors != null) foreach (var a in anchors) if (a != null) a.enabled = false;
        if (ringGlows != null) foreach (var g in ringGlows) if (g != null) { g.startLevel = 0f; g.SetNow(0f); }
#if UNITY_EDITOR
        string cmd = UnityEditor.EditorPrefs.GetString("Salazar_AbyssCmd", "");
        if (!string.IsNullOrEmpty(cmd) && Application.isPlaying)
        {
            UnityEditor.EditorPrefs.SetString("Salazar_AbyssCmd", "");
            StartCoroutine(AutoRun(cmd));
        }
#endif
    }

    Vector3 Local(Vector3 world) { return corridor != null ? corridor.InverseTransformPoint(world) : world; }

    void Update()
    {
        TestKeys();
        UpdateMagic();
        var cam = Camera.main;
        if (cam == null || corridor == null || m_Recovering) return;
        Vector3 p = Local(cam.transform.position);
        bool inZ = p.z > 2.2f && p.z < 5.8f;
        bool inSeg = p.x >= segmentStartX && p.x <= segmentEndX && inZ;

        // remember the safe floor the player stands on
        if (inSeg && p.y > fallCameraY + 0.3f && safeSpots != null)
        {
            for (int i = 0; i < safeSpots.Length; i++)
            {
                if (safeSpots[i] == null || i >= safeHalfLength.Length) continue;
                float sx = Local(safeSpots[i].position).x;
                if (Mathf.Abs(p.x - sx) < safeHalfLength[i] - 0.1f) { if (m_Last != i) { m_Last = i; m_StandSince = Time.time; m_NextHint2 = Time.time + hint2Seconds; } break; }
            }
        }

        if (inSeg && !m_Hinted && p.y > fallCameraY)
        {
            m_Hinted = true;
            m_StandSince = Time.time;
            m_NextHint2 = Time.time + hint2Seconds;
            StartCoroutine(ExplainThenHint());
            AddTask();
        }
        if (inSeg && m_Hinted && !Crossed && Time.time >= m_NextHint2 && m_Last < (safeSpots != null ? safeSpots.Length - 1 : 0))
        {
            m_NextHint2 = Time.time + hint2Seconds * 1.6f;
            SnakeRoomUtil.Say(msgHint2, 6f);
        }
        if (inSeg && p.y < fallCameraY)
        {
            StartCoroutine(Recover());
            return;
        }
        if (!Crossed && safeSpots != null && safeSpots.Length > 0 && p.x >= Local(safeSpots[safeSpots.Length - 1].position).x - 0.6f && p.y > fallCameraY)
        {
            Crossed = true;
            CompleteTask();
            Debug.Log("[Salazar] The abyss was crossed.");
        }
    }

    IEnumerator ExplainThenHint()
    {
        SnakeRoomUtil.Say(msgExplain, 5f);                 // first the story ...
        yield return new WaitForSeconds(5.6f);
        SnakeRoomUtil.Say(msgHint, 7f);                    // ... then the controller instruction
    }

    void AddTask()
    {
        if (m_TaskAdded || GameHUD.Instance == null) return;
        m_TaskAdded = true;
        GameHUD.Instance.AddObjective(ObjId, SnakeRoomUtil.FixEnglishInHebrew(taskText), GameHUD.PriorityRoom, false);
    }

    void CompleteTask()
    {
        if (GameHUD.Instance != null && GameHUD.Instance.HasObjective(ObjId)) GameHUD.Instance.CompleteObjective(ObjId);
    }

    IEnumerator Recover()
    {
        m_Recovering = true;
        FallCount++;
        Debug.Log("[Salazar] The player fell into the abyss (#" + FallCount + "): back to safe platform " + m_Last + ".");
        GameFlow.FadeOut(0.25f);
        yield return new WaitForSeconds(0.4f);
        var spot = safeSpots != null && m_Last < safeSpots.Length ? safeSpots[m_Last] : null;
        if (spot != null)
        {
            Vector3 east = corridor.TransformDirection(Vector3.right);
            SalazarPuzzle.PlaceFacing(spot.position, spot.position + east);
        }
        yield return new WaitForSeconds(0.2f);
        GameFlow.FadeIn(0.4f);
        SnakeRoomUtil.Say(msgFall, 4f);
        SalazarFx.Haptic(Camera.main != null ? Camera.main.transform.position : transform.position, 0.4f, 0.2f);
        yield return new WaitForSeconds(0.8f);
        m_Recovering = false;
    }

    /// <summary>Back to the starting state (not needed in a real run; used by the test tools).</summary>
    public void ResetState()
    {
        StopAllCoroutines();
        m_Recovering = false;
        m_Hinted = false;
        m_TaskAdded = false;
        m_Opened = false;
        TeleportEnabled = false;
        m_RingLevel = 0f;
        if (gate != null) gate.CloseNow();
        m_Last = 0;
        Crossed = false;
        CompleteTask();
    }

    // ---------------------------------------------------------------- test tools (editor)

    public void DebugStart()
    {
        foreach (var f in SnakeRoomFreezable.All)                 // the test pretends that the channel is already frozen (the real game needs Glacius)
            if (f != null && !f.IsFrozen && f.water != null) { f.taskText = ""; f.blockedMessage = ""; f.hintMessage = ""; f.Freeze(f.water.bounds.center); }
        if (safeSpots == null || safeSpots.Length == 0) return;
        Vector3 east = corridor.TransformDirection(Vector3.right);
        SalazarPuzzle.PlaceFacing(safeSpots[0].position, safeSpots[0].position + east);
        Debug.Log("[Salazar] TEST: the player stands on the entry platform of the abyss.");
    }

    /// <summary>The same request that the teleport ray sends when the player lets go of the stick: through the rig's own TeleportationProvider.</summary>
    public void DebugTeleportNext()
    {
        if (anchors == null) return;
        var cam = Camera.main;
        if (cam == null) return;
        float x = Local(cam.transform.position).x;
        foreach (var a in anchors)
        {
            if (a == null) continue;
            if (Local(a.transform.position).x > x + 0.8f)
            {
                a.RequestTeleport();
                Debug.Log("[Salazar] TEST: teleport request sent to the anchor \"" + a.name + "\" (the rig's TeleportationProvider moves the player).");
                return;
            }
        }
        Debug.Log("[Salazar] TEST: no anchor ahead.");
    }

    public void DebugFall()
    {
        if (safeSpots == null || safeSpots.Length < 2) return;
        Vector3 gap = (safeSpots[0].position + safeSpots[1].position) * 0.5f;
        Vector3 east = corridor.TransformDirection(Vector3.right);
        SalazarPuzzle.PlaceFacing(gap - corridor.up * 1.6f, gap - corridor.up * 1.6f + east);
        Debug.Log("[Salazar] TEST: the player was put into the gap; the fall recovery must fade out and bring them back.");
    }

#if UNITY_EDITOR
    IEnumerator AutoRun(string cmd)
    {
        yield return new WaitForSeconds(2.5f);
        DebugStart();
        if (cmd == "start") yield break;
        yield return new WaitForSeconds(3f);
        if (cmd == "fall") { DebugFall(); yield break; }
        for (int i = 0; i < 4; i++) { DebugTeleportNext(); yield return new WaitForSeconds(2.2f); }
    }
#endif

    void TestKeys()
    {
#if UNITY_EDITOR
        var kb = Keyboard.current;
        if (kb == null) return;
        if (kb.numpad7Key.wasPressedThisFrame) DebugStart();
        if (kb.numpad8Key.wasPressedThisFrame) DebugTeleportNext();
        if (kb.numpad9Key.wasPressedThisFrame) DebugFall();
#endif
    }
}
