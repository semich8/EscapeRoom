// GameFlowInstaller.cs - one-time installers (editor only). Menu: Tools > Basilisk > Flow
//   B) Opening menu scene   C1) Intro cutscene scene   C2) Ending scenes (success + fail)   D) Config asset + Build Settings
// Each command is independent and safe to run again: it asks before replacing a scene it built before, and it never touches
// SnakeRoom.unity or any Basilisk-room file. Nothing here uses the book of the Basilisk room.
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class GameFlowInstaller
{
    const string OpeningPath = "Assets/Scenes/Opening.unity";
    const string IntroPath = "Assets/Scenes/Intro_Cutscene.unity";
    const string SuccessPath = "Assets/Scenes/Ending_Success.unity";
    const string FailPath = "Assets/Scenes/Ending_Fail.unity";

    static readonly Color Warm = new Color(1f, 0.78f, 0.4f, 1f);

    // ================================================================ menu commands
    // [INTRO FIX V2] marker: this file contains the "slab not static" fix and the two Intro DEBUG test commands.
    [MenuItem("Tools/Basilisk/Flow/B) Build Opening menu scene")]
    static void BuildOpening()
    {
        if (!Confirm(OpeningPath)) return;
        BuildOpeningScene();
        Save(OpeningPath);
        Debug.Log("[GameFlow B] Opening scene built: " + OpeningPath);
    }

    /// <summary>V8: used by "Install All": rebuilds the Opening scene and the Intro scene from scratch WITHOUT asking (they are generated, never hand-edited) and refreshes the Build Settings.</summary>
    public static void RebuildV8()
    {
        GameFlowKit.EnsureFolder("Assets/Scenes");
        BuildOpeningScene();
        Save(OpeningPath);
        Debug.Log("[GameFlow V8] Opening scene rebuilt: " + OpeningPath);
        BuildIntroScene();
        Save(IntroPath);
        Debug.Log("[GameFlow V8] Intro scene rebuilt: " + IntroPath);
        ConfigAndBuildSettings();
    }

    [MenuItem("Tools/Basilisk/Flow/C1) Build Intro cutscene scene")]
    static void BuildIntro()
    {
        if (!Confirm(IntroPath)) return;
        BuildIntroScene();
        Save(IntroPath);
        Debug.Log("[GameFlow C1] Intro cutscene scene built: " + IntroPath + ". Run D to add it to the Build Settings.");
    }

    [MenuItem("Tools/Basilisk/Flow/C2) Build ending scenes (success + fail)")]
    static void BuildEndings()
    {
        if (!Confirm(SuccessPath) || !Confirm(FailPath)) return;
        BuildEnding(true, SuccessPath);
        BuildEnding(false, FailPath);
        Debug.Log("[GameFlow C2] Ending scenes built. Run D to add them to the Build Settings.");
    }

    [MenuItem("Tools/Basilisk/Flow/D) Config asset + Build Settings")]
    static void ConfigAndBuildSettings()
    {
        GameFlowKit.EnsureFolder(GameFlowKit.Dir + "/Resources");
        GameFlowKit.EnsureFolder(GameFlowKit.Dir + "/Resources/GameFlowAudio");
        string readme = GameFlowKit.Dir + "/Resources/GameFlowAudio/README.txt";
        if (!File.Exists(readme))
            File.WriteAllText(readme, "Put licensed music here: Music_Opening, Music_Intro, Music_Success, Music_Fail (.mp3 / .ogg / .wav). They play in a loop. No file = no music.\n");
        const string cfgPath = GameFlowKit.Dir + "/Resources/GameFlowConfig.asset";
        var cfg = AssetDatabase.LoadAssetAtPath<GameFlowConfig>(cfgPath);
        if (cfg == null) AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<GameFlowConfig>(), cfgPath);
        else if (string.IsNullOrEmpty(cfg.introScene)) { cfg.introScene = "Intro_Cutscene"; EditorUtility.SetDirty(cfg); }

        var wanted = new[] { OpeningPath, IntroPath, "Assets/Scenes/SnakeRoom.unity", SuccessPath, FailPath };
        var list = new List<EditorBuildSettingsScene>();
        foreach (var p in wanted)
            if (File.Exists(p)) list.Add(new EditorBuildSettingsScene(p, true));
            else Debug.LogWarning("[GameFlow D] Scene not found yet (run its installer, then D again): " + p);
        foreach (var s in EditorBuildSettings.scenes)
            if (!System.Array.Exists(wanted, x => x == s.path)) list.Add(s);       // keep anything else (e.g. the partner's room later)
        EditorBuildSettings.scenes = list.ToArray();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[GameFlow D] Build Settings scene list: " + string.Join(", ", list.ConvertAll(s => Path.GetFileNameWithoutExtension(s.path))));
    }

    // ---------------------------------------------------------------- tests
    [MenuItem("Tools/Basilisk/Flow/Test/Open SUCCESS ending scene (preview, no timer)")]
    static void PreviewSuccess() { OpenForPreview(SuccessPath); }

    [MenuItem("Tools/Basilisk/Flow/Test/Open FAIL ending scene (preview, no timer)")]
    static void PreviewFail() { OpenForPreview(FailPath); }

    [MenuItem("Tools/Basilisk/Flow/Test/Open INTRO cutscene scene (preview)")]
    static void PreviewIntro() { OpenForPreview(IntroPath); }

    [MenuItem("Tools/Basilisk/Flow/Test/Intro DEBUG: show the corridor with the wall fully open (Edit mode, do NOT save)")]
    static void IntroDebugEdit()
    {
        OpenForPreview(IntroPath);
        var ic = Object.FindFirstObjectByType<IntroCutsceneController>();
        if (ic == null) { Debug.LogError("[GameFlow] No IntroCutsceneController in the scene. Run C1 first."); return; }
        ic.ShowOpenState();
        Debug.LogWarning("[GameFlow] Intro scene shown with the wall open (Edit mode). This changes the open scene only; do NOT save it (close without saving, or run C1 again).");
    }

    [MenuItem("Tools/Basilisk/Flow/Test/Intro DEBUG: Play the intro scene frozen with the wall open")]
    static void IntroDebugPlay()
    {
        OpenForPreview(IntroPath);
        EditorPrefs.SetBool("GF_IntroDebugOpen", true);          // read once by IntroCutsceneController.Start
        EditorApplication.isPlaying = true;
    }

    [MenuItem("Tools/Basilisk/Flow/Test/Open the Opening scene (then press Play)")]
    static void OpenOpening() { OpenForPreview(OpeningPath); }

    static void OpenForPreview(string path)
    {
        if (!File.Exists(path)) { EditorUtility.DisplayDialog("Flow", path + " does not exist yet. Run its installer first.", "OK"); return; }
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        Debug.Log("[GameFlow] Scene opened. Press Play to watch it (it works on its own: no rooms and no timer are needed; a sample time is shown).");
    }

    [MenuItem("Tools/Basilisk/Flow/Test/Show SUCCESS ending now (during Play)")]
    static void TestSuccess() { if (PlayOnly()) GameFlow.Succeed(); }

    [MenuItem("Tools/Basilisk/Flow/Test/Show FAIL ending now (during Play)")]
    static void TestFail() { if (PlayOnly()) GameFlow.Fail(); }

    [MenuItem("Tools/Basilisk/Flow/Test/Start the game now (skip opening and intro)")]
    static void TestStart() { if (PlayOnly()) GameFlow.StartGame(); }

    [MenuItem("Tools/Basilisk/Flow/Test/Simulate: current room solved")]
    static void TestRoomSolved() { if (PlayOnly()) GameFlow.CompleteCurrentRoom(); }

    [MenuItem("Tools/Basilisk/Flow/Test/Switch: solving the Basilisk room alone WINS (ON/OFF)")]
    static void ToggleWin()
    {
        var cfg = AssetDatabase.LoadAssetAtPath<GameFlowConfig>(GameFlowKit.Dir + "/Resources/GameFlowConfig.asset");
        if (cfg == null) { EditorUtility.DisplayDialog("Flow", "Run D) Config asset + Build Settings first.", "OK"); return; }
        cfg.winWhenListedRoomsDone = !cfg.winWhenListedRoomsDone;
        EditorUtility.SetDirty(cfg);
        AssetDatabase.SaveAssets();
        Debug.Log("[GameFlow] winWhenListedRoomsDone = " + cfg.winWhenListedRoomsDone + (cfg.winWhenListedRoomsDone ? "  (TEST MODE: the Basilisk room alone wins)" : "  (normal)"));
    }

    static bool PlayOnly()
    {
        if (Application.isPlaying) return true;
        EditorUtility.DisplayDialog("Flow test", "Press Play first, then use this command.", "OK");
        return false;
    }

    static bool Confirm(string path)
    {
        if (!File.Exists(path)) return EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
        return EditorUtility.DisplayDialog("Replace scene?", path + " already exists. Build it again from scratch? (Manual changes in it will be lost.)", "Replace", "Cancel")
               && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
    }

    static void Save(string path)
    {
        GameFlowKit.EnsureFolder("Assets/Scenes");
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), path);
        AssetDatabase.SaveAssets();
    }

    static void NewScene() { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); }

    static Light Moon(Transform parent, Color color, float intensity)
    {
        var moon = GameFlowKit.MakeLight("Moonlight", parent, new Vector3(0f, 6f, 0f), LightType.Directional, color, intensity, 10f);
        moon.transform.localEulerAngles = new Vector3(55f, -25f, 0f);
        return moon;
    }

    static Transform Group(string name, Transform parent, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        ((RectTransform)go.transform).sizeDelta = size;
        go.AddComponent<CanvasGroup>();
        return go.transform;
    }

    // ================================================================ B: the opening menu
    static void BuildOpeningScene()
    {
        NewScene();
        var M = GameFlowBuild.MakeMats("GF_Open", new Color(0.62f, 0.62f, 0.72f), Warm);
        GameFlowBuild.Environment(new Color(0.13f, 0.14f, 0.22f), new Color(0.05f, 0.06f, 0.11f), 0.022f);
        var world = new GameObject("World").transform;

        // the great hall: carpet, shelves, columns, moonlit windows
        var tint = new Color(0.62f, 0.62f, 0.72f);
        var hall = GameFlowBuild.Hall(world, "Hall", Vector3.zero, 12f, 14f, 6.5f, M, false);
        var shelfMat = GameFlowKit.Lit("GF_Open_Bookshelf", GameFlowKit.Tex("bookshelf.png"), tint, Vector2.one, 0.2f);
        foreach (float z in new[] { -4.2f, 0f, 4.2f })
        {
            GameFlowKit.Quad("ShelfL", hall.root, new Vector3(-5.99f, 2.5f, z), new Vector3(0f, -90f, 0f), new Vector2(3.4f, 4.6f), shelfMat);
            GameFlowKit.Quad("ShelfR", hall.root, new Vector3(5.99f, 2.5f, z), new Vector3(0f, 90f, 0f), new Vector2(3.4f, 4.6f), shelfMat);
        }
        GameFlowKit.Quad("Carpet", hall.root, new Vector3(0f, 0.012f, -1f), new Vector3(90f, 0f, 0f), new Vector2(2.6f, 12f),
            GameFlowKit.Lit("GF_Open_Carpet", GameFlowKit.Tex("carpet.png"), Color.white, new Vector2(1f, 3f), 0.1f));
        foreach (float z in new[] { -4.6f, 0f, 4.6f })
            foreach (float x in new[] { -4.4f, 4.4f })
            {
                var col = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                col.name = "Column";
                col.transform.SetParent(hall.root, false);
                col.transform.localPosition = new Vector3(x, 3.3f, z);
                col.transform.localScale = new Vector3(0.7f, 3.3f, 0.7f);
                col.GetComponent<MeshRenderer>().sharedMaterial = M.marble;
            }
        var windowMat = GameFlowKit.Unlit("GF_Open_Window", GameFlowKit.Tex("window.png"), new Color(0.55f, 0.65f, 1f));
        var shaftMat = GameFlowKit.Glow("GF_Open_Shaft", GameFlowKit.Tex("shaft.png"), new Color(0.45f, 0.55f, 1f, 0.35f), false);
        foreach (float x in new[] { -3.6f, 0f, 3.6f })
        {
            GameFlowKit.Quad("Window", hall.root, new Vector3(x, 3.4f, 6.98f), Vector3.zero, new Vector2(1.9f, 4.4f), windowMat);
            GameFlowKit.Quad("Shaft", hall.root, new Vector3(x, 2.9f, 5.2f), new Vector3(-8f, 0f, 0f), new Vector2(2.2f, 5.2f), shaftMat);
        }

        // focal point: a slowly turning golden sigil on the floor, floating candles, sparks
        var spin = GameFlowKit.Empty("SigilSpin", world, new Vector3(0f, 0.03f, 0f));
        var sm = spin.gameObject.AddComponent<MagicMotion>();
        sm.bob = Vector3.zero; sm.spinDegreesPerSecond = 6f;
        // the Deathly Hallows sign: thin glowing gold LINES lying on the floor (triangle, circle inside it, vertical line).
        // No texture and no filled surface, so the floor and the carpet stay visible inside the shapes.
        var sign = GameFlowKit.Empty("DeathlyHallowsSign", spin, Vector3.zero);
        sign.localEulerAngles = new Vector3(90f, 0f, 0f);
        GameFlowBuild.HallowsSign(sign, 1.62f);
        var candleRing = GameFlowBuild.Candles(world, Vector3.zero, 18, 2.3f, M);
        // the one candle that floats between the player and the title (dead centre of the view) is removed; the others stay
        var eye = new Vector3(0f, 1.6f, -4.6f);
        for (int i = candleRing.childCount - 1; i >= 0; i--)
        {
            var cd = candleRing.GetChild(i);
            var rel = cd.position - eye;
            if (cd.position.z < 0.5f && Mathf.Abs(Mathf.Atan2(rel.x, rel.z) * Mathf.Rad2Deg) < 8f)
            {
                Debug.Log("[GameFlow B] removed the candle in front of the title: " + cd.name + " at " + cd.position);
                Object.DestroyImmediate(cd.gameObject);
            }
        }
        // V8: candles that hang in front of the TITLE (seen from the player's eye, through the title's rectangle: 8 m wide, from 2.2 to 3.9 m high on the title plane) are LOWERED until they
        // appear below the letters. They are moved, not removed, so the room keeps its candles; nothing stays behind or between the letters (the last letters of the word "האסור" included).
        int lowered = 0;
        for (int i = 0; i < candleRing.childCount; i++)
        {
            var cd = candleRing.GetChild(i);
            var rel = cd.position - eye;
            if (rel.z <= 0.1f) continue;
            float sc = (0.5f - eye.z) / rel.z;                               // the title plane is z = 0.5
            float hx = eye.x + rel.x * sc, hy = eye.y + rel.y * sc;
            if (Mathf.Abs(hx) < 4.0f && hy > 2.15f && hy < 3.9f)
            {
                float newY = Mathf.Max(1.0f, eye.y + (1.95f - eye.y) / sc);   // its picture ends 5 cm under the letters' lower edge
                var pos = cd.position; pos.y = newY; cd.position = pos;
                lowered++;
            }
        }
        Debug.Log("[GameFlow B V8] candles lowered out of the title's way: " + lowered);
        Moon(world, new Color(0.55f, 0.65f, 1f), 0.5f);
        var center = GameFlowKit.MakeLight("CenterLight", world, new Vector3(0f, 1.7f, 0f), LightType.Point, new Color(1f, 0.74f, 0.42f), 2.2f, 7f);
        var cm = center.gameObject.AddComponent<MagicMotion>();
        cm.bob = Vector3.zero; cm.flickerLight = center; cm.flickerAmount = 0.08f;
        GameFlowKit.MakeLight("HallFill", world, new Vector3(0f, 3.4f, -1f), LightType.Point, new Color(1f, 0.82f, 0.55f), 1.0f, 9f);
        var moteColor = new Color(1f, 0.85f, 0.5f, 0.55f);
        GameFlowKit.Particles("DustMotes", world, new Vector3(0f, 3f, 0f), M.mote, 10f, 9f, 0.08f, 0.06f, moteColor, new Vector3(10f, 5f, 12f));
        GameFlowKit.Particles("SigilSparks", world, new Vector3(0f, 0.1f, 0f), M.mote, 12f, 3.5f, 0.35f, 0.045f, moteColor, Vector3.zero, -0.02f, true, 0, 25f)
            .transform.localEulerAngles = new Vector3(-90f, 0f, 0f);

        GameFlowBuild.PlayerAndPlumbing(new Vector3(0f, 0f, -4.6f));

        // ---- UI (kept well inside the field of view: panels about 2 m away, 25 degrees to each side)
        var ui = GameFlowKit.Empty("UI", world, Vector3.zero);
        var titleGo = new GameObject("Title");
        titleGo.transform.SetParent(ui, false);
        titleGo.transform.localPosition = new Vector3(0f, 3.0f, 0.5f);
        var title = titleGo.AddComponent<TextMeshPro>();
        var font = GameFlowKit.Load<TMP_FontAsset>(GameFlowKit.FontBold);
        if (font != null) title.font = font;
        title.isRightToLeftText = true;
        title.text = "הוגוורטס: האגף האסור";
        title.fontSize = 7f;
        title.alignment = TextAlignmentOptions.Center;
        title.color = GameFlowKit.Gold;
        title.rectTransform.sizeDelta = new Vector2(11f, 1.6f);
        title.textWrappingMode = TextWrappingModes.NoWrap;

        var story = GameFlowKit.WorldCanvas("StoryCanvas", ui, new Vector3(-0.95f, 1.3f, -2.6f), new Vector3(0f, -25f, 0f), new Vector2(900f, 640f), 0.95f);
        GameFlowKit.FramedPanel("Panel", story.transform, new Vector2(900f, 640f), Vector2.zero);
        GameFlowKit.Text("Heading", story.transform, "המשימה", 62f, GameFlowKit.Gold, new Vector2(800f, 100f), new Vector2(0f, 230f), true);
        GameFlowKit.Text("Body", story.transform,
            "במהלך שיטוט לילי בהוגוורטס גיליתם מעבר סודי שלא הכרתם. ברגע שנכנסתם, המעבר ננעל מאחוריכם.\n\nלרשותכם שרביט ועשר דקות למצוא דרך חזרה.",
            44f, new Color(0.96f, 0.93f, 0.86f), new Vector2(810f, 440f), new Vector2(0f, -40f));

        var ctrl = GameFlowKit.WorldCanvas("ControlsCanvas", ui, new Vector3(0.95f, 1.3f, -2.6f), new Vector3(0f, 25f, 0f), new Vector2(900f, 640f), 0.95f);
        GameFlowKit.FramedPanel("Panel", ctrl.transform, new Vector2(900f, 640f), Vector2.zero);
        GameFlowKit.Text("Heading", ctrl.transform, "בקרים", 62f, GameFlowKit.Gold, new Vector2(800f, 100f), new Vector2(0f, 240f), true);
        GameFlowKit.Text("Rows", ctrl.transform,
            "תנועה – הסטיק השמאלי\nסיבוב – הסטיק הימני\nאחיזה – כפתור האחיזה בצד הבקר\n" +
            "לחשים – B פותח את הגלגל, הסטיק הימני בוחר, ההדק מפעיל\nטלפורטציה – דחיפת הסטיק הימני קדימה, כיוון אל משטח זוהר ושחרור",
            38f, new Color(0.96f, 0.93f, 0.86f), new Vector2(820f, 440f), new Vector2(0f, -30f), false, TextAlignmentOptions.Right);

        var start = GameFlowKit.WorldCanvas("StartCanvas", ui, new Vector3(0f, 1.3f, -2.5f), new Vector3(10f, 0f, 0f), new Vector2(700f, 220f), 0.8f);
        var btn = GameFlowKit.MakeButton("StartButton", start.transform, "התחל משחק", new Vector2(560f, 150f), Vector2.zero, 84f);
        var box = btn.gameObject.AddComponent<BoxCollider>();
        box.size = new Vector3(560f, 150f, 20f);

        var ctl = world.gameObject.AddComponent<OpeningSceneController>();
        ctl.startButton = btn;
        ctl.canvases = new[] { story, ctrl, start };
        ctl.menuObjects = new[] { titleGo, story.gameObject, ctrl.gameObject, start.gameObject };
        ctl.audioParent = world;
    }

    // ================================================================ C1: the intro cutscene scene (all around the player, no screen)
    // Story told by the world: a moonlit corridor, a part of the stone wall slides aside and shows a secret passage whose torches
    // light up one by one; fade to black; the player is inside the passage and the wall slides shut behind them and locks.
    // The sequence is played by IntroCutsceneController (a timeline in code). No signs, no book, no text.
    // The "Performance" URP asset (Low quality / Quest) switches additional lights OFF, so torches are lit with glowing quads.
    static Transform TorchWithGlow(Transform parent, Vector3 pos, float side, GameFlowBuild.Mats M, Material poolWall, Material poolFloor, float wallSize, float floorSize)
    {
        GameFlowBuild.Torch(parent, pos, M, 0f, Warm);
        var t = parent.GetChild(parent.childCount - 1);
        float inward = -side;
        var glow = GameFlowKit.Empty("Glow", t, Vector3.zero);
        GameFlowKit.Quad("WallPool", glow, new Vector3(inward * 0.12f, 0.15f, 0f), new Vector3(0f, side * 90f, 0f), new Vector2(wallSize, wallSize), poolWall);
        GameFlowKit.Quad("FloorPool", glow, new Vector3(inward * 1.2f, -pos.y + 0.04f, 0f), new Vector3(90f, 0f, 0f), new Vector2(floorSize, floorSize), poolFloor);
        return t;
    }

    // ---------------------------------------------------------------- V8: the new intro (a lobby-like corridor, a stone slab that closes behind the player)
    const string LobbyMatDir = "Assets/SnakeRoom/Materials/Stage16/";

    /// <summary>A private copy of one of the Basilisk lobby's own materials (same shader, texture, colour), with a tiling that fits a long corridor wall. Falls back to the given material.</summary>
    static Material LobbyCopy(string srcName, string newName, Vector2 tiling, Material fallback)
    {
        var src = AssetDatabase.LoadAssetAtPath<Material>(LobbyMatDir + srcName + ".mat");
        if (src == null) { Debug.LogWarning("[GameFlow C1 V8] The lobby material " + srcName + " was not found; a similar one is used."); return fallback; }
        GameFlowKit.EnsureFolder(GameFlowKit.Dir + "/Materials");
        string path = GameFlowKit.Dir + "/Materials/" + newName + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(src); AssetDatabase.CreateAsset(m, path); }
        else { m.shader = src.shader; m.CopyPropertiesFromMaterial(src); }
        string tex = m.HasProperty("_BaseMap") ? "_BaseMap" : (m.HasProperty("_MainTex") ? "_MainTex" : null);
        if (tex != null) m.SetTextureScale(tex, tiling);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material LobbyMat(string name, Material fallback)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(LobbyMatDir + name + ".mat");
        if (m == null) { Debug.LogWarning("[GameFlow C1 V9] The lobby material " + name + " was not found in " + LobbyMatDir + "; a similar one is used."); return fallback; }
        return m;
    }

    /// <summary>
    /// V9: the intro = a replica of the REAL entrance lobby of the Basilisk room, built with the lobby's own builder helpers (SrBuild.Slab / Quad) and its own materials,
    /// with the same measurements read from the Basilisk scene: interior width 3.2 m (x -1.6..1.6), height 3.0 m, length 5.3 m (z 0..5.3 here = -13.6..-8.3 there), torches at
    /// (-1.25, 1.9, 1.2) and (1.25, 1.9, 3.4), banners at x +-1.54 / z 2.3, ceiling beams at z 1.4 and 3.6, wall ribs at z 0.5 / 2.4 / 4.3, doorway 2.4 x 2.6 with a white stone frame.
    /// The front doorway leads (as in the real lobby) into darkness; the back doorway is the passage the player came from: a stone door falls from a slot in the ceiling and closes it.
    /// The camera is moved by a real AnimationClip on the wrapper "IntroCameraRig" (parent of the XR rig).
    /// </summary>
    static void BuildIntroScene()
    {
        foreach (var old in new[] { GameFlowKit.Dir + "/Animation/Intro_Cutscene.anim", GameFlowKit.Dir + "/Animation/Intro_Cutscene.controller" })
            if (AssetDatabase.LoadAssetAtPath<Object>(old) != null) AssetDatabase.DeleteAsset(old);

        Debug.Log("[GameFlow C1 V9] Building the NEW intro scene (a replica of the real lobby, an animated camera, a falling stone door).");
        NewScene();
        var M = GameFlowBuild.MakeMats("GF_Intro", new Color(0.88f, 0.86f, 0.95f), Warm);
        GameFlowBuild.Environment(new Color(0.02f, 0.02f, 0.03f), Color.black, 0.0f);
        var world = new GameObject("World").transform;

        var stoneA = LobbyMat("LobbyStoneA", M.stoneSide);
        var stoneC = LobbyMat("LobbyStoneC", M.stoneEnd);
        var ceil = LobbyMat("LobbyCeiling", M.ceiling);
        var board = LobbyMat("LobbyBoard", M.floor);
        var iron = LobbyMat("LobbyIron", M.dark);
        var banner = LobbyMat("LobbyBanner", M.door);
        var flameM = LobbyMat("LobbyFlame", M.flame);
        var haloHi = LobbyMat("LobbyHaloHi", M.flame);
        var haloLo = LobbyMat("LobbyHaloLo", M.flame);
        var poolHi = LobbyMat("LobbyPoolHi", M.flame);
        var poolLo = LobbyMat("LobbyPoolLo", M.flame);
        var fog = LobbyMat("LobbyFog", M.dark);
        var voidMat = LobbyCopy("LobbyIron", "GF_Intro_V9_Void", Vector2.one, M.dark);
        if (voidMat != null && voidMat.HasProperty("_BaseColor")) { voidMat.SetColor("_BaseColor", new Color(0.004f, 0.004f, 0.006f, 1f)); EditorUtility.SetDirty(voidMat); }

        const float X = 1.6f, H = 3.0f, Len = 5.3f, HW = 1.2f, DOOR_H = 2.6f;           // the real lobby's numbers (see above)
        var t3 = new Vector2(3f, 3f);
        float zc = Len * 0.5f;
        var hall = GameFlowKit.Empty("Corridor", world, Vector3.zero);

        // the shell (same pieces, thicknesses and texture sizes as the real lobby)
        SrBuild.Slab(hall, "Floor", new Vector3(0, -0.1f, zc), new Vector3(2 * X, 0.2f, Len), board, t3, true, false);
        SrBuild.Slab(hall, "Ceiling", new Vector3(0, H + 0.1f, zc), new Vector3(2 * X + 0.6f, 0.2f, Len + 0.3f), ceil, t3);
        SrBuild.Slab(hall, "WallL", new Vector3(-X - 0.15f, H * 0.5f, zc), new Vector3(0.3f, H, Len + 0.3f), stoneA, t3);
        SrBuild.Slab(hall, "WallR", new Vector3(X + 0.15f, H * 0.5f, zc), new Vector3(0.3f, H, Len + 0.3f), stoneA, t3);
        float pw = X - HW;
        // front (leads into the Basilisk room's dark): panels + frame exactly as in the lobby
        SrBuild.Slab(hall, "FrontPanelL", new Vector3(-(HW + pw * 0.5f), H * 0.5f, Len + 0.05f), new Vector3(pw, H, 0.1f), stoneC, t3, false);
        SrBuild.Slab(hall, "FrontPanelR", new Vector3((HW + pw * 0.5f), H * 0.5f, Len + 0.05f), new Vector3(pw, H, 0.1f), stoneC, t3, false);
        SrBuild.Slab(hall, "FrontPanelTop", new Vector3(0, DOOR_H + (H - DOOR_H) * 0.5f, Len + 0.05f), new Vector3(2 * HW, H - DOOR_H, 0.1f), stoneC, t3, false);
        SrBuild.Slab(hall, "DoorPostL", new Vector3(-HW - 0.3f, DOOR_H * 0.5f, Len - 0.3f), new Vector3(0.6f, DOOR_H, 0.6f), stoneC, t3);
        SrBuild.Slab(hall, "DoorPostR", new Vector3(HW + 0.3f, DOOR_H * 0.5f, Len - 0.3f), new Vector3(0.6f, DOOR_H, 0.6f), stoneC, t3);
        SrBuild.Slab(hall, "DoorLintel", new Vector3(0, DOOR_H + 0.25f, Len - 0.3f), new Vector3(2 * HW + 1.2f, 0.5f, 0.6f), stoneA, t3);
        SrBuild.Quad(hall, "FrontVoid", new Vector3(0, 1.5f, Len + 0.6f), Vector3.zero, new Vector2(3.4f, 3.2f), voidMat);
        // back: the same doorway, mirrored (the passage the player came from)
        SrBuild.Slab(hall, "BackPanelL", new Vector3(-(HW + pw * 0.5f) - 0.15f, H * 0.5f, -0.15f), new Vector3(pw + 0.3f, H, 0.3f), stoneC, t3);
        SrBuild.Slab(hall, "BackPanelR", new Vector3((HW + pw * 0.5f) + 0.15f, H * 0.5f, -0.15f), new Vector3(pw + 0.3f, H, 0.3f), stoneC, t3);
        SrBuild.Slab(hall, "BackPanelTop", new Vector3(0, DOOR_H + (H - DOOR_H) * 0.5f, -0.15f), new Vector3(2 * HW, H - DOOR_H, 0.3f), stoneC, t3);
        SrBuild.Slab(hall, "BackPostL", new Vector3(-HW - 0.3f, DOOR_H * 0.5f, 0.3f), new Vector3(0.6f, DOOR_H, 0.6f), stoneC, t3);
        SrBuild.Slab(hall, "BackPostR", new Vector3(HW + 0.3f, DOOR_H * 0.5f, 0.3f), new Vector3(0.6f, DOOR_H, 0.6f), stoneC, t3);
        SrBuild.Slab(hall, "BackLintel", new Vector3(0, DOOR_H + 0.25f, 0.3f), new Vector3(2 * HW + 1.2f, 0.5f, 0.6f), stoneA, t3);
        SrBuild.Quad(hall, "BackVoid", new Vector3(0, 1.4f, -0.9f), new Vector3(0, 180, 0), new Vector2(3.4f, 3.2f), voidMat);
        foreach (float bz in new[] { 1.4f, 3.6f })
            SrBuild.Slab(hall, "Beam", new Vector3(0, H - 0.25f, bz), new Vector3(2 * X, 0.5f, 0.5f), stoneA, t3, false);
        foreach (float sx in new[] { -1f, 1f })
            foreach (float rz in new[] { 0.5f, 2.4f, 4.3f })
                SrBuild.Slab(hall, "Rib", new Vector3(sx * (X - 0.15f), H * 0.5f, rz), new Vector3(0.3f, H, 0.5f), stoneC, t3, false);
        foreach (float sx in new[] { -1f, 1f })
            SrBuild.Slab(hall, "Banner", new Vector3(sx * (X - 0.06f), 2.1f, 2.3f), new Vector3(0.05f, 1.9f, 0.8f), banner, new Vector2(1.2f, 1.2f), false, false);

        // two torches, as in the lobby (a bracket and a cup stay; the flame, halo and floor pool form a group that goes out)
        var flames = new List<Transform>();
        var torchGroups = new List<GameObject>();
        foreach (var tp in new[] { new Vector3(-(X - 0.35f), 1.9f, 1.2f), new Vector3(X - 0.35f, 1.9f, 3.4f) })
        {
            float side = Mathf.Sign(tp.x);
            SrBuild.Slab(hall, "Bracket", tp + new Vector3(-side * 0.12f, -0.25f, 0), new Vector3(0.1f, 0.5f, 0.1f), iron, new Vector2(1, 1), false, false);
            SrBuild.Slab(hall, "Cup", tp, new Vector3(0.22f, 0.14f, 0.22f), iron, new Vector2(1, 1), false, false);
            var grp = GameFlowKit.Empty("TorchLight", hall, Vector3.zero);
            Vector3 fp = tp + Vector3.up * 0.38f;
            flames.Add(SrBuild.Quad(grp, "Flame", fp, new Vector3(0, 0, 0), new Vector2(0.4f, 0.75f), flameM));
            flames.Add(SrBuild.Quad(grp, "Flame", fp, new Vector3(0, 90, 0), new Vector2(0.4f, 0.75f), flameM));
            SrBuild.Quad(grp, "Halo", fp + new Vector3(-side * 0.3f, 0, 0), new Vector3(0, 90, 0), new Vector2(3.2f, 3.2f), side < 0 ? haloHi : haloLo);
            SrBuild.Quad(grp, "Pool", new Vector3(tp.x - side * 0.9f, 0.015f, tp.z), new Vector3(90, 0, 0), new Vector2(3.4f, 3.4f), side < 0 ? poolHi : poolLo);
            torchGroups.Add(grp.gameObject);
        }
        for (int i = 0; i < 5; i++)
            SrBuild.Quad(hall, "Fog" + i, new Vector3(0, H * 0.5f, 0.6f + i * 0.9f), Vector3.zero, new Vector2(2 * X - 0.1f, H - 0.1f), fog);
        var fx = hall.gameObject.AddComponent<SnakeRoomMagicCorridorFx>();
        fx.lights = new Light[0]; fx.crystals = new Transform[0]; fx.orbs = new Transform[0]; fx.flames = flames.ToArray(); fx.spinners = new Transform[0];

        // the stone door: 2.44 wide, 2.7 high, 0.22 thick, inside the back doorway (between the stone posts); RAISED it hangs in the ceiling (hidden by the ceiling slab),
        // a dark slot in the ceiling shows where it comes from. Its straps are plain boxes. The clip drops it.
        const float slabC = 1.34f, slabUp = 2.75f;
        var slab = SrBuild.Slab(hall, "StoneSlab", new Vector3(0, slabC + slabUp, 0.28f), new Vector3(2 * HW + 0.04f, 2.7f, 0.22f), stoneC, new Vector2(1.5f, 1.5f), true, false);
        GameObjectUtility.SetStaticEditorFlags(slab.gameObject, 0);
        foreach (float sy in new[] { -0.85f, 0.2f, 1.1f })
            SrBuild.Slab(slab, "Strap", new Vector3(0, sy, 0.125f), new Vector3(2.3f, 0.1f, 0.04f), iron, new Vector2(1, 1), false, false);
        SrBuild.Slab(hall, "CeilingSlot", new Vector3(0, H - 0.012f, 0.28f), new Vector3(2.5f, 0.024f, 0.36f), voidMat, new Vector2(1, 1), false, false);
        var doorway = GameFlowKit.Empty("DoorwayPoint", world, new Vector3(0f, 1.4f, 0.25f));

        // dust for the slam
        var dust = GameFlowKit.Particles("SlabDust", world, new Vector3(0f, 0.3f, 0.8f), M.mote, 0f, 2.4f, 0.5f, 0.55f, new Color(0.72f, 0.68f, 0.62f, 0.4f), new Vector3(2.4f, 0.2f, 0.3f), -0.02f, false, 50);
        dust.gameObject.SetActive(false);

        // the player: the XR rig stands at the lobby's own spawn point (0.8 m from the back wall, looking along +z), inside the animated wrapper
        GameFlowBuild.PlayerAndPlumbing(new Vector3(0f, 0f, 0.8f));
        Camera cam = null;
        foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { if (cam == null || c.CompareTag("MainCamera")) cam = c; }
        var wrap = GameFlowKit.Empty("IntroCameraRig", world, new Vector3(0f, 0f, 0.8f));
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.transform.root.SetParent(wrap, true);
        }
        else Debug.LogError("[GameFlow C1 V9] No camera was found in the intro scene: the rig could not be placed in the animated wrapper.");

        // ---- the animation: ONE clip on the scene's root ("World"): the camera wrapper (position, yaw, pitch, roll) and the falling door
        var clip = GameFlowKit.NewClip("Intro_Cutscene");
        const float Length = 7.5f;
        var T = typeof(Transform);
        GameFlowKit.Curve(clip, world, wrap, T, "m_LocalPosition.x", 0f, 0f, Length, 0f);
        GameFlowKit.Curve(clip, world, wrap, T, "m_LocalPosition.z", 0f, 0.8f, 0.6f, 1.25f, 1.5f, 2.1f, 2.5f, 2.95f, 3.1f, 3.0f, Length, 3.0f);
        // y: head bob while walking (lowest at each footfall), a small drop at the flinch, then the shake of the slam
        var yk = new List<float> { 0f, 0f };
        for (int k = 0; k < 4; k++) { float ts = 0.45f + k * 0.55f; yk.Add(ts - 0.2f); yk.Add(0.012f); yk.Add(ts); yk.Add(-0.022f); }
        yk.AddRange(new[] { 2.6f, 0f, 2.9f, 0f, 3.05f, -0.05f, 3.4f, -0.01f, 4.0f, 0f, 4.9f, 0f, 4.94f, -0.05f, 4.99f, 0.03f, 5.05f, -0.025f, 5.12f, 0.015f, 5.2f, 0f, Length, 0f });
        GameFlowKit.Curve(clip, world, wrap, T, "m_LocalPosition.y", yk.ToArray());
        GameFlowKit.Curve(clip, world, wrap, T, "localEulerAnglesRaw.y", 0f, 0f, 2.9f, 0f, 3.4f, 100f, 3.85f, 184f, 4.15f, 180f, Length, 180f);
        GameFlowKit.Curve(clip, world, wrap, T, "localEulerAnglesRaw.x", 0f, 0f, 2.85f, 0f, 3.05f, 5f, 3.4f, 0f, 3.95f, -7f, 4.9f, -2f, 5.0f, 3f, 5.4f, 0f, Length, 0f);
        GameFlowKit.Curve(clip, world, wrap, T, "localEulerAnglesRaw.z", 0f, 0f, 2.5f, 0f, 2.6f, 0.4f, 2.7f, -0.4f, 2.8f, 0.3f, 2.9f, 0f, 4.9f, 0f, 4.94f, 1.6f, 5.0f, -1.4f, 5.07f, 1.0f, 5.15f, -0.6f, 5.25f, 0.2f, 5.4f, 0f, Length, 0f);
        // the door: hangs up until 4.1 s, then falls like a heavy stone (free fall: distance grows with the square of the time), lands at 4.9 s, a tiny bounce
        GameFlowKit.Curve(clip, world, slab, T, "m_LocalPosition.y", 0f, slabC + slabUp, 4.1f, slabC + slabUp, 4.3f, slabC + slabUp * 0.9375f, 4.5f, slabC + slabUp * 0.75f, 4.7f, slabC + slabUp * 0.4375f, 4.9f, slabC, 4.95f, slabC + 0.03f, 5.03f, slabC, Length, slabC);
        GameFlowKit.FinishClip(clip, Length, "OnCutsceneEnd");
        var ctrl = GameFlowKit.NewController("Intro_Cutscene", clip, true);
        var anim = world.gameObject.AddComponent<Animator>();
        anim.runtimeAnimatorController = ctrl;
        anim.applyRootMotion = false;

        var ic = world.gameObject.AddComponent<IntroCutsceneController>();
        ic.audioParent = world;
        ic.cameraRig = wrap;
        ic.slab = slab;
        ic.doorwayPoint = doorway;
        ic.torchObjects = torchGroups.ToArray();
        ic.dust = dust.gameObject;
        ic.length = Length;
        Debug.Log("[GameFlow C1 V9] Intro built: a " + (2 * X).ToString("0.0") + " x " + H.ToString("0.0") + " x " + Len.ToString("0.0") + " m copy of the real lobby, 2 torches, stone door above the back doorway, camera wrapper at z 0.8, clip " + Length + " s.");
    }

    /// <summary>The time row of the success ending: the words (right-to-left) and, separately, the digits M:SS (left-to-right),
    /// so that the digits are never reversed. The controller fills the digits and hides the row when there is no real run.</summary>
    static TextMeshProUGUI MakeTimeRow(Transform canvas, out TextMeshProUGUI label)
    {
        label = GameFlowKit.Text("TimeLabel", canvas, "זמן שנותר:", 66f, GameFlowKit.Gold, new Vector2(380f, 90f), new Vector2(120f, -70f), true, TextAlignmentOptions.Right);
        var value = GameFlowKit.Text("Time", canvas, "3:34", 66f, GameFlowKit.Gold, new Vector2(240f, 90f), new Vector2(-150f, -70f), true, TextAlignmentOptions.Right);
        value.isRightToLeftText = false;
        value.textWrappingMode = TextWrappingModes.NoWrap;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        return value;
    }

    [MenuItem("Tools/Basilisk/Flow/Fix) Endings: remove ice symbols + fix the time row")]
    static void FixEndings()
    {
        if (!EditorUtility.DisplayDialog("Fix the ending scenes",
            "Opens Ending_Success and Ending_Fail one after the other, deletes the ice-flake runes (RuneGold / RuneRed and their holders) and, in the success scene, replaces the time text with a separate label and a left-to-right M:SS value. Nothing else is changed. Continue?", "Fix", "Cancel")) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        foreach (var path in new[] { SuccessPath, FailPath })
        {
            if (!File.Exists(path)) { Debug.LogWarning("[GameFlow Fix] missing: " + path); continue; }
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            int removed = 0;
            var doomed = new List<GameObject>();
            foreach (var root in scene.GetRootGameObjects()) CollectRunes(root.transform, doomed);
            foreach (var g in doomed) if (g != null) { Object.DestroyImmediate(g); removed++; }
            Debug.Log("[GameFlow Fix] " + path + ": removed " + removed + " rune objects");
            if (path == SuccessPath)
            {
                var ctl = Object.FindFirstObjectByType<EndingSceneController>();
                Transform parent = null;
                foreach (var t in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (t.gameObject.name == "Time" || t.gameObject.name == "TimeLabel") { parent = t.transform.parent; Object.DestroyImmediate(t.gameObject); }
                if (parent != null && ctl != null)
                {
                    TextMeshProUGUI label;
                    ctl.timeText = MakeTimeRow(parent, out label);
                    ctl.timeLabel = label;
                    EditorUtility.SetDirty(ctl);
                    Debug.Log("[GameFlow Fix] time row rebuilt (label + left-to-right digits)");
                }
                else Debug.LogWarning("[GameFlow Fix] could not find the time text in " + path);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        AssetDatabase.SaveAssets();
    }

    static void CollectRunes(Transform t, List<GameObject> list)
    {
        if (t.name == "RuneGold" || t.name == "RuneRed" || t.name.EndsWith("_Runes")) { list.Add(t.gameObject); return; }
        foreach (Transform c in t) CollectRunes(c, list);
    }

    // ================================================================ C2: endings
    static void BuildEnding(bool success, string path)
    {
        NewScene();
        var M = GameFlowBuild.MakeMats(success ? "GF_Win" : "GF_Fail",
            success ? new Color(0.85f, 0.78f, 0.68f) : new Color(0.45f, 0.42f, 0.55f),
            success ? Warm : new Color(0.6f, 0.5f, 1f, 1f));
        if (success) GameFlowBuild.Environment(new Color(0.22f, 0.18f, 0.16f), new Color(0.35f, 0.26f, 0.18f), 0.012f);
        else GameFlowBuild.Environment(new Color(0.06f, 0.05f, 0.1f), new Color(0.04f, 0.03f, 0.08f), 0.03f);
        var world = new GameObject("World").transform;

        const float W = 8f, L = 14f, H = 6f, Op = 3.2f;
        var hall = GameFlowBuild.Hall(world, "Hall", Vector3.zero, W, L, H, M, true, Op, false);   // no runes on the gate
        GameFlowBuild.Torches(hall, W, L, M, 3.5f, 7f, success ? 1.4f : 0.9f, success ? new Color(1f, 0.72f, 0.4f) : new Color(0.6f, 0.45f, 1f));
        var candles = GameFlowBuild.Candles(world, new Vector3(0f, 0f, -1f), success ? 12 : 14, 2.4f, M, 2.2f);

        Light beyondLight, dawnLight = null;
        GameObject sunGlow = null, shaft = null;
        var beyond = GameFlowBuild.Beyond(world, new Vector3(0f, 0f, L / 2f), 8f, 14f, M, success);
        if (success)
        {
            sunGlow = GameFlowKit.Quad("SunGlow", world, new Vector3(0f, 3.0f, L / 2f + 20f), Vector3.zero, new Vector2(30f, 22f),
                GameFlowKit.Glow("GF_Win_Sun", GameFlowKit.Tex("glow.png"), new Color(1f, 0.85f, 0.55f, 1f), false));
            sunGlow.SetActive(false);
            shaft = GameFlowKit.Quad("GateShaft", world, new Vector3(0f, 2.6f, L / 2f - 3.2f), new Vector3(-6f, 0f, 0f), new Vector2(4.2f, 6f), M.shaft);
            shaft.SetActive(false);
            beyondLight = GameFlowKit.MakeLight("BeyondLight", world, new Vector3(0f, 2.5f, L / 2f + 1.5f), LightType.Point, new Color(1f, 0.85f, 0.6f), 0f, 14f);
            dawnLight = GameFlowKit.MakeLight("DawnLight", world, new Vector3(0f, 5f, L / 2f + 4f), LightType.Directional, new Color(1f, 0.8f, 0.55f), 0f, 10f);
            dawnLight.transform.localEulerAngles = new Vector3(8f, 180f, 0f);          // low sun shining into the hall
            Moon(world, new Color(0.4f, 0.45f, 0.8f), 0.2f);
        }
        else
        {
            beyondLight = GameFlowKit.MakeLight("LastLight", world, new Vector3(0f, 2.5f, L / 2f + 1.5f), LightType.Point, new Color(0.6f, 0.4f, 1f), 3f, 10f);
            Moon(world, new Color(0.45f, 0.45f, 0.85f), 0.22f);
        }
        var fill = GameFlowKit.MakeLight("HallFill", world, new Vector3(0f, 3.5f, -1f), LightType.Point,
            success ? new Color(1f, 0.82f, 0.55f) : new Color(0.45f, 0.38f, 0.8f), success ? 1.0f : 0.8f, 9f);
        var motes = success ? new Color(1f, 0.88f, 0.55f, 0.6f) : new Color(0.6f, 0.45f, 1f, 0.35f);
        GameFlowKit.Particles("Motes", world, new Vector3(0f, 3f, 0f), M.mote, success ? 14f : 7f, 9f, 0.1f, 0.06f, motes, new Vector3(7f, 5f, 12f));
        GameObject burstGo = null;
        if (success)
        {
            var burst = GameFlowKit.Particles("GoldBurst", world, new Vector3(0f, 1.8f, L / 2f - 0.5f), M.mote, 0f, 3f, 2.6f, 0.07f, new Color(1f, 0.9f, 0.6f, 0.9f), Vector3.zero, -0.03f, false, 90, 85f);
            burst.transform.localEulerAngles = new Vector3(-180f, 0f, 0f);       // toward the player
            burst.gameObject.SetActive(false);
            burstGo = burst.gameObject;
        }
        else
        {
            GameFlowKit.Particles("DarkHaze", world, new Vector3(0f, 1.2f, 0f), GameFlowKit.Glow("GF_Fail_Haze", GameFlowKit.Tex("glow.png"), Color.white, true),
                3f, 9f, 0.12f, 1.4f, new Color(0.35f, 0.2f, 0.6f, 0.16f), new Vector3(7f, 1.5f, 11f));
        }

        GameFlowBuild.PlayerAndPlumbing(new Vector3(0f, 0f, -4.8f));

        // --- the panel: appears only after the cinematic part
        var canvas = GameFlowKit.WorldCanvas("EndingCanvas", world, new Vector3(0f, 1.75f, -2.6f), Vector3.zero, new Vector2(1200f, 760f), 1.5f);
        GameFlowKit.FramedPanel("Panel", canvas.transform, new Vector2(1200f, 760f), Vector2.zero);
        string title = success ? "הצלחתם לברוח!" : "הזמן אזל";
        string body = success ? "פתרתם את האתגרים ומצאתם את הדרך החוצה מהאגף האסור."
                              : "לא הצלחתם למצוא את הדרך החוצה בזמן.\nשערי האגף האסור ננעלו.";
        GameFlowKit.Text("Title", canvas.transform, title, 120f, success ? GameFlowKit.Gold : new Color(0.8f, 0.7f, 1f), new Vector2(1100f, 170f), new Vector2(0f, 270f), true);
        GameFlowKit.Text("Body", canvas.transform, body, 58f, new Color(0.97f, 0.95f, 0.9f), new Vector2(1080f, 220f), new Vector2(0f, 90f));
        TextMeshProUGUI timeLabel = null;
        var timeText = success ? MakeTimeRow(canvas.transform, out timeLabel) : null;
        var again = GameFlowKit.MakeButton("NewGame", canvas.transform, "משחק חדש", new Vector2(480f, 120f), new Vector2(-270f, -250f), 62f);
        var menu = GameFlowKit.MakeButton("Menu", canvas.transform, "חזרה לתפריט הראשי", new Vector2(480f, 120f), new Vector2(270f, -250f), 50f);
        foreach (var b in new[] { again, menu }) { var bc = b.gameObject.AddComponent<BoxCollider>(); bc.size = new Vector3(480f, 120f, 20f); }

        var ctl = world.gameObject.AddComponent<EndingSceneController>();
        ctl.success = success;
        ctl.timeText = timeText;
        ctl.timeLabel = timeLabel;
        ctl.menuButton = menu;
        ctl.newGameButton = again;
        ctl.panelGroup = canvas.GetComponent<CanvasGroup>();
        ctl.canvases = new[] { canvas };
        ctl.panelAppearAfter = success ? 8f : 10f;

        // --- the animation
        float len = success ? 9f : 11f;
        var clip = GameFlowKit.NewClip(success ? "Ending_Success" : "Ending_Fail");
        var T = typeof(Transform);
        float open = Op * 0.75f, shut = Op / 4f;
        if (success)
        {
            // the old gate stands locked, then opens slowly to the dawn
            GameFlowKit.Curve(clip, world, hall.leafL, T, "m_LocalPosition.x", 0f, -shut, 1.5f, -shut, 6.5f, -open);
            GameFlowKit.Curve(clip, world, hall.leafR, T, "m_LocalPosition.x", 0f, shut, 1.5f, shut, 6.5f, open);
            GameFlowKit.Curve(clip, world, beyondLight.transform, typeof(Light), "m_Intensity", 0f, 0f, 2f, 0f, 6.5f, 9f);
            GameFlowKit.Curve(clip, world, dawnLight.transform, typeof(Light), "m_Intensity", 0f, 0f, 2f, 0f, 7f, 1.6f);
            GameFlowKit.Curve(clip, world, fill.transform, typeof(Light), "m_Intensity", 0f, 0.5f, 7f, 1.2f);
            GameFlowKit.Switch(clip, world, sunGlow.transform, 2.2f);
            GameFlowKit.Switch(clip, world, shaft.transform, 3.2f);
            GameFlowKit.Switch(clip, world, burstGo.transform, 3.4f);
            GameFlowKit.Curve(clip, world, candles, T, "localEulerAnglesRaw.y", 0f, 0f, len, 30f);
        }
        else
        {
            // the gate is still ajar, the light dies, the gate slams shut and locks, the candles go out one by one
            GameFlowKit.Curve(clip, world, hall.leafL, T, "m_LocalPosition.x", 0f, -open * 0.9f, 1.0f, -open * 0.9f, 4.0f, -shut);
            GameFlowKit.Curve(clip, world, hall.leafR, T, "m_LocalPosition.x", 0f, open * 0.9f, 1.0f, open * 0.9f, 4.0f, shut);
            GameFlowKit.Curve(clip, world, beyondLight.transform, typeof(Light), "m_Intensity", 0f, 3f, 1.0f, 3f, 4.2f, 0f);
            GameFlowKit.Curve(clip, world, fill.transform, typeof(Light), "m_Intensity", 0f, 0.8f, 5f, 0.5f, 10f, 0.12f);
            foreach (var red in GameFlowBuild.RedRunes(hall)) GameFlowKit.Switch(clip, world, red.transform, 4.0f);
            int i = 0;
            foreach (Transform c in candles) { var f = c.Find("Flame"); if (f != null) GameFlowKit.Switch(clip, world, f, 0.01f, 4.6f + (i++) * 0.35f); }
        }
        GameFlowKit.FinishClip(clip, len, null);
        var ctrl = GameFlowKit.NewController(success ? "Ending_Success" : "Ending_Fail", clip, true);
        var animator = world.gameObject.AddComponent<Animator>();
        animator.runtimeAnimatorController = ctrl;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        Save(path);
    }
}
