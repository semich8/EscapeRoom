using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// V10 visual upgrade ("PBR-lite" for the Quest 2). Part of Install All (runs at its end, safe to run again) and also available on its own under Tools > Basilisk > V10.
///  1. Generates four small tiling detail-normal textures (rough stone, dark wood, hammered metal, flagstone) with code. They are written ONCE; if a file already exists it is kept, so you can
///     replace any of them with a better texture of your own (same file name) and Install All will never overwrite it.
///  2. Switches the room materials from SnakeRoom/FireLit and SnakeRoom/Baked to SnakeRoom/FireLitPBR and SnakeRoom/BakedPBR (same settings + bump, soft highlights, reflection, cavity).
///     A material that has been upgraded carries the marker _V10Applied = 1 and is never touched again (so your own tweaks stay). The old shader of every changed material is written to
///     Assets/SnakeRoom/V10/Backup/shader_backup.txt, and "Revert" puts it back.
///  3. Builds architectural mouldings (a stepped plinth along the walls and a cornice under the ceiling, with real chamfers) in the Basilisk room. Rebuilt identically each run: no duplicates.
/// If the two new shaders do not compile, NOTHING is changed (a clear error is logged instead).
/// </summary>
public static class SnakeRoomV10
{
    const string Tag = "[V10]";
    const string Root = "Assets/SnakeRoom/V10";
    const string TexDir = Root + "/Textures";
    const string MeshDir = Root + "/Meshes";
    const string BackupDir = Root + "/Backup";
    const string BackupFile = BackupDir + "/shader_backup.txt";
    const string FireLitPBR = "SnakeRoom/FireLitPBR", BakedPBR = "SnakeRoom/BakedPBR", FireLit = "SnakeRoom/FireLit", Baked = "SnakeRoom/Baked";
    const string TrimName = "V10_Trim";
    const string PropsName = "V10_Props";
    const string ScanDir = Root + "/Textures/Scan";
    const string ScanBackupFile = BackupDir + "/scan_backup.txt";
    const float Marker = 3f;                      // V10.2 marker (V10 wrote 1, V10.1 wrote 2: such a material is re-configured once)
    static Texture2D scanAshlarA, scanAshlarN, scanAshlarM, scanDressA, scanDressN, scanDressM, scanWoodN, scanMetalN;
    static bool scanReady;
    static HashSet<string> scanSaved;
    static Dictionary<string, string[]> scanOrig = new Dictionary<string, string[]>();
    static StringBuilder scanBackupSb;
    const string CandleDir = Root + "/CC0/brass_candleholders";
    const string GobletDir = Root + "/CC0/brass_goblets";
    const string ChaliceName = "V10_Chalice";
    static readonly string[] MaterialFolders = { "Assets/SnakeRoom/Materials", "Assets/SnakeRoom/Salazar/Generated", "Assets/GameFlow" };

    enum Cls { Skip, Stone, Wood, Metal }

    // ------------------------------------------------------------------ menu

    [MenuItem("Tools/Basilisk/V10/1) Apply the visual upgrade (also done by Install All)")]
    public static void MenuApply()
    {
        if (EditorApplication.isPlaying) { Debug.LogError(Tag + " Stop Play mode first."); return; }
        var scene = SceneManagerActive();
        ApplyAll(scene);
        if (scene.IsValid()) { UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene); }
    }

    [MenuItem("Tools/Basilisk/V10/2) Revert to the V9.4 look (old shaders back, mouldings removed)")]
    public static void MenuRevert()
    {
        if (EditorApplication.isPlaying) { Debug.LogError(Tag + " Stop Play mode first."); return; }
        int back = 0;
        if (File.Exists(BackupFile))
        {
            foreach (var line in File.ReadAllLines(BackupFile))
            {
                int bar = line.IndexOf('|');
                if (bar <= 0) continue;
                var m = AssetDatabase.LoadAssetAtPath<Material>(line.Substring(0, bar));
                var sh = Shader.Find(line.Substring(bar + 1));
                if (m == null || sh == null) continue;
                m.shader = sh;
                m.SetFloat("_V10Applied", 0f);
                EditorUtility.SetDirty(m);
                back++;
            }
            AssetDatabase.DeleteAsset(BackupFile);
            if (File.Exists(BackupFile)) File.Delete(BackupFile);
        }
        if (File.Exists(ScanBackupFile))
        {
            foreach (var line in File.ReadAllLines(ScanBackupFile))
            {
                var parts = line.Split('|');
                if (parts.Length < 3) continue;
                var m = AssetDatabase.LoadAssetAtPath<Material>(parts[0]);
                if (m == null) continue;
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", string.IsNullOrEmpty(parts[1]) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(parts[1]));
                var c = parts[2].Split(',');
                if (c.Length == 4 && m.HasProperty("_BaseColor"))
                    m.SetColor("_BaseColor", new Color(float.Parse(c[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(c[1], System.Globalization.CultureInfo.InvariantCulture),
                                                       float.Parse(c[2], System.Globalization.CultureInfo.InvariantCulture), float.Parse(c[3], System.Globalization.CultureInfo.InvariantCulture)));
                EditorUtility.SetDirty(m);
            }
            AssetDatabase.DeleteAsset(ScanBackupFile);
            if (File.Exists(ScanBackupFile)) File.Delete(ScanBackupFile);
        }
        var scene = SceneManagerActive();
        int trims = RemoveTrims(scene);
        RemoveProps(scene);
        RemoveChalice(scene);
        AssetDatabase.SaveAssets();
        if (scene.IsValid()) { UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene); }
        Debug.Log(Tag + " REVERT: " + back + " material(s) are back on their old shader, " + trims + " moulding group(s) removed. (The generated textures stay in " + TexDir + ".)");
    }

    [MenuItem("Tools/Basilisk/V10/3) Verify the upgrade")]
    public static void MenuVerify()
    {
        int problems = 0;
        Verify(ref problems);
        if (problems == 0) Debug.Log(Tag + " VERIFY: OK."); else Debug.LogError(Tag + " VERIFY: " + problems + " problem(s) (see above).");
    }

    [MenuItem("Tools/Basilisk/V10/4) Regenerate the four detail textures (overwrites them)")]
    public static void MenuRegenerate()
    {
        foreach (var n in new[] { "v10_stone_n", "v10_wood_n", "v10_metal_n", "v10_flag_n" })
            AssetDatabase.DeleteAsset(TexDir + "/" + n + ".png");
        EnsureTextures();
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    static Scene SceneManagerActive() { return UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene(); }

    // ------------------------------------------------------------------ apply

    public static void ApplyAll(Scene scene)
    {
        string why;
        if (!ShadersOk(out why)) { Debug.LogError(Tag + " The visual upgrade was NOT applied and nothing was changed: " + why); return; }
        EnsureFolder(Root);
        EnsureTextures();
        var stoneN = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/v10_stone_n.png");
        var woodN = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/v10_wood_n.png");
        var metalN = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/v10_metal_n.png");
        var flagN = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/v10_flag_n.png");
        if (stoneN == null || woodN == null || metalN == null || flagN == null) { Debug.LogError(Tag + " The detail textures could not be loaded; nothing was changed."); return; }

        var shFire = Shader.Find(FireLitPBR);
        var shBaked = Shader.Find(BakedPBR);
        var known = LoadBackupPaths();
        scanReady = LoadScanTextures();
        scanSaved = LoadScanSaved();
        scanBackupSb = new StringBuilder();
        var sb = new StringBuilder();
        int upgraded = 0, already = 0, skipped = 0, other = 0, stone = 0, wood = 0, metal = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Material", ExistingFolders()))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null || m.shader == null) continue;
            string sn = m.shader.name;
            bool isFire = sn == FireLit, isBaked = sn == Baked;
            bool isPbr = sn == FireLitPBR || sn == BakedPBR;
            if (isPbr && m.HasProperty("_V10Applied") && m.GetFloat("_V10Applied") >= Marker - 0.5f) { already++; continue; }
            if (!isPbr && !isFire && !isBaked) { other++; continue; }
            Cls c = Classify(m.name);
            if (c == Cls.Skip) { if (isPbr) already++; else skipped++; continue; }
            if (!isPbr)
            {
                if (!known.Contains(path)) { sb.Append(path).Append('|').Append(sn).Append('\n'); known.Add(path); }
                m.shader = isFire ? shFire : shBaked;
            }
            Configure(m, c, stoneN, woodN, metalN, flagN);
            EditorUtility.SetDirty(m);
            upgraded++;
            if (c == Cls.Stone) stone++; else if (c == Cls.Wood) wood++; else metal++;
        }
        if (sb.Length > 0)
        {
            EnsureFolder(BackupDir);
            File.AppendAllText(BackupFile, sb.ToString());
        }
        if (scanBackupSb.Length > 0) { EnsureFolder(BackupDir); File.AppendAllText(ScanBackupFile, scanBackupSb.ToString()); }
        AssetDatabase.SaveAssets();
        EnsureKeepMaterials();
        int trims = BuildTrims(scene);
        int props = 0;
        try { props += BuildFireBowls(scene, shFire); } catch (System.Exception e) { Debug.LogWarning(Tag + " BOWL: skipped (" + e.Message + ")."); }
        try { props += BuildProps(scene, shFire); } catch (System.Exception e) { Debug.LogWarning(Tag + " PROPS: skipped (" + e.Message + ")."); }
        WireRoom(scene, shFire, metalN);
        Debug.Log(Tag + " UPGRADE: " + upgraded + " material(s) switched now (stone " + stone + ", wood " + wood + ", metal " + metal + "), " + already + " were already upgraded (left as they are), "
                  + skipped + " effect / unlit / special ones skipped on purpose, " + other + " use other shaders (not touched). Mouldings: " + trims + " group(s). Candelabra: " + props + ". Old shaders are listed in " + BackupFile + ".");
    }

    /// <summary>Scene part: the run-time helper on the room, and the shield decoration's shader field (its materials are made at run time) pointed at the PBR-lite shader.</summary>
    static void WireRoom(Scene scene, Shader shFire, Texture2D metalN)
    {
        if (!scene.IsValid()) return;
        SnakeRoomController room = null;
        foreach (var root in scene.GetRootGameObjects()) { room = root.GetComponentInChildren<SnakeRoomController>(true); if (room != null) break; }
        if (room == null) return;
        var rt = room.GetComponent<SnakeRoomV10Runtime>();
        if (rt == null) rt = room.gameObject.AddComponent<SnakeRoomV10Runtime>();
        rt.metalDetail = (scanReady && scanMetalN != null) ? scanMetalN : metalN;
        EditorUtility.SetDirty(rt);
        var decor = room.GetComponentInChildren<SnakeRoomShieldDecor>(true);
        if (decor != null && (decor.litShader == null || decor.litShader.name == FireLit))
        {
            decor.litShader = shFire;
            EditorUtility.SetDirty(decor);
            Debug.Log(Tag + " The shield decoration now builds its materials from " + FireLitPBR + ".");
        }
    }

    static string[] ExistingFolders()
    {
        var list = new List<string>();
        foreach (var f in MaterialFolders) if (AssetDatabase.IsValidFolder(f)) list.Add(f);
        return list.ToArray();
    }

    static HashSet<string> LoadBackupPaths()
    {
        var set = new HashSet<string>();
        if (File.Exists(BackupFile))
            foreach (var line in File.ReadAllLines(BackupFile)) { int bar = line.IndexOf('|'); if (bar > 0) set.Add(line.Substring(0, bar)); }
        return set;
    }

    static bool ShadersOk(out string why)
    {
        why = "";
        foreach (var n in new[] { FireLitPBR, BakedPBR })
        {
            var sh = Shader.Find(n);
            if (sh == null) { why = "the shader \"" + n + "\" was not found (wait for Unity to finish importing, then try again)."; return false; }
            foreach (var msg in ShaderUtil.GetShaderMessages(sh))
                if (msg.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error)
                { why = "the shader \"" + n + "\" does not compile: " + msg.message + " (" + msg.file + " line " + msg.line + ")."; return false; }
            if (!sh.isSupported) { why = "the shader \"" + n + "\" is not supported on this graphics device."; return false; }
        }
        return true;
    }

    // names that must never get surface detail: lights, fire, water, ice, glass, crystals, eyes, cloth, effects
    static readonly string[] SkipWords = { "flame", "fire", "glow", "halo", "beam", "mote", "haze", "shaft", "ember", "steam", "hint", "ice", "water", "moon", "window", "screen", "sun", "spill", "pool", "dawn",
        "backdrop", "void", "fog", "crystal", "gem", "eye", "black", "rune", "coal", "carpet", "wax", "banner", "candle", "book", "teddy", "pastel", "cream", "red", "pink", "hallows", "overlay",
        "puddle", "chess", "snake", "scale", "skin", "statue", "bone", "cover", "emerald", "lockcrystal" };
    static readonly string[] MetalWords = { "metal", "iron", "bronze", "gold", "brass", "silver", "ring", "gate", "bowl", "frame", "serpent" };
    static readonly string[] WoodWords = { "oak", "wood", "shelf", "door", "torchwood" };
    static readonly string[] StoneWords = { "stone", "wall", "pillar", "floor", "ceiling", "marble", "slab", "block" };

    static Cls Classify(string name)
    {
        string n = name.ToLowerInvariant();
        foreach (var w in SkipWords) if (n.Contains(w)) { if (w == "black" && n.Contains("marble")) break; return Cls.Skip; }
        foreach (var w in MetalWords) if (n.Contains(w)) return Cls.Metal;
        foreach (var w in WoodWords) if (n.Contains(w)) return Cls.Wood;
        foreach (var w in StoneWords) if (n.Contains(w)) return Cls.Stone;
        return Cls.Skip;
    }

    static void Configure(Material m, Cls c, Texture2D stoneN, Texture2D woodN, Texture2D metalN, Texture2D flagN)
    {
        string n = m.name.ToLowerInvariant();
        if (scanReady)
        {
            if (c == Cls.Stone) { ConfigureStone(m, n); return; }
            // wood and metal keep their own colour; the detail is a REAL scan (fine grained wood, hammered metal) instead of invented noise, and the highlights are soft
            bool wood = c == Cls.Wood;
            Set(m, "_DetailNormal", wood ? scanWoodN : scanMetalN);
            SetF(m, "_DetailMode", 1f); SetF(m, "_DetailUVScale", wood ? 2f : 3f); SetF(m, "_DetailStrength", wood ? 0.45f : 0.35f);
            SetF(m, "_Smoothness", wood ? 0.28f : ((n.Contains("gold") || n.Contains("bronze") || n.Contains("brass")) ? 0.5f : 0.42f));
            SetF(m, "_Metallic", wood ? 0f : 0.8f); SetF(m, "_EnvStrength", wood ? 0.06f : 0.3f); SetF(m, "_Cavity", 0.5f);
            SetF(m, "_V10Applied", Marker);
            return;
        }
        bool floor = n.Contains("floor") || n.Contains("marble");
        Texture2D tex; float smooth, metallic, env, strength, cavity, mode, tiling = 1.6f, uvScale = 5f;
        switch (c)
        {
            case Cls.Stone:
                tex = floor ? flagN : stoneN; smooth = 0.2f; metallic = 0f; env = 0.08f; strength = 0.35f; cavity = 0.5f; mode = 0f; tiling = floor ? 1.2f : 1.6f;
                break;
            case Cls.Wood:
                tex = woodN; smooth = 0.25f; metallic = 0f; env = 0.06f; strength = 0.4f; cavity = 0.5f; mode = 1f; uvScale = 3f;
                break;
            default:
                tex = metalN; smooth = 0.45f; metallic = 0.8f; env = 0.3f; strength = 0.35f; cavity = 0.4f; mode = 1f; uvScale = 6f;
                break;
        }
        Set(m, "_DetailNormal", tex);
        SetF(m, "_DetailMode", mode); SetF(m, "_DetailTiling", tiling); SetF(m, "_DetailUVScale", uvScale); SetF(m, "_DetailStrength", strength);
        SetF(m, "_Smoothness", smooth); SetF(m, "_Metallic", metallic); SetF(m, "_EnvStrength", env); SetF(m, "_Cavity", cavity);
        SetF(m, "_V10Applied", Marker);
    }

    /// <summary>
    /// V10.2: the big ashlar wall texture looked like cartoon bricks with thick black mortar on every surface, so it is NOT used any more. Walls, floors and ceilings go back to their own original colour map
    /// (restored from the backup written by V10.1 if it was replaced) with no extra relief laid over it. Only real carved columns / pillars (and the mouldings) get the carved-stone scan set.
    /// </summary>
    static void ConfigureStone(Material m, string n)
    {
        if (n.Contains("pillar") || n.Contains("column")) { ConfigureScanStone(m, n); return; }
        string path = AssetDatabase.GetAssetPath(m);
        string[] orig;
        if (!string.IsNullOrEmpty(path) && scanOrig.TryGetValue(path, out orig) && orig.Length >= 3)
        {
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", string.IsNullOrEmpty(orig[1]) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(orig[1]));
            var c = orig[2].Split(',');
            if (c.Length == 4 && m.HasProperty("_BaseColor"))
                m.SetColor("_BaseColor", new Color(float.Parse(c[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(c[1], System.Globalization.CultureInfo.InvariantCulture),
                                                   float.Parse(c[2], System.Globalization.CultureInfo.InvariantCulture), float.Parse(c[3], System.Globalization.CultureInfo.InvariantCulture)));
        }
        SetF(m, "_DetailMode", 0f); SetF(m, "_DetailStrength", 0f); SetF(m, "_Cavity", 0f);
        SetF(m, "_Smoothness", 0.2f); SetF(m, "_Metallic", 0f); SetF(m, "_EnvStrength", 0.05f);
        SetF(m, "_V10Applied", Marker);
    }

    /// <summary>Stone: a matching scan set (colour + normal + occlusion/roughness, all from the same stone, all projected the same way). Pillars, columns and marble get the carved "dressed" stone, the rest the ashlar wall.</summary>
    static void ConfigureScanStone(Material m, string n)
    {
        bool dressed = n.Contains("pillar") || n.Contains("column") || n.Contains("marble") || n.Contains("slab");
        SaveScanBackup(m);
        if (m.HasProperty("_BaseMap")) { m.SetTexture("_BaseMap", dressed ? scanDressA : scanAshlarA); m.SetTextureScale("_BaseMap", Vector2.one); m.SetTextureOffset("_BaseMap", Vector2.zero); }
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", dressed ? new Color(1.6f, 1.6f, 1.6f, 1f) : new Color(1.5f, 1.5f, 1.5f, 1f));
        Set(m, "_DetailNormal", dressed ? scanDressN : scanAshlarN);
        Set(m, "_MaskMap", dressed ? scanDressM : scanAshlarM);
        SetF(m, "_DetailMode", 2f); SetF(m, "_DetailTiling", dressed ? 2.4f : 6f); SetF(m, "_DetailStrength", 0.9f);
        SetF(m, "_Smoothness", 0.4f); SetF(m, "_Metallic", 0f); SetF(m, "_EnvStrength", 0.05f); SetF(m, "_Cavity", 0.8f);
        SetF(m, "_V10Applied", Marker);
    }

    static void SaveScanBackup(Material m)
    {
        string path = AssetDatabase.GetAssetPath(m);
        if (string.IsNullOrEmpty(path) || scanSaved.Contains(path) || !m.HasProperty("_BaseMap")) return;
        var t = m.GetTexture("_BaseMap");
        string tp = t != null ? AssetDatabase.GetAssetPath(t) : "";
        Color col = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white;
        scanBackupSb.Append(path).Append('|').Append(tp).Append('|').Append(col.r.ToString("R", System.Globalization.CultureInfo.InvariantCulture)).Append(',').Append(col.g.ToString("R", System.Globalization.CultureInfo.InvariantCulture)).Append(',')
                    .Append(col.b.ToString("R", System.Globalization.CultureInfo.InvariantCulture)).Append(',').Append(col.a.ToString("R", System.Globalization.CultureInfo.InvariantCulture)).Append('\n');
        scanSaved.Add(path);
    }

    static HashSet<string> LoadScanSaved()
    {
        var set = new HashSet<string>();
        scanOrig.Clear();
        if (File.Exists(ScanBackupFile))
            foreach (var line in File.ReadAllLines(ScanBackupFile))
            {
                int bar = line.IndexOf('|');
                if (bar <= 0) continue;
                set.Add(line.Substring(0, bar));
                scanOrig[line.Substring(0, bar)] = line.Split('|');
            }
        return set;
    }

    static readonly string[] ScanFiles = { "v10_ashlar_a.jpg", "v10_ashlar_n.png", "v10_ashlar_m.png", "v10_dressed_a.jpg", "v10_dressed_n.png", "v10_dressed_m.png", "v10_scan_wood_n.png", "v10_scan_metal_n.png" };

    /// <summary>Imports the CC0 scan-based textures (copied from the reference project, reduced to 2048 / 1024) with the right settings: colour = sRGB, everything else = data (not colour), ASTC 6x6 on Android.</summary>
    static bool LoadScanTextures()
    {
        foreach (var f in ScanFiles) if (!File.Exists(Path.Combine(Directory.GetCurrentDirectory(), ScanDir + "/" + f))) { Debug.LogWarning(Tag + " Scan texture missing: " + f + " (stone/wood/metal keep the simple detail)."); return false; }
        foreach (var f in ScanFiles) ImportTex(ScanDir + "/" + f, !f.EndsWith("_a.jpg"), f.StartsWith("v10_scan") ? 1024 : 2048);
        scanAshlarA = Load("v10_ashlar_a.jpg"); scanAshlarN = Load("v10_ashlar_n.png"); scanAshlarM = Load("v10_ashlar_m.png");
        scanDressA = Load("v10_dressed_a.jpg"); scanDressN = Load("v10_dressed_n.png"); scanDressM = Load("v10_dressed_m.png");
        scanWoodN = Load("v10_scan_wood_n.png"); scanMetalN = Load("v10_scan_metal_n.png");
        return scanAshlarA != null && scanAshlarN != null && scanAshlarM != null && scanDressA != null && scanDressN != null && scanDressM != null && scanWoodN != null && scanMetalN != null;
    }

    static Texture2D Load(string f) { return AssetDatabase.LoadAssetAtPath<Texture2D>(ScanDir + "/" + f); }

    static void Set(Material m, string prop, Texture2D t) { if (m.HasProperty(prop)) m.SetTexture(prop, t); }
    static void SetF(Material m, string prop, float v) { if (m.HasProperty(prop)) m.SetFloat(prop, v); }

    /// <summary>One tiny material per new shader in Resources/KeepShaders (like the project's other shaders), so a build never strips them.</summary>
    static void EnsureKeepMaterials()
    {
        const string dir = "Assets/SnakeRoom/Resources/KeepShaders";
        if (!AssetDatabase.IsValidFolder(dir)) return;
        foreach (var n in new[] { FireLitPBR, BakedPBR })
        {
            string path = dir + "/Keep_" + n.Replace("SnakeRoom/", "SnakeRoom_") + ".mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) continue;
            var sh = Shader.Find(n);
            if (sh == null) continue;
            AssetDatabase.CreateAsset(new Material(sh) { name = Path.GetFileNameWithoutExtension(path) }, path);
        }
    }

    // ------------------------------------------------------------------ verify

    public static void Verify(ref int problems)
    {
        string why;
        if (!ShadersOk(out why)) { Debug.LogError("[V10] VERIFY: " + why); problems++; return; }
        foreach (var n in new[] { "v10_stone_n", "v10_wood_n", "v10_metal_n", "v10_flag_n" })
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/" + n + ".png") == null) { Debug.LogError("[V10] VERIFY: texture " + n + ".png is missing. Run Install All."); problems++; }
        int pbr = 0, pink = 0, noMarker = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Material", ExistingFolders()))
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            if (m == null || m.shader == null) continue;
            if (m.shader.name == FireLitPBR || m.shader.name == BakedPBR)
            {
                pbr++;
                if (!m.HasProperty("_V10Applied") || m.GetFloat("_V10Applied") < 0.5f) noMarker++;
                if (!m.shader.isSupported) pink++;
            }
        }
        Debug.Log("[V10] VERIFY: " + pbr + " material(s) use the PBR-lite shaders (" + noMarker + " without the V10 marker, " + pink + " unsupported).");
        if (pink > 0) { Debug.LogError("[V10] VERIFY: some PBR materials are unsupported (they would be pink)."); problems++; }
        if (pbr == 0) { Debug.LogError("[V10] VERIFY: no material was upgraded. Run Install All."); problems++; }
        var room = Object.FindFirstObjectByType<SnakeRoomController>(FindObjectsInactive.Include);
        if (room != null)
        {
            var trim = room.transform.Find(TrimName);
            if (trim == null) { Debug.LogError("[V10] VERIFY: the architectural mouldings (\"" + TrimName + "\") are not in the Basilisk room. Run Install All."); problems++; }
            else if (trim.GetComponentsInChildren<Collider>(true).Length > 0) { Debug.LogError("[V10] VERIFY: the mouldings must have no colliders."); problems++; }
            else Debug.Log("[V10] VERIFY: " + trim.childCount + " moulding piece(s), no colliders.");
            var rt = room.GetComponent<SnakeRoomV10Runtime>();
            if (rt == null) { Debug.LogError("[V10] VERIFY: SnakeRoomV10Runtime is missing on the room. Run Install All."); problems++; }
        }
        else Debug.LogWarning("[V10] VERIFY: the Basilisk room is not in the open scene; mouldings were not checked.");
    }

    // ------------------------------------------------------------------ mouldings (real geometry with chamfers)

    static int RemoveTrims(Scene scene)
    {
        int n = 0;
        if (!scene.IsValid()) return 0;
        foreach (var root in scene.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t != null && t.name == TrimName && t.parent != null) { Object.DestroyImmediate(t.gameObject); n++; }
        return n;
    }

    /// <summary>
    /// A stepped plinth at the foot of the back, front and left walls and a cornice under the ceiling. The profile is extruded along the wall: every step has a flat top and a small chamfer, so the
    /// light catches an edge (the walls were bare flat boxes). No colliders (the player cannot touch them), not marked Static (the room is moved at run time). Inner face is 4 cm clear of the wall: no z-fighting.
    /// The right wall (the gate) is left alone.
    /// </summary>
    static int BuildTrims(Scene scene)
    {
        if (!scene.IsValid()) return 0;
        RemoveTrims(scene);
        SnakeRoomController room = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            room = root.GetComponentInChildren<SnakeRoomController>(true);
            if (room != null) break;
        }
        if (room == null) { Debug.LogWarning(Tag + " MOULDINGS: the Basilisk room was not found in this scene; no mouldings built."); return 0; }
        // the wall slabs tell us the room's real size (inner face of the walls, in the room's own coordinates)
        Transform back = FindDeep(room.transform, "Wall_Back"), front = FindDeep(room.transform, "Wall_Front"), left = FindDeep(room.transform, "Wall_Left");
        if (back == null || front == null || left == null) { Debug.LogWarning(Tag + " MOULDINGS: wall objects not found; no mouldings built."); return 0; }
        float half = room.transform.InverseTransformPoint(back.position).z - back.lossyScale.z * 0.5f / Mathf.Max(0.0001f, room.transform.lossyScale.z) - 0.04f;      // inner face of the back wall, 4 cm clear
        if (half < 3f || half > 20f) { Debug.LogWarning(Tag + " MOULDINGS: the room size looks wrong (" + half.ToString("0.00") + " m); no mouldings built."); return 0; }
        Material mat = TrimMaterial();
        if (mat == null) { Debug.LogWarning(Tag + " MOULDINGS: no stone material to copy; no mouldings built."); return 0; }

        EnsureFolder(MeshDir);
        Mesh plinth = MakeMoulding("V10_Plinth", new[] { new Vector2(0f, 0f), new Vector2(0.20f, 0f), new Vector2(0.20f, 0.26f), new Vector2(0.15f, 0.31f), new Vector2(0.15f, 0.40f), new Vector2(0.10f, 0.45f), new Vector2(0.10f, 0.52f), new Vector2(0f, 0.52f) }, 4f);
        Mesh cornice = MakeMoulding("V10_Cornice", new[] { new Vector2(0f, 0f), new Vector2(0.10f, 0f), new Vector2(0.10f, 0.08f), new Vector2(0.20f, 0.14f), new Vector2(0.28f, 0.14f), new Vector2(0.28f, 0.30f), new Vector2(0.20f, 0.36f), new Vector2(0f, 0.36f) }, 4f);
        AssetDatabase.SaveAssets();

        var group = new GameObject(TrimName).transform;
        group.SetParent(room.transform, false);
        // profile x = depth away from the wall (towards the room), y = height. The extrusion runs along local Z; the yaw turns local +X to point into the room.
        float full = half * 2f - 0.02f;
        AddPiece(group, "Plinth_Back", plinth, mat, new Vector3(0f, 0f, half), 90f, full);
        AddPiece(group, "Plinth_Front", plinth, mat, new Vector3(0f, 0f, -half), -90f, full);
        AddPiece(group, "Plinth_Left", plinth, mat, new Vector3(-half, 0f, 0f), 0f, full - 2f * 0.2f);          // ends where the back and front pieces begin: nothing overlaps
        float cy = 6.62f;
        AddPiece(group, "Cornice_Back", cornice, mat, new Vector3(0f, cy, half), 90f, full);
        AddPiece(group, "Cornice_Front", cornice, mat, new Vector3(0f, cy, -half), -90f, full);
        AddPiece(group, "Cornice_Left", cornice, mat, new Vector3(-half, cy, 0f), 0f, full - 2f * 0.28f);
        return group.childCount;
    }


    // ------------------------------------------------------------------ CC0 candelabra (Poly Haven, public domain)

    static void ImportTex(string path, bool data, int maxSize)
    {
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) return;
        bool changed = false;
        if (ti.textureType != TextureImporterType.Default) { ti.textureType = TextureImporterType.Default; changed = true; }      // NOT "Normal map": the shaders read the red/green channels directly
        if (ti.sRGBTexture == data) { ti.sRGBTexture = !data; changed = true; }
        if (!ti.mipmapEnabled) { ti.mipmapEnabled = true; changed = true; }
        if (ti.maxTextureSize != maxSize) { ti.maxTextureSize = maxSize; changed = true; }
        var android = ti.GetPlatformTextureSettings("Android");
        if (!android.overridden || android.format != TextureImporterFormat.ASTC_6x6 || android.maxTextureSize != maxSize)
        {
            android.overridden = true; android.maxTextureSize = maxSize; android.format = TextureImporterFormat.ASTC_6x6;
            ti.SetPlatformTextureSettings(android); changed = true;
        }
        if (changed) ti.SaveAndReimport();
    }

    /// <summary>Two real 3D brass candelabra (CC0 scan from Poly Haven, copied from the reference project; see Assets/SnakeRoom/V10/CC0/LICENSE_CC0.txt) in two empty corners of the Basilisk room.
    /// Visual only: no colliders, not Static. Rebuilt each run (no duplicates). If the files are missing nothing happens.</summary>
    static int BuildProps(Scene scene, Shader sh)
    {
        if (!scene.IsValid() || sh == null) return 0;
        foreach (var root in scene.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t != null && t.name == PropsName && t.parent != null) { Object.DestroyImmediate(t.gameObject); break; }
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(CandleDir + "/brass_candleholders.fbx");
        if (model == null) { Debug.LogWarning(Tag + " PROPS: brass_candleholders.fbx is not in the project; no candelabra built."); return 0; }
        SnakeRoomController room = null;
        foreach (var root in scene.GetRootGameObjects()) { room = root.GetComponentInChildren<SnakeRoomController>(true); if (room != null) break; }
        if (room == null) return 0;
        foreach (var f in new[] { "02_a", "03_a", "candles_a" }) ImportTex(CandleDir + "/brass_candleholders_" + f + ".png", false, 1024);
        foreach (var f in new[] { "02_n", "03_n", "candles_n" }) ImportTex(CandleDir + "/brass_candleholders_" + f + ".png", true, 1024);
        var group = new GameObject(PropsName).transform;
        group.SetParent(room.transform, false);
        var spots = new[] { new Vector3(-6.7f, 0f, 6.7f), new Vector3(6.7f, 0f, 6.7f) };
        for (int i = 0; i < spots.Length; i++)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
            go.name = "Candelabra_" + (i + 1);
            go.transform.SetParent(group, false);
            go.transform.localRotation = Quaternion.Euler(0f, i == 0 ? 135f : 225f, 0f);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            KeepTallestOnly(go);        // the file holds three different candle holders side by side; we want only the big candelabra
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int k = 0; k < mats.Length; k++) mats[k] = PropMaterial(mats[k] != null ? mats[k].name : r.name, sh);
                r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                if (r.name.ToLowerInvariant().Contains("flame")) r.enabled = false;        // the fire of our room provides the light; no painted flame
            }
            // size: about 1.3 m tall, feet on the floor
            var b = new Bounds(go.transform.position, Vector3.zero); bool any = false;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) { if (!r.enabled) continue; if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
            if (any && b.size.y > 0.001f) go.transform.localScale = Vector3.one * Mathf.Clamp(1.3f / b.size.y, 0.01f, 100f);
            any = false;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) { if (!r.enabled) continue; if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
            go.transform.localPosition = spots[i];
            var bb = BoundsOf(go);
            var wp = room.transform.TransformPoint(spots[i]);
            go.transform.position += new Vector3(wp.x - bb.center.x, room.transform.position.y - bb.min.y, wp.z - bb.center.z);      // centred on the spot, feet exactly on the floor
        }
        return group.childCount;
    }

    /// <summary>The model files of the collection hold several objects side by side. Keeps only the tallest mesh and deletes the others.</summary>
    static void KeepTallestOnly(GameObject go)
    {
        var rends = new List<Renderer>(go.GetComponentsInChildren<Renderer>(true));
        if (rends.Count < 2) return;
        Renderer best = null; float h = -1f;
        foreach (var r in rends) if (r.bounds.size.y > h) { h = r.bounds.size.y; best = r; }
        foreach (var r in rends)
            if (r != best && r != null && r.gameObject != go && !best.transform.IsChildOf(r.transform)) Object.DestroyImmediate(r.gameObject);
    }

    // ------------------------------------------------------------------ fire bowl: real brass chalice (CC0) instead of the plain cylinder

    /// <summary>The fire bowl's visual: the grey cylinder "Base" is only switched off (renderer), never deleted (collider, scripts and references stay), and a brass chalice scan stands in its place.
    /// The flame, coals, embers and the fire light are not touched, so the fire lighting and the dark/light mechanic work exactly as before.</summary>
    static int BuildFireBowls(Scene scene, Shader sh)
    {
        if (!scene.IsValid() || sh == null) return 0;
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(GobletDir + "/brass_goblets.fbx");
        if (model == null) { Debug.LogWarning(Tag + " BOWL: brass_goblets.fbx is not in the project; the fire bowl keeps its old look."); return 0; }
        ImportTex(GobletDir + "/brass_goblet_01_a.png", false, 1024);
        ImportTex(GobletDir + "/brass_goblet_01_n.png", true, 1024);
        Material mat = ChaliceMaterial(sh);
        int n = 0;
        foreach (var root in scene.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t == null || t.name != "FireBowl") continue;
                var old = t.Find(ChaliceName);
                if (old != null) Object.DestroyImmediate(old.gameObject);
                var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
                PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                go.name = ChaliceName;
                go.transform.SetParent(t, false);
                go.transform.localRotation = Quaternion.identity;
                go.transform.localScale = Vector3.one;
                // keep only goblet 01
                var rends = new List<Renderer>(go.GetComponentsInChildren<Renderer>(true));
                Renderer keep = null;
                foreach (var r in rends) if (r.gameObject.name.ToLowerInvariant().Contains("goblet_01")) keep = r;
                if (keep == null && rends.Count > 0) keep = rends[0];
                foreach (var r in rends) if (r != keep && r.gameObject != go) Object.DestroyImmediate(r.gameObject);
                foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = new Material[r.sharedMaterials.Length];
                    for (int k = 0; k < mats.Length; k++) mats[k] = mat;
                    r.sharedMaterials = mats;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows = false;
                }
                // size: the chalice is 27 cm in the file; stand it about 1.05 m tall (the flame sits at 1.25 m), feet on the floor, centred under the flame
                Bounds b = BoundsOf(go);
                if (b.size.y > 0.001f) go.transform.localScale = Vector3.one * Mathf.Clamp(1.05f / b.size.y, 0.01f, 100f);
                b = BoundsOf(go);
                go.transform.position += new Vector3(t.position.x - b.center.x, t.position.y - b.min.y, t.position.z - b.center.z);
                var baseT = t.Find("Base");
                if (baseT != null) { var br = baseT.GetComponent<Renderer>(); if (br != null) br.enabled = false; }
                n++;
            }
        return n;
    }

    static Bounds BoundsOf(GameObject go)
    {
        Bounds b = new Bounds(go.transform.position, Vector3.zero); bool any = false;
        foreach (var r in go.GetComponentsInChildren<Renderer>(true)) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
        return b;
    }

    static Material ChaliceMaterial(Shader sh)
    {
        string path = Root + "/CC0/V10_Chalice.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        m = new Material(sh) { name = "V10_Chalice" };
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(GobletDir + "/brass_goblet_01_a.png"));
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
        Set(m, "_DetailNormal", AssetDatabase.LoadAssetAtPath<Texture2D>(GobletDir + "/brass_goblet_01_n.png"));
        SetF(m, "_DetailMode", 1f); SetF(m, "_DetailUVScale", 1f); SetF(m, "_DetailStrength", 0.8f);
        SetF(m, "_Smoothness", 0.5f); SetF(m, "_Metallic", 0.85f); SetF(m, "_EnvStrength", 0.3f); SetF(m, "_Cavity", 0.4f);
        SetF(m, "_V10Applied", Marker);
        AssetDatabase.CreateAsset(m, path);
        return AssetDatabase.LoadAssetAtPath<Material>(path);
    }

    static void RemoveChalice(Scene scene)
    {
        if (!scene.IsValid()) return;
        foreach (var root in scene.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t != null && t.name == "FireBowl")
                {
                    var c = t.Find(ChaliceName); if (c != null) Object.DestroyImmediate(c.gameObject);
                    var b = t.Find("Base"); if (b != null) { var r = b.GetComponent<Renderer>(); if (r != null) r.enabled = true; }
                }
    }

    static void RemoveProps(Scene scene)
    {
        if (!scene.IsValid()) return;
        foreach (var root in scene.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t != null && t.name == PropsName && t.parent != null) { Object.DestroyImmediate(t.gameObject); break; }
    }

    static Material PropMaterial(string src, Shader sh)
    {
        string n = src.ToLowerInvariant(), key = n.Contains("candle") && !n.Contains("holders_0") ? "candles" : n.Contains("03") ? "03" : "02";
        string path = Root + "/CC0/V10_Candle_" + key + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        m = new Material(sh) { name = "V10_Candle_" + key };
        var a = AssetDatabase.LoadAssetAtPath<Texture2D>(CandleDir + "/brass_candleholders_" + key + "_a.png");
        var nm = AssetDatabase.LoadAssetAtPath<Texture2D>(CandleDir + "/brass_candleholders_" + key + "_n.png");
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", a);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
        Set(m, "_DetailNormal", nm);
        SetF(m, "_DetailMode", 1f); SetF(m, "_DetailUVScale", 1f); SetF(m, "_DetailStrength", 0.8f);
        bool wax = key == "candles";
        SetF(m, "_Smoothness", wax ? 0.25f : 0.5f); SetF(m, "_Metallic", wax ? 0f : 0.85f); SetF(m, "_EnvStrength", wax ? 0.05f : 0.45f); SetF(m, "_Cavity", 0.4f);
        SetF(m, "_V10Applied", Marker);
        AssetDatabase.CreateAsset(m, path);
        return AssetDatabase.LoadAssetAtPath<Material>(path);
    }

    static Transform FindDeep(Transform root, string name)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
        return null;
    }

    internal static Material TrimMaterial()
    {
        const string path = Root + "/V10_TrimStone.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
        {
            if (scanReady && existing.HasProperty("_V10Applied") && existing.GetFloat("_V10Applied") < Marker - 0.5f) { ConfigureScanStone(existing, "pillar"); EditorUtility.SetDirty(existing); }
            return existing;
        }
        Material src = AssetDatabase.LoadAssetAtPath<Material>("Assets/SnakeRoom/Materials/Stage6b_Stone.mat");
        if (src == null) src = AssetDatabase.LoadAssetAtPath<Material>("Assets/SnakeRoom/Materials/Stage6_Wall.mat");
        if (src == null) return null;
        var m = new Material(src) { name = "V10_TrimStone" };
        if (m.shader != null && m.shader.name == FireLit) m.shader = Shader.Find(FireLitPBR);
        if (m.shader != null && m.shader.name == FireLitPBR)
        {
            Set(m, "_DetailNormal", AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/v10_stone_n.png"));
            SetF(m, "_DetailMode", 0f); SetF(m, "_DetailTiling", 1.4f); SetF(m, "_DetailStrength", 1.2f); SetF(m, "_Smoothness", 0.22f); SetF(m, "_Metallic", 0f);
            SetF(m, "_EnvStrength", 0.1f); SetF(m, "_Cavity", 0.6f); SetF(m, "_V10Applied", 1f);
        }
        if (m.HasProperty("_BaseColor")) { var col = m.GetColor("_BaseColor"); m.SetColor("_BaseColor", new Color(col.r * 0.9f, col.g * 0.9f, col.b * 0.9f, 1f)); }
        if (scanReady && m.shader != null && m.shader.name == FireLitPBR) ConfigureScanStone(m, "pillar");
        AssetDatabase.CreateAsset(m, path);
        return AssetDatabase.LoadAssetAtPath<Material>(path);
    }

    internal static bool TrimKit(out Mesh plinth, out Mesh cornice, out Material mat)
    {
        plinth = AssetDatabase.LoadAssetAtPath<Mesh>(MeshDir + "/V10_Plinth.asset");
        cornice = AssetDatabase.LoadAssetAtPath<Mesh>(MeshDir + "/V10_Cornice.asset");
        mat = TrimMaterial();
        return plinth != null && cornice != null && mat != null;
    }

    internal static void AddPiece(Transform parent, string name, Mesh mesh, Material mat, Vector3 pos, float yaw, float length)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        go.transform.localScale = new Vector3(1f, 1f, length / 4f);      // the mesh is 4 m long; scaling only stretches it along the wall
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    /// <summary>Extrudes a 2D profile (x = depth, y = height; closed polygon, counter-clockwise) 4 m along Z (centred). Every profile edge becomes a flat strip with its own normal (hard chamfers), plus two end caps.</summary>
    static Mesh MakeMoulding(string name, Vector2[] prof, float length)
    {
        string path = MeshDir + "/" + name + ".asset";
        AssetDatabase.DeleteAsset(path);
        var verts = new List<Vector3>(); var norms = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
        float z0 = -length * 0.5f, z1 = length * 0.5f;
        float run = 0f;
        for (int i = 0; i < prof.Length; i++)
        {
            Vector2 a = prof[i], b = prof[(i + 1) % prof.Length];
            Vector2 e = b - a;
            float len = e.magnitude;
            if (len < 1e-4f) continue;
            Vector2 n2 = new Vector2(e.y, -e.x) / len;                         // outward for a counter-clockwise polygon
            Vector3 n = new Vector3(n2.x, n2.y, 0f);
            int s = verts.Count;
            verts.Add(new Vector3(a.x, a.y, z0)); verts.Add(new Vector3(b.x, b.y, z0)); verts.Add(new Vector3(b.x, b.y, z1)); verts.Add(new Vector3(a.x, a.y, z1));
            for (int k = 0; k < 4; k++) norms.Add(n);
            uvs.Add(new Vector2(0f, run)); uvs.Add(new Vector2(0f, run + len)); uvs.Add(new Vector2(length, run + len)); uvs.Add(new Vector2(length, run));
            tris.AddRange(new[] { s, s + 2, s + 1, s, s + 3, s + 2 });
            run += len;
        }
        // end caps: a simple fan from the first point (the profile is a convex-ish polygon of few points)
        for (int side = 0; side < 2; side++)
        {
            float z = side == 0 ? z0 : z1;
            Vector3 n = new Vector3(0f, 0f, side == 0 ? -1f : 1f);
            int s = verts.Count;
            for (int i = 0; i < prof.Length; i++) { verts.Add(new Vector3(prof[i].x, prof[i].y, z)); norms.Add(n); uvs.Add(prof[i]); }
            for (int i = 1; i < prof.Length - 1; i++)
            {
                if (side == 0) tris.AddRange(new[] { s, s + i, s + i + 1 }); else tris.AddRange(new[] { s, s + i + 1, s + i });
            }
        }
        var mesh = new Mesh { name = name };
        mesh.SetVertices(verts); mesh.SetNormals(norms); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, path);
        return AssetDatabase.LoadAssetAtPath<Mesh>(path);
    }

    // ------------------------------------------------------------------ detail texture generator (all tileable)

    const int Size = 512;

    static void EnsureTextures()
    {
        EnsureFolder(TexDir);
        Make("v10_stone_n", StoneHeight, 5.5f);
        Make("v10_flag_n", FlagHeight, 5.0f);
        Make("v10_wood_n", WoodHeight, 4.0f);
        Make("v10_metal_n", MetalHeight, 4.5f);
        AssetDatabase.SaveAssets();
    }

    delegate float HeightFn(float u, float v);

    static void Make(string name, HeightFn fn, float strength)
    {
        string assetPath = TexDir + "/" + name + ".png";
        if (File.Exists(Path.Combine(Directory.GetCurrentDirectory(), assetPath))) return;         // never overwrite (you may have replaced it with your own)
        var h = new float[Size, Size];
        float min = 1e9f, max = -1e9f;
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float v = fn(x / (float)Size, y / (float)Size);
                h[x, y] = v;
                if (v < min) min = v; if (v > max) max = v;
            }
        float span = Mathf.Max(1e-4f, max - min);
        var px = new Color32[Size * Size];
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float hx = (h[(x + 1) % Size, y] - h[(x - 1 + Size) % Size, y]) / span;
                float hy = (h[x, (y + 1) % Size] - h[x, (y - 1 + Size) % Size]) / span;
                Vector3 n = new Vector3(-hx * strength * 8f, -hy * strength * 8f, 1f).normalized;
                float cav = Mathf.Clamp01(0.45f + 0.55f * ((h[x, y] - min) / span));
                px[y * Size + x] = new Color32((byte)Mathf.RoundToInt((n.x * 0.5f + 0.5f) * 255f), (byte)Mathf.RoundToInt((n.y * 0.5f + 0.5f) * 255f), (byte)Mathf.RoundToInt((n.z * 0.5f + 0.5f) * 255f), (byte)Mathf.RoundToInt(cav * 255f));
            }
        var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false, true);
        tex.SetPixels32(px);
        File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(), assetPath), tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (imp != null)
        {
            imp.textureType = TextureImporterType.Default;
            imp.sRGBTexture = false;                       // data, not colour
            imp.alphaSource = TextureImporterAlphaSource.FromInput;
            imp.alphaIsTransparency = false;
            imp.mipmapEnabled = true;
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.filterMode = FilterMode.Trilinear;
            imp.anisoLevel = 4;
            imp.maxTextureSize = 512;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            var android = imp.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = 512;
            android.format = TextureImporterFormat.ASTC_6x6;           // Quest 2: 4 channels, about 1/4 of the memory of the raw texture
            imp.SetPlatformTextureSettings(android);
            imp.SaveAndReimport();
        }
        Debug.Log(Tag + " TEXTURE: " + assetPath + " generated (512 x 512, tiling, compressed for Quest 2).");
    }

    // ----- periodic noise (everything wraps, so the textures tile without seams)

    static int Mod(int a, int m) { int r = a % m; return r < 0 ? r + m : r; }

    static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 144665);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFFFFu) / (float)0x1000000;
        }
    }

    static float VNoise(float x, float y, int px, int py, int seed)
    {
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        float fx = x - x0, fy = y - y0;
        fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
        int xa = Mod(x0, px), xb = Mod(x0 + 1, px), ya = Mod(y0, py), yb = Mod(y0 + 1, py);
        float a = Mathf.Lerp(Hash(xa, ya, seed), Hash(xb, ya, seed), fx);
        float b = Mathf.Lerp(Hash(xa, yb, seed), Hash(xb, yb, seed), fx);
        return Mathf.Lerp(a, b, fy);
    }

    static float Fbm(float u, float v, int px, int py, int oct, int seed)
    {
        float sum = 0f, amp = 0.5f, norm = 0f;
        for (int o = 0; o < oct; o++)
        {
            sum += amp * VNoise(u * px, v * py, px, py, seed + o * 17);
            norm += amp; amp *= 0.5f; px *= 2; py *= 2;
        }
        return sum / norm;
    }

    /// <summary>Worley (cell) noise that wraps: F1 and F2 distances in cell units.</summary>
    static void Worley(float u, float v, int cells, int seed, out float f1, out float f2)
    {
        float x = u * cells, y = v * cells;
        int cx = Mathf.FloorToInt(x), cy = Mathf.FloorToInt(y);
        f1 = 9f; f2 = 9f;
        for (int j = -1; j <= 1; j++)
            for (int i = -1; i <= 1; i++)
            {
                int gx = cx + i, gy = cy + j;
                int hx = Mod(gx, cells), hy = Mod(gy, cells);
                float px = gx + Hash(hx, hy, seed), py = gy + Hash(hx, hy, seed + 101);
                float d = Mathf.Sqrt((px - x) * (px - x) + (py - y) * (py - y));
                if (d < f1) { f2 = f1; f1 = d; } else if (d < f2) f2 = d;
            }
    }

    /// <summary>Rough natural stone: broad lumps, a network of thin cracks, fine grain and a few pits. No block pattern, so it suits any albedo underneath.</summary>
    static float StoneHeight(float u, float v)
    {
        float f1, f2;
        Worley(u, v, 6, 3, out f1, out f2);
        float crack = 1f - Mathf.Clamp01((f2 - f1) / 0.09f);                       // 1 inside a crack line
        float plates = Mathf.Clamp01(f1 * 1.1f);                                   // slightly domed pieces between the cracks
        float lumps = Fbm(u, v, 5, 5, 5, 11);
        float grain = Fbm(u, v, 48, 48, 2, 29);
        float pit = Mathf.Pow(Fbm(u, v, 14, 14, 2, 41), 3f);
        return lumps * 0.55f + plates * 0.18f + grain * 0.10f - crack * 0.42f - pit * 0.25f;
    }

    /// <summary>Flagstones for floors: big slabs separated by deep joints, lightly worn.</summary>
    static float FlagHeight(float u, float v)
    {
        float f1, f2;
        Worley(u, v, 4, 7, out f1, out f2);
        float joint = 1f - Mathf.Clamp01((f2 - f1) / 0.07f);
        return Fbm(u, v, 6, 6, 5, 5) * 0.45f + Fbm(u, v, 56, 56, 2, 9) * 0.08f - joint * 0.6f;
    }

    /// <summary>Dark wood: long grain along the surface, a few soft rings and small cracks across.</summary>
    static float WoodHeight(float u, float v)
    {
        float grain = Fbm(u, v, 3, 56, 4, 13);
        float rings = 0.5f + 0.5f * Mathf.Sin((v * 6f + Fbm(u, v, 3, 6, 3, 31) * 2.2f) * Mathf.PI * 2f);
        float crack = Mathf.Pow(Fbm(u, v, 2, 24, 2, 77), 6f);
        return grain * 0.55f + rings * 0.25f - crack * 0.9f;
    }

    /// <summary>Old hammered metal: shallow dimples and fine brushed scratches.</summary>
    static float MetalHeight(float u, float v)
    {
        float f1, f2;
        Worley(u, v, 11, 19, out f1, out f2);
        float dimple = Mathf.Clamp01(f1 * 1.3f);
        float scratch = Fbm(u, v, 4, 120, 3, 61);
        return dimple * 0.5f + scratch * 0.18f + Fbm(u, v, 6, 6, 3, 23) * 0.2f;
    }
}
