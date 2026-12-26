using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// V11 architecture + diagnostics (part of Install All, runs after V10, safe to run again).
///  1. MOULDINGS FOR EVERY ROOM. V10 gave only the Basilisk room a stepped plinth and a cornice. Here the same real-geometry mouldings are laid along the inner face of every wall slab of the lobby, the magic
///     corridor (library), the treasure room and the other rooms of the scene. Walls are found by name ("Wall..."), measured with their renderer bounds (axis-aligned walls only), and the side that faces the
///     room is found by pointing at the middle of that room's walls. Pieces have no colliders, are not Static, sit 4 cm clear of the wall (no z-fighting), and stop where a wall slab stops (door openings stay open).
///  2. HIERARCHY REPORT: Assets/SnakeRoom/V11/Reports/hierarchy_&lt;scene&gt;.txt lists every object of the scene (path, world bounds, mesh, components, materials). It is what lets the next model replacement be exact
///     instead of guessed. Written on every run.
/// Revert: Tools/Basilisk/V11/2) Remove the V11 mouldings.
/// </summary>
public static class SnakeRoomV11
{
    const string Tag = "[V11]";
    const string TrimName = "V11_Trim";
    const string ReportDir = "Assets/SnakeRoom/V11/Reports";
    static readonly string[] RoomRoots = { "EntranceLobby", "MagicCorridor", "TreasureRoom", "SalazarChamber", "SalazarAbyss" };

    [MenuItem("Tools/Basilisk/V11/1) Apply architecture + write the hierarchy report")]
    public static void MenuApply()
    {
        if (EditorApplication.isPlaying) { Debug.LogError(Tag + " Stop Play mode first."); return; }
        var scene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
        ApplyAll(scene);
        if (scene.IsValid()) { UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene); }
    }

    [MenuItem("Tools/Basilisk/V11/2) Remove the V11 mouldings")]
    public static void MenuRemove()
    {
        if (EditorApplication.isPlaying) { Debug.LogError(Tag + " Stop Play mode first."); return; }
        var scene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
        int n = Remove(scene);
        if (scene.IsValid()) { UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene); }
        Debug.Log(Tag + " " + n + " moulding group(s) removed.");
    }

    public static void ApplyAll(Scene scene)
    {
        if (!scene.IsValid()) return;
        try { WriteReport(scene); } catch (System.Exception e) { Debug.LogWarning(Tag + " report skipped: " + e.Message); }
        Mesh plinth, cornice; Material mat;
        if (!SnakeRoomV10.TrimKit(out plinth, out cornice, out mat)) { Debug.LogWarning(Tag + " MOULDINGS: the V10 moulding meshes are missing; run the V10 step first. Nothing built."); return; }
        Remove(scene);
        int rooms = 0, pieces = 0;
        foreach (var root in scene.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t == null || System.Array.IndexOf(RoomRoots, t.name) < 0) continue;
                if (t.GetComponentInParent<SnakeRoomController>(true) != null) continue;           // the Basilisk room has its own mouldings (V10)
                int n = BuildRoom(t, plinth, cornice, mat);
                if (n > 0) { rooms++; pieces += n; }
            }
        Debug.Log(Tag + " ARCHITECTURE: " + pieces + " moulding piece(s) in " + rooms + " room(s). Hierarchy report: " + ReportDir + ".");
    }

    struct Wall { public Transform t; public Bounds b; public bool alongX; }

    static int BuildRoom(Transform room, Mesh plinth, Mesh cornice, Material mat)
    {
        var walls = new List<Wall>();
        foreach (var r in room.GetComponentsInChildren<MeshRenderer>(false))
        {
            string n = r.gameObject.name;
            if (!n.StartsWith("Wall")) continue;
            string l = n.ToLowerInvariant();
            if (l.Contains("top") || l.Contains("lintel") || l.Contains("plug") || l.Contains("window") || l.Contains("rest")) continue;
            if (r.transform.parent != null && r.transform.parent.name == TrimName) continue;
            float yaw = Mathf.Repeat(r.transform.eulerAngles.y, 90f);
            if (yaw > 1f && yaw < 89f) continue;                                           // only axis-aligned slabs
            var b = r.bounds;
            bool thinX = b.size.x < b.size.z;
            float thin = thinX ? b.size.x : b.size.z, len = thinX ? b.size.z : b.size.x;
            if (thin > 1.3f || len < 0.8f || b.size.y < 2.0f) continue;
            walls.Add(new Wall { t = r.transform, b = b, alongX = !thinX });
        }
        if (walls.Count < 2) return 0;
        Vector3 mid = Vector3.zero;
        foreach (var w in walls) mid += w.b.center;
        mid /= walls.Count;
        var group = new GameObject(TrimName).transform;
        group.SetParent(room, true);
        int made = 0;
        for (int i = 0; i < walls.Count; i++)
        {
            var w = walls[i];
            Vector3 c = w.b.center;
            float thin = w.alongX ? w.b.size.z : w.b.size.x, len = w.alongX ? w.b.size.x : w.b.size.z;
            // which way is "into the room": towards the middle of the room's walls along the thin axis
            float sign = w.alongX ? Mathf.Sign(mid.z - c.z) : Mathf.Sign(mid.x - c.x);
            if (Mathf.Abs(w.alongX ? mid.z - c.z : mid.x - c.x) < 0.3f) continue;          // ambiguous (the wall is in the middle): do nothing rather than guess
            Vector3 face = c;
            if (w.alongX) face.z += sign * (thin * 0.5f + 0.04f); else face.x += sign * (thin * 0.5f + 0.04f);
            float yaw = w.alongX ? (sign > 0 ? -90f : 90f) : (sign > 0 ? 0f : 180f);       // local +X of the profile must point into the room
            float cy = w.b.max.y - 0.38f;
            float length = len - 0.02f;
            if (length < 0.6f) continue;
            Piece(group, "Plinth_" + w.t.name + "_" + i, plinth, mat, new Vector3(face.x, w.b.min.y, face.z), yaw, length);
            Piece(group, "Cornice_" + w.t.name + "_" + i, cornice, mat, new Vector3(face.x, cy, face.z), yaw, length);
            made += 2;
        }
        if (made == 0) Object.DestroyImmediate(group.gameObject);
        return made;
    }

    static void Piece(Transform group, string name, Mesh mesh, Material mat, Vector3 worldPos, float yaw, float length)
    {
        SnakeRoomV10.AddPiece(group, name, mesh, mat, Vector3.zero, yaw, length);
        var t = group.Find(name);
        if (t != null) { t.position = worldPos; t.rotation = Quaternion.Euler(0f, yaw, 0f); }
    }

    static int Remove(Scene scene)
    {
        int n = 0;
        if (!scene.IsValid()) return 0;
        foreach (var root in scene.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t != null && t.name == TrimName && t.parent != null) { Object.DestroyImmediate(t.gameObject); n++; }
        return n;
    }

    // ------------------------------------------------------------------ hierarchy report

    static void WriteReport(Scene scene)
    {
        if (!AssetDatabase.IsValidFolder("Assets/SnakeRoom/V11")) AssetDatabase.CreateFolder("Assets/SnakeRoom", "V11");
        if (!AssetDatabase.IsValidFolder(ReportDir)) AssetDatabase.CreateFolder("Assets/SnakeRoom/V11", "Reports");
        var sb = new StringBuilder();
        sb.Append("# scene ").Append(scene.name).Append("\n# path | active | local pos | world bounds center / size | mesh | components | materials(shader)\n");
        foreach (var root in scene.GetRootGameObjects()) Dump(root.transform, "", sb, 0);
        File.WriteAllText(Path.Combine(Directory.GetCurrentDirectory(), ReportDir, "hierarchy_" + scene.name + ".txt"), sb.ToString());
    }

    static void Dump(Transform t, string parent, StringBuilder sb, int depth)
    {
        if (depth > 12) return;
        string path = parent + "/" + t.name;
        var comps = new List<string>();
        foreach (var c in t.GetComponents<Component>()) if (c != null && !(c is Transform)) comps.Add(c.GetType().Name);
        string mesh = "", mats = "", bounds = "";
        var mf = t.GetComponent<MeshFilter>();
        if (mf != null && mf.sharedMesh != null) mesh = mf.sharedMesh.name;
        var r = t.GetComponent<Renderer>();
        if (r != null)
        {
            var b = r.bounds; bounds = b.center.ToString("0.00") + " / " + b.size.ToString("0.00");
            var l = new List<string>();
            foreach (var m in r.sharedMaterials) if (m != null) l.Add(m.name + "(" + (m.shader != null ? m.shader.name : "?") + ")");
            mats = string.Join(",", l);
        }
        sb.Append(path).Append(" | ").Append(t.gameObject.activeSelf ? "on" : "off").Append(" | ").Append(t.localPosition.ToString("0.00")).Append(" | ").Append(bounds).Append(" | ").Append(mesh).Append(" | ").Append(string.Join(",", comps)).Append(" | ").Append(mats).Append('\n');
        foreach (Transform c in t) Dump(c, path, sb, depth + 1);
    }

    // ------------------------------------------------------------------ verify

    public static void Verify(ref int problems)
    {
        int groups = 0, colliders = 0;
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t != null && t.name == TrimName) { groups++; colliders += t.GetComponentsInChildren<Collider>(true).Length; }
        if (colliders > 0) { Debug.LogError("[V11] VERIFY: the V11 mouldings must have no colliders (" + colliders + " found)."); problems++; }
        Debug.Log("[V11] VERIFY: " + groups + " moulding group(s) from V11 in the open scene, no colliders. (0 is fine if this scene has no lobby / corridor / treasure room.)");
    }
}
