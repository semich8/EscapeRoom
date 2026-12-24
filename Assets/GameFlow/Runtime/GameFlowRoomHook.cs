using UnityEngine;

/// <summary>
/// For the second room (and any future room): put this component on any object in the room's scene and call
/// Complete() when the player solves the room, e.g. from a UnityEvent, or from code: GameFlow.CompleteCurrentRoom().
/// The Basilisk room does NOT need it - GameFlow listens to its SpellLearned event by itself.
/// </summary>
public class GameFlowRoomHook : MonoBehaviour
{
    public void Complete() { GameFlow.CompleteCurrentRoom(); }
    /// <summary>Optional: the room itself decides the player lost (e.g. a trap). Normally the timer does this.</summary>
    public void FailRun() { GameFlow.Fail(); }
}
