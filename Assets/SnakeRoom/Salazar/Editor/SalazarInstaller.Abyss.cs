using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

/// <summary>
/// Part of "Install All": the collapsed segment between the corridor's end doorway (x 28.2) and the treasure room, with three safe stone
/// platforms, real TeleportationAnchors and the fall recovery. It is built as a child of "MagicCorridor" (corridor coordinates; floor = 0).
/// The treasure room is moved east by AbyssShift (the whole "SalazarLegacy" root), so nothing is squeezed into the water channel or the bookshelves.
/// </summary>
public static partial class SalazarInstaller
{
    const float AbyssShift = 14.2f;                 // 1.4 entry + 3 x (2.0 gap + 1.6 platform) + 2.0 gap
    const string AbyssName = "SalazarAbyss";
    const float AbyssX0 = 28.2f;
    const float PitFloorY = -3.3f;

    static void BuildAbyss(Transform corridor, Material floorMat, Material wallMat, Material ceilMat, Material darkMat, Material bronze, Material flame, Material glow)
    {
        var scene = corridor.gameObject.scene;
        RemoveNamed(scene, AbyssName);
        var root = new GameObject(AbyssName);
        root.transform.SetParent(corridor, false);
        root.transform.localPosition = Vector3.zero;
        root.transform.localRotation = Quaternion.identity;
        var rt = root.transform;
        float x1 = AbyssX0 + AbyssShift;            // 42.4: where the treasure room's floor starts

        // V4 (flicker fix): the abyss shell is 2 cm INSIDE the corridor's own wall and ceiling surfaces (inner faces at z 2.52 / 5.48, ceiling at y 3.28), so no two surfaces share a plane where they overlap at the join (x 28.2 .. 28.5)
        // shell: two walls (down to the pit floor), ceiling, pit floor
        float wallH = 3.3f - PitFloorY + 0.1f;      // from the pit floor to the corridor's ceiling
        float wallY = (3.3f + PitFloorY) * 0.5f;
        float len = AbyssShift, cxm = AbyssX0 + len * 0.5f;
        Prim(PrimitiveType.Cube, "WallNorth", rt, new Vector3(cxm, wallY, 2.37f), new Vector3(len, wallH, 0.3f), wallMat, true, null);
        Prim(PrimitiveType.Cube, "WallSouth", rt, new Vector3(cxm, wallY, 5.63f), new Vector3(len, wallH, 0.3f), wallMat, true, null);
        Prim(PrimitiveType.Cube, "Ceiling", rt, new Vector3(cxm, 3.39f, 4f), new Vector3(len, 0.22f, 3.6f), ceilMat, true, null);
        Prim(PrimitiveType.Cube, "PitFloor", rt, new Vector3(cxm, PitFloorY - 0.1f, 4f), new Vector3(len, 0.2f, 3.06f), darkMat, true, null);

        // the safe floors: entry (flush with the corridor), three platforms, the room's landing
        float[] xs = { 28.2f, 31.6f, 35.2f, 38.8f };
        float[] ls = { 1.4f, 1.6f, 1.6f, 1.6f };
        string[] names = { "EntryFloor", "PlatformA", "PlatformB", "PlatformC" };
        var spots = new Transform[5];
        var halves = new float[5];
        var anchors = new TeleportationAnchor[4];
        for (int i = 0; i < 4; i++)
        {
            float cx = xs[i] + ls[i] * 0.5f;
            float topDrop = i == 0 ? 0.004f : 0f;                // the entry floor is 4 mm lower than the corridor's sill: no shared plane at the join
            Prim(PrimitiveType.Cube, names[i], rt, new Vector3(cx, -0.25f - topDrop, 4f), new Vector3(ls[i], 0.5f, 3.06f), floorMat, true, null);
            if (i > 0)
            {
                Prim(PrimitiveType.Cylinder, names[i] + "_Column", rt, new Vector3(cx, (PitFloorY - 0.5f) * 0.5f - 0.25f, 4f), new Vector3(0.9f, (-0.5f - PitFloorY) * 0.5f, 0.9f), darkMat, false, null);
                // broken edge pieces (rubble) on both sides
                Prim(PrimitiveType.Cube, names[i] + "_RubbleW", rt, new Vector3(xs[i] - 0.05f, -0.45f, 3.3f), new Vector3(0.35f, 0.25f, 0.4f), darkMat, false, new Vector3(12f, 25f, 18f));
                Prim(PrimitiveType.Cube, names[i] + "_RubbleE", rt, new Vector3(xs[i] + ls[i] + 0.05f, -0.5f, 4.8f), new Vector3(0.4f, 0.22f, 0.3f), darkMat, false, new Vector3(-10f, -30f, 14f));
            }
            var spot = new GameObject("SafeSpot_" + i).transform;
            spot.SetParent(rt, false);
            spot.localPosition = new Vector3(cx, 0f, 4f);
            spot.localRotation = Quaternion.Euler(0f, 90f, 0f);          // faces along the corridor (+x)
            spots[i] = spot;
            halves[i] = ls[i] * 0.5f;
            if (i > 0) anchors[i - 1] = MakeAnchor(rt, names[i], cx, 0f, ls[i], glow);
        }
        // the landing: on the treasure room's own floor, one metre inside its doorway
        var landSpot = new GameObject("SafeSpot_4").transform;
        landSpot.SetParent(rt, false);
        landSpot.localPosition = new Vector3(x1 + 1.5f, 0f, 4f);
        landSpot.localRotation = Quaternion.Euler(0f, 90f, 0f);
        spots[4] = landSpot;
        halves[4] = 1.6f;
        anchors = new[] { anchors[0], anchors[1], anchors[2], MakeAnchor(rt, "Landing", x1 + 1.5f, 0f, 1.6f, glow) };

        // light (fake fire lights like the rest of the room: bowls with flames and soft halos)
        Sconce(rt, new Vector3(30.6f, 2.0f, 2.6f), new Vector3(0, 0, 1), bronze, flame, glow);
        Sconce(rt, new Vector3(34.4f, 2.0f, 5.4f), new Vector3(0, 0, -1), bronze, flame, glow);
        Sconce(rt, new Vector3(37.9f, 2.0f, 2.6f), new Vector3(0, 0, 1), bronze, flame, glow);
        Sconce(rt, new Vector3(41.1f, 2.0f, 5.4f), new Vector3(0, 0, -1), bronze, flame, glow);
        // a faint warm glow at the bottom of the pit (it only suggests depth)
        var pitGlow = AddGlow(rt, "PitGlow", new Vector3(cxm, PitFloorY + 0.05f, 4f), 5.5f, false, false, glow, new Color(0.9f, 0.35f, 0.15f), 0f, 0f);
        pitGlow.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
        pitGlow.startLevel = 0.35f;

        // the iron gate in the doorway at the end of the original corridor (closed until the water is frozen)
        var gate = BuildGate(rt, darkMat, bronze);
        var rings = new SalazarGlow[anchors.Length];
        for (int i = 0; i < anchors.Length; i++) rings[i] = anchors[i] != null ? anchors[i].GetComponentInChildren<SalazarGlow>(true) : null;

        var ab = root.AddComponent<SalazarAbyss>();
        ab.gate = gate;
        ab.ringGlows = rings;
        ab.corridor = corridor;
        ab.segmentStartX = 28.5f;
        ab.segmentEndX = x1;
        ab.safeSpots = spots;
        ab.safeHalfLength = halves;
        ab.anchors = anchors;
        Debug.Log(Tag + " ABYSS built: x " + AbyssX0 + " .. " + x1 + " (corridor coordinates), 3 platforms + landing with real TeleportationAnchors; the treasure room was moved " + AbyssShift + " m east.");
    }

    /// <summary>A two-leaf iron gate (dark bars, bronze frame, gold knobs) in the doorway x 28.2..28.5, z 3.35..4.65, below the lintel (y 2.4). Each leaf has a collider.</summary>
    static SalazarGate BuildGate(Transform rt, Material metal, Material bronze)
    {
        var gold = MakeSolid("Gate_Gold", new Color(0.96f, 0.75f, 0.28f));
        var iron = MakeSolid("Gate_Iron", new Color(0.16f, 0.15f, 0.14f));
        var go = new GameObject("TeleportGate");
        go.transform.SetParent(rt, false);
        go.transform.localPosition = new Vector3(28.35f, 0f, 4f);
        var gate = go.AddComponent<SalazarGate>();
        const float H = 2.35f, W = 0.65f;
        for (int side = 0; side < 2; side++)
        {
            float dir = side == 0 ? -1f : 1f;                      // left leaf hinges at z 3.35, right leaf at z 4.65
            var pivot = new GameObject(side == 0 ? "LeafL" : "LeafR").transform;
            pivot.SetParent(go.transform, false);
            pivot.localPosition = new Vector3(0f, 0f, dir * 0.65f);
            // frame
            Prim(PrimitiveType.Cube, "Bottom", pivot, new Vector3(0f, 0.12f, -dir * W * 0.5f), new Vector3(0.07f, 0.1f, W), bronze, false, null);
            Prim(PrimitiveType.Cube, "Top", pivot, new Vector3(0f, H - 0.05f, -dir * W * 0.5f), new Vector3(0.07f, 0.1f, W), bronze, false, null);
            Prim(PrimitiveType.Cube, "Mid", pivot, new Vector3(0f, H * 0.5f, -dir * W * 0.5f), new Vector3(0.05f, 0.06f, W), iron, false, null);
            Prim(PrimitiveType.Cube, "Hinge", pivot, new Vector3(0f, H * 0.5f, 0f), new Vector3(0.09f, H, 0.07f), bronze, false, null);
            Prim(PrimitiveType.Cube, "Free", pivot, new Vector3(0f, H * 0.5f, -dir * (W - 0.035f)), new Vector3(0.09f, H, 0.07f), bronze, false, null);
            for (int b = 1; b <= 4; b++)
                Prim(PrimitiveType.Cylinder, "Bar" + b, pivot, new Vector3(0f, H * 0.5f, -dir * (W * b / 5f)), new Vector3(0.035f, H * 0.5f - 0.05f, 0.035f), iron, false, null);
            Prim(PrimitiveType.Sphere, "Knob", pivot, new Vector3(0.06f, H * 0.5f, -dir * (W - 0.1f)), Vector3.one * 0.07f, gold, false, null);
            var col = pivot.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, H * 0.5f, -dir * W * 0.5f);
            col.size = new Vector3(0.12f, H, W);
            if (side == 0) gate.leafL = pivot; else gate.leafR = pivot;
        }
        return gate;
    }

    /// <summary>
    /// V5 flicker fix at the SOURCE. Measured in the scene: the pillars "StepC" (x 26.05..26.35, z up to 2.5 / from 5.5) overlap the first 0.15 m of the corridor's side
    /// walls "WallC" (x 26.2..28.2, inner face also z 2.5 / 5.5) and of the ceiling "CeilingC" (x 26.2..28.2, underside also y 3.2, same as the header "HeaderC"):
    /// two stone surfaces in the same plane = flicker. The walls and the ceiling now START at x 26.35, where the pillars end (same textures, same design,
    /// nothing is shifted; 0.15 m of hidden duplicate surface is removed). The values are absolute, so running it again changes nothing.
    /// </summary>
    static void FixCorridorJoin(Transform corridor)
    {
        int n = 0;
        foreach (var t in corridor.GetComponentsInChildren<Transform>(true))
        {
            if (t.parent != corridor) continue;
            if (t.name == "WallC" || t.name == "CeilingC")
            {
                var s = t.localScale; s.x = 0.925f; t.localScale = s;           // 2.0 m -> 1.85 m
                var p = t.localPosition; p.x = 27.275f; t.localPosition = p;     // x range 26.35 .. 28.2
                n++;
            }
        }
        Debug.Log(Tag + " JOIN: " + n + " corridor piece(s) (WallC x2, CeilingC) no longer overlap the pillars at x 26.2 (expected 3).");
    }

    static TeleportationAnchor MakeAnchor(Transform parent, string name, float x, float y, float length, Material glow)
    {
        var go = new GameObject("Teleport_" + name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(x, y + 0.03f, 4f);
        var col = go.AddComponent<BoxCollider>();
        col.size = new Vector3(length * 0.9f, 0.06f, 2.6f);
        var point = new GameObject("AnchorPoint").transform;
        point.SetParent(go.transform, false);
        point.localPosition = new Vector3(0f, -0.03f, 0f);
        point.localRotation = Quaternion.Euler(0f, 90f, 0f);             // the player arrives facing along the corridor (+x)
        var a = go.AddComponent<TeleportationAnchor>();
        a.teleportAnchorTransform = point;
        a.matchOrientation = MatchOrientation.TargetUpAndForward;
        a.interactionLayers = InteractionLayerMask.GetMask("Teleport");
        var g = AddGlow(go.transform, "TeleportGlow", new Vector3(0f, 0.0f, 0f), Mathf.Min(1.6f, length), true, false, glow, new Color(0.45f, 1f, 0.8f), 0f, 0f);
        g.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
        g.startLevel = 0f;                                   // V5: dark until the water is frozen
        return a;
    }

    static void VerifyAbyss(ref int problems)
    {
        var ab = Object.FindFirstObjectByType<SalazarAbyss>(FindObjectsInactive.Include);
        if (ab == null) { Debug.LogError("[Salazar] VERIFY ABYSS: not in the scene. Run Install All."); problems++; return; }
        int before = problems;
        if (ab.corridor == null || ab.corridor.name != "MagicCorridor" || ab.transform.parent != ab.corridor) { Debug.LogError("[Salazar] VERIFY ABYSS: it must be a child of MagicCorridor."); problems++; }
        if (ab.safeSpots == null || ab.safeSpots.Length != 5 || ab.safeHalfLength == null || ab.safeHalfLength.Length != 5) { Debug.LogError("[Salazar] VERIFY ABYSS: 5 safe spots expected (entry, 3 platforms, landing)."); problems++; }
        else
        {
            foreach (var s in ab.safeSpots) if (s == null) { Debug.LogError("[Salazar] VERIFY ABYSS: a safe spot is missing."); problems++; break; }
            // every safe spot must have solid floor under it
            for (int i = 0; i < ab.safeSpots.Length && ab.safeSpots[i] != null; i++)
            {
                if (!Physics.Raycast(ab.safeSpots[i].position + Vector3.up * 0.5f, Vector3.down, out var hit, 1.5f) && i < 4)
                    Debug.LogWarning("[Salazar] VERIFY ABYSS (warning): no collider under safe spot " + i + " (physics may need Play mode / auto-sync).");
            }
        }
        int layer = InteractionLayerMask.NameToLayer("Teleport");
        if (ab.anchors == null || ab.anchors.Length != 4) { Debug.LogError("[Salazar] VERIFY ABYSS: 4 teleportation anchors expected (3 platforms + landing)."); problems++; }
        else foreach (var a in ab.anchors)
            {
                if (a == null) { Debug.LogError("[Salazar] VERIFY ABYSS: an anchor is missing."); problems++; continue; }
                if (a.GetComponent<Collider>() == null) { Debug.LogError("[Salazar] VERIFY ABYSS: anchor " + a.name + " has no collider."); problems++; }
                if (a.teleportAnchorTransform == null) { Debug.LogError("[Salazar] VERIFY ABYSS: anchor " + a.name + " has no destination."); problems++; }
                if (layer >= 0 && ((int)a.interactionLayers & (1 << layer)) == 0) { Debug.LogError("[Salazar] VERIFY ABYSS: anchor " + a.name + " is not on the \"Teleport\" interaction layer."); problems++; }
            }
        // the rig's real teleport provider must exist in the scene
        if (Object.FindFirstObjectByType<TeleportationProvider>(FindObjectsInactive.Include) == null)
        { Debug.LogWarning("[Salazar] VERIFY ABYSS (warning): no TeleportationProvider found in the open scene (the rig may be a nested prefab; check the rig has one)."); }
        // the treasure room must start where the abyss ends
        var legacy = Object.FindFirstObjectByType<SalazarPuzzle>(FindObjectsInactive.Include);
        if (legacy != null && Mathf.Abs(legacy.transform.localPosition.x - AbyssShift) > 0.01f) { Debug.LogError("[Salazar] VERIFY ABYSS: the treasure room is not shifted by " + AbyssShift + " m. Run Install All."); problems++; }
        if (problems == before) Debug.Log("[Salazar] VERIFY ABYSS: OK (3 platforms + landing, 4 anchors on layer Teleport, fall recovery component). Real teleporting must be tested with a headset.");
    }
}
