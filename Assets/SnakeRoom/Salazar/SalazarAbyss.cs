using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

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
    [Tooltip("Camera height (corridor coordinates) below which the player counts as falling.")]
    public float fallCameraY = 0.3f;

    [Header("Texts (Hebrew)")]
    public string msgHint = "הרצפה קרסה! דחפו את הג'ויסטיק הימני קדימה, כוונו אל משטח האבן הזוהר ושחררו כדי לעבור.";
    public string msgHint2 = "החזיקו את הג'ויסטיק הימני קדימה, כוונו את הקרן אל המשטח הזוהר הבא, ושחררו.";
    public string msgFall = "נפלתם! חזרתם למשטח הבטוח האחרון.";
    public string taskText = "חצו את התהום בעזרת טלפורט";
    public float hint2Seconds = 25f;

    public bool Crossed { get; private set; }
    public int FallCount { get; private set; }
    public static SalazarAbyss Instance { get; private set; }

    int m_Last;                                      // index of the last safe spot
    bool m_Recovering, m_Hinted, m_TaskAdded;
    float m_StandSince = -1f, m_NextHint2;
    const string ObjId = "salazar_abyss";

    void Awake() { Instance = this; }
    void OnDestroy() { if (Instance == this) Instance = null; }

    void Start()
    {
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
            SnakeRoomUtil.Say(msgHint, 7f);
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
        m_Last = 0;
        Crossed = false;
        CompleteTask();
    }

    // ---------------------------------------------------------------- test tools (editor)

    public void DebugStart()
    {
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
