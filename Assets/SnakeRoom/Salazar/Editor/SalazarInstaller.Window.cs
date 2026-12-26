using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Part of "Install All": the enchanted window (living picture) on the treasure room's south wall: a gold frame, a surface that shows a
/// RenderTexture, a separate small camera + a miniature night scene (castle, lake, moon, clouds) built from simple unlit shapes, and an Animator
/// with a real looping Animation Clip (the camera flies over the lake, the clouds drift). Everything is a child of the treasure room's root.
/// </summary>
public static partial class SalazarInstaller
{
    const string WindowName = "LivingWindow";
    const float WindowCx = 32.3f, WindowSconceDx = 1.3f;          // V8: the picture's centre x in the room's frame, and the south candles' distance from it

    static Material MakeUnlit(string name, Color c)
    {
        string path = Gen + "/Materials/" + name + ".mat";
        AssetDatabase.DeleteAsset(path);
        var sh = Shader.Find("Universal Render Pipeline/Unlit");
        if (sh == null) { Debug.LogError(Tag + " The shader Universal Render Pipeline/Unlit was not found."); return null; }
        var m = new Material(sh) { name = name };
        m.SetColor("_BaseColor", c);
        AssetDatabase.CreateAsset(m, path);
        return AssetDatabase.LoadAssetAtPath<Material>(path);
    }

    static Mesh MakeConeMesh(string name, int sides)
    {
        GameEnsure();
        string path = Gen + "/Meshes/" + name + ".asset";
        var verts = new List<Vector3>();
        var tris = new List<int>();
        var tip = new Vector3(0f, 0.5f, 0f);
        for (int i = 0; i < sides; i++)
        {
            float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
            var p0 = new Vector3(Mathf.Cos(a0) * 0.5f, -0.5f, Mathf.Sin(a0) * 0.5f);
            var p1 = new Vector3(Mathf.Cos(a1) * 0.5f, -0.5f, Mathf.Sin(a1) * 0.5f);
            // both windings: it is seen from outside only, but an unlit material may be double-sided or not
            int b = verts.Count;
            verts.Add(p0); verts.Add(p1); verts.Add(tip);
            tris.Add(b); tris.Add(b + 2); tris.Add(b + 1);
            tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
        }
        var m = new Mesh { name = name };
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
        return AssetDatabase.LoadAssetAtPath<Mesh>(path);
    }

    static GameObject MeshObj(string name, Transform parent, Vector3 pos, Vector3 scale, Mesh mesh, Material mat)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return go;
    }

    static void BuildWindow(Transform rt, Material gold, Material dark)
    {
        var old = rt.Find(WindowName);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        GameEnsure();
        GameFlowKit.EnsureFolder(Gen + "/Animation");

        // ---- the picture's RenderTexture (small: the headset must stay fast)
        string rtPath = Gen + "/Salazar_WindowView.renderTexture";
        AssetDatabase.DeleteAsset(rtPath);
        var rtex = new RenderTexture(512, 384, 16, RenderTextureFormat.ARGB32) { name = "Salazar_WindowView", antiAliasing = 1, useMipMap = false };
        AssetDatabase.CreateAsset(rtex, rtPath);
        rtex = AssetDatabase.LoadAssetAtPath<RenderTexture>(rtPath);

        var surfMat = MakeUnlit("Salazar_WindowSurface", Color.white);
        surfMat.SetTexture("_BaseMap", rtex);
        var skyMat = MakeUnlit("Salazar_WinSky", new Color(0.10f, 0.14f, 0.30f));
        var lakeMat = MakeUnlit("Salazar_WinLake", new Color(0.03f, 0.06f, 0.14f));
        var moonMat = MakeUnlit("Salazar_WinMoon", new Color(0.95f, 0.95f, 0.82f));
        var roadMat = MakeUnlit("Salazar_WinMoonPath", new Color(0.35f, 0.40f, 0.50f));
        var rockMat = MakeUnlit("Salazar_WinRock", new Color(0.02f, 0.03f, 0.05f));
        var castleMat = MakeUnlit("Salazar_WinCastle", new Color(0.05f, 0.06f, 0.10f));
        var roofMat = MakeUnlit("Salazar_WinRoof", new Color(0.03f, 0.04f, 0.07f));
        var lightMat = MakeUnlit("Salazar_WinLights", new Color(1f, 0.78f, 0.38f));
        var cloudMat = MakeUnlit("Salazar_WinCloud", new Color(0.16f, 0.19f, 0.32f));
        var starMat = MakeUnlit("Salazar_WinStar", new Color(0.9f, 0.92f, 1f));
        var cone = MakeConeMesh("Salazar_Cone", 10);
        var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        var cyl = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
        var sph = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
        var quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");

        // ---- the frame on the south wall (inner face of the wall at z 8.0), between the two south pillars
        float cx = WindowCx, cy = 1.95f, wz = 7.93f;
        var win = new GameObject(WindowName).transform;
        win.SetParent(rt, false);
        win.localPosition = new Vector3(cx, cy, wz);
        win.localRotation = Quaternion.Euler(0f, 180f, 0f);              // the picture faces into the room (-z)
        const float W = 1.5f, H = 1.1f;
        var surf = MeshObj("Picture", win, Vector3.zero, new Vector3(W, H, 1f), quad, surfMat);
        surf.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        Prim(PrimitiveType.Cube, "FrameTop", win, new Vector3(0f, H * 0.5f + 0.06f, 0.02f), new Vector3(W + 0.28f, 0.12f, 0.08f), gold, false, null);
        Prim(PrimitiveType.Cube, "FrameBottom", win, new Vector3(0f, -H * 0.5f - 0.06f, 0.02f), new Vector3(W + 0.28f, 0.12f, 0.08f), gold, false, null);
        Prim(PrimitiveType.Cube, "FrameLeft", win, new Vector3(-W * 0.5f - 0.06f, 0f, 0.02f), new Vector3(0.12f, H, 0.08f), gold, false, null);
        Prim(PrimitiveType.Cube, "FrameRight", win, new Vector3(W * 0.5f + 0.06f, 0f, 0.02f), new Vector3(0.12f, H, 0.08f), gold, false, null);
        Prim(PrimitiveType.Cube, "Backing", win, new Vector3(0f, 0f, -0.04f), new Vector3(W + 0.2f, H + 0.2f, 0.03f), dark, false, null);
        // the frame's top is a little crown: two small gold spheres
        Prim(PrimitiveType.Sphere, "CrownL", win, new Vector3(-0.3f, H * 0.5f + 0.16f, 0.02f), Vector3.one * 0.1f, gold, false, null);
        Prim(PrimitiveType.Sphere, "CrownR", win, new Vector3(0.3f, H * 0.5f + 0.16f, 0.02f), Vector3.one * 0.1f, gold, false, null);

        // ---- the miniature world, far above the room (nothing of the room is in the picture camera's range)
        var world = new GameObject("World").transform;
        world.SetParent(win, false);
        world.position = rt.position + new Vector3(0f, 400f, 0f);
        world.rotation = Quaternion.identity;
        // V7 ROOT CAUSE of the grey window: the scene has EXPONENTIAL FOG (density 0.1, colour 0.2/0.235/0.3 = bluish grey). The miniature stood 110-170 m from the picture
        // camera, where this fog hides everything completely (exp(-0.1 * 112) is almost 0), so the whole picture was just the fog colour. The miniature is now built
        // at 1:50 (every distance 50 times shorter: at most 3.4 m, where the fog is thin), and the window also switches the fog off while its camera draws.
        world.localScale = Vector3.one * 0.02f;
        MeshObj("Sky", world, new Vector3(0f, 40f, 170f), new Vector3(420f, 130f, 1f), quad, skyMat);   // a quad shows its face to a viewer on its -z side: the camera looks along +z
        MeshObj("Lake", world, new Vector3(0f, 0f, 90f), new Vector3(400f, 1f, 260f), cube, lakeMat).transform.localPosition = new Vector3(0f, -0.5f, 90f);
        MeshObj("Moon", world, new Vector3(-30f, 52f, 160f), Vector3.one * 9f, sph, moonMat);
        MeshObj("MoonPath", world, new Vector3(-30f, 0.05f, 100f), new Vector3(9f, 0.05f, 120f), cube, roadMat);
        MeshObj("Cliff", world, new Vector3(0f, -4f, 118f), new Vector3(110f, 36f, 44f), sph, rockMat);
        // the castle: a long hall, towers with pointed roofs, small lit windows
        MeshObj("Hall", world, new Vector3(0f, 18f, 112f), new Vector3(30f, 11f, 10f), cube, castleMat);
        float[] tx = { -17f, -9f, 0f, 8f, 16f, 22f };
        float[] th = { 20f, 28f, 36f, 24f, 31f, 18f };
        for (int i = 0; i < tx.Length; i++)
        {
            float h = th[i];
            MeshObj("Tower" + i, world, new Vector3(tx[i], 12f + h * 0.5f, 112f + (i % 2) * 3f), new Vector3(5.2f, h, 5.2f), cyl, castleMat).transform.localScale = new Vector3(5.2f, h * 0.5f, 5.2f);
            MeshObj("Roof" + i, world, new Vector3(tx[i], 12f + h + 5f, 112f + (i % 2) * 3f), new Vector3(7f, 10f, 7f), cone, roofMat);
        }
        var rnd = new System.Random(7);
        for (int i = 0; i < 26; i++)
        {
            float x = -14f + (float)rnd.NextDouble() * 28f, y = 14f + (float)rnd.NextDouble() * 26f;
            MeshObj("Light" + i, world, new Vector3(x, y, 106f), new Vector3(0.9f, 1.4f, 1f), quad, lightMat);
        }
        for (int i = 0; i < 40; i++)
        {
            float x = -150f + (float)rnd.NextDouble() * 300f, y = 25f + (float)rnd.NextDouble() * 70f;
            MeshObj("Star" + i, world, new Vector3(x, y, 168f), Vector3.one * (0.7f + (float)rnd.NextDouble() * 0.7f), quad, starMat);
        }
        var clouds = new GameObject("Clouds").transform;
        clouds.SetParent(world, false);
        for (int i = 0; i < 4; i++)
            MeshObj("Cloud" + i, clouds, new Vector3(-60f + i * 38f, 46f + (i % 2) * 8f, 150f - i * 6f), new Vector3(46f, 7f, 10f), sph, cloudMat);

        // ---- the picture camera (inside the world, child of the world so the Animator moves it)
        var camGo = new GameObject("Cam");
        camGo.transform.SetParent(world, false);
        camGo.transform.localPosition = new Vector3(0f, 24f, 0f);
        camGo.transform.localRotation = Quaternion.Euler(4f, 0f, 0f);
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.05f, 0.07f, 0.18f);
        cam.fieldOfView = 50f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 12f;
        cam.targetTexture = rtex;
        cam.depth = -50f;
        cam.allowHDR = false;
        cam.allowMSAA = false;
        cam.useOcclusionCulling = false;
        cam.enabled = false;
        var data = camGo.AddComponent<UniversalAdditionalCameraData>();
        data.renderShadows = false;
        data.renderPostProcessing = false;
        data.antialiasing = AntialiasingMode.None;

        // ---- the Animation Clip + Animator (a real looping clip: camera flight + drifting clouds)
        var clip = MakeViewClip("Salazar_WindowViewLoop");
        string ctrlPath = Gen + "/Animation/Salazar_WindowView.controller";
        AssetDatabase.DeleteAsset(ctrlPath);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        var st = ctrl.layers[0].stateMachine.AddState("Loop");
        st.motion = clip;
        ctrl.layers[0].stateMachine.defaultState = st;
        EditorUtility.SetDirty(ctrl);
        var anim = world.gameObject.AddComponent<Animator>();
        anim.runtimeAnimatorController = ctrl;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;            // one small clip: it keeps running, so the picture is alive the moment the camera draws
        anim.applyRootMotion = false;

        var lw = win.gameObject.AddComponent<SalazarLivingWindow>();
        lw.pictureCamera = cam;
        lw.window = surf.transform;
        Debug.Log(Tag + " WINDOW built on the south wall (picture camera + RenderTexture 512x384 + looping clip).");
    }

    static AnimationClip MakeViewClip(string name)
    {
        string path = Gen + "/Animation/" + name + ".anim";
        var clip = new AnimationClip { name = name, frameRate = 30f };
        clip.legacy = false;
        const float T = 40f;
        // the camera: a slow flight towards the castle and back, a gentle sway and a slow turn (every curve ends where it began, so the loop is seamless).
        // V8: the movement is about twice as big as in V7 (same slow 40 s loop), so it is clearly a CAMERA moving through the scene and not a still picture:
        // the camera drifts 14 units sideways, rises, flies 46 units towards the castle (it stands 112 away) and turns 10 degrees; units are of the 1:50 miniature.
        Curve(clip, "Cam", "m_LocalPosition.x", 0f, -14f, 0f, 14f, 0f, T);
        Curve(clip, "Cam", "m_LocalPosition.y", 24f, 33f, 26f, 34f, 24f, T);
        Curve(clip, "Cam", "m_LocalPosition.z", 0f, 24f, 46f, 24f, 0f, T);
        Curve(clip, "Cam", "localEulerAnglesRaw.y", 0f, -10f, 0f, 10f, 0f, T);
        Curve(clip, "Cam", "localEulerAnglesRaw.x", 4f, 7f, 4f, 7f, 4f, T);
        // the clouds drift to the side and back
        Curve(clip, "Clouds", "m_LocalPosition.x", 0f, 22f, 0f, -22f, 0f, T);
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(clip, path);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var saved = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        int curves = saved != null ? AnimationUtility.GetCurveBindings(saved).Length : 0;
        Debug.Log(Tag + " Clip " + name + ": " + curves + " curves, " + (saved != null ? saved.length.ToString("0.0") : "?") + " s, loop.");
        if (saved == null || curves == 0) Debug.LogError(Tag + " The clip " + name + " came out EMPTY.");
        return saved;
    }

    static void Curve(AnimationClip clip, string path, string prop, float v0, float v1, float v2, float v3, float v4, float length)
    {
        var c = new AnimationCurve(new Keyframe(0f, v0), new Keyframe(length * 0.25f, v1), new Keyframe(length * 0.5f, v2), new Keyframe(length * 0.75f, v3), new Keyframe(length, v4));
        for (int i = 0; i < c.length; i++) c.SmoothTangents(i, 0f);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), prop), c);
    }

    static void VerifyWindow(ref int problems)
    {
        var w = Object.FindFirstObjectByType<SalazarLivingWindow>(FindObjectsInactive.Include);
        if (w == null) { Debug.LogError("[Salazar] VERIFY WINDOW: the living window is not in the scene. Run Install All."); problems++; return; }
        int before = problems;
        if (w.pictureCamera == null || w.pictureCamera.targetTexture == null) { Debug.LogError("[Salazar] VERIFY WINDOW: the picture camera or its RenderTexture is missing."); problems++; }
        else Debug.Log("[Salazar] VERIFY WINDOW: RenderTexture " + w.pictureCamera.targetTexture.width + "x" + w.pictureCamera.targetTexture.height + ", camera starts switched off (it is switched on near the window).");
        var anim = w.GetComponentInChildren<Animator>(true);
        if (anim == null || !(anim.runtimeAnimatorController is AnimatorController ac) || ac.animationClips.Length < 1) { Debug.LogError("[Salazar] VERIFY WINDOW: no Animator with a clip."); problems++; }
        else foreach (var clip in ac.animationClips)
            {
                int curves = AnimationUtility.GetCurveBindings(clip).Length;
                Debug.Log("[Salazar] VERIFY WINDOW: clip " + clip.name + ": " + curves + " curves, " + clip.length.ToString("0.0") + " s, loop=" + clip.isLooping);
                if (curves < 3) { Debug.LogError("[Salazar] VERIFY WINDOW: the view clip is empty or too small."); problems++; }
                // V8: the clip must move the CAMERA object itself (path "Cam"), not only the clouds
                int camCurves = 0;
                foreach (var bnd in AnimationUtility.GetCurveBindings(clip)) if (bnd.path == "Cam") camCurves++;
                if (camCurves < 3) { Debug.LogError("[Salazar] VERIFY WINDOW: the clip has only " + camCurves + " curves on the camera (\"Cam\"); the picture would not look like a moving camera."); problems++; }
                else Debug.Log("[Salazar] VERIFY WINDOW: the clip moves the camera itself with " + camCurves + " curves (position and rotation).");
            }
        if (w.window == null) { Debug.LogError("[Salazar] VERIFY WINDOW: the picture surface is missing."); problems++; }
        if (problems == before) Debug.Log("[Salazar] VERIFY WINDOW: OK. How it looks and how fast it runs must be checked in Play mode and on the headset.");
    }
}
