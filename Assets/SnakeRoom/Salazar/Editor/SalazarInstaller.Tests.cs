using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Tools > Basilisk > Final Polish > Test: PC tests (Play mode, no headset). They use the real game logic where it exists (the spell targets, the sockets,
/// the toolkit's teleport request, the hinge wheel's own torque, GameFlow). They never prove that VR input works: that is the headset's job.
/// Keys while playing (all chosen so that they do not clash with the project's own keys): Y/N/U/O/P/T (treasure room), F6/F7/F8 (book cage),
/// Numpad 4/5 (shield), Numpad 7/8/9 (abyss).
/// </summary>
public static partial class SalazarInstaller
{
    static void RunPrefsTest(string prefsKey, string cmd, string what)
    {
        if (EditorApplication.isPlaying) { Debug.LogError("[Salazar] Stop Play mode first."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        EditorPrefs.SetString(prefsKey, cmd);
        Debug.Log("[Salazar] Starting Play mode: " + what + ". About 2.5 s after the start the test places the player by the room's own placement. "
                  + "A keyboard / editor test does NOT prove that the VR hands, sockets or teleport ray work.");
        EditorApplication.isPlaying = true;
    }

    [MenuItem("Tools/Basilisk/Final Polish/Test/5) Shield: flames out, Leviosa lifts the shield (stage)")]
    public static void TestShieldStage() { RunPrefsTest("Salazar_ShieldCmd", "stage", "shield stage (Numpad 4 = again, Numpad 5 = put it in the socket)"); }

    [MenuItem("Tools/Basilisk/Final Polish/Test/6) Shield: into the pedestal socket (hand-over)")]
    public static void TestShieldDock() { RunPrefsTest("Salazar_ShieldCmd", "dock", "shield lifted, then the socket hand-over"); }

    [MenuItem("Tools/Basilisk/Final Polish/Test/7) Book cage: show the cage (stage)")]
    public static void TestCageStage() { RunPrefsTest("Salazar_CageCmd", "stage", "book cage stage (F6 = again, F7 = throw at the next lock, F8 = open)"); }

    [MenuItem("Tools/Basilisk/Final Polish/Test/8) Book cage: throw the crystal at lock 1")]
    public static void TestCageThrow() { RunPrefsTest("Salazar_CageCmd", "throw1", "crystal thrown at the first lock crystal"); }

    [MenuItem("Tools/Basilisk/Final Polish/Test/9) Book cage: all three locks, cage opens")]
    public static void TestCageAll() { RunPrefsTest("Salazar_CageCmd", "all", "three throws, the cage opens"); }

    [MenuItem("Tools/Basilisk/Final Polish/Test/10) Abyss: start on the entry platform")]
    public static void TestAbyssStart() { RunPrefsTest("Salazar_AbyssCmd", "start", "abyss start (Numpad 7 start, 8 teleport to the next platform, 9 fall)"); }

    [MenuItem("Tools/Basilisk/Final Polish/Test/11) Abyss: teleport across (real teleport requests)")]
    public static void TestAbyssCross() { RunPrefsTest("Salazar_AbyssCmd", "cross", "four teleport requests across the platforms"); }

    [MenuItem("Tools/Basilisk/Final Polish/Test/12) Abyss: fall and recovery")]
    public static void TestAbyssFall() { RunPrefsTest("Salazar_AbyssCmd", "fall", "the player is put into the gap: fade, back to the last safe platform"); }

    [MenuItem("Tools/Basilisk/Final Polish/Test/13) GameFlow: complete the current room (real transition)")]
    public static void TestRoomComplete()
    {
        if (!EditorApplication.isPlaying) { Debug.LogError("[Salazar] Start Play mode first (open the Opening scene via the game flow to see the real transition to the next scene)."); return; }
        Debug.Log("[Salazar] TEST: GameFlow.CompleteCurrentRoom() - with no 2nd room in the build this goes to the success ending.");
        GameFlow.CompleteCurrentRoom();
    }
}
