using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Part of "Install All": the book cage in the Basilisk room (around the Glacius book). Built as a child of the book's own parent
/// (the room object that stands 100 m below the world's zero), in that object's local coordinates, so it is always where the book is.
/// </summary>
public static partial class SalazarInstaller
{
    const string CageName = "SalazarBookCage";
    const float CageHeight = 1.6f;

    static void BuildCage(Scene scene, Material glowTemplate)
    {
        // ---- find the book
        SnakeRoomController room = null;
        foreach (var go in scene.GetRootGameObjects())
        {
            room = go.GetComponentInChildren<SnakeRoomController>(true);
            if (room != null) break;
        }
        if (room == null || room.book == null || room.book.parent == null)
        {
            Debug.LogError(Tag + " CAGE: the SnakeRoomController with its \"book\" was not found. The book cage was NOT built.");
            return;
        }
        Transform bookParent = room.book.parent;
        Vector3 bp = room.book.localPosition;                  // the book in the room's own coordinates (x 6.2, y 1.2, z 4)
        RemoveNamed(scene, CageName);

        // ---- materials (plain colours; distinct names, so the treasure room's materials are not touched)
        var metal = MakeSolid("Cage_DarkMetal", new Color(0.20f, 0.18f, 0.16f));
        var bronze = MakeSolid("Cage_Bronze", new Color(0.50f, 0.32f, 0.14f));
        var gold = MakeSolid("Cage_Gold", new Color(0.96f, 0.75f, 0.28f));
        var emerald = MakeSolid("Cage_Emerald", new Color(0.07f, 0.55f, 0.30f));
        var crystalIdle = MakeUnlit("Cage_CrystalIdle", new Color(0.06f, 0.38f, 0.22f));      // V5: unlit = even brightness from every side
        var crystalCharged = MakeUnlit("Cage_CrystalCharged", new Color(0.55f, 1f, 0.75f));
        var lockMat = MakeSolid("Cage_LockCrystal", new Color(0.55f, 0.12f, 0.38f));

        // ---- the Animator: two real clips + a controller
        var open = MakeCageClip("Salazar_CageOpen", true);
        var close = MakeCageClip("Salazar_CageClose", false);
        var controller = MakeController("Salazar_Cage", open, close);
        if (open == null || close == null || controller == null)
        {
            Debug.LogError(Tag + " CAGE: the animation files could not be built. The book cage was NOT built.");
            return;
        }

        var meshCrystal = MakeCrystalMesh("Salazar_CrystalMesh", 6, 0.07f, 0.16f, 0.10f);
        var meshLock = MakeCrystalMesh("Salazar_LockMesh", 6, 0.09f, 0.14f, 0.13f);

        var root = new GameObject(CageName);
        root.transform.SetParent(bookParent, false);
        root.transform.localPosition = Vector3.zero;
        root.transform.localRotation = Quaternion.identity;
        var parts = new GameObject("Parts");
        parts.transform.SetParent(root.transform, false);
        var pt = parts.transform;
        // V4: the cage is built around the PARTS origin (cage centre, on the floor). SalazarCage.Relocate moves "Parts" to the real book at run time.
        float cx = 0f, cz = 0f, baseY = 0f;

        // ---- the cage (Animator on "Cage"; the two door leaves and the cap move)
        var cage = new GameObject("Cage");
        cage.transform.SetParent(pt, false);
        cage.transform.localPosition = new Vector3(cx, baseY, cz);
        const float R = 0.55f, H = CageHeight;
        Prim(PrimitiveType.Cylinder, "BaseDisc", cage.transform, new Vector3(0f, 0.015f, 0f), new Vector3(R * 2.5f, 0.015f, R * 2.5f), metal, true, null);
        Prim(PrimitiveType.Cylinder, "BaseRing", cage.transform, new Vector3(0f, 0.045f, 0f), new Vector3(R * 2.15f, 0.015f, R * 2.15f), gold, false, null);

        // back bars + rails (fixed)
        var backAngles = new List<float> { -110f, -80f, -50f, -20f, 10f, 40f, 70f, 110f };
        for (int i = 0; i < backAngles.Count; i++)
        {
            Vector2 p = Ring(R, backAngles[i]);
            Bar(cage.transform, "BackBar_" + i, new Vector3(p.x, 0f, p.y), H, metal, true);
            if (i > 0) { Vector2 q = Ring(R, backAngles[i - 1]); Rails(cage.transform, "BackRail_" + i, q, p, H, bronze); }
        }
        // two door leaves: each has its own pivot at the outer bar (110 deg / 250 deg), so the leaf swings away from the front
        var doorL = LeafBuild(cage.transform, "DoorL", R, H, new[] { 110f, 133f, 156f, 177f }, metal, bronze);
        var doorR = LeafBuild(cage.transform, "DoorR", R, H, new[] { 250f, 227f, 204f, 183f }, metal, bronze);

        // the cap (rises a little when the cage opens)
        var cap = new GameObject("Cap");
        cap.transform.SetParent(cage.transform, false);
        cap.transform.localPosition = new Vector3(0f, H, 0f);
        Prim(PrimitiveType.Cylinder, "CapRing", cap.transform, new Vector3(0f, 0.01f, 0f), new Vector3(R * 2.15f, 0.015f, R * 2.15f), gold, false, null);
        Prim(PrimitiveType.Sphere, "CapDome", cap.transform, new Vector3(0f, 0.05f, 0f), new Vector3(R * 2.1f, 0.30f, R * 2.1f), metal, false, null);
        Prim(PrimitiveType.Sphere, "Finial", cap.transform, new Vector3(0f, 0.20f, 0f), new Vector3(0.10f, 0.14f, 0.10f), gold, false, null);

        // ---- the metal lock on the door (falls to the floor and disappears when the cage opens)
        var pad = new GameObject("Padlock");
        pad.transform.SetParent(cage.transform, false);
        pad.transform.localPosition = new Vector3(-R - 0.07f, 0.95f, 0f);
        Prim(PrimitiveType.Cube, "Hasp", pad.transform, new Vector3(0.06f, 0.02f, 0f), new Vector3(0.025f, 0.07f, 0.22f), gold, false, null);
        Prim(PrimitiveType.Cube, "Body", pad.transform, new Vector3(0f, -0.03f, 0f), new Vector3(0.11f, 0.17f, 0.15f), bronze, false, null);
        Prim(PrimitiveType.Cube, "FrontPlate", pad.transform, new Vector3(-0.058f, -0.03f, 0f), new Vector3(0.012f, 0.13f, 0.11f), gold, false, null);
        Prim(PrimitiveType.Cube, "Keyhole", pad.transform, new Vector3(-0.066f, -0.04f, 0f), new Vector3(0.008f, 0.05f, 0.015f), metal, false, null);
        Prim(PrimitiveType.Sphere, "KeyholeRound", pad.transform, new Vector3(-0.066f, -0.01f, 0f), new Vector3(0.012f, 0.03f, 0.03f), metal, false, null);
        Prim(PrimitiveType.Cylinder, "ShackleL", pad.transform, new Vector3(0f, 0.115f, -0.05f), new Vector3(0.022f, 0.045f, 0.022f), metal, false, null);
        Prim(PrimitiveType.Cylinder, "ShackleR", pad.transform, new Vector3(0f, 0.115f, 0.05f), new Vector3(0.022f, 0.045f, 0.022f), metal, false, null);
        Prim(PrimitiveType.Cylinder, "ShackleTop", pad.transform, new Vector3(0f, 0.16f, 0f), new Vector3(0.022f, 0.052f, 0.022f), metal, false, new Vector3(90f, 0f, 0f));
        var padBox = pad.AddComponent<BoxCollider>();
        padBox.center = new Vector3(0f, 0.02f, 0f);
        padBox.size = new Vector3(0.13f, 0.30f, 0.17f);
        var padRb = pad.AddComponent<Rigidbody>();
        padRb.isKinematic = true;                       // switched on by SalazarCage when the cage opens

        var anim = cage.AddComponent<Animator>();
        anim.runtimeAnimatorController = controller;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        // ---- the crystal stand (west of the cage; the player stands in front of it)
        float sx = cx - 3.0f;
        var stand = new GameObject("CrystalStand");
        stand.transform.SetParent(pt, false);
        stand.transform.localPosition = new Vector3(sx, 0f, cz);
        Prim(PrimitiveType.Cylinder, "Foot", stand.transform, new Vector3(0f, 0.05f, 0f), new Vector3(0.50f, 0.05f, 0.50f), metal, true, null);
        Prim(PrimitiveType.Cylinder, "Column", stand.transform, new Vector3(0f, 0.48f, 0f), new Vector3(0.24f, 0.43f, 0.24f), metal, true, null);
        Prim(PrimitiveType.Cylinder, "Collar", stand.transform, new Vector3(0f, 0.86f, 0f), new Vector3(0.34f, 0.03f, 0.34f), bronze, false, null);
        Prim(PrimitiveType.Cube, "Plate", stand.transform, new Vector3(0f, 0.915f, 0f), new Vector3(0.44f, 0.03f, 0.36f), gold, true, null);
        Prim(PrimitiveType.Cube, "RailN", stand.transform, new Vector3(0f, 0.95f, 0.115f), new Vector3(0.40f, 0.04f, 0.03f), gold, false, null);
        Prim(PrimitiveType.Cube, "RailS", stand.transform, new Vector3(0f, 0.95f, -0.115f), new Vector3(0.40f, 0.04f, 0.03f), gold, false, null);

        // ---- the crystal (grab with the grip, charge with the trigger, throw)
        var cGo = new GameObject("CageCrystal");
        cGo.transform.SetParent(pt, false);
        cGo.transform.localPosition = new Vector3(sx, 1.00f, cz);      // SalazarCage.Relocate sets the real place at run time
        cGo.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);       // lies along x, pointing at the cage
        var cBody = CrystalMesh("Body", cGo.transform, meshCrystal, crystalIdle);
        var cBox = cGo.AddComponent<BoxCollider>();
        cBox.size = new Vector3(0.15f, 0.34f, 0.15f);
        var rb = cGo.AddComponent<Rigidbody>();
        rb.mass = 0.3f;
        rb.linearDamping = 0.1f;
        rb.angularDamping = 0.5f;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        var cGrab = AddGrab(cGo, 1 << 0, true);
        var cGlow = AddGlow(cGo.transform, "Glow", Vector3.zero, 0.55f, false, true, glowTemplate, new Color(0.35f, 1f, 0.6f), 0f, 0f);
        var crystal = cGo.AddComponent<SalazarCrystal>();
        crystal.grab = cGrab;
        crystal.glow = cGlow;
        crystal.body = cBody;
        crystal.idleMat = crystalIdle;
        crystal.chargedMat = crystalCharged;

        // ---- three lock crystals on bronze posts (between the stand and the cage, easy to hit)
        var locks = new SalazarLock[3];
        float[] ang = { 142f, 180f, 218f };
        for (int i = 0; i < 3; i++)
        {
            Vector2 p = Ring(1.5f, ang[i]);          // SalazarCage.Relocate may move the posts if something stands there
            var post = new GameObject("LockPost_" + i);
            post.transform.SetParent(pt, false);
            post.transform.localPosition = new Vector3(cx + p.x, 0f, cz + p.y);
            Prim(PrimitiveType.Cylinder, "Foot", post.transform, new Vector3(0f, 0.04f, 0f), new Vector3(0.32f, 0.04f, 0.32f), metal, true, null);
            Prim(PrimitiveType.Cylinder, "Shaft", post.transform, new Vector3(0f, 0.55f, 0f), new Vector3(0.14f, 0.50f, 0.14f), bronze, true, null);
            Prim(PrimitiveType.Cylinder, "Cup", post.transform, new Vector3(0f, 1.07f, 0f), new Vector3(0.28f, 0.03f, 0.28f), gold, false, null);
            var lg = new GameObject("LockCrystal_" + i);
            lg.transform.SetParent(post.transform, false);
            lg.transform.localPosition = new Vector3(0f, 1.32f, 0f);
            var lBody = CrystalMesh("Body", lg.transform, meshLock, lockMat);
            var sc = lg.AddComponent<SphereCollider>();
            sc.radius = 0.2f;
            var zone = new GameObject("ForgivingZone");
            zone.transform.SetParent(lg.transform, false);
            var zc = zone.AddComponent<SphereCollider>();
            zc.isTrigger = true;
            zc.radius = 0.5f;
            var lGlow = AddGlow(lg.transform, "Glow", Vector3.zero, 0.75f, false, true, glowTemplate, new Color(0.9f, 0.3f, 0.65f), 0f, 0f);
            var lk = lg.AddComponent<SalazarLock>();
            lk.body = lBody;
            lk.glow = lGlow;
            lk.aimPoint = lg.transform;
            locks[i] = lk;
        }

        var spot = new GameObject("TestSpot");
        spot.transform.SetParent(pt, false);
        spot.transform.localPosition = new Vector3(sx - 1.6f, 0f, cz);

        var sc2 = root.AddComponent<SalazarCage>();
        sc2.parts = parts;
        sc2.animator = anim;
        sc2.doorL = doorL;
        sc2.doorR = doorR;
        sc2.cap = cap.transform;
        sc2.locks = locks;
        sc2.crystal = crystal;
        sc2.testSpot = spot.transform;
        sc2.stand = stand.transform;
        sc2.padlock = pad.transform;
        sc2.posts = new Transform[3];
        for (int i = 0; i < 3; i++) sc2.posts[i] = locks[i].transform.parent;
        Debug.Log(Tag + " CAGE built under \"" + bookParent.name + "\" around the book at local " + bp.ToString("0.00") + " (cage root: " + CageName + ").");
    }

    static Vector2 Ring(float r, float deg) { float a = deg * Mathf.Deg2Rad; return new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r); }

    static GameObject Bar(Transform parent, string name, Vector3 pos, float h, Material mat, bool collider)
    {
        return Prim(PrimitiveType.Cylinder, name, parent, pos + new Vector3(0f, h * 0.5f, 0f), new Vector3(0.035f, h * 0.5f, 0.035f), mat, collider, null);
    }

    /// <summary>Three thin rails (top, middle, bottom) between two bars (no collider).</summary>
    static void Rails(Transform parent, string name, Vector2 a, Vector2 b, float h, Material mat)
    {
        Vector2 d = b - a;
        float len = d.magnitude;
        float yaw = -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        Vector2 m = (a + b) * 0.5f;
        foreach (float y in new[] { 0.07f, h * 0.5f, h - 0.04f })
            Prim(PrimitiveType.Cube, name, parent, new Vector3(m.x, y, m.y), new Vector3(len, 0.03f, 0.03f), mat, false, new Vector3(0f, yaw, 0f));
    }

    /// <summary>A door leaf: an empty pivot on the first bar, with its bars and rails around it (so rotating the pivot swings it).</summary>
    static Transform LeafBuild(Transform cage, string name, float R, float h, float[] angles, Material metal, Material bronze)
    {
        Vector2 pivot = Ring(R, angles[0]);
        var leaf = new GameObject(name);
        leaf.transform.SetParent(cage, false);
        leaf.transform.localPosition = new Vector3(pivot.x, 0f, pivot.y);
        for (int i = 0; i < angles.Length; i++)
        {
            Vector2 p = Ring(R, angles[i]) - pivot;
            Bar(leaf.transform, name + "_Bar_" + i, new Vector3(p.x, 0f, p.y), h, metal, true);
            if (i > 0) Rails(leaf.transform, name + "_Rail_" + i, Ring(R, angles[i - 1]) - pivot, p, h, bronze);
        }
        return leaf.transform;
    }

    static Renderer CrystalMesh(string name, Transform parent, Mesh mesh, Material mat)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return r;
    }

    /// <summary>A pointed crystal (a prism with a point at both ends), flat-shaded, saved as a mesh asset. Long axis = Y.</summary>
    static Mesh MakeCrystalMesh(string name, int sides, float radius, float halfBody, float tip)
    {
        GameEnsure();
        string path = Gen + "/Meshes/" + name + ".asset";
        var verts = new List<Vector3>();
        var tris = new List<int>();
        System.Action<Vector3, Vector3, Vector3> tri = (a, b, c) =>
        {
            int i = verts.Count;
            // the front side must face away from the middle of the crystal (Unity: the normal is cross(b-a, c-a)); fix the winding here
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), (a + b + c) / 3f) < 0f) { var tmp = b; b = c; c = tmp; }
            verts.Add(a); verts.Add(b); verts.Add(c);
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
        };
        var top = new Vector3(0f, halfBody + tip, 0f);
        var bot = new Vector3(0f, -halfBody - tip, 0f);
        for (int i = 0; i < sides; i++)
        {
            float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
            var t0 = new Vector3(Mathf.Cos(a0) * radius, halfBody, Mathf.Sin(a0) * radius);
            var t1 = new Vector3(Mathf.Cos(a1) * radius, halfBody, Mathf.Sin(a1) * radius);
            var b0 = new Vector3(t0.x, -halfBody, t0.z);
            var b1 = new Vector3(t1.x, -halfBody, t1.z);
            tri(t0, t1, top);          // upper point (wound so that the outside faces away from the axis)
            tri(t0, b0, t1);           // the side: two triangles
            tri(t1, b0, b1);
            tri(b0, bot, b1);          // lower point
        }
        var mesh = new Mesh { name = name };
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        return AssetDatabase.LoadAssetAtPath<Mesh>(path);
    }

    static void GameEnsure() { GameFlowKit.EnsureFolder(Gen + "/Meshes"); }

    static void RemoveNamed(Scene scene, string name)
    {
        var doomed = new List<GameObject>();
        foreach (var go in scene.GetRootGameObjects())
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
                if (t.name == name) doomed.Add(t.gameObject);
        foreach (var d in doomed) if (d != null) Object.DestroyImmediate(d);
    }

    static AnimationClip MakeCageClip(string name, bool open)
    {
        string path = Gen + "/Animation/" + name + ".anim";
        var clip = new AnimationClip { name = name, frameRate = 60f };
        clip.legacy = false;
        // door leaves swing 105 degrees away (left +, right -); the cap rises 0.3 m
        var doorL = Scaled(open, 105f, 1.4f);
        var doorR = Scaled(open, -105f, 1.4f);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("DoorL", typeof(Transform), "localEulerAnglesRaw.y"), doorL);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("DoorR", typeof(Transform), "localEulerAnglesRaw.y"), doorR);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("Cap", typeof(Transform), "m_LocalPosition.y"), CapCurve(open));
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = false;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(clip, path);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var saved = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        int curves = saved != null ? AnimationUtility.GetCurveBindings(saved).Length : 0;
        Debug.Log(Tag + " Clip " + name + ": " + curves + " curves, " + (saved != null ? saved.length.ToString("0.00") : "?") + " s.");
        if (saved == null || curves == 0) { Debug.LogError(Tag + " The clip " + name + " came out EMPTY."); return null; }
        return saved;
    }

    // smooth 0 -> value (open) or value -> 0 (close) over "len" seconds
    static AnimationCurve Scaled(bool open, float value, float len)
    {
        float from = open ? 0f : value, to = open ? value : 0f;
        return new AnimationCurve(new Keyframe(0f, from, 0f, 0f), new Keyframe(len * 0.6f, Mathf.Lerp(from, to, 0.85f)), new Keyframe(len, to, 0f, 0f));
    }

    // the cap first rises (during the open) and returns to its starting height on close; its starting height is the cage height
    static AnimationCurve CapCurve(bool open)
    {
        const float h = CageHeight;
        float from = open ? h : h + 0.3f, to = open ? h + 0.3f : h;
        return new AnimationCurve(new Keyframe(0f, from, 0f, 0f), new Keyframe(0.8f, Mathf.Lerp(from, to, 0.9f)), new Keyframe(1.4f, to, 0f, 0f));
    }

    static void VerifyCage(ref int problems)
    {
        var cage = Object.FindFirstObjectByType<SalazarCage>(FindObjectsInactive.Include);
        if (cage == null) { Debug.LogError("[Salazar] VERIFY CAGE: the book cage is not in the scene. Run Install All."); problems++; return; }
        int before = problems;
        int n = 0;
        foreach (var c in Object.FindObjectsByType<SalazarCage>(FindObjectsInactive.Include, FindObjectsSortMode.None)) n++;
        if (n != 1) { Debug.LogError("[Salazar] VERIFY CAGE: " + n + " cages found (expected 1)."); problems++; }
        var room = Object.FindFirstObjectByType<SnakeRoomController>(FindObjectsInactive.Include);
        if (room == null || room.book == null) { Debug.LogError("[Salazar] VERIFY CAGE: the room controller or its book is missing."); problems++; }
        else if (cage.transform.parent != room.book.parent) { Debug.LogError("[Salazar] VERIFY CAGE: the cage is not in the book's own parent (positions would be wrong)."); problems++; }
        if (cage.locks == null || cage.locks.Length != 3) { Debug.LogError("[Salazar] VERIFY CAGE: 3 lock crystals expected."); problems++; }
        else foreach (var l in cage.locks)
            {
                if (l == null || l.body == null || l.GetComponentsInChildren<Collider>(true).Length < 2) { Debug.LogError("[Salazar] VERIFY CAGE: a lock crystal is incomplete (needs a body and 2 colliders: solid + forgiving zone)."); problems++; }
            }
        if (cage.crystal == null || cage.crystal.grab == null || cage.crystal.GetComponent<Rigidbody>() == null) { Debug.LogError("[Salazar] VERIFY CAGE: the throwable crystal needs an XRGrabInteractable and a Rigidbody."); problems++; }
        else Debug.Log("[Salazar] VERIFY CAGE: crystal throwOnDetach=" + cage.crystal.grab.throwOnDetach + ", movement=" + cage.crystal.grab.movementType);
        if (cage.doorL == null || cage.doorR == null || cage.cap == null) { Debug.LogError("[Salazar] VERIFY CAGE: door leaves or cap missing."); problems++; }
        if (cage.animator == null || !(cage.animator.runtimeAnimatorController is AnimatorController ac)) { Debug.LogError("[Salazar] VERIFY CAGE: the cage has no AnimatorController."); problems++; }
        else
        {
            var clips = ac.animationClips;
            if (clips.Length < 2) { Debug.LogError("[Salazar] VERIFY CAGE: fewer than 2 clips."); problems++; }
            foreach (var clip in clips)
            {
                int curves = AnimationUtility.GetCurveBindings(clip).Length;
                Debug.Log("[Salazar] VERIFY CAGE: clip " + clip.name + ": " + curves + " curves, " + clip.length.ToString("0.00") + " s");
                if (curves == 0) { Debug.LogError("[Salazar] VERIFY CAGE: clip " + clip.name + " is EMPTY."); problems++; }
            }
        }
        if (cage.parts == null) { Debug.LogError("[Salazar] VERIFY CAGE: \"parts\" not assigned."); problems++; }
        if (cage.padlock == null || cage.padlock.GetComponent<Rigidbody>() == null || cage.padlock.GetComponent<Collider>() == null) { Debug.LogError("[Salazar] VERIFY CAGE: the metal lock (padlock with Rigidbody + collider) is missing."); problems++; }
        if (cage.stand == null || cage.posts == null || cage.posts.Length != 3 || System.Array.IndexOf(cage.posts, null) >= 0) { Debug.LogError("[Salazar] VERIFY CAGE: the crystal stand or the 3 lock posts are not linked (they are placed around the real book at run time)."); problems++; }
        if (cage.crystal != null && cage.crystal.grab != null && cage.crystal.grab.throwOnDetach == false) { Debug.LogError("[Salazar] VERIFY CAGE: the crystal does not fly when released (throwOnDetach off)."); problems++; }
        if (problems == before) Debug.Log("[Salazar] VERIFY CAGE: OK (cage, 3 locks, crystal, Animator with 2 clips). Behaviour must still be tested in Play mode and on the headset.");
    }
}
