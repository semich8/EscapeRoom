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
        // the handle (V5): a short U-shaped grip in dark bronze (two posts and a cross bar, with real thickness), lying across the shield's face inside its outline.
        // It does not glow. A small component keeps its size constant whatever the shield's scale is.
        RemoveNamed(scene, "SalazarShieldHandle");
        var handleGo = new GameObject("SalazarShieldHandle");
        handleGo.transform.SetParent(shield.transform, false);
        // V7: the U handle (a "suitcase handle") is built here only as a shape, in its own frame: +x = away from the shield's rim, +y = the shield's face normal, +z = along the rim.
        // SalazarShieldGrab.PlaceHandle puts it on the TRUE outer rim at run time (right narrow side as the player sees the placed shield), from the shield's real
        // mesh bounds, rotation and scale: no local axis is assumed to be "the right side". 20 cm long, 7.8 cm clear gap to the rim, 3.4 cm thick, dark bronze, no glow.
        handleGo.transform.position = shield.transform.position;
        handleGo.transform.rotation = shield.transform.rotation;
        handleGo.AddComponent<SalazarCounterScale>();                                         // net scale 1 (world metres) even if the shield is scaled
        var hBronze = MakeSolid("Shield_HandleBronze", new Color(0.55f, 0.38f, 0.14f));
        const float reach = 0.095f, halfLen = 0.10f, th = 0.034f;
        foreach (float sz in new[] { -1f, 1f })
        {
            Prim(PrimitiveType.Cylinder, "Post", handleGo.transform, new Vector3(reach * 0.5f, 0f, sz * halfLen), new Vector3(th, reach * 0.5f, th), hBronze, false, new Vector3(0f, 0f, 90f));
            Prim(PrimitiveType.Sphere, "Corner", handleGo.transform, new Vector3(reach, 0f, sz * halfLen), Vector3.one * th * 1.15f, hBronze, false, null);
        }
        Prim(PrimitiveType.Cylinder, "CrossBar", handleGo.transform, new Vector3(reach, 0f, 0f), new Vector3(th, halfLen, th), hBronze, false, new Vector3(90f, 0f, 0f));
        Prim(PrimitiveType.Cube, "RimPlate", handleGo.transform, new Vector3(0.012f, 0f, 0f), new Vector3(0.024f, th * 1.1f, halfLen * 2f + th), hBronze, false, null);    // a small mounting plate on the rim
        var hc = handleGo.AddComponent<BoxCollider>();                                        // the collider covers exactly the U (and a little around it)
        hc.center = new Vector3(reach * 0.5f + 0.01f, 0f, 0f);
        hc.size = new Vector3(reach + 0.06f, 0.09f, halfLen * 2f + 0.07f);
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
        if (sg.transform.Find("SalazarShieldHandle") == null) { Debug.LogError("[Salazar] VERIFY SHIELD: the handle (grip bar with collider) is missing: the placed shield could not be aimed by hand."); problems++; }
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
