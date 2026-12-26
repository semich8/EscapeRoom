using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Part of "Install All": the extra hand way to put the shield on its pedestal (XRGrabInteractable on the shield + XRSocketInteractor at the
/// pedestal, own interaction layer). The wand's way (Leviosa carry) is NOT replaced.
/// </summary>
public static partial class SalazarInstaller
{
    const string ShieldLayerName = "SalazarShield";
    const string ShieldSocketName = "SalazarShieldSocket";

    /// <summary>Adds (or finds) a named XR Interaction Layer in the toolkit's layer settings.</summary>
    static int EnsureLayerNamed(string layerName)
    {
        var asset = AssetDatabase.LoadAssetAtPath<Object>(LayerAsset);
        if (asset == null) { Debug.LogError(Tag + " The file " + LayerAsset + " was not found."); return -1; }
        var so = new SerializedObject(asset);
        var names = so.FindProperty("m_LayerNames");
        if (names == null || !names.isArray) { Debug.LogError(Tag + " The layer-names list was not found in " + LayerAsset + "."); return -1; }
        int free = -1;
        for (int i = 0; i < names.arraySize; i++)
        {
            string n = names.GetArrayElementAtIndex(i).stringValue;
            if (n == layerName) return i;
            if (free < 0 && i >= 1 && i < 31 && string.IsNullOrEmpty(n)) free = i;
        }
        if (free < 0) { Debug.LogError(Tag + " No free interaction layer slot for " + layerName + "."); return -1; }
        names.GetArrayElementAtIndex(free).stringValue = layerName;
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssets();
        Debug.Log(Tag + " Added the interaction layer \"" + layerName + "\" at index " + free + ".");
        return free;
    }

    static int LayerIndexOf(string layerName)
    {
        var asset = AssetDatabase.LoadAssetAtPath<Object>(LayerAsset);
        if (asset == null) return -1;
        var names = new SerializedObject(asset).FindProperty("m_LayerNames");
        if (names == null) return -1;
        for (int i = 0; i < names.arraySize; i++)
            if (names.GetArrayElementAtIndex(i).stringValue == layerName) return i;
        return -1;
    }

    static void BuildShield(Scene scene)
    {
        ShieldTarget shield = null;
        foreach (var go in scene.GetRootGameObjects())
        {
            shield = go.GetComponentInChildren<ShieldTarget>(true);
            if (shield != null) break;
        }
        if (shield == null || shield.placePoint == null)
        {
            Debug.LogError(Tag + " SHIELD: the ShieldTarget (with its placePoint) was not found. The shield socket was NOT built.");
            return;
        }
        int layer = EnsureLayerNamed(ShieldLayerName);
        if (layer < 1) return;
        int grabMask = (1 << 0) | (1 << layer);        // hands (Default) + the socket's layer
        int socketMask = 1 << layer;                    // the socket accepts ONLY this layer

        // remove an earlier install (our own components only)
        RemoveNamed(scene, ShieldSocketName);
        var oldGrab = shield.GetComponent<SalazarShieldGrab>();
        if (oldGrab != null) Object.DestroyImmediate(oldGrab);
        var oldXr = shield.GetComponent<XRGrabInteractable>();
        if (oldXr != null) Object.DestroyImmediate(oldXr);

        // the socket at the pedestal's place point
        var sockGo = new GameObject(ShieldSocketName);
        sockGo.transform.SetParent(shield.placePoint.parent, false);
        sockGo.transform.position = shield.placePoint.position;
        sockGo.transform.rotation = shield.placePoint.rotation;
        var trig = sockGo.AddComponent<SphereCollider>();
        trig.isTrigger = true;
        trig.radius = 0.45f;
        var socket = sockGo.AddComponent<XRSocketInteractor>();
        socket.interactionLayers = socketMask;
        socket.showInteractableHoverMeshes = false;
        socket.socketActive = false;

        // the shield: a kinematic Rigidbody (it is moved by scripts and by the hand, never by physics) + the grab
        var rb = shield.GetComponent<Rigidbody>();
        if (rb == null) rb = shield.gameObject.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        // V9 ROOT CAUSE of the invisible handle: it was a CHILD of the shield, and the shield has a non-uniform scale (0.9 / 0.04 / 0.9) AND is rotated 90 degrees.
        // A counter-scale on a child that has its own rotation cannot cancel that scale (the child is sheared / squashed to almost nothing), so the bronze U was there but flat and invisible. (Second cause: the helper class SalazarCounterScale lived inside SalazarShieldGrab.cs; Unity can only keep a component in a saved scene when its class has its own file of the same name, so after saving it became a \"missing script\" and did nothing.)
        // The new GRIP BAR is NOT a child of the shield: it is a child of the shield's alcove (scale 1, no rotation), a plain horizontal bar standing in front of the pedestal's top plate,
        // in the same cool cyan-white as the plate, with a soft pulse while it waits for a hand. SalazarShieldGrab puts it in place when the shield lands.
        RemoveNamed(scene, "SalazarShieldHandle");           // the old experimental handle
        RemoveNamed(scene, "SalazarShieldGripBar");
        var gripGo = new GameObject("SalazarShieldGripBar");
        Transform barParent = shield.transform.parent != null ? shield.transform.parent : shield.transform;
        gripGo.transform.SetParent(barParent, false);
        gripGo.transform.position = shield.placePoint.position + Vector3.up * -0.22f;
        gripGo.transform.rotation = Quaternion.identity;
        // V9.3: the visible handle is made at run time by SalazarShieldGrab (old bronze grip, dark-gold wrap, fine green Slytherin rings). Here only its three plain MATERIALS are made
        // (referenced by the component, so they are included in builds). The blue V9.1 material is deleted.
        GameFlowKit.EnsureFolder(Gen + "/Materials");
        AssetDatabase.DeleteAsset(Gen + "/Materials/Shield_GripBarBright.mat");
        var hBronze = MakeSolid("Shield_HandleBronze", new Color(0.36f, 0.22f, 0.10f));
        var hGold = MakeSolid("Shield_HandleDarkGold", new Color(0.62f, 0.45f, 0.16f));
        var hGreen = MakeSolid("Shield_HandleGreen", new Color(0.05f, 0.34f, 0.19f));
        var gripCol = gripGo.AddComponent<BoxCollider>();                                     // a forgiving grab area around the bar
        gripCol.size = new Vector3(0.76f, 0.24f, 0.24f);
        var gripRb = gripGo.AddComponent<Rigidbody>();
        gripRb.isKinematic = true;
        gripRb.useGravity = false;
        var gripGrab = gripGo.AddComponent<XRGrabInteractable>();
        gripGrab.movementType = XRBaseInteractable.MovementType.Instantaneous;
        gripGrab.interactionLayers = 1 << 0;                                                 // the hands' normal layer (the bar is never carried into a socket)
        gripGrab.throwOnDetach = false;
        gripGrab.trackPosition = false;                                                      // the bar never moves: it is only held; the snake's light logic turns the shield
        gripGrab.trackRotation = false;
        gripGrab.useDynamicAttach = false;
        gripGrab.retainTransformParent = true;
        gripGo.AddComponent<SalazarGripPulse>();
        gripGo.SetActive(false);                                                              // shown by SalazarShieldGrab once the shield stands on the pedestal
        var grab = shield.gameObject.AddComponent<XRGrabInteractable>();
        grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
        grab.interactionLayers = grabMask;
        grab.throwOnDetach = false;
        grab.trackPosition = true;
        grab.trackRotation = true;
        grab.useDynamicAttach = true;
        grab.retainTransformParent = true;
        var sg = shield.gameObject.AddComponent<SalazarShieldGrab>();
        sg.shield = shield;
        sg.grab = grab;
        sg.socket = socket;
        sg.aimGrab = gripGrab;
        sg.gripBar = gripGo.transform;
        sg.handleBronze = hBronze;
        sg.handleGold = hGold;
        sg.handleGreen = hGreen;
        Debug.Log(Tag + " SHIELD: socket \"" + ShieldSocketName + "\" at the pedestal (layer \"" + ShieldLayerName + "\" = " + layer + "), grab on the shield (off until Leviosa lifts it).");
    }

    static void VerifyShield(ref int problems)
    {
        var sg = Object.FindFirstObjectByType<SalazarShieldGrab>(FindObjectsInactive.Include);
        if (sg == null) { Debug.LogError("[Salazar] VERIFY SHIELD: no shield grab in the scene. Run Install All."); problems++; return; }
        int before = problems;
        int layer = LayerIndexOf(ShieldLayerName);
        if (layer < 1) { Debug.LogError("[Salazar] VERIFY SHIELD: the interaction layer \"" + ShieldLayerName + "\" does not exist."); problems++; }
        if (sg.shield == null || sg.shield.placePoint == null) { Debug.LogError("[Salazar] VERIFY SHIELD: ShieldTarget or its placePoint missing."); problems++; }
        if (sg.gripBar == null || sg.aimGrab == null || sg.gripBar.GetComponent<Collider>() == null) { Debug.LogError("[Salazar] VERIFY SHIELD: the grip bar (with a collider and its own XRGrabInteractable) is missing: the placed shield could not be aimed by hand."); problems++; }
        else if (sg.gripBar.IsChildOf(sg.shield.transform)) { Debug.LogError("[Salazar] VERIFY SHIELD: the grip bar is a child of the (non-uniformly scaled) shield: it would be squashed. It must be a child of the alcove."); problems++; }
        if (sg.transform.Find("SalazarShieldHandle") != null) { Debug.LogError("[Salazar] VERIFY SHIELD: the old experimental handle is still there."); problems++; }
        if (sg.grab == null || sg.socket == null) { Debug.LogError("[Salazar] VERIFY SHIELD: grab or socket missing."); problems++; }
        else
        {
            if (layer >= 1)
            {
                if ((int)sg.socket.interactionLayers != (1 << layer)) { Debug.LogError("[Salazar] VERIFY SHIELD: the socket's mask is not only \"" + ShieldLayerName + "\"."); problems++; }
                if (((int)sg.grab.interactionLayers & (1 << layer)) == 0) { Debug.LogError("[Salazar] VERIFY SHIELD: the shield grab does not have the socket's layer."); problems++; }
            }
            var col = sg.socket.GetComponent<Collider>();
            if (col == null || !col.isTrigger) { Debug.LogError("[Salazar] VERIFY SHIELD: the socket needs a trigger collider."); problems++; }
            var rb = sg.GetComponent<Rigidbody>();
            if (rb == null || !rb.isKinematic) { Debug.LogError("[Salazar] VERIFY SHIELD: the shield needs a kinematic Rigidbody."); problems++; }
            if (sg.GetComponentsInChildren<Collider>(true).Length == 0) { Debug.LogError("[Salazar] VERIFY SHIELD: the shield has no collider."); problems++; }
            if (sg.shield != null && sg.shield.placePoint != null)
            {
                float d = Vector3.Distance(sg.socket.transform.position, sg.shield.placePoint.position);
                if (d > 0.05f) Debug.LogWarning("[Salazar] VERIFY SHIELD (warning): the socket is " + d.ToString("0.00") + " m from the place point.");
            }
        }
        if (problems == before) Debug.Log("[Salazar] VERIFY SHIELD: OK (XRGrabInteractable + XRSocketInteractor, own layer, kinematic body). The hand interaction itself must be tested with a headset.");
    }
}

public static partial class SalazarInstaller
{
    /// <summary>Pillars (and their coiled-snake decor) moved out of the view from the shield's stand to the cage: name of the pillar, name of its decor, old x/z, new x/z (room coordinates).
    /// V9.2: the pillar in front of the gate wall. V9.4: the pillar near the shield's side, 2.6 m towards the front wall (found from the sight line shield stand -> cage).</summary>
    static readonly object[][] MovedPillars =
    {
        new object[] { "Pillar_4", "PillarDecor_4", 4f, 3f, 4f, 5.5f },
        new object[] { "Pillar_1", "PillarDecor_1", -4f, -4.6f, -4f, -0.3f },     // V10.2: the V9.4 spot (z -4.6) hid the shield from the entrance door; z -0.3 is clear of the door-to-shield and the shield-to-book sight lines
        new object[] { "Pillar_1", "PillarDecor_1", -4f, -2f, -4f, -0.3f },
    };

    /// <summary>Moves the pillars that hid the book and the cage. The book, the cage, the stand and the crystals are not touched. Safe to run again.</summary>
    static void MoveBlockingPillar(Scene scene)
    {
        foreach (var row in MovedPillars)
        {
            string n1 = (string)row[0], n2 = (string)row[1];
            float ox = (float)row[2], oz = (float)row[3], nx = (float)row[4], nz = (float)row[5];
            int moved = 0;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name != n1 && t.name != n2) continue;
                    Vector3 lp = t.localPosition;
                    if (Mathf.Abs(lp.x - nx) < 0.01f && Mathf.Abs(lp.z - nz) < 0.01f) { moved++; continue; }
                    if (Mathf.Abs(lp.x - ox) > 0.05f || Mathf.Abs(lp.z - oz) > 0.05f) { if (IsKnownPillarSpot(t.name, lp)) { moved++; continue; } Debug.LogWarning(Tag + " PILLAR: \"" + t.name + "\" is at " + lp.ToString("0.00") + ", not where expected (" + ox + ", y, " + oz + "); left alone."); continue; }
                    Undo.RecordObject(t, "Move pillar");
                    t.localPosition = new Vector3(nx, lp.y, nz);
                    EditorUtility.SetDirty(t);
                    moved++;
                    Debug.Log(Tag + " PILLAR: \"" + t.name + "\" moved from (" + ox + ", " + lp.y.ToString("0.0") + ", " + oz + ") to (" + nx + ", " + lp.y.ToString("0.0") + ", " + nz + ") so it no longer hides the book and the cage.");
                }
            if (moved == 0) Debug.LogWarning(Tag + " PILLAR: " + n1 + " was not found; nothing moved.");
        }
    }

    static bool IsKnownPillarSpot(string name, Vector3 lp)
    {
        foreach (var r in MovedPillars)
        {
            if ((string)r[0] != name && (string)r[1] != name) continue;
            if (Mathf.Abs(lp.x - (float)r[4]) < 0.01f && Mathf.Abs(lp.z - (float)r[5]) < 0.01f) return true;
        }
        return false;
    }

    static void VerifyPillar(ref int problems)
    {
        foreach (var row in MovedPillars)
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if ((t.name == (string)row[0] || t.name == (string)row[1]) && Mathf.Abs(t.localPosition.x - (float)row[2]) < 0.05f && Mathf.Abs(t.localPosition.z - (float)row[3]) < 0.05f)
                { Debug.LogError("[Salazar] VERIFY PILLAR: \"" + t.name + "\" is still at its old place (" + row[2] + ", " + row[3] + "), in the way of the book and the cage. Run Install All."); problems++; }
    }
}
