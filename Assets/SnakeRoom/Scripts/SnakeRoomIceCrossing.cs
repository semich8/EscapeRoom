using UnityEngine;

/// <summary>
/// Room-complete detector for the Basilisk room: the room counts as finished only when the player has really crossed the frozen
/// water channel and stands on the far side of it. (Freezing the water alone does nothing; reading the book alone does nothing.)
/// It starts by itself with the game, fires once, and does not touch the corridor or the ice mechanics (it only reads them).
/// On completion: the short story message "הדרך נפתחה!" and GameFlow.CompleteCurrentRoom() (which, for now, does NOT end the game).
/// With the Salazar puzzle in the scene, the crossing only opens the puzzle; the puzzle calls GameFlow.CompleteCurrentRoom() when it is solved.
/// </summary>
public class SnakeRoomIceCrossing : MonoBehaviour
{
    [Tooltip("Metres past the water's edge the player must be before the room counts as finished.")]
    public float margin = 1.2f;
    public string message = "הדרך נפתחה!";
    public float messageSeconds = 3.5f;

    public static bool Completed { get; private set; }
    public static event System.Action Crossed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Completed = false; Crossed = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() { new GameObject("SnakeRoom_IceCrossing").AddComponent<SnakeRoomIceCrossing>(); }

    float m_Next;
    int m_LastSide, m_StartSide;
    SnakeRoomFreezable m_Water;

    void Awake() { Completed = false; }

    void Update()
    {
        if (Completed || Time.unscaledTime < m_Next) return;
        m_Next = Time.unscaledTime + 0.2f;
        var cam = Camera.main;
        if (cam == null) return;
        if (m_Water == null)
        {
            if (SnakeRoomFreezable.All.Count == 0) return;
            m_Water = SnakeRoomFreezable.All[0];
            m_LastSide = 0;
        }
        if (m_Water.water == null) return;
        Bounds b = m_Water.water.bounds;
        bool alongX = b.size.x < b.size.z;                     // the thin direction of the channel is the direction of travel
        float half = (alongX ? b.extents.x : b.extents.z);
        float p = alongX ? cam.transform.position.x - b.center.x : cam.transform.position.z - b.center.z;
        int side = p > half + 0.3f ? 1 : p < -half - 0.3f ? -1 : 0;

        if (!m_Water.IsFrozen)
        {
            if (side != 0) m_LastSide = side;                   // the side the player is on before the ice exists
            return;
        }
        if (m_StartSide == 0) m_StartSide = m_LastSide;
        if (m_StartSide == 0) return;
        bool crossed = (m_StartSide > 0 ? p < -half - margin : p > half + margin);
        if (!crossed) return;

        Completed = true;
        if (GameHUD.Instance != null) GameHUD.Instance.ShowMessage(message, messageSeconds);
        Crossed?.Invoke();
        // The Salazar puzzle (behind the ice) is now the last step of the room: when it is part of the scene it finishes the room itself.
        if (SalazarPuzzle.Present)
            Debug.Log("[SnakeRoom] The ice was crossed: the room now waits for the Salazar puzzle (it completes the room).");
        else
            GameFlow.CompleteCurrentRoom();
    }
}
