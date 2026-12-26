using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// V11 "visual replacement" layer. Swaps the mesh of plain Unity cubes / cylinders for real shaped meshes (chamfered boxes, turned posts, toothed gears, rings, gothic columns)
/// and replaces the torch body by a real iron torch. It NEVER touches transforms, colliders, rigidbodies, joints, XR components or scripts, so every mechanic stays as it was.
/// Safe to re-run (objects already upgraded are skipped). Reversible with "Remove". Writes a log to Assets/SnakeRoom/V11/Reports.
/// </summary>
public static class SnakeRoomV11Replace
{
    const string Tag = "[V11-Replace] ";
    const string TorchName = "V11_Torch";
    static readonly string[] OtherScenes = { "Assets/Scenes/Opening.unity", "Assets/Scenes/Intro_Cutscene.unity", "Assets/Scenes/Ending_Success.unity", "Assets/Scenes/Ending_Fail.unity" };

    [MenuItem("Tools/Basilisk/V11/3) Upgrade the Opening / Intro / Endings scenes (props)")]
    public static void UpgradeOtherScenes()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string back = SceneManager.GetActiveScene().path;
        var log = new StringBuilder();
        foreach (var p in OtherScenes)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(p) == null) { log.AppendLine("missing scene: " + p); continue; }
            var sc = EditorSceneManager.OpenScene(p, OpenSceneMode.Single);
            int n = ApplyScene(sc, log);
            if (n > 0) EditorSceneManager.SaveScene(sc);
            log.AppendLine(p + " -> " + n + " objects upgraded");
        }
        if (!string.IsNullOrEmpty(back)) EditorSceneManager.OpenScene(back, OpenSceneMode.Single);
        WriteLog("replace_other_scenes", log);
    }

    [MenuItem("Tools/Basilisk/V11/4) Remove the V11 mesh replacements (this scene)")]
    public static void RemoveMenu() { var log = new StringBuilder(); int n = Remove(SceneManager.GetActiveScene(), log); WriteLog("remove", log); Debug.Log(Tag + "restored " + n + " objects"); }

    public static void ApplyAll(Scene scene)
    {
        var log = new StringBuilder();
        int n = ApplyScene(scene, log);
        WriteLog("replace_" + scene.name, log);
        Debug.Log(Tag + n + " objects upgraded in " + scene.name);
    }

    public static void Verify(ref int problems)
    {
        int up = 0, bad = 0;
        foreach (var f in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (f.sharedMesh == null) continue;
            if (f.sharedMesh.name.StartsWith(SnakeRoomV11Models.Prefix)) { up++; if (f.sharedMesh.vertexCount < 8) bad++; }
        }
        Debug.Log(Tag + "VERIFY: " + up + " meshes replaced, " + bad + " suspicious");
        if (bad > 0) problems += bad;
    }

    static void WriteLog(string name, StringBuilder sb)
    {
        if (!AssetDatabase.IsValidFolder("Assets/SnakeRoom/V11")) AssetDatabase.CreateFolder("Assets/SnakeRoom", "V11");
        if (!AssetDatabase.IsValidFolder("Assets/SnakeRoom/V11/Reports")) AssetDatabase.CreateFolder("Assets/SnakeRoom/V11", "Reports");
        System.IO.File.WriteAllText(Application.dataPath + "/SnakeRoom/V11/Reports/" + name + ".txt", sb.ToString());
        AssetDatabase.Refresh();
    }

    // ---------------------------------------------------------------- apply

    static bool IsPrim(MeshFilter f, string kind) { return f != null && f.sharedMesh != null && f.sharedMesh.name == kind; }
    static bool Starts(string n, params string[] k) { foreach (var s in k) if (n.StartsWith(s, System.StringComparison.OrdinalIgnoreCase)) return true; return false; }
    static string Sz(Vector3 s) { return Mathf.RoundToInt(s.x * 100) + "x" + Mathf.RoundToInt(s.y * 100) + "x" + Mathf.RoundToInt(s.z * 100); }

    static int ApplyScene(Scene scene, StringBuilder log)
    {
        int count = 0;
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == "Dungeon_Zone") continue;                                     // team-shared object: never touched
            foreach (var f in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (f.GetComponentInParent<Canvas>() != null) continue;
                if (f.sharedMesh == null || f.sharedMesh.name.StartsWith(SnakeRoomV11Models.Prefix)) continue;
                Mesh nm = null; string why = null;
                try { nm = Pick(f, out why); } catch (System.Exception ex) { log.AppendLine("ERROR " + Path(f.transform) + ": " + ex.Message); }
                if (nm == null) continue;
                f.sharedMesh = nm; EditorUtility.SetDirty(f); count++;
                log.AppendLine("ok   " + Path(f.transform) + " -> " + nm.name + " (" + why + ")");
            }
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t != null && (t.name == "Torch_Left" || t.name == "Torch_Right" || (t.name.StartsWith("Torch") && t.parent != null && t.parent.name != "Torch")))
                    if (UpgradeTorch(t, log)) count++;
        }
        if (count > 0) { EditorSceneManager.MarkSceneDirty(scene); AssetDatabase.SaveAssets(); }
        return count;
    }

    static string Path(Transform t) { string s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }

    static Mesh Pick(MeshFilter f, out string why)
    {
        why = null;
        string n = f.gameObject.name; Vector3 ls = f.transform.lossyScale; ls = new Vector3(Mathf.Abs(ls.x), Mathf.Abs(ls.y), Mathf.Abs(ls.z));
        string pn = f.transform.parent != null ? f.transform.parent.name : "";
        if (ls.x < 0.005f || ls.y < 0.005f || ls.z < 0.005f) return null;
        if (IsPrim(f, "Cube"))
        {
            if (Starts(n, "Spoke", "BackRail", "Rail", "Plate", "Padlock", "HubGem", "Tooth", "BarV", "BarH", "RimBronze", "Strap", "LockPlate", "LidMesh", "LidTrim", "LidStrap", "FrameTop", "FrameL", "FrameR", "Lintel", "Leaf", "Arm", "Bracket", "Shelf"))
            {
                float bev = Mathf.Clamp(Mathf.Min(ls.x, Mathf.Min(ls.y, ls.z)) * 0.18f, 0.004f, 0.025f);
                why = "chamfered box, bevel " + Mathf.RoundToInt(bev * 1000) + " mm";
                var size = ls; string key = "V11_BB_" + Sz(size) + "_" + Mathf.RoundToInt(bev * 1000);
                return SnakeRoomV11Models.LoadOrCreate(key, () => SnakeRoomV11Models.BevelBox(size, bev));
            }
            return null;
        }
        if (IsPrim(f, "Cylinder"))
        {
            Vector3 s = f.transform.localScale; s = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
            bool keyObj = pn.IndexOf("Key", System.StringComparison.OrdinalIgnoreCase) >= 0;
            if (Starts(n, "RimOuter")) { why = "toothed gear, 20 teeth"; return SnakeRoomV11Models.LoadOrCreate("V11_CY_Gear20", () => SnakeRoomV11Models.Gear(20, 0f, 0.07f)); }
            if (Starts(n, "Bow")) { why = "ring"; DisableHole(f.transform.parent, true); return SnakeRoomV11Models.LoadOrCreate("V11_CY_Ring", () => SnakeRoomV11Models.Gear(0, 0.62f, 0f)); }
            if (Starts(n, "Column")) { why = "gothic column"; return SnakeRoomV11Models.LoadOrCreate("V11_CY_Column_" + Sz(ls), () => SnakeRoomV11Models.Column(s.x, s.y)); }
            if (Starts(n, "BackBar", "Bar", "Handle") && !Starts(n, "HandleSeat", "HandleStem")) { why = "iron bar with collars"; return SnakeRoomV11Models.LoadOrCreate("V11_CY_Bar", () => SnakeRoomV11Models.Turned(SnakeRoomV11Models.FromFractions(SnakeRoomV11Models.Bar), 12)); }
            if (Starts(n, "Shaft") && keyObj) { why = "key shaft"; return SnakeRoomV11Models.LoadOrCreate("V11_CY_Bar", () => SnakeRoomV11Models.Turned(SnakeRoomV11Models.FromFractions(SnakeRoomV11Models.Bar), 12)); }
            if (Starts(n, "Shaft", "Stem")) { why = "turned baluster"; return SnakeRoomV11Models.LoadOrCreate("V11_CY_Baluster", () => SnakeRoomV11Models.Turned(SnakeRoomV11Models.FromFractions(SnakeRoomV11Models.Baluster), 20)); }
            if (Starts(n, "Foot")) { why = "stepped foot"; return SnakeRoomV11Models.LoadOrCreate("V11_CY_Foot", () => SnakeRoomV11Models.Turned(SnakeRoomV11Models.FromFractions(SnakeRoomV11Models.Foot), 28)); }
            if (Starts(n, "Cup")) { why = "dish"; return SnakeRoomV11Models.LoadOrCreate("V11_CY_Dish", () => SnakeRoomV11Models.Turned(SnakeRoomV11Models.FromFractions(SnakeRoomV11Models.Dish), 28)); }
            if (Starts(n, "Collar", "BaseDisc", "BaseRing", "RimInner", "HandleSeat", "Plate"))
            {
                float c = Mathf.Clamp(Mathf.Min(ls.x * 0.5f, ls.y) * 0.25f, 0.004f, 0.03f);
                why = "chamfered disc";
                var size = ls; string key = "V11_CY_Ch_" + Sz(size) + "_" + Mathf.RoundToInt(c * 1000);
                return SnakeRoomV11Models.LoadOrCreate(key, () => SnakeRoomV11Models.Turned(SnakeRoomV11Models.ChamferProfile(size, c), 32));
            }
        }
        return null;
    }

    static void DisableHole(Transform keyRoot, bool off)
    {
        if (keyRoot == null) return;
        foreach (var r in keyRoot.GetComponentsInChildren<Renderer>(true)) if (r.gameObject.name == "BowHole") r.enabled = !off;
    }

    static bool UpgradeTorch(Transform torch, StringBuilder log)
    {
        if (torch.Find(TorchName) != null) return false;
        Transform body = torch.Find("Body"), rings = torch.Find("Rings");
        if (body == null) return false;
        var bf = body.GetComponent<MeshFilter>(); var br = body.GetComponent<MeshRenderer>();
        if (bf == null || bf.sharedMesh == null || br == null) return false;
        Bounds b = bf.sharedMesh.bounds; Vector3 ls = body.localScale;
        // the torch body must be a tall shape along local Y; anything else is left alone (logged)
        if (b.size.y * Mathf.Abs(ls.y) < b.size.x * Mathf.Abs(ls.x) * 1.5f || b.size.y * Mathf.Abs(ls.y) < b.size.z * Mathf.Abs(ls.z) * 1.5f) { log.AppendLine("skip " + Path(torch) + ": body is not a tall Y shape"); return false; }
        float yMin = (b.min.y) * ls.y, yMax = (b.max.y) * ls.y;
        float r = Mathf.Max(b.extents.x * Mathf.Abs(ls.x), b.extents.z * Mathf.Abs(ls.z));
        if (yMax < yMin) { var tmp = yMin; yMin = yMax; yMax = tmp; }
        float cx = b.center.x * ls.x, cz = b.center.z * ls.z;
        var go = new GameObject(TorchName); go.transform.SetParent(body.parent, false);
        go.transform.localPosition = body.localPosition + body.localRotation * new Vector3(cx, 0, cz); go.transform.localRotation = body.localRotation; go.transform.localScale = Vector3.one;
        var mf = go.AddComponent<MeshFilter>(); var mr = go.AddComponent<MeshRenderer>();
        string key = "V11_Torch_" + Mathf.RoundToInt((yMax - yMin) * 100) + "_" + Mathf.RoundToInt(r * 1000);
        float y0 = yMin, y1 = yMax, rr = r;
        mf.sharedMesh = SnakeRoomV11Models.LoadOrCreate(key, () => SnakeRoomV11Models.Torch(y0, y1, rr));
        mr.sharedMaterial = br.sharedMaterial; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        br.enabled = false; var rf = rings != null ? rings.GetComponent<Renderer>() : null; if (rf != null) rf.enabled = false;
        log.AppendLine("ok   " + Path(torch) + " -> iron torch (" + Mathf.RoundToInt((yMax - yMin) * 100) + " cm); old body/rings hidden, flame and light unchanged");
        return true;
    }

    // ---------------------------------------------------------------- remove

    static int Remove(Scene scene, StringBuilder log)
    {
        int n = 0;
        var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx"); var cyl = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var f in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (f.sharedMesh == null) continue;
                string mn = f.sharedMesh.name;
                if (mn.StartsWith("V11_BB_")) { f.sharedMesh = cube; n++; EditorUtility.SetDirty(f); }
                else if (mn.StartsWith("V11_CY_")) { f.sharedMesh = cyl; n++; EditorUtility.SetDirty(f); if (mn == "V11_CY_Ring") DisableHole(f.transform.parent, false); }
            }
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t == null || t.name != TorchName) continue;
                var p = t.parent; var bd = p != null ? p.Find("Body") : null; var rg = p != null ? p.Find("Rings") : null;
                if (bd != null && bd.GetComponent<Renderer>() != null) bd.GetComponent<Renderer>().enabled = true;
                if (rg != null && rg.GetComponent<Renderer>() != null) rg.GetComponent<Renderer>().enabled = true;
                Object.DestroyImmediate(t.gameObject); n++;
            }
        }
        if (n > 0) EditorSceneManager.MarkSceneDirty(scene);
        return n;
    }
}
