using UnityEngine;
using UnityEngine.XR;

/// <summary>
/// V15: the partner room's hands and wand (CC0 MakeHuman base, her sculpting and poses), shown in place of the skin of our own rig. Only pictures change: our rig still finds the wand's place,
/// the wand tip, the sleeves, every input and every grab. If a mesh is missing nothing happens and the old hands stay.
/// </summary>
[DefaultExecutionOrder(200)]
public class SnakeRoomHands : MonoBehaviour
{
    public Mesh rightHand, leftHand, wand;
    public Material skin, wandMaterial, robe;
    [Header("Right hand in the wand's space, left hand in the controller's space")]
    public Vector3 rightPosition, rightEuler, leftPosition, leftEuler;
    [Tooltip("Where the partner's wand sits on ours (metres along our wand).")] public float wandAlong = 0.045f;
    [Tooltip("Cuffs: where the wrists are, in the space of the new hands.")] public Vector3 rightWrist, leftWrist;

    SkinnedMeshRenderer m_Left; float m_Fist, m_Point; float m_Next; bool m_Done;
    UnityEngine.XR.Interaction.Toolkit.Interactors.XRBaseInteractor[] m_LeftHands;

    void LateUpdate()
    {
        if (!m_Done) { if (Time.unscaledTime < m_Next) return; m_Next = Time.unscaledTime + 0.25f; TryBuild(); return; }
        if (m_Left == null) return;
        float grip = 0f, trig = 0f; var dev = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
        if (dev.isValid) { dev.TryGetFeatureValue(CommonUsages.grip, out grip); dev.TryGetFeatureValue(CommonUsages.trigger, out trig); }
        if (m_LeftHands != null) foreach (var h in m_LeftHands) if (h != null && h.hasSelection) grip = 1f;
        m_Fist = Mathf.MoveTowards(m_Fist, grip, Time.deltaTime * 7f); m_Point = Mathf.MoveTowards(m_Point, Mathf.Clamp01(trig - grip), Time.deltaTime * 7f);
        m_Left.SetBlendShapeWeight(0, 100f * Mathf.SmoothStep(0, 1, m_Point)); m_Left.SetBlendShapeWeight(1, 100f * Mathf.SmoothStep(0, 1, m_Fist));
    }

    void TryBuild()
    {
        var ph = FindFirstObjectByType<PlayerHands>(); if (ph == null || ph.WandTip == null || rightHand == null || leftHand == null || skin == null) return;
        var ourWand = ph.WandTip.parent; var rig = ourWand.parent; var old = rig.Find("RightHand"); m_Done = true;
        if (old != null)
        {
            Hide(old, "Mesh"); Hide(old, "Nails"); var r = Make("V15_RightHand", ourWand, rightHand, false); r.transform.localPosition = rightPosition; r.transform.localRotation = Quaternion.Euler(rightEuler); Cuff(old, r.transform, rightWrist);
        }
        if (wand != null && wandMaterial != null) { var wr = ourWand.GetComponent<MeshRenderer>(); if (wr != null) wr.enabled = false; var w = new GameObject("V15_Wand"); w.transform.SetParent(ourWand, false); w.transform.localPosition = new Vector3(0, 0, wandAlong); float want = ph.WandTip.localPosition.z - wandAlong; w.transform.localScale = new Vector3(1.12f, 1.12f, want / Mathf.Max(0.01f, wand.bounds.max.z)); w.AddComponent<MeshFilter>().sharedMesh = wand; Setup(w.AddComponent<MeshRenderer>(), wandMaterial); }
        var lc = ph.LeftController; var lr = lc != null ? lc.Find("LeftHandRig") : null; var lo = lr != null ? lr.Find("LeftHand") : null;
        if (lo != null)
        {
            Hide(lo, "Mesh"); Hide(lo, "Nails"); m_Left = (SkinnedMeshRenderer)Make("V15_LeftHand", lr, leftHand, true); m_Left.transform.localPosition = leftPosition; m_Left.transform.localRotation = Quaternion.Euler(leftEuler); Cuff(lo, m_Left.transform, leftWrist);
            m_LeftHands = lc.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Interactors.XRBaseInteractor>(true);
        }
        Debug.Log("[SnakeRoom V15] hands and wand of the partner room are shown.");
    }

    static void Hide(Transform h, string n) { var t = h.Find(n); if (t != null) { var r = t.GetComponent<Renderer>(); if (r != null) r.enabled = false; } }
    // the sleeve keeps following the arm (PlayerHands does that every frame); only the place where it starts moves to the new wrist
    void Cuff(Transform oldHand, Transform newHand, Vector3 wrist) { var s = oldHand.Find("Sleeve"); if (s == null) return; s.position = newHand.TransformPoint(wrist); if (robe != null) foreach (var r in s.GetComponentsInChildren<MeshRenderer>(true)) r.sharedMaterial = robe; }
    Renderer Make(string n, Transform p, Mesh m, bool poses)
    {
        var g = new GameObject(n); g.transform.SetParent(p, false); g.layer = p.gameObject.layer; Renderer r;
        if (poses) { var s = g.AddComponent<SkinnedMeshRenderer>(); s.sharedMesh = m; s.localBounds = new Bounds(new Vector3(0, 0, -0.08f), Vector3.one * 0.5f); r = s; } else { g.AddComponent<MeshFilter>().sharedMesh = m; r = g.AddComponent<MeshRenderer>(); }
        Setup(r, skin); return r;
    }
    static void Setup(Renderer r, Material m) { var mf = r.GetComponent<MeshFilter>(); int n = mf != null && mf.sharedMesh != null ? mf.sharedMesh.subMeshCount : 1; var ms = new Material[n]; for (int i = 0; i < n; i++) ms[i] = m; r.sharedMaterials = ms; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off; }
}
