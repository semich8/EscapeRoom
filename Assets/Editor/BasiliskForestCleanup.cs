#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// One-time cleanup of the old forest + intro/fall sequence (previous partner's work) from the Basilisk project.
/// Menu: Tools > Basilisk > Forest Cleanup > 1) Dry run (changes nothing)   /   2) Run cleanup.
///
/// Both commands do the same steps; the dry run does them on a TEMPORARY COPY of the SnakeRoom scene and deletes the copy at the end:
///  1. Checks that "Forest_Zone" and "IntroDirector" exist exactly once in Assets/Scenes/SnakeRoom.unity AND are switched off.
///     Also checks that nothing else in the scene points at them (or at their children) and that none of their children is a prefab instance.
///     If anything is unclear: STOP, nothing is changed.
///  2. Removes both objects (and all their children) from the scene (copy in the dry run, the real scene in "Run cleanup").
///  3. Recomputes the dependencies of the scene WITHOUT them (Unity's AssetDatabase.GetDependencies).
///  4. For each candidate file prints DELETE or KEEP. A file is kept when ANY of these is true:
///       - something that stays still depends on it (scene, SpellBookLectern, SnakeRoom folder, hands, wand, HUD, fonts, XR, other prefabs/scenes),
///       - code that stays refers to its class name (scripts) or to its file name / folder path / shader name (assets, runtime code),
///       - it is on the protected list (MeshBuilder.cs).
///     A kept file also keeps everything it needs.
///  5. Run cleanup only: deletes the DELETE files. Build Settings, player position, XR Rig, lighting, mechanics, spells, HUD, sound: untouched.
/// Git is not touched.
/// </summary>
public static class BasiliskForestCleanup
{
    const string SnakeScene = "Assets/Scenes/SnakeRoom.unity";
    const string TempScene = "Assets/__BasiliskForestSim.unity";
    static readonly string[] SceneObjectsToRemove = { "Forest_Zone", "IntroDirector" };

    // candidates: single files or whole folders (every file inside is still checked)
    static readonly string[] Candidates =
    {
        "Assets/Scripts/Intro/BatFlyby.cs", "Assets/Scripts/Intro/DarkForest.cs", "Assets/Scripts/Intro/FallChute.cs", "Assets/Scripts/Intro/FallSounds.cs",
        "Assets/Scripts/Intro/Flora.cs", "Assets/Scripts/Intro/ForestAmbience.cs", "Assets/Scripts/Intro/ForestMist.cs", "Assets/Scripts/Intro/IntroMusic.cs",
        "Assets/Scripts/Intro/IntroSequence.cs", "Assets/Scripts/Intro/IntroSlideshow.cs", "Assets/Scripts/Intro/Moon.cs",
        "Assets/Scripts/Editor/ForestAssetBaker.cs",
        "Assets/Shaders/ForestLit.shader", "Assets/Shaders/Mist.shader", "Assets/Shaders/SkyGlow.shader",
        "Assets/Materials/Forest", "Assets/Art/Forest", "Assets/Art/Slides", "Assets/Audio/Nature",
        "Assets/Audio/Music/MagicMystery_mfcc_Pixabay.mp3",
    };

    // never deleted, whatever happens (shared infrastructure)
    static readonly string[] Protected =
    {
        "Assets/Scripts/Intro/MeshBuilder.cs",   // used by DevilsSnare.cs (the spell book)
    };

    // everything under these (and everything they use) stays
    static readonly string[] KeepRootFolders =
    {
        "Assets/SnakeRoom", "Assets/Fonts", "Assets/Materials/Wand", "Assets/Materials/UI", "Assets/Materials/Dungeon", "Assets/Art/Hands", "Assets/Art/Wand",
        "Assets/Art/Dungeon", "Assets/Resources", "Assets/TextMesh Pro", "Assets/Settings", "Assets/XR", "Assets/XRI", "Assets/VRTemplateAssets", "Assets/Samples",
        "Assets/Prefabs", "Assets/Scenes",
    };

    [MenuItem("Tools/Basilisk/Forest Cleanup/1) Dry run (changes nothing)")]
    static void DryRun() { Run(false); }

    [MenuItem("Tools/Basilisk/Forest Cleanup/2) Run cleanup")]
    static void Execute()
    {
        if (!EditorUtility.DisplayDialog("Basilisk forest cleanup",
                "This removes Forest_Zone and IntroDirector from the SnakeRoom scene (after checking they are off) and DELETES the old forest/intro files.\n\n" +
                "Run the dry run first and make sure Git is clean (undo = git restore).\nContinue?", "Run", "Cancel"))
            return;
        Run(true);
    }

    static void Run(bool apply)
    {
        var log = new StringBuilder();
        log.AppendLine(apply ? "=== Forest cleanup: APPLY ===" : "=== Forest cleanup: DRY RUN (the real scene is not changed) ===");
        bool copied = false;
        try
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SnakeScene) == null) { Stop(log, SnakeScene + " not found."); return; }
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) { Stop(log, "An open scene has unsaved changes (" + SceneManager.GetSceneAt(i).name + "). Save it, then run again."); return; }

            // 1-3: scene work on the real scene (apply) or on a temporary copy (dry run)
            string target = SnakeScene;
            if (!apply)
            {
                AssetDatabase.DeleteAsset(TempScene);
                if (!AssetDatabase.CopyAsset(SnakeScene, TempScene)) { Stop(log, "Could not make the temporary scene copy."); return; }
                copied = true;
                target = TempScene;
            }
            if (!RemoveFromScene(target, apply, log)) return;

            // 4: keep-set, computed from the scene WITHOUT the forest
            AssetDatabase.SaveAssets();
            var roots = new List<string> { target, "Assets/Prefabs/Dungeon/Puzzle/SpellBookLectern.prefab" };
            foreach (var folder in KeepRootFolders)
                if (AssetDatabase.IsValidFolder(folder))
                    roots.AddRange(AssetDatabase.FindAssets("", new[] { folder }).Select(AssetDatabase.GUIDToAssetPath)
                        .Where(p => !AssetDatabase.IsValidFolder(p) && p != SnakeScene && p != TempScene));
            // every script that is not a candidate also stays (they keep what they serialize)
            var candidateFiles = ExpandCandidates();
            roots.AddRange(Directory.GetFiles("Assets", "*.cs", SearchOption.AllDirectories).Select(f => f.Replace('\\', '/')).Where(f => !candidateFiles.Contains(f)));
            var keep = new HashSet<string>(AssetDatabase.GetDependencies(roots.Distinct().ToArray(), true));
            foreach (var r in roots) keep.Add(r);

            var deleteSet = new List<string>();
            var keptReasons = new Dictionary<string, string>();
            foreach (var f in candidateFiles)
            {
                if (Protected.Contains(f)) keptReasons[f] = "protected shared code";
                else if (keep.Contains(f)) keptReasons[f] = "something that stays still depends on it";
                else deleteSet.Add(f);
            }

            // 5: code checks (class names in all staying code; file names / folders / shader names in runtime code)
            GuardCode(deleteSet, keptReasons, log);

            // a kept file keeps what it needs
            for (bool again = true; again;)
            {
                again = false;
                var needed = new HashSet<string>(AssetDatabase.GetDependencies(keptReasons.Keys.ToArray(), true));
                foreach (var d in deleteSet.Where(needed.Contains).ToList())
                { deleteSet.Remove(d); keptReasons[d] = "needed by a file that is kept"; again = true; }
            }

            long bytes = 0;
            foreach (var f in candidateFiles.OrderBy(x => x))
            {
                if (keptReasons.TryGetValue(f, out var why)) log.AppendLine("  KEEP   " + f + "   (" + why + ")");
                else { log.AppendLine("  DELETE " + f); bytes += new FileInfo(f).Length; }
            }
            log.AppendLine((apply ? "Deleting " : "Would delete ") + deleteSet.Count + " files (" + (bytes / 1048576f).ToString("F1") + " MB). Kept: " + keptReasons.Count + ".");

            if (apply)
            {
                foreach (var f in deleteSet) AssetDatabase.DeleteAsset(f);
                foreach (var dir in new[] { "Assets/Materials/Forest", "Assets/Art/Forest/Textures", "Assets/Art/Forest", "Assets/Art/Slides", "Assets/Audio/Nature", "Assets/Audio/Music" })
                    if (AssetDatabase.IsValidFolder(dir) && AssetDatabase.FindAssets("", new[] { dir }).Length == 0) AssetDatabase.DeleteAsset(dir);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }
            Debug.Log(log.ToString());
            EditorUtility.DisplayDialog(apply ? "Forest cleanup finished" : "Dry run finished",
                (apply ? "Deleted " : "Would delete ") + deleteSet.Count + " files, keep " + keptReasons.Count + ". See the Console.", "OK");
        }
        finally
        {
            if (copied) AssetDatabase.DeleteAsset(TempScene);
        }
    }

    static void Stop(StringBuilder log, string why)
    {
        log.AppendLine("STOPPED, nothing was changed: " + why);
        Debug.LogWarning(log.ToString());
        EditorUtility.DisplayDialog("Forest cleanup stopped", why + "\nNothing was changed.", "OK");
    }

    // ---- scene ---------------------------------------------------------------------------------------------------------------------------

    static bool RemoveFromScene(string path, bool saveIsReal, StringBuilder log)
    {
        Scene scene = SceneManager.GetSceneByPath(path);
        bool openedHere = false;
        if (!scene.IsValid() || !scene.isLoaded) { scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive); openedHere = true; }
        try
        {
            var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject).ToList();
            var roots = new List<GameObject>();
            foreach (var n in SceneObjectsToRemove)
            {
                var found = all.Where(g => g.name == n).ToList();
                if (found.Count != 1) { Stop(log, "\"" + n + "\" was found " + found.Count + " times in the scene (expected 1)."); return false; }
                if (found[0].activeSelf) { Stop(log, "\"" + n + "\" is ACTIVE (switched on) in the scene. It is only removed when it is off."); return false; }
                roots.Add(found[0]);
            }
            var removed = new HashSet<GameObject>(roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject));
            foreach (var g in removed.OrderBy(g => PathOf(g)))
            {
                log.AppendLine("  SCENE-REMOVE " + PathOf(g));
                if (PrefabUtility.IsPartOfPrefabInstance(g)) { Stop(log, "\"" + g.name + "\" is part of a prefab instance. Unclear: nothing removed."); return false; }
            }

            // does anything that stays point at the removed objects?
            foreach (var g in all.Where(x => !removed.Contains(x)))
                foreach (var c in g.GetComponents<Component>())
                {
                    if (c == null || c is Transform) continue;
                    var so = new SerializedObject(c);
                    for (var p = so.GetIterator(); p.NextVisible(true);)
                    {
                        if (p.propertyType != SerializedPropertyType.ObjectReference || p.objectReferenceValue == null) continue;
                        var o = p.objectReferenceValue;
                        var go = o is GameObject gg ? gg : (o as Component) != null ? ((Component)o).gameObject : null;
                        if (go != null && removed.Contains(go))
                        { Stop(log, "\"" + PathOf(g) + "\" (" + c.GetType().Name + "." + p.propertyPath + ") points at \"" + PathOf(go) + "\". Unclear: nothing removed."); return false; }
                    }
                }

            foreach (var r in roots) Object.DestroyImmediate(r);
            EditorSceneManager.SaveScene(scene);
            log.AppendLine("Scene " + (saveIsReal ? path : "(temporary copy)") + ": removed " + removed.Count + " objects, saved.");
            return true;
        }
        finally
        {
            if (openedHere) EditorSceneManager.CloseScene(scene, true);
        }
    }

    static string PathOf(GameObject g)
    {
        var s = g.name;
        for (var t = g.transform.parent; t != null; t = t.parent) s = t.name + "/" + s;
        return s;
    }

    // ---- files ---------------------------------------------------------------------------------------------------------------------------

    static HashSet<string> ExpandCandidates()
    {
        var set = new HashSet<string>();
        foreach (var c in Candidates)
        {
            if (AssetDatabase.IsValidFolder(c))
                foreach (var p in AssetDatabase.FindAssets("", new[] { c }).Select(AssetDatabase.GUIDToAssetPath).Where(p => !AssetDatabase.IsValidFolder(p))) set.Add(p);
            else if (File.Exists(c)) set.Add(c);
        }
        return set;
    }

    static string Strip(string t)
    {
        t = Regex.Replace(t, @"/\*.*?\*/", "", RegexOptions.Singleline);
        return Regex.Replace(t, @"//[^\r\n]*", "");
    }

    static void GuardCode(List<string> deleteSet, Dictionary<string, string> kept, StringBuilder log)
    {
        var all = Directory.GetFiles("Assets", "*.cs", SearchOption.AllDirectories).Select(f => f.Replace('\\', '/'))
            .Where(f => !f.EndsWith("/BasiliskForestCleanup.cs") && !f.EndsWith("/BasiliskFinalCleanup.cs")).ToList();
        for (bool changed = true; changed;)
        {
            changed = false;
            var deleting = new HashSet<string>(deleteSet);
            var staying = all.Where(f => !deleting.Contains(f)).ToDictionary(f => f, f => Strip(File.ReadAllText(f)));
            var runtime = staying.Where(kv => !kv.Key.Contains("/Editor/")).ToList();

            foreach (var f in deleteSet.ToList())
            {
                string hit = null;
                if (f.EndsWith(".cs"))
                {
                    var names = new List<string> { Path.GetFileNameWithoutExtension(f) };
                    names.AddRange(Regex.Matches(Strip(File.ReadAllText(f)), @"\b(?:class|struct|enum|interface)\s+(\w+)").Cast<Match>().Select(m => m.Groups[1].Value));
                    foreach (var n in names.Distinct())
                    {
                        var rx = new Regex(@"\b" + Regex.Escape(n) + @"\b");
                        var h = staying.FirstOrDefault(kv => rx.IsMatch(kv.Value));
                        if (h.Key != null) { hit = n + " is used in " + h.Key; break; }
                    }
                }
                else
                {
                    var needles = new List<string> { Path.GetFileNameWithoutExtension(f), Path.GetFileName(f) };
                    if (f.EndsWith(".shader"))
                    {
                        var m = Regex.Match(File.ReadAllText(f), "Shader\\s+\"([^\"]+)\"");
                        if (m.Success) needles.Add(m.Groups[1].Value);
                    }
                    foreach (var folder in new[] { "Materials/Forest", "Art/Forest", "Art/Slides", "Audio/Nature" })
                        if (f.Contains("Assets/" + folder + "/")) needles.Add(folder);
                    foreach (var n in needles.Distinct())
                    {
                        var h = runtime.FirstOrDefault(kv => kv.Value.Contains(n));
                        if (h.Key != null) { hit = "\"" + n + "\" appears in runtime code " + h.Key; break; }
                    }
                }
                if (hit != null) { deleteSet.Remove(f); kept[f] = "code that stays refers to it: " + hit; changed = true; }
            }
        }
    }
}
#endif
