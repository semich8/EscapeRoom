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

    static void BuildIntroScene()
    {
        // leftovers of the earlier intro (the wall that slid aside, the ball of light, the passage): the old assets are removed
        foreach (var old in new[] { GameFlowKit.Dir + "/Textures/GateSeal.png", GameFlowKit.Dir + "/Materials/GF_Intro_SealGold.mat", GameFlowKit.Dir + "/Materials/GF_Intro_SealRed.mat",
                                     GameFlowKit.Dir + "/Materials/GF_Intro_Gold.mat", GameFlowKit.Dir + "/Materials/IntroCameraRT.renderTexture",
                                     GameFlowKit.Dir + "/Materials/GF_Intro_OrbCore.mat", GameFlowKit.Dir + "/Materials/GF_Intro_OrbHalo.mat", GameFlowKit.Dir + "/Materials/GF_Intro_Mist.mat",
                                     GameFlowKit.Dir + "/Materials/GF_Intro_MoonShaft.mat", GameFlowKit.Dir + "/Materials/GF_Intro_Window.mat", GameFlowKit.Dir + "/Materials/GF_Intro_PassageFloor.mat",
                                     GameFlowKit.Dir + "/Materials/GF_Intro_Carpet.mat", GameFlowKit.Dir + "/Materials/GF_Intro_Slab.mat",
                                     GameFlowKit.Dir + "/Animation/Intro_Cutscene.anim", GameFlowKit.Dir + "/Animation/Intro_Cutscene.controller" })
            if (AssetDatabase.LoadAssetAtPath<Object>(old) != null) AssetDatabase.DeleteAsset(old);

        Debug.Log("[GameFlow C1 V8] Building the NEW intro scene (a lobby-like corridor; a stone slab closes behind the player).");
        NewScene();
        var M = GameFlowBuild.MakeMats("GF_Intro", new Color(0.88f, 0.86f, 0.95f), Warm);
        GameFlowBuild.Environment(new Color(0.13f, 0.14f, 0.21f), new Color(0.04f, 0.045f, 0.08f), 0.018f);
        var world = new GameObject("World").transform;

        // ---- the lobby's own materials (copies with a tiling for a long corridor): chess floor, stone walls, ceiling, beams, iron
        const float W = 5f, H = 4.0f, Zb = -3f, Zf = 13f, Len = Zf - Zb;                       // x -2.5..2.5, z -3..13 (start point z = 0)
        var floorBlack = LobbyCopy("LobbyMarbleBlack", "GF_Intro_V8_FloorBlack", new Vector2(W, Len), M.floor);
        var floorWhite = LobbyCopy("LobbyMarbleWhite", "GF_Intro_V8_FloorWhite", Vector2.one, M.marble);
        var wallLong = LobbyCopy("LobbyStoneA", "GF_Intro_V8_WallLong", new Vector2(Len / 2f, H / 2f), M.stoneSide);
        var wallEnd = LobbyCopy("LobbyStoneA", "GF_Intro_V8_WallEnd", new Vector2(W / 2f, H / 2f), M.stoneEnd);
        var ceil = LobbyCopy("LobbyCeiling", "GF_Intro_V8_Ceiling", new Vector2(W / 2f, Len / 2f), M.ceiling);
        var beam = LobbyCopy("LobbyBeam", "GF_Intro_V8_Beam", new Vector2(1f, 1f), M.dark);
        var iron = LobbyCopy("LobbyIron", "GF_Intro_V8_Iron", new Vector2(1f, 1f), M.dark);
        var banner = LobbyCopy("LobbyBanner", "GF_Intro_V8_Banner", Vector2.one, M.door);
        var slabMat = LobbyCopy("LobbyStoneC", "GF_Intro_V8_Slab", new Vector2(1.6f, 1.6f), M.stoneEnd);

        var hall = GameFlowKit.Empty("Corridor", world, Vector3.zero);
        float cz = (Zb + Zf) * 0.5f;
        GameFlowKit.Box("FloorBase", hall, new Vector3(0f, -0.1f, cz), new Vector3(W, 0.2f, Len), floorBlack);
        for (int ix = 0; ix < 5; ix++)                                                           // the chess floor: white squares (1 x 1 m) on the black marble
            for (int iz = 0; iz < (int)Len; iz++)
                if (((ix + iz) & 1) == 0)
                    GameFlowKit.Quad("Tile", hall, new Vector3(-2f + ix, 0.004f, Zb + 0.5f + iz), new Vector3(90f, 0f, 0f), new Vector2(1f, 1f), floorWhite);
        GameFlowKit.Box("Ceiling", hall, new Vector3(0f, H + 0.1f, cz - 0.15f), new Vector3(W + 0.6f, 0.2f, Len + 0.3f), ceil);
        for (float z = Zb + 2f; z < Zf - 0.5f; z += 3f)
            GameFlowKit.Box("Beam", hall, new Vector3(0f, H - 0.17f, z), new Vector3(W, 0.34f, 0.4f), beam);
        GameFlowKit.Box("WallL", hall, new Vector3(-W / 2f - 0.15f, H / 2f, cz), new Vector3(0.3f, H, Len + 0.6f), wallLong);
        GameFlowKit.Box("WallR", hall, new Vector3(W / 2f + 0.15f, H / 2f, cz), new Vector3(0.3f, H, Len + 0.6f), wallLong);
        // the far end: a closed pair of iron-bound doors, like the lobby's way into the Basilisk room
        GameFlowKit.Box("WallFront", hall, new Vector3(0f, H / 2f, Zf + 0.15f), new Vector3(W + 0.6f, H, 0.3f), wallEnd);
        GameFlowKit.Box("DoorL", hall, new Vector3(-0.55f, 1.55f, Zf - 0.1f), new Vector3(1.05f, 3.1f, 0.18f), iron);
        GameFlowKit.Box("DoorR", hall, new Vector3(0.55f, 1.55f, Zf - 0.1f), new Vector3(1.05f, 3.1f, 0.18f), iron);
        GameFlowKit.Box("DoorFrameL", hall, new Vector3(-1.2f, 1.7f, Zf - 0.15f), new Vector3(0.22f, 3.4f, 0.3f), floorWhite);
        GameFlowKit.Box("DoorFrameR", hall, new Vector3(1.2f, 1.7f, Zf - 0.15f), new Vector3(0.22f, 3.4f, 0.3f), floorWhite);
        GameFlowKit.Box("DoorFrameTop", hall, new Vector3(0f, 3.5f, Zf - 0.15f), new Vector3(2.64f, 0.22f, 0.3f), floorWhite);
        // the way back: a doorway in the back wall (2.4 m wide, 3.2 m high) and, behind it, a small dim room: this is the doorway the stone slab closes
        const float OpW = 2.4f, OpH = 3.2f;
        float sideW = (W + 0.6f - OpW) / 2f;
        GameFlowKit.Box("BackL", hall, new Vector3(-(OpW / 2f + sideW / 2f), H / 2f, Zb - 0.15f), new Vector3(sideW, H, 0.3f), wallEnd);
        GameFlowKit.Box("BackR", hall, new Vector3(OpW / 2f + sideW / 2f, H / 2f, Zb - 0.15f), new Vector3(sideW, H, 0.3f), wallEnd);
        GameFlowKit.Box("BackLintel", hall, new Vector3(0f, OpH + (H - OpH) / 2f, Zb - 0.15f), new Vector3(OpW, H - OpH, 0.3f), wallEnd);
        GameFlowKit.Box("DoorwayFrameL", hall, new Vector3(-OpW / 2f - 0.11f, OpH / 2f, Zb + 0.05f), new Vector3(0.22f, OpH, 0.14f), floorWhite);
        GameFlowKit.Box("DoorwayFrameR", hall, new Vector3(OpW / 2f + 0.11f, OpH / 2f, Zb + 0.05f), new Vector3(0.22f, OpH, 0.14f), floorWhite);
        GameFlowKit.Box("DoorwayFrameTop", hall, new Vector3(0f, OpH + 0.11f, Zb + 0.05f), new Vector3(OpW + 0.44f, 0.22f, 0.14f), floorWhite);
        var alcove = GameFlowKit.Empty("Alcove", world, new Vector3(0f, 0f, Zb - 0.3f));
        GameFlowKit.Box("Floor", alcove, new Vector3(0f, -0.1f, -1.6f), new Vector3(3.2f, 0.2f, 3.2f), floorBlack);
        GameFlowKit.Box("Ceiling", alcove, new Vector3(0f, 3.6f, -1.6f), new Vector3(3.6f, 0.2f, 3.4f), ceil);
        GameFlowKit.Box("WallL", alcove, new Vector3(-1.7f, 1.8f, -1.6f), new Vector3(0.2f, 3.6f, 3.4f), wallEnd);
        GameFlowKit.Box("WallR", alcove, new Vector3(1.7f, 1.8f, -1.6f), new Vector3(0.2f, 3.6f, 3.4f), wallEnd);
        GameFlowKit.Box("End", alcove, new Vector3(0f, 1.8f, -3.3f), new Vector3(3.6f, 3.6f, 0.2f), wallEnd);
        var alcoveGlow = GameFlowKit.Glow("GF_Intro_V8_AlcoveGlow", GameFlowKit.Tex("glow.png"), new Color(1f, 0.62f, 0.3f, 0.32f), false);
        GameFlowKit.Quad("AlcoveGlow", alcove, new Vector3(0f, 1.4f, -3.15f), Vector3.zero, new Vector2(3.0f, 3.0f), alcoveGlow).transform.localEulerAngles = new Vector3(0f, 180f, 0f);

        // the stone slab: it hangs RAISED above the ceiling (invisible from inside) and comes down into the doorway. It is 2 cm recessed behind the wall's face and slimmer than the
        // wall, so when it is up it is completely hidden inside the lintel. Its collider is off until it falls. It must move, so it is not static.
        var slab = GameFlowKit.Box("StoneSlab", hall, new Vector3(0f, OpH / 2f, Zb - 0.15f), new Vector3(OpW + 0.04f, OpH + 0.04f, 0.26f), slabMat);
        GameObjectUtility.SetStaticEditorFlags(slab, 0);
        var slabCol = slab.GetComponent<Collider>();
        var doorway = GameFlowKit.Empty("DoorwayPoint", world, new Vector3(0f, 1.6f, Zb - 0.15f));
        // a plain wall behind the doorway's front: after closing it must look like wall: the same stone as the wall (copy "WallEnd"); the slab's tiling is stronger so the blocks look the same size

        // banners like in the lobby, and torches with glowing pools (the "Performance" URP asset switches additional lights off, so the light is drawn as glow quads)
        foreach (float z in new[] { 6.5f, 10.5f })
            foreach (float side in new[] { -1f, 1f })
                GameFlowKit.Quad("Banner", hall, new Vector3(side * (W / 2f - 0.02f), 2.1f, z), new Vector3(0f, side * 90f, 0f), new Vector2(1.0f, 2.3f), banner);
        var poolWall = GameFlowKit.Glow("GF_Intro_PoolWall", GameFlowKit.Tex("glow.png"), new Color(1f, 0.62f, 0.28f, 0.55f), false);
        var poolFloor = GameFlowKit.Glow("GF_Intro_PoolFloor", GameFlowKit.Tex("glow.png"), new Color(1f, 0.58f, 0.25f, 0.42f), false);
        var torches = new List<Transform>();
        foreach (float z in new[] { 1.5f, 4.5f, 8.5f, 11.5f })
            foreach (float side in new[] { -1f, 1f })
                torches.Add(TorchWithGlow(hall, new Vector3(side * (W / 2f - 0.08f), 2.3f, z), side, M, poolWall, poolFloor, 3.4f, 4.2f));
        var moon = Moon(world, new Color(0.5f, 0.57f, 0.98f), 0.8f);

        // the trigger (3.5 m in front of the start point; it is a marker: the controller watches the player's head against its plane) and the puff of dust
        var trig = GameFlowKit.Empty("IntroTrigger", world, new Vector3(0f, 1.5f, 3.5f));
        var tc = trig.gameObject.AddComponent<BoxCollider>();
        tc.isTrigger = true;
        tc.size = new Vector3(W, 3f, 0.2f);
        var dustMat = M.mote;
        var dust = GameFlowKit.Particles("SlabDust", world, new Vector3(0f, 0.3f, Zb + 0.3f), dustMat, 0f, 2.4f, 0.5f, 0.55f, new Color(0.72f, 0.68f, 0.62f, 0.4f), new Vector3(2.4f, 0.2f, 0.3f), -0.02f, false, 50);
        dust.gameObject.SetActive(false);

        GameFlowBuild.PlayerAndPlumbing(new Vector3(0f, 0f, 0f));                                // the player starts at z = 0, looking along +z

        var ic = world.gameObject.AddComponent<IntroCutsceneController>();
        ic.audioParent = world;
        ic.mainLight = moon;
        ic.torches = torches.ToArray();
        ic.slab = slab.transform;
        ic.slabRaise = 4.4f;
        ic.slabCollider = slabCol;
        ic.doorwayPoint = doorway;
        ic.triggerPlane = trig;
        ic.dust = dust.gameObject;
        Debug.Log("[GameFlow C1 V8] Intro built: " + torches.Count + " torches, slab above the doorway at z=" + Zb + ", trigger at z=3.5, player at z=0.");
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
