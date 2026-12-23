#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// One-time cleanup of Room 1 (the previous partner's room) after the restore of the Basilisk project.
/// Menu: Tools > Basilisk > Final Cleanup > 1) Dry run (changes nothing)   /   2) Run cleanup.
/// What it does, in this order:
///  1. Build Settings: the only scene becomes Assets/Scenes/SnakeRoom.unity.
///  2. Deletes Room 1 assets (list below) - but ONLY if nothing the Basilisk room needs depends on them.
///     "Needs" = everything under Assets/SnakeRoom, Assets/Fonts, Assets/Materials/{Forest,UI,Wand}, Assets/Resources,
///     the SnakeRoom scene and SpellBookLectern.prefab, plus everything those use (recursive dependencies).
///     An asset that is still used is SKIPPED and reported ("kept").
///  3. Deletes Assets/Scenes/EscapeRoom_Main.unity.
/// It never touches design, positions, mechanics, lighting, HUD, spells, graphics or XR settings.
/// Git is not touched: review with "git status" and commit yourself.
/// </summary>
public static class BasiliskFinalCleanup
{
    const string SnakeScene = "Assets/Scenes/SnakeRoom.unity";
    const string MainScene = "Assets/Scenes/EscapeRoom_Main.unity";

    // Whole folders or single files to delete (each file inside is still checked against the keep-set).
    static readonly string[] DeleteList =
    {
        // prefabs: everything of Dungeon except Puzzle/SpellBookLectern.prefab
        "Assets/Prefabs/Dungeon/ChuteEnd.prefab",
        "Assets/Prefabs/Dungeon/Room1.prefab",
        "Assets/Prefabs/Dungeon/Props",
        "Assets/Prefabs/Dungeon/Puzzle/DevilsSnareCurtain.prefab",
        "Assets/Prefabs/Dungeon/Puzzle/LightCrystal.prefab",
        "Assets/Prefabs/Dungeon/Puzzle/LightCrystal_Eye.prefab",
        "Assets/Prefabs/Dungeon/Puzzle/LightCrystal_Lightning.prefab",
        "Assets/Prefabs/Dungeon/Puzzle/LightCrystal_Moon.prefab",
        "Assets/Prefabs/Dungeon/Puzzle/LightCrystal_Serpent.prefab",
        "Assets/Prefabs/Dungeon/Puzzle/SerpentDoor.prefab",
        "Assets/Prefabs/Dungeon/Puzzle/SerpentGate.prefab",
        // scripts of Room 1 only (SpellBook, SerpentDoor, SerpentCarving, DevilsSnare, DungeonSounds, LightBarrier stay)
        "Assets/Scripts/Dungeon/CrystalSequenceLock.cs",
        "Assets/Scripts/Dungeon/DungeonSpace.cs",
        "Assets/Scripts/Dungeon/FloatingCandles.cs",
        "Assets/Scripts/Dungeon/HiddenInscription.cs",
        "Assets/Scripts/Dungeon/LightCrystal.cs",
        "Assets/Scripts/Dungeon/Room1Ambience.cs",
        "Assets/Scripts/Dungeon/Room1Story.cs",
        "Assets/Scripts/Dungeon/RoomLighting.cs",
        "Assets/Scripts/Dungeon/SnareGrabber.cs",
        "Assets/Scripts/Dungeon/SnareShroud.cs",
        "Assets/Scripts/Dungeon/WaterDrip.cs",
        // shaders only Room 1 materials use
        "Assets/Shaders/CarvedGlyph.shader",
        "Assets/Shaders/CauldronBrew.shader",
        "Assets/Shaders/DungeonDust.shader",
        "Assets/Shaders/DungeonPuddle.shader",
        "Assets/Shaders/RevealInk.shader",
        // materials
        "Assets/Materials/Dungeon/Alchemy",
        "Assets/Materials/Dungeon/Chute",
        "Assets/Materials/Dungeon/Crystal",
        "Assets/Materials/Dungeon/Desk",
        "Assets/Materials/Dungeon/Door",
        "Assets/Materials/Dungeon/Potions",
        "Assets/Materials/Dungeon/Props",
        "Assets/Materials/Dungeon/Book/M_Leather.mat",
        "Assets/Materials/Dungeon/Book/M_Leather2.mat",
        "Assets/Materials/Dungeon/M_DungeonCeiling.mat",
        "Assets/Materials/Dungeon/M_DungeonFloor.mat",
        "Assets/Materials/Dungeon/M_DungeonIron.mat",
        "Assets/Materials/Dungeon/M_DungeonWoodMeshUV.mat",
        "Assets/Materials/Dungeon/M_RustyIron.mat",
        "Assets/Materials/Dungeon/Plants/M_DungeonBroadleaf.mat",
        "Assets/Materials/Dungeon/Plants/M_DungeonFern.mat",
        "Assets/Materials/Dungeon/Plants/M_DungeonGrass.mat",
        // textures (the 14 the Basilisk room / the book use are NOT here)
        "Assets/Art/Dungeon/Textures/T_CandleFlame.png",
        "Assets/Art/Dungeon/Textures/T_Cauldron.png",
        "Assets/Art/Dungeon/Textures/T_Cauldron_N.png",
        "Assets/Art/Dungeon/Textures/T_Cobweb.png",
        "Assets/Art/Dungeon/Textures/T_Crystal.png",
        "Assets/Art/Dungeon/Textures/T_Crystal_N.png",
        "Assets/Art/Dungeon/Textures/T_HiddenInscription.png",
        "Assets/Art/Dungeon/Textures/T_PlaqueStone.png",
        "Assets/Art/Dungeon/Textures/T_PlaqueStone_N.png",
        "Assets/Art/Dungeon/Textures/T_PuddleMask.png",
        "Assets/Art/Dungeon/Textures/T_RuneGlyphs.png",
        "Assets/Art/Dungeon/Textures/T_RustyIron.png",
        "Assets/Art/Dungeon/Textures/T_RustyIron_N.png",
        "Assets/Art/Dungeon/Textures/T_SerpentIron.png",
        "Assets/Art/Dungeon/Textures/T_SerpentIron_N.png",
        "Assets/Art/Dungeon/Textures/T_SerpentMouth.png",
        "Assets/Art/Dungeon/Textures/T_WoodWear.png",
        // meshes (Book/*, Plants/DevilsSnare_Book, Props/BonePile, Props/StoneBlock stay)
        "Assets/Art/Dungeon/Meshes/Chute",
        "Assets/Art/Dungeon/Meshes/Crystal",
        "Assets/Art/Dungeon/Meshes/Door",
        "Assets/Art/Dungeon/Meshes/Room",
        "Assets/Art/Dungeon/Meshes/Plants",   // DevilsSnare_Book.asset is protected by the keep-set
        "Assets/Art/Dungeon/Meshes/Props",    // BonePile.asset and StoneBlock.asset are protected by the keep-set
        // audio
        "Assets/Audio/Dungeon",
        "Assets/Audio/Music/dark_music_room1.mp3",
    };

    // Everything under these roots is "needed" (plus their dependencies).
    static readonly string[] KeepRootFolders =
    {
        "Assets/SnakeRoom", "Assets/Fonts", "Assets/Materials/Forest", "Assets/Materials/UI", "Assets/Materials/Wand",
        "Assets/Art/Hands", "Assets/Art/Wand", "Assets/Art/Slides", "Assets/Art/Forest", "Assets/Resources", "Assets/TextMesh Pro",
        "Assets/Settings", "Assets/XR", "Assets/XRI", "Assets/VRTemplateAssets", "Assets/Samples",
    };
    static readonly string[] KeepRootFiles =
    {
        SnakeScene, "Assets/Prefabs/Dungeon/Puzzle/SpellBookLectern.prefab",
    };

    [MenuItem("Tools/Basilisk/Final Cleanup/1) Dry run (changes nothing)")]
    static void DryRun() { Run(false); }

    [MenuItem("Tools/Basilisk/Final Cleanup/2) Run cleanup")]
    static void Execute()
    {
        if (!EditorUtility.DisplayDialog("Basilisk final cleanup",
                "This will switch Build Settings to the SnakeRoom scene and DELETE Room 1 assets and the EscapeRoom_Main scene.\n\n" +
                "Run the dry run first and make sure Git is clean (you can undo with git restore).\nContinue?", "Run", "Cancel"))
            return;
        Run(true);
    }

    static void Run(bool apply)
    {
        var log = new StringBuilder();
        log.AppendLine(apply ? "=== Basilisk final cleanup: APPLY ===" : "=== Basilisk final cleanup: DRY RUN (nothing is changed) ===");

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SnakeScene) == null)
        {
            Debug.LogError("[Cleanup] " + SnakeScene + " was not found. Stopped, nothing changed.");
            return;
        }

        // 1) the keep-set
        var roots = new List<string>(KeepRootFiles);
        foreach (var folder in KeepRootFolders)
            if (AssetDatabase.IsValidFolder(folder))
                roots.AddRange(AssetDatabase.FindAssets("", new[] { folder }).Select(AssetDatabase.GUIDToAssetPath).Where(p => !AssetDatabase.IsValidFolder(p)));
        var keep = new HashSet<string>(AssetDatabase.GetDependencies(roots.Distinct().ToArray(), true));
        foreach (var r in roots) keep.Add(r);
        log.AppendLine("Needed assets (keep-set): " + keep.Count);

        // 2) Build Settings
        log.AppendLine("Build Settings -> [" + SnakeScene + "]");
        if (apply)
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(SnakeScene, true) };

        // 3) delete list
        int deleted = 0, kept = 0, missing = 0;
        long bytes = 0;
        var toDelete = new List<string>();
        foreach (var entry in DeleteList)
        {
            if (AssetDatabase.IsValidFolder(entry))
            {
                var files = AssetDatabase.FindAssets("", new[] { entry }).Select(AssetDatabase.GUIDToAssetPath).Where(p => !AssetDatabase.IsValidFolder(p)).Distinct();
                foreach (var f in files) Consider(f, keep, toDelete, log, ref kept);
            }
            else if (File.Exists(entry)) Consider(entry, keep, toDelete, log, ref kept);
            else { missing++; log.AppendLine("  (already gone) " + entry); }
        }
        // C# scripts: also keep any script whose class names still appear in code that stays (extra check on top of GetDependencies)
        GuardScripts(toDelete, log, ref kept);

        // the main scene, last
        if (File.Exists(MainScene)) toDelete.Add(MainScene);

        foreach (var p in toDelete)
        {
            log.AppendLine("  DELETE " + p);
            bytes += new FileInfo(p).Length;
            if (apply && AssetDatabase.DeleteAsset(p)) deleted++;
            else if (!apply) deleted++;
        }

        // remove folders left empty
        if (apply)
        {
            foreach (var dir in new[] { "Assets/Prefabs/Dungeon/Props", "Assets/Materials/Dungeon/Alchemy", "Assets/Materials/Dungeon/Chute", "Assets/Materials/Dungeon/Crystal",
                         "Assets/Materials/Dungeon/Desk", "Assets/Materials/Dungeon/Door", "Assets/Materials/Dungeon/Potions", "Assets/Materials/Dungeon/Props",
                         "Assets/Art/Dungeon/Meshes/Chute", "Assets/Art/Dungeon/Meshes/Crystal", "Assets/Art/Dungeon/Meshes/Door", "Assets/Art/Dungeon/Meshes/Room",
                         "Assets/Audio/Dungeon" })
                if (AssetDatabase.IsValidFolder(dir) && AssetDatabase.FindAssets("", new[] { dir }).Length == 0) AssetDatabase.DeleteAsset(dir);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        log.AppendLine((apply ? "Deleted: " : "Would delete: ") + deleted + " files (" + (bytes / 1048576f).ToString("F1") + " MB). Kept because still needed: " + kept + ". Already gone: " + missing + ".");
        Debug.Log(log.ToString());
        if (!apply) EditorUtility.DisplayDialog("Dry run finished", "See the Console for the full list.\nWould delete " + deleted + " files, keep " + kept + " that are still needed.", "OK");
        else EditorUtility.DisplayDialog("Cleanup finished", "Deleted " + deleted + " files. Open SnakeRoom, press Play and check the Console.", "OK");
    }

    static string StripComments(string t)
    {
        t = System.Text.RegularExpressions.Regex.Replace(t, @"/\*.*?\*/", "", System.Text.RegularExpressions.RegexOptions.Singleline);
        return System.Text.RegularExpressions.Regex.Replace(t, @"//[^\r\n]*", "");
    }

    static void GuardScripts(List<string> toDelete, StringBuilder log, ref int kept)
    {
        var scripts = toDelete.Where(p => p.EndsWith(".cs")).ToList();
        if (scripts.Count == 0) return;
        var deleting = new HashSet<string>(toDelete);
        // all code that stays: every .cs in Assets (not in the delete list)
        var staying = Directory.GetFiles("Assets", "*.cs", SearchOption.AllDirectories)
            .Select(f => f.Replace('\\', '/')).Where(f => !deleting.Contains(f) && !f.EndsWith("/BasiliskFinalCleanup.cs")).ToList();
        var stayText = staying.ToDictionary(f => f, f => StripComments(File.ReadAllText(f)));
        var blocked = new List<string>();
        foreach (var s in scripts)
        {
            var names = new List<string> { Path.GetFileNameWithoutExtension(s) };
            foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(
                         StripComments(File.ReadAllText(s)), @"\b(?:class|struct|enum|interface)\s+(\w+)"))
                names.Add(m.Groups[1].Value);
            string hit = null;
            foreach (var n in names.Distinct())
            {
                foreach (var kv in stayText)
                    if (System.Text.RegularExpressions.Regex.IsMatch(kv.Value, @"\b" + System.Text.RegularExpressions.Regex.Escape(n) + @"\b"))
                    { hit = n + " is used in " + kv.Key; break; }
                if (hit != null) break;
            }
            if (hit != null) { blocked.Add(s); kept++; log.AppendLine("  KEEP (referenced by code that stays: " + hit + ") " + s); }
        }
        foreach (var b in blocked) toDelete.Remove(b);
        if (blocked.Count > 0) GuardScripts(toDelete, log, ref kept);   // a kept script may use another one: check again until nothing changes
    }

    static void Consider(string path, HashSet<string> keep, List<string> toDelete, StringBuilder log, ref int kept)
    {
        if (path.EndsWith(".meta")) return;
        if (keep.Contains(path)) { kept++; log.AppendLine("  KEEP (still needed) " + path); }
        else toDelete.Add(path);
    }
}
#endif
