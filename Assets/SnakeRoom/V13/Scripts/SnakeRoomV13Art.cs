using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// V13: the art library of the room. Meshes and materials made by the editor (Tools > Basilisk > V13) are kept here, so the scripts that build things
/// when the game starts (shield body, shield stand, fire bowl, aiming grip) use real models instead of primitives. Without it they fall back to the old look.
/// </summary>
public class SnakeRoomV13Art : MonoBehaviour
{
    public Mesh[] meshes;
    public Material[] materials;

    static SnakeRoomV13Art s_I;
    readonly Dictionary<string, Mesh> m_M = new Dictionary<string, Mesh>();
    readonly Dictionary<string, Material> m_T = new Dictionary<string, Material>();

    public static SnakeRoomV13Art I
    {
        get { if (s_I == null) s_I = Object.FindFirstObjectByType<SnakeRoomV13Art>(FindObjectsInactive.Include); return s_I; }
    }

    public Mesh M(string n)
    {
        if (m_M.Count == 0 && meshes != null) foreach (var m in meshes) if (m != null) m_M[m.name] = m;
        Mesh r; return m_M.TryGetValue("V13_" + n, out r) ? r : null;
    }

    public Material T(string n)
    {
        if (m_T.Count == 0 && materials != null) foreach (var m in materials) if (m != null) m_T[m.name] = m;
        Material r; return m_T.TryGetValue("V13_" + n, out r) ? r : null;
    }

    /// <summary>A new visual (no collider, no shadows) under a parent, or null when the mesh is missing.</summary>
    public GameObject Put(Transform parent, string mesh, params Material[] mats)
    {
        var m = M(mesh); if (m == null) return null;
        var go = new GameObject("V13_" + mesh); go.layer = parent.gameObject.layer; go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = mats;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return go;
    }
}
