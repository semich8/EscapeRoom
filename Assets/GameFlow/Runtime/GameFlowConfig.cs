using UnityEngine;

/// <summary>
/// The one place that says which scenes the game uses and in which order. Edit the asset
/// Assets/GameFlow/Resources/GameFlowConfig.asset (created by Tools > Basilisk > Flow > D) in the Inspector.
/// To connect the second room: write its scene name under "Room Scenes" after "SnakeRoom", add the scene to
/// File > Build Profiles > Scene List, and call GameFlow.CompleteCurrentRoom() when the player solves it.
/// </summary>
public class GameFlowConfig : ScriptableObject
{
    [Header("Scene names (exactly as the scene files are called)")]
    public string openingScene = "Opening";
    [Tooltip("The short cinematic between the Start button and the first room. Empty or not in the Build Settings = skipped.")]
    public string introScene = "Intro_Cutscene";
    [Tooltip("In playing order. The game is won when EVERY scene in this list was completed.")]
    public string[] roomScenes = { "SnakeRoom" };
    public string endingSuccessScene = "Ending_Success";
    public string endingFailScene = "Ending_Fail";

    [Header("Rules")]
    [Tooltip("ON = finishing the last listed room wins the game. OFF (default) = the game is only won when the second room is connected, " +
             "so finishing the Basilisk room alone does NOT end the game. Turn it ON only to test the success ending.")]
    public bool winWhenListedRoomsDone = false;
    [Tooltip("Seconds between solving a room and leaving it (lets the player see the reward).")]
    public float roomCompleteDelay = 6f;
    [Tooltip("Seconds between the timer reaching zero and the failure ending (the failure message is shown meanwhile).")]
    public float failDelay = 3.5f;
    public float fadeSeconds = 1.2f;
    [Tooltip("0 = use SharedGameTimer.DefaultDurationSeconds (10 minutes).")]
    public float timerSeconds = 0f;
}
