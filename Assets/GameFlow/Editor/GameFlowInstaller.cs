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
    [MenuItem("Tools/Basilisk/Flow/B) Build Opening menu scene")]
    static void BuildOpening()
    {
        if (!Confirm(OpeningPath)) return;
        BuildOpeningScene();
        Save(OpeningPath);
        Debug.Log("[GameFlow B] Opening scene built: " + OpeningPath);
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
        GameFlowKit.Quad("Sigil", spin, Vector3.zero, new Vector3(90f, 0f, 0f), new Vector2(3.6f, 3.6f), M.runeGold);
        GameFlowBuild.Candles(world, Vector3.zero, 18, 2.3f, M);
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

        var story = GameFlowKit.WorldCanvas("StoryCanvas", ui, new Vector3(-0.95f, 1.6f, -2.6f), new Vector3(0f, -25f, 0f), new Vector2(900f, 640f), 0.95f);
        GameFlowKit.FramedPanel("Panel", story.transform, new Vector2(900f, 640f), Vector2.zero);
        GameFlowKit.Text("Heading", story.transform, "המשימה", 62f, GameFlowKit.Gold, new Vector2(800f, 100f), new Vector2(0f, 230f), true);
        GameFlowKit.Text("Body", story.transform,
            "במהלך שיטוט לילי בהוגוורטס גיליתם מעבר סודי שלא הכרתם. ברגע שנכנסתם, המעבר ננעל מאחוריכם.\n\nלרשותכם שרביט ועשר דקות למצוא דרך חזרה.",
            44f, new Color(0.96f, 0.93f, 0.86f), new Vector2(810f, 440f), new Vector2(0f, -40f));

        var ctrl = GameFlowKit.WorldCanvas("ControlsCanvas", ui, new Vector3(0.95f, 1.6f, -2.6f), new Vector3(0f, 25f, 0f), new Vector2(900f, 640f), 0.95f);
        GameFlowKit.FramedPanel("Panel", ctrl.transform, new Vector2(900f, 640f), Vector2.zero);
        GameFlowKit.Text("Heading", ctrl.transform, "בקרים", 62f, GameFlowKit.Gold, new Vector2(800f, 100f), new Vector2(0f, 240f), true);
        GameFlowKit.Text("Rows", ctrl.transform,
            "תנועה – הסטיק השמאלי\nסיבוב – הסטיק הימני\nאחיזה – כפתור האחיזה בצד הבקר\n" +
            "לחשים – B פותח את הגלגל, הסטיק הימני בוחר, ההדק מפעיל\nטלפורטציה, כשהיא זמינה – דחיפת הסטיק קדימה",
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

    // ================================================================ C1: the intro cutscene scene
    static void BuildIntroScene()
    {
        NewScene();
        var M = GameFlowBuild.MakeMats("GF_Intro", new Color(0.55f, 0.55f, 0.68f), Warm);
        GameFlowBuild.Environment(new Color(0.08f, 0.09f, 0.16f), new Color(0.04f, 0.05f, 0.1f), 0.03f);
        var world = new GameObject("World").transform;

        // --- the antechamber where the player stands: dark, a few candles, a big framed window on the far wall
        var ante = GameFlowBuild.Hall(world, "Antechamber", Vector3.zero, 7f, 8f, 5f, M, false);
        GameFlowBuild.Candles(world, new Vector3(0f, 0f, 0f), 8, 2.0f, M, 2.2f);
        Moon(world, new Color(0.35f, 0.4f, 0.8f), 0.25f);
        var pulse = GameFlowKit.MakeLight("ScreenGlow", world, new Vector3(0f, 2.4f, 2.6f), LightType.Point, new Color(0.7f, 0.6f, 1f), 1.2f, 7f);
        var pm = pulse.gameObject.AddComponent<MagicMotion>();
        pm.bob = Vector3.zero; pm.flickerLight = pulse; pm.flickerAmount = 0.25f; pm.bobSpeed = 0.3f;
        GameFlowKit.MakeLight("Fill", world, new Vector3(0f, 3.5f, -2f), LightType.Point, new Color(1f, 0.8f, 0.55f), 0.7f, 8f);
        GameFlowKit.Particles("Dust", world, new Vector3(0f, 2.5f, 0f), M.mote, 6f, 9f, 0.06f, 0.05f, new Color(1f, 0.85f, 0.5f, 0.45f), new Vector3(6f, 4f, 7f));

        // the cinematic camera's picture on a gold-framed window
        GameFlowKit.EnsureFolder(GameFlowKit.Dir + "/Materials");
        const string rtPath = GameFlowKit.Dir + "/Materials/IntroCameraRT.renderTexture";
        AssetDatabase.DeleteAsset(rtPath);
        var rt = new RenderTexture(1280, 720, 16) { name = "IntroCameraRT" };
        AssetDatabase.CreateAsset(rt, rtPath);
        var screenMat = GameFlowKit.Unlit("GF_Intro_Screen", rt, Color.white);
        var gold = GameFlowKit.Lit("GF_Intro_Gold", GameFlowKit.Tex("marble_black.png"), new Color(1f, 0.82f, 0.4f), Vector2.one, 0.7f, new Color(0.25f, 0.18f, 0.05f));
        const float sw = 3.6f, sh = 2.025f, sy = 2.45f, sz = 3.85f;
        GameFlowKit.Quad("Screen", world, new Vector3(0f, sy, sz), Vector3.zero, new Vector2(sw, sh), screenMat);
        GameFlowKit.Box("FrameTop", world, new Vector3(0f, sy + sh / 2f + 0.08f, sz + 0.02f), new Vector3(sw + 0.4f, 0.16f, 0.15f), gold, false);
        GameFlowKit.Box("FrameBottom", world, new Vector3(0f, sy - sh / 2f - 0.08f, sz + 0.02f), new Vector3(sw + 0.4f, 0.16f, 0.15f), gold, false);
        GameFlowKit.Box("FrameLeft", world, new Vector3(-sw / 2f - 0.12f, sy, sz + 0.02f), new Vector3(0.16f, sh, 0.15f), gold, false);
        GameFlowKit.Box("FrameRight", world, new Vector3(sw / 2f + 0.12f, sy, sz + 0.02f), new Vector3(0.16f, sh, 0.15f), gold, false);

        // --- the corridor with the gate (far away from the antechamber, filmed by the cinematic camera)
        var cine = GameFlowKit.Empty("Cinematic", world, Vector3.zero);
        var cor = GameFlowBuild.Hall(cine, "Corridor", new Vector3(60f, 0f, 7f), 5f, 14f, 4.8f, M, true, 2.4f);
        GameFlowBuild.Torches(cor, 5f, 14f, M, 3.4f, 6.8f, 1.6f, new Color(1f, 0.7f, 0.35f));
        var beyond = GameFlowBuild.Beyond(cine, new Vector3(60f, 0f, 14f), 8f, 12f, M, true);
        var beyondLight = GameFlowKit.MakeLight("BeyondLight", cine, new Vector3(60f, 2.5f, 15.5f), LightType.Point, new Color(1f, 0.85f, 0.6f), 0f, 12f);
        var sun = GameFlowKit.Quad("BeyondGlow", cine, new Vector3(60f, 2.2f, 15f), Vector3.zero, new Vector2(7f, 6f),
            GameFlowKit.Glow("GF_Intro_Glow", GameFlowKit.Tex("glow.png"), new Color(1f, 0.9f, 0.7f, 0.9f), false));
        sun.SetActive(false);

        var camGo = new GameObject("CinemaCam");
        camGo.transform.SetParent(cine, false);
        camGo.transform.position = new Vector3(60f, 1.6f, 0.6f);
        var cam = camGo.AddComponent<Camera>();
        cam.targetTexture = rt;
        cam.fieldOfView = 62f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 80f;
        cam.depth = -10f;

        GameFlowBuild.PlayerAndPlumbing(new Vector3(0f, 0f, -2.2f));

        // --- subtitles: big, short, over the lower part of the window (nothing else is there)
        var capCanvas = GameFlowKit.WorldCanvas("SubtitleCanvas", world, new Vector3(0f, sy - 0.62f, sz - 0.06f), Vector3.zero, new Vector2(1400f, 200f), 3.2f);
        capCanvas.GetComponent<UnityEngine.UI.GraphicRaycaster>().enabled = false;
        capCanvas.GetComponent<UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster>().enabled = false;
        string[] lines = { "מעבר סודי נחשף...", "...והוא ננעל מאחוריכם" };
        var groups = new Transform[2];
        for (int i = 0; i < 2; i++)
        {
            groups[i] = Group("Subtitle" + (i + 1), capCanvas.transform, new Vector2(1400f, 200f));
            groups[i].GetComponent<CanvasGroup>().alpha = 0f;
            GameFlowKit.Panel("Band", groups[i], new Vector2(1100f, 150f), Vector2.zero, new Color(0f, 0f, 0f, 0.55f));
            GameFlowKit.Text("Text", groups[i], lines[i], 96f, Color.white, new Vector2(1100f, 150f), Vector2.zero, true);
        }

        // --- the animation (11 s): camera flight, gate opens, camera passes through, gate closes and locks
        const float Len = 11f;
        float op = cor.opening;
        var clip = GameFlowKit.NewClip("Intro_Cutscene");
        var T = typeof(Transform);
        GameFlowKit.Curve(clip, world, camGo.transform, T, "m_LocalPosition.x", 0f, 60f, Len, 60f);
        GameFlowKit.Curve(clip, world, camGo.transform, T, "m_LocalPosition.y", 0f, 1.6f, 4f, 1.7f, 8f, 1.6f, Len, 1.6f);
        GameFlowKit.Curve(clip, world, camGo.transform, T, "m_LocalPosition.z", 0f, 0.6f, 3.4f, 9.6f, 5.4f, 12.6f, 7.2f, 17.4f, Len, 17.6f);
        GameFlowKit.Curve(clip, world, camGo.transform, T, "localEulerAnglesRaw.y", 0f, 0f, 7f, 0f, 8.5f, 180f, Len, 180f);
        GameFlowKit.Curve(clip, world, camGo.transform, T, "localEulerAnglesRaw.z", 0f, 0f, 9.1f, 0f, 9.2f, 1.4f, 9.3f, -1.1f, 9.45f, 0.7f, 9.7f, 0f);
        GameFlowKit.Curve(clip, world, cor.leafL, T, "m_LocalPosition.x", 0f, -op / 4f, 3.0f, -op / 4f, 5.4f, -op * 0.75f, 8.1f, -op * 0.75f, 9.1f, -op / 4f);
        GameFlowKit.Curve(clip, world, cor.leafR, T, "m_LocalPosition.x", 0f, op / 4f, 3.0f, op / 4f, 5.4f, op * 0.75f, 8.1f, op * 0.75f, 9.1f, op / 4f);
        GameFlowKit.Curve(clip, world, beyondLight.transform, typeof(Light), "m_Intensity", 0f, 0f, 3.0f, 0f, 5.2f, 7f, 8.1f, 6f, 9.2f, 0f);
        GameFlowKit.Switch(clip, world, sun.transform, 3.2f, 9.2f);
        foreach (var red in GameFlowBuild.RedRunes(cor)) GameFlowKit.Switch(clip, world, red.transform, 9.0f);
        GameFlowKit.Curve(clip, world, groups[0], typeof(CanvasGroup), "m_Alpha", 0f, 0f, 1.0f, 0f, 1.8f, 1f, 4.4f, 1f, 5.2f, 0f);
        GameFlowKit.Curve(clip, world, groups[1], typeof(CanvasGroup), "m_Alpha", 0f, 0f, 8.0f, 0f, 8.8f, 1f, 10.4f, 1f, Len, 0f);
        GameFlowKit.FinishClip(clip, Len, "OnCutsceneEnd");
        var ctrl = GameFlowKit.NewController("Intro_Cutscene", clip, true);
        var animator = world.gameObject.AddComponent<Animator>();
        animator.runtimeAnimatorController = ctrl;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        var ic = world.gameObject.AddComponent<IntroCutsceneController>();
        ic.canvases = new[] { capCanvas };
        ic.audioParent = world;
        ic.length = Len;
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
        var hall = GameFlowBuild.Hall(world, "Hall", Vector3.zero, W, L, H, M, true, Op);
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
        var timeText = GameFlowKit.Text("Time", canvas.transform, "", 66f, GameFlowKit.Gold, new Vector2(1000f, 90f), new Vector2(0f, -70f), true);
        var again = GameFlowKit.MakeButton("NewGame", canvas.transform, "משחק חדש", new Vector2(480f, 120f), new Vector2(-270f, -250f), 62f);
        var menu = GameFlowKit.MakeButton("Menu", canvas.transform, "חזרה לתפריט הראשי", new Vector2(480f, 120f), new Vector2(270f, -250f), 50f);
        foreach (var b in new[] { again, menu }) { var bc = b.gameObject.AddComponent<BoxCollider>(); bc.size = new Vector3(480f, 120f, 20f); }

        var ctl = world.gameObject.AddComponent<EndingSceneController>();
        ctl.success = success;
        ctl.timeText = timeText;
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
