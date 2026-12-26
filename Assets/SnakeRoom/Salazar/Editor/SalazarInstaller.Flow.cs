using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// V8, part of "Install All" / "Verify All": the Opening scene (menu) and the new Intro scene are built by GameFlowInstaller.RebuildV8 (generated scenes: they are rebuilt
/// from scratch every time, so a second run never leaves duplicates), and checked here without changing anything.
/// </summary>
public static partial class SalazarInstaller
{
    const string OpeningScenePath = "Assets/Scenes/Opening.unity";
    const string IntroScenePath = "Assets/Scenes/Intro_Cutscene.unity";

    static void RebuildFlowScenes()
    {
        try { GameFlowInstaller.RebuildV8(); }
        catch (System.Exception e) { Debug.LogError(Tag + " FLOW: the Opening / Intro scenes could not be rebuilt: " + e.Message + ". Run Tools > Basilisk > Flow > B, C1 and D by hand."); }
    }

    static bool CandleHidesTitle(Vector3 candlePos)
    {
        var eye = new Vector3(0f, 1.6f, -4.6f);
        var rel = candlePos - eye;
        if (rel.z <= 0.1f) return false;
        float sc = (0.5f - eye.z) / rel.z;                                 // the title plane is z = 0.5
        float hx = eye.x + rel.x * sc, hy = eye.y + rel.y * sc;
        return Mathf.Abs(hx) < 4.0f && hy > 2.15f && hy < 3.9f;
    }

    static T[] InScene<T>(Scene s) where T : Component
    {
        var list = new System.Collections.Generic.List<T>();
        foreach (var go in s.GetRootGameObjects()) list.AddRange(go.GetComponentsInChildren<T>(true));
        return list.ToArray();
    }

    static void VerifyFlowV8(ref int problems)
    {
        int before = problems;
        foreach (var path in new[] { OpeningScenePath, IntroScenePath })
            if (!File.Exists(path)) { Debug.LogError("[Salazar] VERIFY FLOW: the scene " + path + " does not exist. Run Install All."); problems++; return; }
        // the build settings
        int inBuild = 0;
        foreach (var s in EditorBuildSettings.scenes) if (s.enabled && (s.path == OpeningScenePath || s.path == IntroScenePath)) inBuild++;
        if (inBuild != 2) { Debug.LogError("[Salazar] VERIFY FLOW: Opening and Intro_Cutscene are not both in the Build Settings. Run Install All."); problems++; }

        foreach (var path in new[] { OpeningScenePath, IntroScenePath })
        {
            var already = SceneManager.GetSceneByPath(path);
            bool wasLoaded = already.IsValid() && already.isLoaded;
            var sc = wasLoaded ? already : EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                if (path == OpeningScenePath) CheckOpening(sc, ref problems);
                else CheckIntro(sc, ref problems);
            }
            finally { if (!wasLoaded) EditorSceneManager.CloseScene(sc, true); }
        }
        if (problems == before) Debug.Log("[Salazar] VERIFY FLOW: OK (Opening text/candles, new Intro scene, Build Settings). The way it looks and plays must be checked in Play mode and on the headset.");
    }

    static void CheckOpening(Scene sc, ref int problems)
    {
        foreach (var t in InScene<TMPro.TMP_Text>(sc))
            if (t.text != null && t.text.Contains("מעל התהום")) { Debug.LogError("[Salazar] VERIFY FLOW: the Opening scene still says \"(מעל התהום)\" in the controls. Run Install All."); problems++; }
        int hiding = 0, candles = 0;
        foreach (var tr in InScene<Transform>(sc))
            if (tr.name.StartsWith("Candle") && tr.parent != null && tr.parent.name == "CandleRing") { candles++; if (CandleHidesTitle(tr.position)) hiding++; }
        if (candles == 0) { Debug.LogError("[Salazar] VERIFY FLOW: the Opening scene has no candle ring."); problems++; }
        else if (hiding > 0) { Debug.LogError("[Salazar] VERIFY FLOW: " + hiding + " candle(s) of the Opening scene still hang in front of the title. Run Install All."); problems++; }
        else Debug.Log("[Salazar] VERIFY FLOW: Opening: " + candles + " candles, none in front of the title; no \"(מעל התהום)\" in the controls.");
        if (InScene<OpeningSceneController>(sc).Length != 1) { Debug.LogError("[Salazar] VERIFY FLOW: the Opening scene needs exactly one OpeningSceneController."); problems++; }
    }

    static void CheckIntro(Scene sc, ref int problems)
    {
        var ics = InScene<IntroCutsceneController>(sc);
        if (ics.Length != 1) { Debug.LogError("[Salazar] VERIFY FLOW: the Intro scene needs exactly one IntroCutsceneController (found " + ics.Length + ")."); problems++; return; }
        var ic = ics[0];
        if (ic.slab == null || ic.triggerPlane == null || ic.doorwayPoint == null || ic.slabCollider == null || ic.mainLight == null || ic.dust == null)
        { Debug.LogError("[Salazar] VERIFY FLOW: the intro controller is missing the slab, the trigger, the doorway, the slab collider, the light or the dust. Run Install All."); problems++; return; }
        if (ic.torches == null || ic.torches.Length < 6) { Debug.LogError("[Salazar] VERIFY FLOW: the intro corridor has too few torches."); problems++; }
        float gap = ic.triggerPlane.position.z - ic.doorwayPoint.position.z;
        if (gap < 4f) { Debug.LogError("[Salazar] VERIFY FLOW: the trigger is only " + gap.ToString("0.0") + " m in front of the doorway (the slab could close on the player)."); problems++; }
        else Debug.Log("[Salazar] VERIFY FLOW: intro: trigger " + gap.ToString("0.0") + " m in front of the doorway the slab closes (the player starts 3.0 m in front of it).");
        foreach (var old in new[] { "LightBall", "Passage", "SecretSlab", "PassageGlow" })
            foreach (var tr in InScene<Transform>(sc))
                if (tr.name == old) { Debug.LogError("[Salazar] VERIFY FLOW: the old intro object \"" + old + "\" is still in the Intro scene (yellow strip / glowing ball / opening wall). Run Install All."); problems++; break; }
        if (InScene<Camera>(sc).Length < 1) { Debug.LogError("[Salazar] VERIFY FLOW: the Intro scene has no camera (XR rig)."); problems++; }
        var slabCol = ic.slabCollider;
        if (slabCol != null && slabCol.gameObject != ic.slab.gameObject) { Debug.LogError("[Salazar] VERIFY FLOW: the slab's collider is not on the slab."); problems++; }
    }

    /// <summary>V8: the two candles next to the picture frame stand symmetrically (same height, same distance) and none is in front of the picture.</summary>
    static void VerifyWindowCandles(Transform root, ref int problems)
    {
        int before = problems;
        int near = 0; float lx = float.NaN, rx = float.NaN, ly = 0f, ry = 0f;
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name != "Sconce") continue;
            var p = root.InverseTransformPoint(t.position);
            if (p.z < 7.0f) continue;                                           // only the south wall (the picture's wall)
            float dx = p.x - WindowCx;
            if (Mathf.Abs(dx) < 1.0f) { Debug.LogError("[Salazar] VERIFY WINDOW: a candle (x " + p.x.ToString("0.00") + ") stands in front of the picture. Run Install All."); problems++; }
            if (Mathf.Abs(dx) < 2.0f) { near++; if (dx < 0f) { lx = dx; ly = p.y; } else { rx = dx; ry = p.y; } }
        }
        if (near != 2 || float.IsNaN(lx) || float.IsNaN(rx)) { Debug.LogError("[Salazar] VERIFY WINDOW: expected exactly one candle on each side of the picture, found " + near + ". Run Install All."); problems++; }
        else if (Mathf.Abs(-lx - rx) > 0.02f || Mathf.Abs(ly - ry) > 0.02f) { Debug.LogError("[Salazar] VERIFY WINDOW: the two candles are not symmetric (distances " + (-lx).ToString("0.00") + " / " + rx.ToString("0.00") + ", heights " + ly.ToString("0.00") + " / " + ry.ToString("0.00") + ")."); problems++; }
        if (problems == before) Debug.Log("[Salazar] VERIFY WINDOW: the candles stand symmetrically, " + rx.ToString("0.00") + " m on each side of the picture's centre, same height; none in front of the picture.");
    }

    /// <summary>V8 read-only facts about code changes that cannot be seen in the scene.</summary>
    static void VerifyV8Misc(ref int problems)
    {
        if (typeof(SalazarAbyss).GetField("msgHint") != null) { Debug.LogError("[Salazar] VERIFY: the removed teleport instruction (msgHint, \"הרצפה קרסה...\") still exists in SalazarAbyss."); problems++; }
        else Debug.Log("[Salazar] VERIFY: the message \"הרצפה קרסה! דחפו את הג'ויסטיק...\" is gone from the code; \"אבני המעבר הקסומות...\" stays.");
    }
}
