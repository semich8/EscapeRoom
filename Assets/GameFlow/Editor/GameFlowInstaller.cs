// GameFlowInstaller.cs - Stage 18 one-time installers (editor only). Menu: Tools > Basilisk > Flow
//   B) Build Opening scene          C1) Add cutscene to Opening      C2) Build ending scenes      D) Config + Build Settings
// Each command is independent and safe to run again: it asks before replacing a scene it built before, and it never touches
// SnakeRoom.unity or any Basilisk-room file.
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class GameFlowInstaller
{
    const string OpeningPath = "Assets/Scenes/Opening.unity";
    const string SuccessPath = "Assets/Scenes/Ending_Success.unity";
    const string FailPath = "Assets/Scenes/Ending_Fail.unity";

    class World
    {
        public Transform root, ring, lectern, book, cover, spine, body;
        public Light bookLight;
        public Transform burst;
        public List<Transform> flames = new List<Transform>();
    }

    // ================================================================ menu
    [MenuItem("Tools/Basilisk/Flow/B) Build Opening scene")]
    static void BuildOpening()
    {
        if (!Confirm(OpeningPath)) return;
        var w = BuildWorld("opening");
        BuildOpeningUi(w);
        Save(OpeningPath);
        Debug.Log("[GameFlow B] Opening scene built: " + OpeningPath + ". Next: C1 (cutscene), then D (Build Settings).");
    }

    [MenuItem("Tools/Basilisk/Flow/C1) Add cutscene to Opening scene")]
    static void AddCutscene()
    {
        if (!File.Exists(OpeningPath)) { EditorUtility.DisplayDialog("Cutscene", "Run B) Build Opening scene first.", "OK"); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(OpeningPath, OpenSceneMode.Single);
        var rootGo = GameObject.Find("World");
        if (rootGo == null) { Debug.LogError("[GameFlow C1] The object 'World' was not found in Opening."); return; }
        var w = Rewire(rootGo.transform);
        BuildCutscene(w);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Debug.Log("[GameFlow C1] The cutscene (about 13 seconds) was added to the Opening scene.");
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
            File.WriteAllText(readme, "Put licensed music here: Music_Opening, Music_Success, Music_Fail (.mp3 / .ogg / .wav). They play in a loop. No file = no music.\n");
        const string cfgPath = GameFlowKit.Dir + "/Resources/GameFlowConfig.asset";
        if (AssetDatabase.LoadAssetAtPath<GameFlowConfig>(cfgPath) == null)
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<GameFlowConfig>(), cfgPath);

        var wanted = new[] { OpeningPath, "Assets/Scenes/SnakeRoom.unity", SuccessPath, FailPath };
        var list = new List<EditorBuildSettingsScene>();
        foreach (var p in wanted)
            if (File.Exists(p)) list.Add(new EditorBuildSettingsScene(p, true));
            else Debug.LogWarning("[GameFlow D] Scene not found yet (run its installer, then D again): " + p);
        foreach (var s in EditorBuildSettings.scenes)           // keep anything else that was there (e.g. the partner's room later)
            if (!System.Array.Exists(wanted, x => x == s.path)) list.Add(s);
        EditorBuildSettings.scenes = list.ToArray();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[GameFlow D] Build Settings scene list: " + string.Join(", ", list.ConvertAll(s => Path.GetFileNameWithoutExtension(s.path))) + ". Config: " + cfgPath);
    }

    // ---------------------------------------------------------------- test commands (Play mode)
    [MenuItem("Tools/Basilisk/Flow/Test/Show SUCCESS ending now")]
    static void TestSuccess() { if (PlayOnly()) GameFlow.Succeed(); }

    [MenuItem("Tools/Basilisk/Flow/Test/Show FAIL ending now")]
    static void TestFail() { if (PlayOnly()) GameFlow.Fail(); }

    [MenuItem("Tools/Basilisk/Flow/Test/Start the game now (skip the opening)")]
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

    [MenuItem("Tools/Basilisk/Flow/Test/Open the Opening scene (then press Play)")]
    static void OpenOpening()
    {
        if (!File.Exists(OpeningPath)) { EditorUtility.DisplayDialog("Flow", "Run B) first.", "OK"); return; }
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(OpeningPath, OpenSceneMode.Single);
    }

    static bool PlayOnly()
    {
        if (Application.isPlaying) return true;
        EditorUtility.DisplayDialog("Flow test", "Press Play first (start from the Opening scene or from SnakeRoom), then use this command.", "OK");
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

    // ================================================================ the world (hall, lectern, candles, lights, rig)
    static World BuildWorld(string mood)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        bool fail = mood == "fail", win = mood == "success";

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = fail ? new Color(0.07f, 0.06f, 0.12f) : win ? new Color(0.30f, 0.27f, 0.22f) : new Color(0.13f, 0.14f, 0.22f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = fail ? new Color(0.04f, 0.03f, 0.08f) : win ? new Color(0.20f, 0.16f, 0.10f) : new Color(0.05f, 0.06f, 0.11f);
        RenderSettings.fogDensity = 0.022f;
        RenderSettings.skybox = null;

        var w = new World();
        var rootGo = new GameObject("World");
        w.root = rootGo.transform;

        // ---- hall: 12 m wide, 14 m long (z -7..7), 6.5 m high
        var wallTint = fail ? new Color(0.45f, 0.42f, 0.55f) : win ? new Color(0.85f, 0.78f, 0.68f) : new Color(0.62f, 0.62f, 0.72f);
        var stoneSide = GameFlowKit.Lit("GF_StoneSide", GameFlowKit.Tex("stone_a.png"), wallTint, new Vector2(5f, 2f), 0.15f);
        var stoneEnd = GameFlowKit.Lit("GF_StoneEnd", GameFlowKit.Tex("stone_b.png"), wallTint, new Vector2(4f, 2f), 0.15f);
        var floorMat = GameFlowKit.Lit("GF_Floor", GameFlowKit.Tex("chess_floor.png"), wallTint, new Vector2(3f, 3.5f), 0.45f);
        var ceilMat = GameFlowKit.Lit("GF_Ceiling", GameFlowKit.Tex("ceiling_wood.png"), wallTint * 0.8f, new Vector2(4f, 4f), 0.2f);
        var hall = GameFlowKit.Empty("Hall", w.root, Vector3.zero);
        GameFlowKit.Box("Floor", hall, new Vector3(0f, -0.1f, 0f), new Vector3(12f, 0.2f, 14f), floorMat);
        GameFlowKit.Box("Ceiling", hall, new Vector3(0f, 6.6f, 0f), new Vector3(12f, 0.2f, 14f), ceilMat);
        GameFlowKit.Box("WallLeft", hall, new Vector3(-6.15f, 3.25f, 0f), new Vector3(0.3f, 6.5f, 14.6f), stoneSide);
        GameFlowKit.Box("WallRight", hall, new Vector3(6.15f, 3.25f, 0f), new Vector3(0.3f, 6.5f, 14.6f), stoneSide);
        GameFlowKit.Box("WallBack", hall, new Vector3(0f, 3.25f, 7.15f), new Vector3(12f, 6.5f, 0.3f), stoneEnd);
        GameFlowKit.Box("WallFront", hall, new Vector3(0f, 3.25f, -7.15f), new Vector3(12f, 6.5f, 0.3f), stoneEnd);

        // bookshelves on both side walls, carpet down the middle, marble columns
        var shelfMat = GameFlowKit.Lit("GF_Bookshelf", GameFlowKit.Tex("bookshelf.png"), wallTint, Vector2.one, 0.2f);
        foreach (float z in new[] { -4.2f, 0f, 4.2f })
        {
            GameFlowKit.Quad("ShelfL", hall, new Vector3(-5.99f, 2.5f, z), new Vector3(0f, -90f, 0f), new Vector2(3.4f, 4.6f), shelfMat);
            GameFlowKit.Quad("ShelfR", hall, new Vector3(5.99f, 2.5f, z), new Vector3(0f, 90f, 0f), new Vector2(3.4f, 4.6f), shelfMat);
        }
        var carpetMat = GameFlowKit.Lit("GF_Carpet", GameFlowKit.Tex("carpet.png"), fail ? new Color(0.35f, 0.3f, 0.4f) : Color.white, new Vector2(1f, 3f), 0.1f);
        GameFlowKit.Quad("Carpet", hall, new Vector3(0f, 0.012f, -1.5f), new Vector3(90f, 0f, 0f), new Vector2(2.6f, 11f), carpetMat);
        var marble = GameFlowKit.Lit("GF_Marble", GameFlowKit.Tex("marble_white.png"), wallTint, new Vector2(1f, 2f), 0.6f);
        foreach (float z in new[] { -4.6f, 0f, 4.6f })
            foreach (float x in new[] { -4.4f, 4.4f })
            {
                var col = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                col.name = "Column";
                col.transform.SetParent(hall, false);
                col.transform.localPosition = new Vector3(x, 3.3f, z);
                col.transform.localScale = new Vector3(0.7f, 3.3f, 0.7f);
                col.GetComponent<MeshRenderer>().sharedMaterial = marble;
            }

        // tall moonlit windows on the back wall + soft light shafts
        var windowMat = GameFlowKit.Unlit("GF_Window", GameFlowKit.Tex("window.png"), fail ? new Color(0.35f, 0.3f, 0.6f) : win ? new Color(1f, 0.9f, 0.65f) : new Color(0.55f, 0.65f, 1f));
        var shaftMat = GameFlowKit.Glow("GF_Shaft", GameFlowKit.Tex("shaft.png"), fail ? new Color(0.25f, 0.2f, 0.5f, 0.35f) : win ? new Color(1f, 0.85f, 0.5f, 0.45f) : new Color(0.45f, 0.55f, 1f, 0.35f), false);
        foreach (float x in new[] { -3.6f, 0f, 3.6f })
        {
            GameFlowKit.Quad("Window", hall, new Vector3(x, 3.4f, 6.98f), Vector3.zero, new Vector2(1.9f, 4.4f), windowMat);
            GameFlowKit.Quad("Shaft", hall, new Vector3(x, 2.9f, 5.2f), new Vector3(-8f, 0f, 0f), new Vector2(2.2f, 5.2f), shaftMat);
        }

        // ---- lectern with the ancient book (the Basilisk room's own prefab, stripped of its puzzle scripts)
        var prefab = GameFlowKit.Load<GameObject>(GameFlowKit.BookPrefab);
        if (prefab != null)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            inst.name = "Lectern";
            inst.transform.SetParent(w.root, false);
            inst.transform.localPosition = Vector3.zero;
            foreach (var mb in inst.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(mb);
            foreach (var n in new[] { "Vines", "Writing", "Sparks" })
            {
                var t = FindDeep(inst.transform, n);
                if (t != null) Object.DestroyImmediate(t.gameObject);
            }
            foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            w.lectern = inst.transform;
            w.book = inst.transform.Find("Book");
            w.body = FindDeep(inst.transform, "Body");
            w.cover = FindDeep(inst.transform, "FrontCover");
            w.spine = FindDeep(inst.transform, "Spine");
            GameFlowKit.Box("LecternBlock", w.root, new Vector3(0f, 0.5f, 0f), new Vector3(0.9f, 1f, 0.9f), floorMat).GetComponent<MeshRenderer>().enabled = false;   // invisible collider
        }
        SetBookPose(w, win ? 0f : fail ? 1f : 0f);

        // ---- candles (18 floating), each with a flame; a gentle bob and flicker
        w.ring = GameFlowKit.Empty("CandleRing", w.root, Vector3.zero);
        var wax = GameFlowKit.Lit("GF_Wax", GameFlowKit.Tex("marble_white.png"), new Color(0.95f, 0.88f, 0.72f), Vector2.one, 0.35f, new Color(0.25f, 0.18f, 0.08f));
        var flameMat = GameFlowKit.Glow("GF_Flame", GameFlowKit.Tex("flame.png"), fail ? new Color(0.55f, 0.45f, 1f, 1f) : new Color(1f, 0.78f, 0.4f, 1f), false);
        for (int i = 0; i < 18; i++)
        {
            float ang = (i * 20f + (i % 3) * 5f) * Mathf.Deg2Rad;
            float r = 2.3f + (i % 3) * 0.6f;
            float y = 2.0f + ((i * 7) % 9) * 0.16f;
            var c = GameFlowKit.Empty("Candle" + i, w.ring, new Vector3(Mathf.Sin(ang) * r, y, Mathf.Cos(ang) * r));
            var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.name = "Wax";
            body.transform.SetParent(c, false);
            body.transform.localScale = new Vector3(0.07f, 0.11f, 0.07f);
            body.GetComponent<MeshRenderer>().sharedMaterial = wax;
            body.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var flame = GameFlowKit.Empty("Flame", c, new Vector3(0f, 0.2f, 0f));
            GameFlowKit.Quad("F1", flame, Vector3.zero, Vector3.zero, new Vector2(0.10f, 0.18f), flameMat);
            GameFlowKit.Quad("F2", flame, Vector3.zero, new Vector3(0f, 90f, 0f), new Vector2(0.10f, 0.18f), flameMat);
            w.flames.Add(flame);
            var m = c.gameObject.AddComponent<MagicMotion>();
            m.bob = new Vector3(0f, 0.05f, 0f);
            m.bobSpeed = 0.35f + 0.08f * (i % 4);
            m.phase = i * 0.37f;
            m.flame = flame;
        }

        // ---- lights (few, no shadows: comfortable for Quest 2)
        var moon = GameFlowKit.MakeLight("Moonlight", w.root, new Vector3(0f, 6f, 0f), LightType.Directional,
            fail ? new Color(0.45f, 0.45f, 0.85f) : win ? new Color(1f, 0.9f, 0.7f) : new Color(0.55f, 0.65f, 1f), fail ? 0.25f : win ? 0.9f : 0.5f, 10f);
        moon.transform.localEulerAngles = new Vector3(55f, -25f, 0f);
        w.bookLight = GameFlowKit.MakeLight("BookLight", w.root, new Vector3(0f, 1.7f, 0f), LightType.Point,
            fail ? new Color(0.55f, 0.35f, 0.95f) : new Color(1f, 0.74f, 0.42f), fail ? 1.2f : win ? 2f : 2.4f, 7f);
        var bm = w.bookLight.gameObject.AddComponent<MagicMotion>();
        bm.bob = Vector3.zero; bm.flickerLight = w.bookLight; bm.flickerAmount = 0.08f; bm.bobSpeed = 0.2f;
        GameFlowKit.MakeLight("HallFill", w.root, new Vector3(0f, 3.4f, -1f), LightType.Point,
            fail ? new Color(0.4f, 0.35f, 0.7f) : new Color(1f, 0.82f, 0.55f), fail ? 0.5f : 1.0f, 9f);

        // ---- magic particles (few, soft)
        var moteMat = GameFlowKit.Glow("GF_Mote", GameFlowKit.Tex("glow.png"), Color.white, true);
        Color moteColor = fail ? new Color(0.65f, 0.5f, 1f, 0.45f) : new Color(1f, 0.85f, 0.5f, 0.55f);
        GameFlowKit.Particles("DustMotes", w.root, new Vector3(0f, 3f, 0f), moteMat, 10f, 9f, 0.08f, 0.06f, moteColor, new Vector3(10f, 5f, 12f));
        GameFlowKit.Particles("BookSparks", w.root, new Vector3(0f, 1.15f, 0f), moteMat, fail ? 3f : 12f, 3.5f, 0.35f, 0.045f, moteColor, Vector3.zero, -0.02f, true, 0, 25f)
            .transform.localEulerAngles = new Vector3(-90f, 0f, 0f);
        var burst = GameFlowKit.Particles("MagicBurst", w.root, new Vector3(0f, 1.4f, 0f), moteMat, 0f, 2.8f, 2.4f, 0.07f,
            win ? new Color(1f, 0.9f, 0.6f, 0.9f) : new Color(1f, 0.85f, 0.5f, 0.9f), Vector3.zero, -0.03f, false, 90, 80f);
        burst.transform.localEulerAngles = new Vector3(-90f, 0f, 0f);
        burst.gameObject.SetActive(false);
        w.burst = burst.transform;
        if (fail)
        {
            var haze = GameFlowKit.Particles("DarkHaze", w.root, new Vector3(0f, 1.2f, 0f), GameFlowKit.Glow("GF_Haze", GameFlowKit.Tex("glow.png"), Color.white, true),
                3f, 9f, 0.12f, 1.4f, new Color(0.35f, 0.2f, 0.6f, 0.16f), new Vector3(9f, 1.5f, 11f));
            haze.name = "DarkHaze";
        }

        // ---- the player and the UI plumbing
        var rig = GameFlowKit.Load<GameObject>(GameFlowKit.RigPrefab);
        if (rig != null)
        {
            var r = (GameObject)PrefabUtility.InstantiatePrefab(rig);
            r.transform.position = new Vector3(0f, 0f, -4.6f);
            r.transform.rotation = Quaternion.identity;
        }
        new GameObject("XR Interaction Manager", typeof(UnityEngine.XR.Interaction.Toolkit.XRInteractionManager));
        new GameObject("EventSystem", typeof(EventSystem), typeof(UnityEngine.XR.Interaction.Toolkit.UI.XRUIInputModule));
        return w;
    }

    static Transform FindDeep(Transform t, string name)
    {
        if (t.name == name) return t;
        foreach (Transform c in t)
        {
            var f = FindDeep(c, name);
            if (f != null) return f;
        }
        return null;
    }

    /// <summary>Rebuilds the references after reopening a saved scene.</summary>
    static World Rewire(Transform root)
    {
        var w = new World { root = root };
        w.lectern = FindDeep(root, "Lectern");
        w.book = w.lectern != null ? w.lectern.Find("Book") : null;
        w.body = FindDeep(root, "Body"); w.cover = FindDeep(root, "FrontCover"); w.spine = FindDeep(root, "Spine");
        w.ring = FindDeep(root, "CandleRing");
        var bl = FindDeep(root, "BookLight");
        w.bookLight = bl != null ? bl.GetComponent<Light>() : null;
        w.burst = FindDeep(root, "MagicBurst");
        if (w.ring != null) foreach (Transform c in w.ring) { var f = c.Find("Flame"); if (f != null) w.flames.Add(f); }
        return w;
    }

    /// <summary>The same maths the Basilisk room's own SpellBook uses (0 = closed, 1 = open).</summary>
    static void BookPose(float open, out float coverZ, out float spineZ, out Vector3 spinePos, out float bodyX)
    {
        coverZ = 180f * (1f - open);
        spineZ = coverZ * 0.5f;
        const float hinge = 0.03f;
        spinePos = new Vector3(0f, hinge, 0f) + Quaternion.Euler(0f, 0f, spineZ) * Vector3.down * Mathf.Lerp(0.002f, hinge + 0.001f, open);
        bodyX = 0.3f * 0.5f * (1f - open);
    }

    static void SetBookPose(World w, float open)
    {
        if (w.cover == null || w.spine == null || w.body == null) return;
        BookPose(open, out float cz, out float sz, out Vector3 sp, out float bx);
        w.cover.localRotation = Quaternion.Euler(0f, 0f, cz);
        w.spine.localRotation = Quaternion.Euler(0f, 0f, sz);
        w.spine.localPosition = sp;
        w.body.localPosition = new Vector3(bx, w.body.localPosition.y, w.body.localPosition.z);
    }

    /// <summary>Curves that open (open0 -> open1) the book between t0 and t1.</summary>
    static void BookCurves(AnimationClip clip, World w, float t0, float t1, float open0, float open1)
    {
        if (w.cover == null) return;
        const int n = 14;
        var times = new float[n + 1]; var cz = new float[2 * (n + 1)]; var sz = new float[2 * (n + 1)];
        var spx = new float[2 * (n + 1)]; var spy = new float[2 * (n + 1)]; var bx = new float[2 * (n + 1)];
        for (int i = 0; i <= n; i++)
        {
            float k = Mathf.SmoothStep(0f, 1f, i / (float)n);
            BookPose(Mathf.Lerp(open0, open1, k), out float c, out float s, out Vector3 p, out float b);
            float t = Mathf.Lerp(t0, t1, i / (float)n);
            cz[2 * i] = sz[2 * i] = spx[2 * i] = spy[2 * i] = bx[2 * i] = t;
            cz[2 * i + 1] = c; sz[2 * i + 1] = s; spx[2 * i + 1] = p.x; spy[2 * i + 1] = p.y; bx[2 * i + 1] = b;
        }
        GameFlowKit.Curve(clip, w.root, w.cover, typeof(Transform), "localEulerAnglesRaw.z", cz);
        GameFlowKit.Curve(clip, w.root, w.spine, typeof(Transform), "localEulerAnglesRaw.z", sz);
        GameFlowKit.Curve(clip, w.root, w.spine, typeof(Transform), "m_LocalPosition.x", spx);
        GameFlowKit.Curve(clip, w.root, w.spine, typeof(Transform), "m_LocalPosition.y", spy);
        GameFlowKit.Curve(clip, w.root, w.body, typeof(Transform), "m_LocalPosition.x", bx);
    }

    // ================================================================ B: the opening UI
    static void BuildOpeningUi(World w)
    {
        var ui = GameFlowKit.Empty("UI", w.root, Vector3.zero);

        // title floating above the book
        var titleGo = new GameObject("Title");
        titleGo.transform.SetParent(ui, false);
        titleGo.transform.localPosition = new Vector3(0f, 3.1f, 0.5f);
        var title = titleGo.AddComponent<TextMeshPro>();
        var font = GameFlowKit.Load<TMP_FontAsset>(GameFlowKit.FontBold);
        if (font != null) title.font = font;
        title.isRightToLeftText = true;
        title.text = "סודות הוגוורטס";
        title.fontSize = 7f;
        title.alignment = TextAlignmentOptions.Center;
        title.color = GameFlowKit.Gold;
        title.rectTransform.sizeDelta = new Vector2(9f, 1.6f);
        title.textWrappingMode = TextWrappingModes.NoWrap;

        // story panel (left), controls panel (right), Start button (centre, low)
        var story = GameFlowKit.WorldCanvas("StoryCanvas", ui, new Vector3(-1.5f, 1.55f, -2.4f), new Vector3(0f, -18f, 0f), new Vector2(900f, 640f), 1.35f);
        GameFlowKit.FramedPanel("Panel", story.transform, new Vector2(900f, 640f), Vector2.zero);
        GameFlowKit.Text("Heading", story.transform, "המשימה", 62f, GameFlowKit.Gold, new Vector2(800f, 100f), new Vector2(0f, 230f), true);
        GameFlowKit.Text("Body", story.transform,
            "נקלעתם לאגף מסתורי בטירת הוגוורטס.\nהקסם חוסם את כל הדרכים.\n\nפתרו את האתגרים הקסומים וברחו,\nלפני שהזמן אוזל!",
            46f, new Color(0.95f, 0.92f, 0.85f), new Vector2(800f, 420f), new Vector2(0f, -40f));

        var ctrl = GameFlowKit.WorldCanvas("ControlsCanvas", ui, new Vector3(1.5f, 1.55f, -2.4f), new Vector3(0f, 18f, 0f), new Vector2(900f, 640f), 1.35f);
        GameFlowKit.FramedPanel("Panel", ctrl.transform, new Vector2(900f, 640f), Vector2.zero);
        GameFlowKit.Text("Heading", ctrl.transform, "בקרים", 62f, GameFlowKit.Gold, new Vector2(800f, 100f), new Vector2(0f, 245f), true);
        GameFlowKit.Text("Rows", ctrl.transform,
            "תנועה – הסטיק השמאלי\nסיבוב – הסטיק הימני\nאחיזה בחפצים – כפתור האחיזה בצד הבקר\n" +
            "לחשים – B פותח את הגלגל, הסטיק הימני בוחר, ההדק הימני מפעיל\nטלפורטציה (כשהיא זמינה) – דחיפת הסטיק קדימה",
            38f, new Color(0.95f, 0.92f, 0.85f), new Vector2(820f, 440f), new Vector2(0f, -30f), false, TextAlignmentOptions.Right);

        var start = GameFlowKit.WorldCanvas("StartCanvas", ui, new Vector3(0f, 1.0f, -2.2f), new Vector3(15f, 0f, 0f), new Vector2(700f, 260f), 1.1f);
        var btn = GameFlowKit.MakeButton("StartButton", start.transform, "התחל משחק", new Vector2(560f, 150f), new Vector2(0f, 25f), 80f);
        var box = btn.gameObject.AddComponent<BoxCollider>();              // lets a mouse ray / the VR ray find it too
        box.size = new Vector3(560f, 150f, 20f);
        GameFlowKit.Text("PcHint", start.transform, "מחשב: Enter או Space", 30f, new Color(0.8f, 0.78f, 0.7f, 0.8f), new Vector2(600f, 50f), new Vector2(0f, -100f));

        var ctl = w.root.gameObject.AddComponent<OpeningSceneController>();
        ctl.startButton = btn;
        ctl.menuGroups = new[] { story.GetComponent<CanvasGroup>(), ctrl.GetComponent<CanvasGroup>(), start.GetComponent<CanvasGroup>() };
        ctl.canvases = new[] { story, ctrl, start };
        ctl.audioParent = w.root;
    }

    // ================================================================ C1: the cutscene
    static void BuildCutscene(World w)
    {
        // remove a previous cutscene
        foreach (var n in new[] { "Cutscene" }) { var old = FindDeep(w.root, n); if (old != null) Object.DestroyImmediate(old.gameObject); }
        var cut = GameFlowKit.Empty("Cutscene", w.root, Vector3.zero);

        var runeTex = GameFlowKit.Load<Texture2D>("Assets/SnakeRoom/Generated/Stage6b/Stage6b_IceRune.png");
        var runeMat = GameFlowKit.Glow("GF_Rune", runeTex != null ? runeTex : GameFlowKit.Tex("glow.png"), new Color(1f, 0.8f, 0.4f, 0.9f), false);
        var rune = GameFlowKit.Quad("RuneCircle", cut, new Vector3(0f, 0.03f, 0f), new Vector3(90f, 0f, 0f), new Vector2(5f, 5f), runeMat);
        rune.transform.localScale = new Vector3(0.001f, 0.001f, 1f);
        var flash = GameFlowKit.MakeLight("FlashLight", cut, new Vector3(0f, 1.5f, -0.5f), LightType.Point, new Color(1f, 0.95f, 0.8f), 0f, 14f);

        var cap = GameFlowKit.WorldCanvas("CaptionCanvas", cut, new Vector3(0f, 2.1f, -2.7f), Vector3.zero, new Vector2(1400f, 200f), 1.6f);
        string[] lines = { "ספר עתיק נפתח מעצמו...", "הקסם סוגר את הדרכים", "מצאו את הדרך החוצה, לפני שהזמן אוזל!" };
        var groups = new CanvasGroup[3];
        for (int i = 0; i < 3; i++)
        {
            var g = Group("Caption" + (i + 1), cap.transform);
            ((RectTransform)g).sizeDelta = new Vector2(1400f, 200f);
            groups[i] = g.GetComponent<CanvasGroup>();
            groups[i].alpha = 0f;
            GameFlowKit.Text("Text", g, lines[i], 70f, new Color(1f, 0.93f, 0.75f), new Vector2(1400f, 200f), Vector2.zero, true);
        }
        cap.GetComponent<GraphicRaycaster>().enabled = false;
        cap.GetComponent<UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster>().enabled = false;

        const float Len = 13f;
        var clip = GameFlowKit.NewClip("Opening_Cutscene");
        BookCurves(clip, w, 0.8f, 4.2f, 0f, 1f);
        if (w.book != null) GameFlowKit.Curve(clip, w.root, w.book, typeof(Transform), "m_LocalPosition.y", 0f, 1.02f, 0.8f, 1.02f, 3.4f, 1.36f);
        if (w.bookLight != null) GameFlowKit.Curve(clip, w.root, w.bookLight.transform, typeof(Light), "m_Intensity", 0f, 2.4f, 2f, 2.4f, 6f, 4.5f, 9f, 3.2f);
        GameFlowKit.Curve(clip, w.root, w.ring, typeof(Transform), "localEulerAnglesRaw.y", 0f, 0f, Len, 70f);
        GameFlowKit.Curve(clip, w.root, w.ring, typeof(Transform), "m_LocalPosition.y", 0f, 0f, 3f, 0f, 9f, 0.5f, Len, 0.5f);
        GameFlowKit.Curve(clip, w.root, rune.transform, typeof(Transform), "m_LocalScale.x", 0f, 0.001f, 4f, 0.001f, 8f, 1f);
        GameFlowKit.Curve(clip, w.root, rune.transform, typeof(Transform), "m_LocalScale.y", 0f, 0.001f, 4f, 0.001f, 8f, 1f);
        GameFlowKit.Curve(clip, w.root, rune.transform, typeof(Transform), "localEulerAnglesRaw.y", 4f, 0f, Len, 90f);
        GameFlowKit.Curve(clip, w.root, flash.transform, typeof(Light), "m_Intensity", 0f, 0f, 9.8f, 0f, 11.2f, 10f, 12.7f, 0f);
        if (w.burst != null) GameFlowKit.Switch(clip, w.root, w.burst, 10.3f);
        GameFlowKit.Curve(clip, w.root, groups[0].transform, typeof(CanvasGroup), "m_Alpha", 0f, 0f, 1.2f, 0f, 2f, 1f, 4.2f, 1f, 5f, 0f);
        GameFlowKit.Curve(clip, w.root, groups[1].transform, typeof(CanvasGroup), "m_Alpha", 0f, 0f, 4.8f, 0f, 5.6f, 1f, 8f, 1f, 8.8f, 0f);
        GameFlowKit.Curve(clip, w.root, groups[2].transform, typeof(CanvasGroup), "m_Alpha", 0f, 0f, 8.6f, 0f, 9.4f, 1f, 11.8f, 1f, 12.6f, 0f);
        GameFlowKit.FinishClip(clip, Len, "OnCutsceneEnd");

        var ctrl = GameFlowKit.NewController("Opening_Cutscene", clip, false);
        var animator = w.root.GetComponent<Animator>();
        if (animator == null) animator = w.root.gameObject.AddComponent<Animator>();
        animator.runtimeAnimatorController = ctrl;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        var oc = w.root.GetComponent<OpeningSceneController>();
        if (oc != null) { oc.cutsceneAnimator = animator; oc.cutsceneSeconds = Len; }
        AssetDatabase.SaveAssets();
    }

    // ================================================================ C2: endings
    static void BuildEnding(bool success, string path)
    {
        var w = BuildWorld(success ? "success" : "fail");
        var ui = GameFlowKit.Empty("UI", w.root, Vector3.zero);
        var canvas = GameFlowKit.WorldCanvas("EndingCanvas", ui, new Vector3(0f, 1.95f, -2.5f), Vector3.zero, new Vector2(1400f, 800f), 1.9f);
        GameFlowKit.FramedPanel("Panel", canvas.transform, new Vector2(1400f, 800f), Vector2.zero).GetComponent<Image>().color = new Color(1f, 0.82f, 0.45f, 0.5f);
        string[] texts = success
            ? new[] { "ברחתם!", "הקסם הוסר, והשערים נפתחו.\nהוגוורטס שקטה שוב, עד הסוד הבא.", "" }
            : new[] { "הזמן אזל", "הקסם השתלט על המקום, והדרכים נסגרו.\nאולי בפעם הבאה תמצאו את הדרך החוצה.", "" };
        var titleG = Group("G_Title", canvas.transform);
        GameFlowKit.Text("Title", titleG, texts[0], 130f, success ? GameFlowKit.Gold : new Color(0.75f, 0.65f, 1f), new Vector2(1300f, 190f), new Vector2(0f, 250f), true);
        var lineG = Group("G_Lines", canvas.transform);
        GameFlowKit.Text("Lines", lineG, texts[1], 56f, new Color(0.96f, 0.93f, 0.85f), new Vector2(1300f, 250f), new Vector2(0f, 60f));
        var timeG = Group("G_Time", canvas.transform);
        var timeText = GameFlowKit.Text("Time", timeG, "", 64f, GameFlowKit.Gold, new Vector2(1300f, 90f), new Vector2(0f, -110f), true);
        var btnG = Group("G_Buttons", canvas.transform);
        var again = GameFlowKit.MakeButton("NewGame", btnG, "משחק חדש", new Vector2(520f, 120f), new Vector2(-300f, -270f), 60f);
        var menu = GameFlowKit.MakeButton("Menu", btnG, "חזרה לתפריט הראשי", new Vector2(520f, 120f), new Vector2(300f, -270f), 54f);
        foreach (var b in new[] { again, menu }) { var bc = b.gameObject.AddComponent<BoxCollider>(); bc.size = new Vector3(520f, 120f, 20f); }
        GameFlowKit.Text("PcHint", btnG, "מחשב: Enter = משחק חדש, Backspace = תפריט", 28f, new Color(0.8f, 0.78f, 0.7f, 0.8f), new Vector2(1200f, 40f), new Vector2(0f, -345f));

        var ctl = w.root.gameObject.AddComponent<EndingSceneController>();
        ctl.success = success;
        ctl.timeText = timeText;
        ctl.menuButton = menu;
        ctl.newGameButton = again;
        ctl.buttonsGroup = btnG.GetComponent<CanvasGroup>();
        ctl.canvases = new[] { canvas };

        const float Len = 12f;
        var clip = GameFlowKit.NewClip(success ? "Ending_Success" : "Ending_Fail");
        GameFlowKit.Curve(clip, w.root, titleG, typeof(CanvasGroup), "m_Alpha", 0f, 0f, 1.5f, 0f, 3.2f, 1f, Len, 1f);
        GameFlowKit.Curve(clip, w.root, lineG, typeof(CanvasGroup), "m_Alpha", 0f, 0f, 3.5f, 0f, 5.2f, 1f, Len, 1f);
        GameFlowKit.Curve(clip, w.root, timeG, typeof(CanvasGroup), "m_Alpha", 0f, 0f, 5.6f, 0f, 6.8f, 1f, Len, 1f);
        if (success)
        {
            BookCurves(clip, w, 0.6f, 3.6f, 0f, 1f);
            if (w.book != null) GameFlowKit.Curve(clip, w.root, w.book, typeof(Transform), "m_LocalPosition.y", 0f, 1.02f, 0.6f, 1.02f, 3.6f, 1.45f);
            GameFlowKit.Curve(clip, w.root, w.bookLight.transform, typeof(Light), "m_Intensity", 0f, 0.6f, 5f, 3.8f, Len, 3.4f);
            GameFlowKit.Curve(clip, w.root, w.ring, typeof(Transform), "m_LocalPosition.y", 0f, 0f, 9f, 0.7f, Len, 0.7f);
            GameFlowKit.Curve(clip, w.root, w.ring, typeof(Transform), "localEulerAnglesRaw.y", 0f, 0f, Len, 40f);
            if (w.burst != null) GameFlowKit.Switch(clip, w.root, w.burst, 1.2f);
        }
        else
        {
            BookCurves(clip, w, 1.2f, 4.2f, 1f, 0f);
            GameFlowKit.Curve(clip, w.root, w.bookLight.transform, typeof(Light), "m_Intensity", 0f, 1.2f, 2f, 1.2f, 6f, 0.25f, Len, 0.2f);
            GameFlowKit.Curve(clip, w.root, w.ring, typeof(Transform), "m_LocalPosition.y", 0f, 0f, 9f, -0.7f, Len, -0.7f);
            for (int i = 0; i < w.flames.Count; i++) GameFlowKit.Switch(clip, w.root, w.flames[i], 0.01f, 1.5f + i * 0.28f);
        }
        GameFlowKit.FinishClip(clip, Len, null);
        var ctrl = GameFlowKit.NewController(success ? "Ending_Success" : "Ending_Fail", clip, true);
        var animator = w.root.gameObject.AddComponent<Animator>();
        animator.runtimeAnimatorController = ctrl;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        Save(path);
    }

    static Transform Group(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        ((RectTransform)go.transform).sizeDelta = new Vector2(1400f, 800f);
        go.AddComponent<CanvasGroup>();
        return go.transform;
    }
}
