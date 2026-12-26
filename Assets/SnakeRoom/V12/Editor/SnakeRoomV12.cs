using System.Collections.Generic;
using System.IO;
using Unity.Collections;
using Unity.Jobs;
using UnityEditor;
using UnityEngine;

/// <summary>
/// V12 visual overhaul of the SnakeRoom scene ONLY (lobby, Basilisk chamber, cage, library corridor, abyss, treasure room).
///  - Purely visual: gameplay roots, colliders, joints, scripts and names stay. Old visuals are switched off (renderer.enabled), new ones are children named V12_*.
///  - The Intro scene shares the Lobby materials and the BakedPBR shader, so those files are never changed: the scene gets its own V12 materials.
///  - Light: one small baked light volume per room (cast here with real shadows), read by SnakeRoom/V12Baked and SnakeRoom/FireLitPBR.
/// Safe to run again. Menu: Tools/Basilisk/V12.
/// </summary>
public static class SnakeRoomV12
{
    public const string Dir = "Assets/SnakeRoom/V12";
    const string G = "V12_Visuals";
    static Transform room; static Vector3 O;

    // ------------------------------------------------------------------ rooms and their lights

    class Lamp { public Vector3 p; public Color c; public float r, s; public Lamp(float x, float y, float z, float cr, float cg, float cb, float k, float range, float size = .12f) { p = new Vector3(x, y, z); c = new Color(cr * k, cg * k, cb * k); r = range; s = size; } }
    class Zone { public string n; public Vector3 min, max; public float cell; public Color amb; public Lamp[] l; }

    static readonly Zone[] Zones =
    {
        new Zone { n = "Lobby", min = new Vector3(-1.7f, 0, -13.8f), max = new Vector3(1.7f, 4.8f, -7.9f), cell = .17f, amb = new Color(.040f, .056f, .092f), l = new[] {
            new Lamp(-1.2f, 2.3f, -12.4f, 1, .64f, .36f, 3.0f, 5.5f), new Lamp(1.2f, 2.3f, -10.2f, 1, .64f, .36f, 3.0f, 5.5f),
            new Lamp(0, 1.5f, -7.9f, .12f, .42f, .40f, 1.6f, 4f, .5f), new Lamp(0, 3.9f, -11.2f, .32f, .48f, .85f, 1.2f, 4.5f, .4f) } },
        new Zone { n = "Corridor", min = new Vector3(8, -.4f, 1.3f), max = new Vector3(28.6f, 6.6f, 6.7f), cell = .25f, amb = new Color(.036f, .048f, .080f), l = new[] {
            new Lamp(12.2f, 3f, 4, 1, .67f, .40f, 2.5f, 6, .5f), new Lamp(16.2f, 3f, 4, 1, .67f, .40f, 2.5f, 6, .5f), new Lamp(20.2f, 3f, 4, 1, .67f, .40f, 2.5f, 6, .5f), new Lamp(24.2f, 3f, 4, 1, .67f, .40f, 2.5f, 6, .5f),
            new Lamp(14, 2.5f, 2.3f, .34f, .5f, 1, 2.6f, 4.5f, .4f), new Lamp(18.5f, 2.5f, 2.3f, .34f, .5f, 1, 2.6f, 4.5f, .4f), new Lamp(23, 2.5f, 2.3f, .34f, .5f, 1, 2.6f, 4.5f, .4f),
            new Lamp(27.7f, 2.35f, 2.95f, 1, .64f, .36f, 1.4f, 3.5f), new Lamp(27.7f, 2.35f, 5.1f, 1, .64f, .36f, 1.4f, 3.5f), new Lamp(9.2f, 2.6f, 4, 1, .6f, .3f, .6f, 3f, .3f) } },
        new Zone { n = "Abyss", min = new Vector3(28.2f, -3.5f, 2.3f), max = new Vector3(42.6f, 5.6f, 5.7f), cell = .25f, amb = new Color(.020f, .034f, .044f), l = new[] {
            new Lamp(30.6f, 2.15f, 2.85f, 1, .64f, .36f, 2.0f, 4.5f), new Lamp(34.4f, 2.15f, 5.15f, 1, .64f, .36f, 2.0f, 4.5f), new Lamp(37.9f, 2.15f, 2.85f, 1, .64f, .36f, 2.0f, 4.5f), new Lamp(41.1f, 2.15f, 5.15f, 1, .64f, .36f, 2.0f, 4.5f),
            new Lamp(32.4f, 4.3f, 4, .30f, .62f, .8f, 2.6f, 6, .3f), new Lamp(36, 4.3f, 4, .30f, .62f, .8f, 2.6f, 6, .3f), new Lamp(39.6f, 4.3f, 4, .30f, .62f, .8f, 2.6f, 6, .3f),
            new Lamp(30.7f, -2.8f, 4, .05f, .6f, .42f, 1.6f, 4.5f, .5f), new Lamp(34.2f, -2.8f, 4, .05f, .6f, .42f, 1.6f, 4.5f, .5f), new Lamp(37.8f, -2.8f, 4, .05f, .6f, .42f, 1.6f, 4.5f, .5f), new Lamp(41.2f, -2.8f, 4, .05f, .6f, .42f, 1.6f, 4.5f, .5f) } },
        new Zone { n = "Treasure", min = new Vector3(42.5f, -.1f, -.1f), max = new Vector3(51.4f, 3.8f, 8.2f), cell = .22f, amb = new Color(.036f, .054f, .070f), l = new[] {
            new Lamp(43.8f, 2.15f, .5f, 1, .64f, .36f, 1.7f, 4.5f), new Lamp(48.2f, 2.15f, .5f, 1, .64f, .36f, 1.7f, 4.5f), new Lamp(45.2f, 2.15f, 7.5f, 1, .64f, .36f, 1.7f, 4.5f), new Lamp(47.8f, 2.15f, 7.5f, 1, .64f, .36f, 1.7f, 4.5f),
            new Lamp(49.3f, 2.15f, 1.5f, 1, .64f, .36f, 1.4f, 4f), new Lamp(45.8f, 2.15f, .5f, 1, .64f, .36f, 1.4f, 4f), new Lamp(43.2f, 2.15f, 1.2f, 1, .64f, .36f, 1.4f, 4f), new Lamp(43.2f, 2.15f, 6.8f, 1, .64f, .36f, 1.4f, 4f),
            new Lamp(46.5f, 2f, 7.4f, .34f, .5f, 1, 2.0f, 5f, .4f), new Lamp(46.5f, 2.9f, 3.6f, 1, .72f, .42f, 1.7f, 3.6f, .2f), new Lamp(50.6f, 2.2f, 4, .1f, .8f, .45f, .8f, 3f, .3f), new Lamp(48.6f, 2.9f, 4.6f, 1, .72f, .42f, 1.6f, 3.6f, .2f) } },
        new Zone { n = "Chamber", min = new Vector3(-8, -.1f, -8), max = new Vector3(8, 7, 8), cell = .3f, amb = Color.black, l = new[] {
            new Lamp(0, 1.5f, 6.3f, .16f, .80f, .50f, .85f, 6, .5f), new Lamp(-6.35f, 1.6f, 6.7f, 1, .62f, .32f, 1.9f, 5, .25f), new Lamp(6.8f, 1.6f, 6.4f, 1, .62f, .32f, 1.9f, 5, .25f),
            new Lamp(-5.9f, 3.9f, -3, .42f, .78f, .74f, 2.8f, 5.5f, .3f), new Lamp(-1.0f, 4.2f, -.2f, .55f, .72f, .70f, 2.4f, 5.5f, .3f), new Lamp(0, 4.4f, 5.2f, .34f, .58f, .54f, 1.3f, 5, .4f), new Lamp(6.3f, 2.6f, 4, 1, .62f, .30f, 1.3f, 4, .3f), new Lamp(-1.5f, 6.4f, -5.4f, .30f, .48f, .72f, 2.4f, 9, .6f), new Lamp(2.0f, 6.4f, .6f, .30f, .48f, .72f, 2.4f, 9, .6f), new Lamp(-5.6f, 6.3f, 4.4f, .22f, .5f, .56f, 1.8f, 7, .6f), new Lamp(5.8f, 6.2f, 3.6f, .30f, .48f, .72f, 1.8f, 7, .6f) } },
    };

    static Zone ZoneOf(Vector3 p) { return p.x > 42.42f ? Zones[3] : p.x > 28.3f ? Zones[2] : p.x > 8.05f ? Zones[1] : p.z < -8.12f ? Zones[0] : Zones[4]; }

    // ------------------------------------------------------------------ menu

    [MenuItem("Tools/Basilisk/V12/1) Build the V12 visuals (SnakeRoom scene)")]
    public static void Build()
    {
        if (!Begin()) return;
        ImportSettings(); Clear();
        SwapMaterials(); Lobby(); Corridor(); Abyss(); Treasure(); Chamber(); Materials();
        Bake(); End();
    }

    [MenuItem("Tools/Basilisk/V12/2) Bake the light volumes again")]
    public static void BakeOnly() { if (!Begin()) return; Bake(); End(); }

    static bool Begin()
    {
        if (EditorApplication.isPlaying) { Debug.LogError("[V12] Stop Play mode first."); return false; }
        var s = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
        if (s.name != "SnakeRoom") { Debug.LogError("[V12] Open the SnakeRoom scene first."); return false; }
        room = GameObject.Find("SnakeRoom").transform; O = room.position; return true;
    }

    static void End() { AssetDatabase.SaveAssets(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(room.gameObject.scene); }

    static void Clear()
    {
        var l = new List<GameObject>(); foreach (var t in room.GetComponentsInChildren<Transform>(true)) if (t.name == G) l.Add(t.gameObject);
        foreach (var g in l) Object.DestroyImmediate(g);
    }

    // ------------------------------------------------------------------ textures

    static void ImportSettings()
    {
        foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { Dir + "/Textures", Dir + "/Models" }))
        {
            string p = AssetDatabase.GUIDToAssetPath(g); var ti = AssetImporter.GetAtPath(p) as TextureImporter; if (ti == null) continue;
            string f = Path.GetFileNameWithoutExtension(p); bool lin = f.EndsWith("_n") || f.EndsWith("_m") || f.EndsWith("_nor_gl") || f.EndsWith("_arm");
            if (ti.userData == "V12b") continue;
            ti.textureType = TextureImporterType.Default; ti.sRGBTexture = !lin; ti.mipmapEnabled = true; ti.anisoLevel = lin ? 2 : 6; ti.maxTextureSize = 2048; ti.wrapMode = TextureWrapMode.Repeat; ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = f.EndsWith("_diff") || f.EndsWith("_nor_gl") ? 2048 : 1024, format = TextureImporterFormat.ASTC_6x6 });
            ti.userData = "V12b"; ti.SaveAndReimport();
        }
    }

    static Texture2D T(string p) { var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p); if (t == null) Debug.LogWarning("[V12] texture missing " + p); return t; }

    // ------------------------------------------------------------------ materials

    class S { public string a, n, m; public float tile = 2, bump = 1, rough = 1, metal, amb = 1, dif = 1, macro = .5f, grime, vc, pit; public int mode; public Color c = Color.white; public bool two; }
    const string TX = Dir + "/Textures/", SC = "Assets/SnakeRoom/V10/Textures/Scan/";
    static S Set(string k, float tile, Color c, float rough = 1, float bump = 1)
    {
        var s = new S { tile = tile, c = c, rough = rough, bump = bump };
        if (k == "ashlar" || k == "dressed") { s.a = SC + "v10_" + k + "_a.jpg"; s.n = SC + "v10_" + k + "_n.png"; s.m = SC + "v10_" + k + "_m.png"; }
        else { s.a = TX + k + "_diff.jpg"; s.n = TX + k + "_nor_gl.jpg"; s.m = TX + k + "_arm.jpg"; }
        return s;
    }
    static S Metal(float r, float g, float b, float rough) { return new S { c = new Color(r, g, b), metal = 1, rough = rough, mode = 2, tile = .55f, bump = .35f, macro = 0, n = SC + "v10_dressed_n.png", m = SC + "v10_dressed_m.png", amb = 2.2f, dif = 1.25f }; }
    static Color C(float r, float g, float b) { return new Color(r, g, b); }

    static S Recipe(string n, string z)
    {
        bool pit = z == "Abyss"; S s;
        switch (n)
        {
            case "LobbyStoneA": s = Set("castle_wall_slates", 2.7f, C(.80f, .79f, .78f), .95f, 1.3f); s.grime = .7f; return s;
            case "CorStone": s = Set("castle_wall_slates", 2.7f, C(.78f, .77f, .76f), .95f, 1.3f); s.grime = .5f; return s;
            case "Salazar_WallX": case "Salazar_WallZ":
                if (pit) { s = Set("castle_wall_slates", 3.1f, C(.66f, .68f, .66f), 1.05f, 1.25f); s.pit = 1; return s; }
                s = Set("ashlar", 5.2f, C(.86f, .80f, .70f), .95f, 1.2f); s.grime = .8f; return s;
            case "LobbyStoneC": case "CorStoneDark": case "Salazar_DarkStone": case "Salazar_Stone": case "Trim":
                s = Set("dressed", 2.1f, n == "Salazar_DarkStone" ? C(.95f, .90f, .80f) : C(.95f, .92f, .86f), .95f, 1.1f); if (pit) { s.pit = 1; s.c = C(.95f, .95f, .88f); } return s;
            case "Vault": s = Set("castle_wall_slates", 2.7f, pit ? C(.55f, .60f, .62f) : C(.62f, .59f, .58f), 1, 1.2f); return s;
            case "Salazar_Ceiling": s = Set("dark_wooden_planks", 2.4f, C(.75f, .58f, .44f), 1.05f, 1.2f); return s;
            case "Salazar_Floor": s = Set("monastery_stone_floor", 2.6f, pit ? C(1.25f, 1.25f, 1.2f) : C(1.05f, .98f, .92f), .72f, 1.2f); if (pit) s.pit = .6f; return s;
            case "CorWood": s = Set("dark_wooden_planks", 2.3f, C(.95f, .80f, .66f), .66f, 1.1f); return s;
            case "CorOak": case "Salazar_Wood": s = Set("dark_wooden_planks", 1.3f, C(.95f, .72f, .53f), .85f, 1.2f); s.mode = 2; return s;
            case "Shelf": s = Set("dark_wooden_planks", .9f, C(1.75f, 1.75f, 1.75f), .85f, .8f); s.mode = 2; s.vc = 1; s.macro = .15f; return s;
            case "Cloth": return new S { vc = 1, rough = .95f, macro = 0, two = true, amb = 1.0f, dif = 1.0f };
            case "Wax": return new S { c = C(.80f, .70f, .52f), rough = .55f, macro = 0, amb = 5, dif = 1.3f, vc = 1 };
            case "LobbyBoard": s = new S { a = "Assets/SnakeRoom/Textures/Stage16/chess_floor.png", mode = 1, c = C(.62f, .56f, .50f), rough = .30f, macro = 0 }; return s;
            case "CorCarpet": case "Salazar_Carpet": s = new S { a = "Assets/SnakeRoom/Textures/Stage16/carpet.png", mode = 1, c = n == "CorCarpet" ? C(.72f, .55f, .50f) : C(1.0f, .85f, .75f), rough = 1, macro = 0 }; return s;
            case "LobbyIron": case "CorIron": case "Gate_Iron": case "Iron": return Metal(.20f, .19f, .19f, .62f);
            case "Wheel_BlackMetal": return Metal(.055f, .06f, .065f, .7f);
            case "Salazar_BronzeSolid": return Metal(.52f, .30f, .13f, .55f);
            case "Salazar_DarkBronze": return Metal(.20f, .13f, .075f, .6f);
            case "Salazar_GoldSolid": case "Gate_Gold": return Metal(.86f, .58f, .21f, .42f);
            case "Salazar_Emerald": return Metal(.045f, .21f, .125f, .5f);
            case "Salazar_Gem": s = Metal(.05f, .55f, .28f, .15f); s.metal = .6f; s.amb = 4; return s;
            case "Cage_DarkMetal": s = Metal(.17f, .165f, .16f, .55f); s.amb = 5; return s;
            case "Cage_Bronze": s = Metal(.42f, .24f, .10f, .5f); s.amb = 5; return s;
            case "Cage_Gold": s = Metal(.80f, .53f, .18f, .4f); s.amb = 4.5f; return s;
            case "Cage_LockCrystal": s = Metal(.46f, .07f, .32f, .12f); s.metal = .55f; s.amb = 9; s.bump = .1f; return s;
        }
        return null;
    }

    static readonly Dictionary<string, Material> made = new Dictionary<string, Material>();

    static Material Mat(string n, Zone z)
    {
        string key = "V12_" + n + "_" + z.n; Material m; if (made.TryGetValue(key, out m) && m != null) return m;
        var s = Recipe(n, z.n); if (s == null) return null;
        string p = Dir + "/Materials/" + key + ".mat"; m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = new Material(Shader.Find("SnakeRoom/V12Baked")); AssetDatabase.CreateAsset(m, p); }
        m.shader = Shader.Find("SnakeRoom/V12Baked"); m.enableInstancing = false;
        m.SetTexture("_BaseMap", s.a != null ? T(s.a) : null); m.SetTexture("_NormalMap", s.n != null ? T(s.n) : null); m.SetTexture("_MaskMap", s.m != null ? T(s.m) : null);
        m.SetColor("_BaseColor", s.c); m.SetFloat("_Mode", s.mode); m.SetFloat("_Tile", s.tile); m.SetFloat("_Bump", s.n != null ? s.bump : 0); m.SetFloat("_RoughMul", s.rough); m.SetFloat("_Metallic", s.metal);
        m.SetFloat("_Ambient", s.amb); m.SetFloat("_Diffuse", s.dif); m.SetFloat("_Macro", s.macro); m.SetFloat("_Grime", s.grime); m.SetFloat("_Pit", s.pit); m.SetFloat("_UseVC", s.vc); m.SetFloat("_FloorY", O.y); m.SetFloat("_Cull", s.two ? 0 : 2);
        m.SetColor("_AmbCol", z.n == "Chamber" ? C(.020f, .032f, .036f) : z.amb); Volume(m, z); EditorUtility.SetDirty(m); made[key] = m; return m;
    }

    static void Volume(Material m, Zone z)
    {
        var a = AssetDatabase.LoadAssetAtPath<Texture3D>(Dir + "/Volumes/Vol_" + z.n + "_col.asset"); var b = AssetDatabase.LoadAssetAtPath<Texture3D>(Dir + "/Volumes/Vol_" + z.n + "_dir.asset");
        if (a != null) m.SetTexture("_VolCol", a); if (b != null) m.SetTexture("_VolDir", b);
        Vector3 s = z.max - z.min; m.SetVector("_VolMin", O + z.min); m.SetVector("_VolInv", new Vector4(1 / s.x, 1 / s.y, 1 / s.z, 0));
    }

    /// <summary>Glow materials (flames, halos) are shared with the Intro too: the scene gets its own, calmer copies.</summary>
    static Material Glow(Material src, float k)
    {
        string p = Dir + "/Materials/V12_" + src.name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = new Material(src); AssetDatabase.CreateAsset(m, p); }
        m.CopyPropertiesFromMaterial(src); if (m.HasProperty("_Intensity")) m.SetFloat("_Intensity", src.GetFloat("_Intensity") * k); EditorUtility.SetDirty(m); return m;
    }

    static void SwapMaterials()
    {
        made.Clear(); int n = 0;
        foreach (string rn in new[] { "EntranceLobby", "MagicCorridor", "SalazarBookCage" })
        {
            var root = room.Find(rn); if (root == null) continue;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var ms = r.sharedMaterials; bool ch = false;
                for (int i = 0; i < ms.Length; i++)
                {
                    var o = ms[i]; if (o == null) continue; string src = o.name;
                    if (src.StartsWith("V12_")) { src = src.Substring(4); foreach (var q in Zones) if (src.EndsWith("_" + q.n)) src = src.Substring(0, src.Length - q.n.Length - 1); }
                    float glow = src == "CorHalo" ? .30f : src == "LobbyHaloHi" || src == "LobbyHaloLo" ? .45f : src == "LobbyPoolHi" || src == "LobbyPoolLo" ? .25f : src == "CorMoon" ? .35f : src == "CorBeam" ? .55f : 0;
                    Material m = null;
                    if (glow > 0) { if (!o.name.StartsWith("V12_")) m = Glow(o, glow); }
                    else m = Mat(src, rn == "SalazarBookCage" ? Zones[4] : ZoneOf(r.bounds.center - O));
                    if (m != null && m != o) { ms[i] = m; ch = true; n++; }
                }
                if (ch) r.sharedMaterials = ms;
            }
        }
        Debug.Log("[V12] materials swapped: " + n);
    }

    // ------------------------------------------------------------------ helpers

    static Transform Group(Transform parent) { var t = parent.Find(G); if (t != null) return t; t = new GameObject(G).transform; t.SetParent(parent, false); t.position = O; t.rotation = Quaternion.identity; var ls = parent.lossyScale; t.localScale = new Vector3(1 / ls.x, 1 / ls.y, 1 / ls.z); return t; }

    static GameObject Put(Transform g, string name, Mesh mesh, Material mat, Vector3 p, float yaw = 0, float k = 1)
    {
        var o = new GameObject("V12_" + name); o.transform.SetParent(g, false); o.transform.position = O + p; o.transform.rotation = Quaternion.Euler(0, yaw, 0); o.transform.localScale = Vector3.one * k;
        o.AddComponent<MeshFilter>().sharedMesh = mesh; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off; return o;
    }

    static void Hide(Transform root, params string[] names) { foreach (var r in root.GetComponentsInChildren<Renderer>(true)) if (System.Array.IndexOf(names, r.name) >= 0) r.enabled = false; }

    static Material ModelMat(string model, string tex, Zone z, Color c, float rough, float metal, float amb)
    {
        string p = Dir + "/Materials/V12_M_" + model + "_" + z.n + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (m == null) { m = new Material(Shader.Find("SnakeRoom/V12Baked")); AssetDatabase.CreateAsset(m, p); }
        string b = Dir + "/Models/" + model + "/" + tex; m.SetTexture("_BaseMap", T(b + "_a.png")); m.SetTexture("_NormalMap", T(b + "_n.png")); m.SetTexture("_MaskMap", T(b + "_m.png"));
        m.SetFloat("_Mode", 1); m.SetColor("_BaseColor", c); m.SetFloat("_RoughMul", rough); m.SetFloat("_Metallic", metal); m.SetFloat("_Ambient", amb); m.SetFloat("_Macro", 0); m.SetFloat("_FloorY", O.y); m.SetColor("_AmbCol", z.amb); Volume(m, z); EditorUtility.SetDirty(m); return m;
    }

    /// <summary>Puts part of an imported model so that its bounds are centred at p with the wanted height / width (thickness follows the width).</summary>
    static GameObject Model(Transform g, string model, string part, Material mat, Vector3 centre, float yaw, float w, float h)
    {
        var a = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "/Models/" + model + "/" + model + ".fbx"); Transform src = null; foreach (var t in a.GetComponentsInChildren<Transform>(true)) if (t.name == part && t.GetComponent<MeshFilter>() != null) src = t; if (src == null) { Debug.LogWarning("[V12] part missing " + part); return null; }
        var pv = new GameObject("V12_" + part); pv.transform.SetParent(g, false);
        var o = Object.Instantiate(src.gameObject, pv.transform); o.name = part; o.transform.localPosition = Vector3.zero; o.transform.rotation = src.rotation; o.transform.localScale = src.lossyScale; pv.transform.position = Vector3.zero; pv.transform.rotation = Quaternion.identity;
        var r = o.GetComponent<MeshRenderer>(); var ms = new Material[r.sharedMaterials.Length]; for (int i = 0; i < ms.Length; i++) ms[i] = mat; r.sharedMaterials = ms; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var b = r.bounds; o.transform.position -= b.center; var ls = pv.transform.localScale; pv.transform.localScale = new Vector3(ls.x * w / b.size.x, ls.y * h / b.size.y, ls.z * w / b.size.x); pv.transform.position = O + centre; pv.transform.rotation = Quaternion.Euler(0, yaw, 0); return pv;
    }

    static void Sconces(Transform root, Transform g, Zone z)
    {
        var mb = new V12Mesh(); mb.Sconce(); var mesh = mb.Save("V12_Sconce");
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name != "Sconce") continue; var br = t.Find("Bracket"); var bo = t.Find("Bowl"); if (br == null || bo == null) continue;
            Vector3 b = bo.GetComponent<Renderer>().bounds.center, a = br.GetComponent<Renderer>().bounds.center, d = b - a; d.y = 0; d.Normalize(); br.GetComponent<Renderer>().enabled = false; bo.GetComponent<Renderer>().enabled = false;
            Vector3 p = b - d * .3f - O; p.y = 1.68f; Put(g, "Sconce", mesh, Mat("Iron", z), p, Quaternion.LookRotation(d).eulerAngles.y);
        }
    }

    // ------------------------------------------------------------------ rooms

    static void Lobby()
    {
        var L = room.Find("EntranceLobby"); var g = Group(L); var z = Zones[0]; var trim = Mat("Trim", z);
        Hide(L, "Ceiling", "Beam", "Rib", "Bracket", "Cup", "Fog1", "Fog3", "Fog4", "Banner");
        L.Find("WallBack").GetComponent<Renderer>().sharedMaterial = Mat("LobbyStoneA", z);
        const float a = 1.6f, sp = 2.45f, h = 2.0f; float z0 = -13.6f, len = 5.4f;
        var v = new V12Mesh(); v.Vault(new Vector3(0, sp, z0), Vector3.right, Vector3.forward, len, a, h, 9, true); Put(g, "Vault", v.Save("V12_LobbyVault"), Mat("Vault", z), Vector3.zero);
        var m = new V12Mesh(); float[] st = { -13.35f, -11.3f, -9.25f };
        foreach (float s in st) { m.ArchRib(new Vector3(0, sp, s), Vector3.right, Vector3.forward, a - .02f, h - .02f, .30f, .17f, 0, 9); foreach (float x in new[] { -1.46f, 1.46f }) m.Column(new Vector3(x, 0, s), .15f, sp + .02f, false, 12); }
        for (int i = 0; i + 1 < st.Length; i++) { float mid = (st[i] + st[i + 1]) / 2, half = (st[i + 1] - st[i]) / 2; foreach (float q in new[] { -half, half }) m.ArchRib(new Vector3(0, sp, mid), Vector3.right, Vector3.forward, a - .02f, h - .02f, .17f, .11f, q, 9); m.Lathe(new Vector3(0, sp + h - .2f, mid), new[] { 0f, 0f, .1f, .02f, .15f, .07f, .15f, .12f, .11f, .19f }, 12); }
        foreach (float x in new[] { -1f, 1f }) { m.Box(new Vector3(x * 1.57f, .13f, -10.95f), new Vector3(.12f, .26f, 5.3f)); m.Box(new Vector3(x * 1.585f, .29f, -10.95f), new Vector3(.08f, .06f, 5.3f)); m.Box(new Vector3(x * 1.575f, sp - .02f, -10.95f), new Vector3(.1f, .1f, 5.3f)); }
        // moulded pointed arch over the way into the chamber (the opening itself stays 2.4 x 2.6 m)
        m.ArchRib(new Vector3(0, 2.6f, -8.98f), Vector3.right, Vector3.forward, 1.3f, 1.35f, .2f, .13f, 0, 9); foreach (float x in new[] { -1.31f, 1.31f }) m.Column(new Vector3(x, 0, -8.98f), .085f, 2.62f, false, 10);
        Put(g, "LobbyStonework", m.Save("V12_LobbyStonework"), trim, Vector3.zero);
        var sc = new V12Mesh(); sc.Sconce(); var sm = sc.Save("V12_Sconce"); Put(g, "Sconce", sm, Mat("Iron", z), new Vector3(-1.58f, 1.78f, -12.4f), 90, 1.1f); Put(g, "Sconce", sm, Mat("Iron", z), new Vector3(1.58f, 1.78f, -10.2f), -90, 1.1f);
        var b = new V12Mesh(); b.Banner(.72f, 1.65f, C(.006f, .034f, .021f), C(.10f, .105f, .095f)); var bm = b.Save("V12_Banner"); Put(g, "Banner", bm, Mat("Cloth", z), new Vector3(-1.59f, 2.32f, -10.3f), 90); Put(g, "Banner", bm, Mat("Cloth", z), new Vector3(1.59f, 2.32f, -12.35f), -90);
        var dm = ModelMat("large_castle_door", "large_castle_door", z, C(.95f, .82f, .70f), .9f, 0, 1.4f); CastleDoor(g, dm, new Vector3(0, 0, -13.57f), 0, 1.75f, 2.4f);
    }

    static void CastleDoor(Transform g, Material dm, Vector3 p, float yaw, float w, float h)
    {
        var q = Quaternion.Euler(0, yaw, 0); float k = w / 2.01f, kh = h / 2.96f;
        Model(g, "large_castle_door", "large_castle_door_frame", dm, p + q * new Vector3(0, 1.48f * kh, 0), yaw, w, h);
        Model(g, "large_castle_door", "large_castle_door_left", dm, p + q * new Vector3(.49f * k, 1.43f * kh, .03f), yaw, .97f * k, 2.79f * kh);
        Model(g, "large_castle_door", "large_castle_door_right", dm, p + q * new Vector3(-.47f * k, 1.43f * kh, .06f), yaw, .97f * k, 2.79f * kh);
    }

    static void Corridor()
    {
        var L = room.Find("MagicCorridor"); var g = Group(L); var z = Zones[1]; var trim = Mat("Trim", z);
        const float a = 2.5f, sp = 4.18f, h = 2.0f, zc = 4f;
        foreach (Transform t in L) { var r = t.GetComponent<Renderer>(); if (r != null && (t.name == "CeilingB" || t.name == "Shelf")) r.enabled = false; }
        var v = new V12Mesh(); v.Vault(new Vector3(10.2f, sp, zc), Vector3.forward, Vector3.right, 16, a, h, 9, true); Put(g, "Vault", v.Save("V12_CorridorVault"), Mat("Vault", z), Vector3.zero);
        var m = new V12Mesh(); float[] st = { 10.5f, 13.2f, 16.25f, 19.25f, 22.25f, 25.9f };
        foreach (float s in st) { m.ArchRib(new Vector3(s, sp, zc), Vector3.forward, Vector3.right, a - .02f, h - .02f, .3f, .2f, 0, 9); foreach (float q in new[] { -1f, 1f }) m.Lathe(new Vector3(s, sp - .42f, zc + q * 2.02f), new[] { 0f, 0f, .05f, .02f, .07f, .12f, .17f, .32f, .19f, .42f, .19f, .48f }, 10); }
        for (int i = 0; i + 1 < st.Length; i++) { float mid = (st[i] + st[i + 1]) / 2, half = (st[i + 1] - st[i]) / 2; foreach (float q in new[] { -half, half }) m.ArchRib(new Vector3(mid, sp, zc), Vector3.forward, Vector3.right, a - .02f, h - .02f, .17f, .12f, q, 9); m.Lathe(new Vector3(mid, sp + h - .22f, zc), new[] { 0f, 0f, .12f, .02f, .18f, .08f, .18f, .13f, .13f, .2f }, 12); }
        // Gothic window surrounds: jambs, hood mould, mullion and tracery in front of the painted night sky
        foreach (float x in new[] { 14f, 18.5f, 23f })
        {
            foreach (float q in new[] { -.7f, .7f }) m.Column(new Vector3(x + q, .75f, 1.98f), .075f, 1.85f, false, 10);
            m.ArchRib(new Vector3(x, 2.55f, 1.95f), Vector3.right, Vector3.forward, .72f, 1.2f, .22f, .1f, 0, 8); m.Box(new Vector3(x, .68f, 1.98f), new Vector3(1.7f, .14f, .36f)); m.Box(new Vector3(x, .58f, 1.94f), new Vector3(1.55f, .08f, .26f));
            m.Box(new Vector3(x, 1.65f, 1.92f), new Vector3(.065f, 1.8f, .09f)); foreach (float q in new[] { -.325f, .325f }) m.ArchRib(new Vector3(x + q, 2.5f, 1.92f), Vector3.right, Vector3.forward, .32f, .5f, .07f, .05f, 0, 5);
            var ring = new List<Vector3>(); for (int i = 0; i <= 16; i++) ring.Add(new Vector3(x + Mathf.Cos(i * Mathf.PI / 8) * .2f, 3.14f + Mathf.Sin(i * Mathf.PI / 8) * .2f, 1.92f)); m.Tube(ring, .035f, .035f, 6);
        }
        foreach (float q in new[] { -1f, 1f }) { m.Column(new Vector3(10.02f, 0, zc + q * 1.58f), .11f, 2.9f, false, 10); m.Column(new Vector3(26.4f, 0, zc + q * 1.58f), .11f, 2.9f, false, 10); }
        m.ArchRib(new Vector3(28.22f, 2.05f, zc), Vector3.forward, Vector3.right, .86f, .85f, .2f, .13f, 0, 8);
        Put(g, "CorridorStonework", m.Save("V12_CorridorStonework"), trim, Vector3.zero);
        // bookcases with modelled books
        var cases = new Mesh[4]; for (int i = 0; i < 4; i++) { var bk = new V12Mesh(); bk.Bookcase(1.5f, 4.2f, .5f, 11 + i * 7); cases[i] = bk.Save("V12_Bookcase" + i); }
        int k = 0; foreach (Transform t in L) if (t.name == "Shelf") { var b = t.GetComponent<Renderer>().bounds; Vector3 c = b.center - O; bool left = c.z < zc; Put(g, "Bookcase", cases[(k * 3 + k / 4) % 4], Mat("Shelf", z), new Vector3(c.x, 0, left ? c.z - .25f : c.z + .25f), left ? 0 : 180); k++; }
        var cols = new[] { C(.075f, .014f, .012f), C(.014f, .035f, .026f), C(.05f, .028f, .014f) }; k = 0;
        foreach (Transform t in L) if (t.name.StartsWith("FloatingBook")) { var mf = t.GetComponent<MeshFilter>(); var bk = new V12Mesh(); bk.Book(new Vector3(.26f, .065f, .36f), cols[k % 3]); mf.sharedMesh = bk.Save("V12_Book" + k % 3); var s = t.localScale; if ((s - Vector3.one).sqrMagnitude > .01f) t.localScale = Vector3.one; var r = t.GetComponent<Renderer>(); var arr = new Material[1]; arr[0] = Mat("Cloth", z); r.sharedMaterials = arr; k++; }
        var wx = new V12Mesh(); wx.col = C(1, .96f, .9f); wx.Lathe(Vector3.zero, new[] { 0f, -.15f, .026f, -.15f, .029f, -.02f, .031f, .09f, .030f, .135f, .024f, .148f, .01f, .135f, 0f, .135f }, 10); foreach (float an in new[] { .3f, 2.2f, 4.4f }) { Vector3 d = new Vector3(Mathf.Cos(an), 0, Mathf.Sin(an)) * .029f; wx.Tube(new List<Vector3> { d + Vector3.up * .13f, d * 1.1f + Vector3.up * .06f, d * 1.12f + Vector3.up * (-.02f - an * .012f) }, .006f, .009f, 5); } var wm = wx.Save("V12_Candle");
        foreach (var t in L.GetComponentsInChildren<Transform>(true)) if (t.name == "Wax" && t.GetComponent<Renderer>() != null) { var r = t.GetComponent<Renderer>(); if (t.GetComponent<MeshFilter>().sharedMesh != wm && t.localScale == Vector3.one) t.GetComponent<MeshFilter>().sharedMesh = wm; r.sharedMaterial = Mat("Wax", z); }
        var sc = new V12Mesh(); sc.Sconce(); var sm = sc.Save("V12_Sconce"); foreach (Transform t in L) if (t.name == "Cup") { var r = t.GetComponent<Renderer>(); r.enabled = false; Vector3 c = r.bounds.center - O; Put(g, "Sconce", sm, Mat("Iron", z), new Vector3(c.x + .3f, c.y - .06f, c.z), -90); }
        var leaf = L.Find("Room5Door/Leaf"); if (leaf != null) { Hide(leaf, "Band0", "Band1"); leaf.Find("Board").GetComponent<Renderer>().enabled = true; var dg = Group(leaf); Model(dg, "large_castle_door", "large_castle_door_left", ModelMat("large_castle_door", "large_castle_door", z, C(.95f, .82f, .70f), .9f, 0, 1.4f), leaf.Find("Board").GetComponent<Renderer>().bounds.center - O + new Vector3(-.06f, 0, 0), -90, 1.32f, 2.4f); }
    }

    static void Abyss()
    {
        var L = room.Find("MagicCorridor/SalazarAbyss"); if (L == null) L = FindDeep("SalazarAbyss"); var g = Group(L); var z = Zones[2]; var trim = Mat("Trim", z); Sconces(L, g, z);
        Hide(L, "Ceiling", "PlatformA_Column", "PlatformB_Column", "PlatformC_Column");
        const float a = 1.5f, sp = 3.2f, h = 1.75f, zc = 4f;
        var v = new V12Mesh(); v.Vault(new Vector3(28.3f, sp, zc), Vector3.forward, Vector3.right, 14.1f, a, h, 9, true); Put(g, "Vault", v.Save("V12_AbyssVault"), Mat("Vault", z), Vector3.zero);
        var m = new V12Mesh();
        foreach (float s in new[] { 30.6f, 34.2f, 37.8f, 41.4f })
        {
            m.ArchRib(new Vector3(s, sp, zc), Vector3.forward, Vector3.right, a - .02f, h - .02f, .34f, .2f, 0, 9);
            foreach (float q in new[] { -1f, 1f }) { m.Lathe(new Vector3(s, sp - .5f, zc + q * 1.42f), new[] { 0f, 0f, .05f, .03f, .08f, .14f, .19f, .38f, .22f, .5f, .22f, .56f }, 10); }
            // the old bridge: its arches still cross the pit wall to wall under the missing floor
            m.ArchRib(new Vector3(s, -2.6f, zc), Vector3.forward, Vector3.right, 1.48f, 1.5f, .55f, .3f, 0, 7);
        }
        foreach (float s in new[] { 32.4f, 36f, 39.6f })
        {
            m.Column(new Vector3(s, -3.35f, zc), .46f, 2.85f, true, 14); m.Box(new Vector3(s, -.04f, zc - 1.38f), new Vector3(1.66f, .1f, .24f)); m.Box(new Vector3(s, -.04f, zc + 1.38f), new Vector3(1.66f, .1f, .24f));
            var rnd = new System.Random((int)(s * 10)); foreach (float e in new[] { -1f, 1f }) for (int i = 0; i < 7; i++) { float q = zc - 1.3f + i * .43f; m.Box(new Vector3(s + e * (.80f + (float)rnd.NextDouble() * .07f), -.20f - (float)rnd.NextDouble() * .16f, q), new Vector3(.26f, .26f + (float)rnd.NextDouble() * .3f, .40f), Quaternion.Euler((float)rnd.NextDouble() * 12 - 6, (float)rnd.NextDouble() * 16 - 8, (float)rnd.NextDouble() * 14 - 7)); }
        }
        foreach (float e in new[] { 29.62f, 42.5f }) { var rnd = new System.Random((int)e); for (int i = 0; i < 7; i++) m.Box(new Vector3(e + (float)rnd.NextDouble() * .1f - .05f, -.26f - (float)rnd.NextDouble() * .2f, zc - 1.3f + i * .43f), new Vector3(.24f, .3f + (float)rnd.NextDouble() * .4f, .4f), Quaternion.Euler(0, (float)rnd.NextDouble() * 20 - 10, (float)rnd.NextDouble() * 16 - 8)); }
        Put(g, "AbyssStonework", m.Save("V12_AbyssStonework"), trim, Vector3.zero);
    }

    static Transform FindDeep(string n) { foreach (var t in room.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t; return null; }

    static void Treasure()
    {
        var L = FindDeep("TreasureRoom"); var g = Group(L); var z = Zones[3]; var trim = Mat("Trim", z); Sconces(L, g, z);
        foreach (string p in new[] { "Pillar00", "Pillar01", "Pillar10", "Pillar11" }) foreach (var r in L.Find(p).GetComponentsInChildren<Renderer>(true)) r.enabled = false;
        var m = new V12Mesh(); foreach (float x in new[] { 44.6f, 48.4f }) foreach (float q in new[] { 1f, 7f }) m.Column(new Vector3(x, 0, q), .27f, 3.32f, true, 14);
        // skirting, string course and blind arcade
        foreach (float w in new[] { .02f, 7.98f }) { m.Box(new Vector3(46.2f, .15f, w), new Vector3(7.1f, .3f, .14f)); m.Box(new Vector3(46.2f, .33f, w), new Vector3(7.1f, .06f, .1f)); m.Box(new Vector3(46.2f, 3.34f, w), new Vector3(7.1f, .16f, .16f)); }
        foreach (float w in new[] { 1.35f, 6.65f }) foreach (float x in new[] { 42.78f, 49.72f }) { float cz = w < 4 ? 1.25f : 6.75f; m.Box(new Vector3(x, .15f, cz), new Vector3(.14f, .3f, 2.5f)); m.Box(new Vector3(x, 3.34f, cz), new Vector3(.16f, .16f, 2.5f)); }
        m.ArchRib(new Vector3(49.66f, 2.3f, 4), Vector3.forward, Vector3.right, 1.12f, 1.05f, .24f, .16f, 0, 9); foreach (float q in new[] { 2.86f, 5.14f }) m.Column(new Vector3(49.62f, 0, q), .1f, 2.32f, false, 10);
        m.ArchRib(new Vector3(42.86f, 2.35f, 4), Vector3.forward, Vector3.right, 1.42f, 1.0f, .26f, .16f, 0, 9); foreach (float q in new[] { 2.55f, 5.45f }) m.Column(new Vector3(42.9f, 0, q), .12f, 2.37f, false, 10);
        // stone niche behind the wheel, so its dark metal reads against light stone
        m.ArchRib(new Vector3(46.5f, 1.35f, .06f), Vector3.right, Vector3.forward, 1.5f, 1.85f, .26f, .16f, 0, 10); foreach (float x in new[] { 45f, 48f }) m.Column(new Vector3(x, 0, .1f), .12f, 1.37f, false, 10);
        // window: sill, jambs and a pointed hood; the picture itself stays free
        m.Box(new Vector3(46.5f, 1.12f, 7.86f), new Vector3(2.2f, .14f, .34f)); m.Box(new Vector3(46.5f, 1.02f, 7.9f), new Vector3(2.0f, .08f, .24f)); foreach (float x in new[] { 45.5f, 47.5f }) m.Column(new Vector3(x, 1.18f, 7.88f), .085f, 1.3f, false, 10); m.ArchRib(new Vector3(46.5f, 2.46f, 7.9f), Vector3.right, Vector3.forward, 1.0f, .82f, .2f, .13f, 0, 9);
        Put(g, "TreasureStonework", m.Save("V12_TreasureStonework"), trim, Vector3.zero);
        // timber ceiling
        var b = new V12Mesh(); for (int i = 0; i < 9; i++) b.Box(new Vector3(46.2f, 3.50f, .5f + i * .875f), new Vector3(7f, .13f, .13f));
        foreach (float x in new[] { 44.6f, 48.4f }) { b.Box(new Vector3(x, 3.4f, 4), new Vector3(.34f, .3f, 8.0f)); foreach (float q in new[] { 1f, 7f }) { float s = q < 4 ? 1 : -1; b.Box(new Vector3(x, 3.0f, q + s * .62f), new Vector3(.2f, .2f, 1.15f), Quaternion.Euler(s * -38, 0, 0)); } }
        Hide(L, "Beam0", "Beam1"); Put(g, "TreasureTimber", b.Save("V12_TreasureTimber"), Mat("Salazar_Wood", z), Vector3.zero);
        var ban = AssetDatabase.LoadAssetAtPath<Mesh>(Dir + "/Meshes/V12_Banner.asset"); foreach (float q in new[] { 1.95f, 6.05f }) Put(g, "Banner", ban, Mat("Cloth", z), new Vector3(42.8f, 2.75f, q), 90, .95f);
        // living window: carved gilt frame
        var W = FindDeep("LivingWindow"); Hide(W, "FrameTop", "FrameBottom", "FrameLeft", "FrameRight", "CrownL", "CrownR"); Model(g, "fancy_picture_frame_01", "fancy_picture_frame_01", ModelMat("fancy_picture_frame_01", "fancy_picture_frame_01", z, C(.95f, .82f, .6f), .8f, .35f, 1.6f), new Vector3(46.5f, 1.95f, 7.87f), 180, 1.74f, 1.34f);
        // exit door: the castle door's leaves move with the old ones
        var dm = ModelMat("large_castle_door", "large_castle_door", z, C(.95f, .82f, .70f), .9f, 0, 1.4f);
        foreach (string s in new[] { "LeafLeft", "LeafRight" }) { var lf = L.Find("ExitDoor/" + s); var q = new Bounds(); bool f = true; foreach (var r in lf.GetComponentsInChildren<Renderer>(true)) { if (f) q = r.bounds; else q.Encapsulate(r.bounds); f = false; r.enabled = false; } Renderer big = null; foreach (var r in lf.GetComponentsInChildren<Renderer>(true)) if (!r.transform.IsChildOf(Group(lf)) && (big == null || r.bounds.size.sqrMagnitude > big.bounds.size.sqrMagnitude)) big = r; if (big != null) big.enabled = true; Model(Group(lf), "large_castle_door", s == "LeafLeft" ? "large_castle_door_right" : "large_castle_door_left", dm, q.center - O + new Vector3(-.05f, 0, 0), -90, .80f, 2.4f); }
        // crossed swords over the chest side wall
        var em = ModelMat("antique_estoc", "antique_estoc", z, Color.white, .8f, .8f, 1.8f); foreach (float s in new[] { -1f, 1f }) { var e = Model(g, "antique_estoc", "antique_estoc", em, new Vector3(49.62f, 1.9f, 6.75f), -90, .32f, 1.3f); if (e != null) e.transform.rotation = Quaternion.Euler(0, -90, s * 38) * Quaternion.Euler(0, 0, 180); }
    }

    static void Chamber()
    {
        var D = room.Find("Stage6_Decor"); var pm = AssetDatabase.LoadAssetAtPath<Material>("Assets/SnakeRoom/Materials/Stage6_Pillar.mat");
        var col = new V12Mesh(); col.Column(Vector3.zero, .56f, 7f, true, 20); var cm = col.Save("V12_ChamberColumn");
        for (int i = 1; i <= 6; i++)
        {
            var p = room.Find("Pillar_" + i); var d = D.Find("PillarDecor_" + i); if (p == null || d == null) continue; p.GetComponent<Renderer>().enabled = false; Hide(d, "Base", "Cap"); Vector3 c = p.position - O; c.y = 0; Put(Group(d), "Column", cm, pm, c);
        }
        var g = Group(room); var m = new V12Mesh(); const float sp = 5.0f, h = 1.88f;
        // great transverse arches, placed clear of every hatch of the snake
        foreach (float z in new[] { -6.9f, -2.0f, 5.45f }) { m.ArchRib(new Vector3(0, sp, z), Vector3.right, Vector3.forward, 7.95f, h, .55f, .42f, 0, 14); foreach (float x in new[] { -7.75f, 7.75f }) m.Lathe(new Vector3(x, sp - .75f, z), new[] { 0f, .25f, .12f, .27f, .16f, .34f, .16f, .42f, .27f, .58f, .36f, .70f, .36f, .8f }, 12); }
        // niche that frames the shield, arch over the gate
        m.ArchRib(new Vector3(-7.96f, 2.1f, -3), Vector3.forward, Vector3.right, 1.45f, 1.75f, .34f, .26f, 0, 12); foreach (float z in new[] { -4.45f, -1.55f }) m.Column(new Vector3(-7.86f, 0, z), .17f, 2.12f, false, 12);
        m.ArchRib(new Vector3(-7.96f, 2.1f, -3), Vector3.forward, Vector3.right, 1.18f, 1.42f, .16f, .14f, 0, 12); m.Box(new Vector3(-7.84f, .3f, -3), new Vector3(.32f, .6f, 2.5f)); m.Box(new Vector3(-7.82f, .63f, -3), new Vector3(.4f, .08f, 2.6f));
        m.ArchRib(new Vector3(7.92f, 3.35f, 4), Vector3.forward, Vector3.right, 1.95f, 1.25f, .42f, .3f, 0, 12);
        Hide(room, "Plinth_Back", "Plinth_Front", "Plinth_Left", "Cornice_Back", "Cornice_Front", "Cornice_Left");
        foreach (float e in new[] { -1f, 1f }) { m.Box(new Vector3(0, 6.84f, e * 7.82f), new Vector3(15.9f, .3f, .28f)); m.Box(new Vector3(0, 6.64f, e * 7.88f), new Vector3(15.9f, .12f, .16f)); }
        m.Box(new Vector3(-7.82f, 6.84f, 0), new Vector3(.28f, .3f, 15.3f)); m.Box(new Vector3(-7.88f, 6.64f, 0), new Vector3(.16f, .12f, 15.3f));
        foreach (float e in new[] { -1f, 1f }) foreach (float x in new[] { -4.6f, 4.6f }) { m.Box(new Vector3(x, .24f, e * 7.86f), new Vector3(6.6f, .48f, .2f)); m.Box(new Vector3(x, .51f, e * 7.89f), new Vector3(6.6f, .07f, .14f)); }
        m.Box(new Vector3(-7.86f, .24f, 0), new Vector3(.2f, .48f, 15.5f)); m.Box(new Vector3(-7.89f, .51f, 0), new Vector3(.14f, .07f, 15.5f));
        Put(g, "ChamberStonework", m.Save("V12_ChamberStonework"), pm, Vector3.zero);
        Flames(g);
    }

    static void GateWood()
    {
        string p = Dir + "/Materials/V12_GateWood.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); var wall = AssetDatabase.LoadAssetAtPath<Material>("Assets/SnakeRoom/Materials/Stage6_Wall.mat");
        if (m == null) { m = new Material(wall); AssetDatabase.CreateAsset(m, p); }
        m.CopyPropertiesFromMaterial(wall); var s = Set("dark_wooden_planks", 1.9f, Color.white); m.SetTexture("_BaseMap", T(s.a)); m.SetTexture("_DetailNormal", T(s.n)); m.SetTexture("_MaskMap", T(s.m)); m.SetFloat("_DetailTiling", 1.9f); m.SetColor("_BaseColor", C(.50f, .36f, .26f)); EditorUtility.SetDirty(m);
        room.Find("Gate").GetComponent<Renderer>().sharedMaterial = m;
    }

    /// <summary>A small flame on every candle of the two candelabra groups (one merged mesh of crossed cards).</summary>
    static void Flames(Transform g)
    {
        var src = AssetDatabase.LoadAssetAtPath<Material>("Assets/SnakeRoom/Materials/Stage16/CorFlame.mat"); var mb = new V12Mesh(); int n = 0;
        foreach (var r in room.Find("V10_Props").GetComponentsInChildren<MeshRenderer>(true))
        {
            var me = r.GetComponent<MeshFilter>().sharedMesh; if (me == null) continue; var vs = me.vertices; int sub = -1; for (int i = 0; i < r.sharedMaterials.Length && i < me.subMeshCount; i++) if (r.sharedMaterials[i] != null && r.sharedMaterials[i].name.Contains("candles")) { sub = i; break; }
            if (sub < 0) continue; var tops = new List<Vector3>(); foreach (int i in me.GetIndices(sub)) { Vector3 w = r.transform.TransformPoint(vs[i]) - O; int hit = -1; for (int k = 0; k < tops.Count; k++) if (new Vector2(tops[k].x - w.x, tops[k].z - w.z).magnitude < .05f) { hit = k; break; } if (hit < 0) tops.Add(w); else if (w.y > tops[hit].y) tops[hit] = w; }
            foreach (var p in tops) { for (int k = 0; k < 2; k++) { Vector3 x = (k == 0 ? Vector3.right : Vector3.forward) * .045f; mb.Quad(p - x - Vector3.up * .02f, p + x - Vector3.up * .02f, p + x + Vector3.up * .15f, p - x + Vector3.up * .15f, Vector3.Cross(x, Vector3.up)); } n++; }
        }
        if (n > 0) Put(g, "CandleFlames", mb.Save("V12_CandleFlames"), src, Vector3.zero); Debug.Log("[V12] candle flames: " + n);
    }

    /// <summary>The chamber's own material files (only SnakeRoom uses them): real scans instead of one ashlar for everything, light volume on.</summary>
    static void Materials()
    {
        var z = Zones[4]; string M = "Assets/SnakeRoom/Materials/";
        System.Action<string, string, float, Color, float, float> F = (n, set, tile, c, sm, bump) =>
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(M + n + ".mat"); if (m == null) { Debug.LogWarning("[V12] no material " + n); return; }
            if (m.shader.name != "SnakeRoom/FireLitPBR") m.shader = Shader.Find("SnakeRoom/FireLitPBR");
            if (set != null) { var s = Set(set, tile, c); m.SetTexture("_BaseMap", T(s.a)); m.SetTexture("_DetailNormal", T(s.n)); m.SetTexture("_MaskMap", T(s.m)); m.SetFloat("_DetailMode", 2); m.SetFloat("_DetailTiling", tile); m.SetFloat("_DetailStrength", bump); m.SetFloat("_Smoothness", sm); m.SetFloat("_EnvStrength", .35f); m.SetFloat("_V10Applied", 2); m.SetColor("_BaseColor", c); m.SetFloat("_Metallic", 0); }
            Volume(m, z); m.SetFloat("_UseVol", 1); m.EnableKeyword("_SRVOL"); m.SetFloat("_VolGain", 3.2f); EditorUtility.SetDirty(m);
        };
        F("Floor", "monastery_stone_floor", 3.4f, C(1.35f, 1.35f, 1.30f), .95f, 1.1f);
        F("Stage6_Wall", "ashlar", 6.5f, C(1.05f, 1.0f, .90f), .5f, 1.15f);
        F("Stage6_Ceiling", "castle_wall_slates", 4.2f, C(.70f, .72f, .72f), .4f, 1.2f);
        F("Stage6_Pillar", "dressed", 2.4f, C(1.20f, 1.10f, .96f), .55f, 1.1f);
        F("Stage6b_Stone", "dressed", 2.4f, C(1.15f, 1.08f, .96f), .55f, 1.1f); F("Stage6b_StoneBlock", "dressed", 2.0f, C(1.15f, 1.05f, .92f), .55f, 1.1f);
        F("Stage6_Cover", "ashlar", 6.5f, C(1.05f, 1.0f, .90f), .5f, 1.15f);
        System.Action<string, Color, float, float> U = (n, c, sm, me) => { F(n, null, 0, c, 0, 0); var m = AssetDatabase.LoadAssetAtPath<Material>(M + n + ".mat"); if (m == null) return; m.SetFloat("_DetailMode", 1); m.SetFloat("_DetailStrength", 0); m.SetFloat("_Cavity", 0); m.SetFloat("_Smoothness", sm); m.SetFloat("_Metallic", me); m.SetFloat("_EnvStrength", .5f); m.SetFloat("_V10Applied", 2); m.SetColor("_BaseColor", c); EditorUtility.SetDirty(m); };
        U("Stage6_Statue", C(1.0f, 1.0f, .92f), .3f, 0); U("Stage6b_CoilSnake", C(.34f, .36f, .26f), .66f, .5f); U("Stage6_Bone", C(.52f, .46f, .34f), .35f, 0);
        U("Stage6b_Ring", C(.95f, .72f, .40f), .5f, .8f);
        U("Stage6b_Iron", C(.24f, .22f, .20f), .5f, .8f);
        GateWood();
        { var m = AssetDatabase.LoadAssetAtPath<Material>("Assets/SnakeRoom/V10/V10_TrimStone.mat"); m.SetColor("_BaseColor", C(1.15f, 1.05f, .90f)); }
        foreach (string n in new[] { "Stage6b_BowlMetal", "Stage6_OldMetal", "Stage6b_TorchWood" }) F(n, null, 0, Color.white, 0, 0);
        { var m = AssetDatabase.LoadAssetAtPath<Material>(M + "SnakeScales.mat"); Volume(m, z); m.SetFloat("_UseVol", 1); m.EnableKeyword("_SRVOL"); m.SetFloat("_VolGain", 3.2f); EditorUtility.SetDirty(m); }
        foreach (string p in new[] { "Assets/SnakeRoom/V10/V10_TrimStone.mat", "Assets/SnakeRoom/V10/CC0/V10_Candle_02.mat", "Assets/SnakeRoom/V10/CC0/V10_Candle_03.mat", "Assets/SnakeRoom/V10/CC0/V10_Candle_candles.mat" }) { var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (m == null || m.shader.name != "SnakeRoom/FireLitPBR") continue; Volume(m, z); m.SetFloat("_UseVol", 1); m.EnableKeyword("_SRVOL"); m.SetFloat("_VolGain", 3.2f); EditorUtility.SetDirty(m); }
    }

    // ------------------------------------------------------------------ light

    static void Bake()
    {
        double t0 = EditorApplication.timeSinceStartup; if (!AssetDatabase.IsValidFolder(Dir + "/Volumes")) AssetDatabase.CreateFolder(Dir, "Volumes");
        const int layer = 31; int mask = 1 << layer; var temp = new GameObject("V12_TempColliders") { hideFlags = HideFlags.DontSave }; var solids = new List<Renderer>(); int rays = 0;
        try
        {
            foreach (var r in room.GetComponentsInChildren<MeshRenderer>(false))
            {
                if (!r.enabled || r.sharedMaterial == null || r.sharedMaterial.renderQueue >= 2450) continue; string sn = r.sharedMaterial.shader.name; if (sn != "SnakeRoom/V12Baked" && !sn.Contains("FireLit")) continue; var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
                if (r.GetComponentInParent<Rigidbody>() != null || r.GetComponentInParent<Basilisk>() != null || r.bounds.size.magnitude < .25f || r.name.Contains("Sconce") || r.name == "Wax" || r.name.StartsWith("FloatingBook") || r.name.StartsWith("brass_")) continue;
                var g = new GameObject("c") { layer = layer, hideFlags = HideFlags.DontSave }; g.transform.SetParent(temp.transform, false); g.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation); g.transform.localScale = r.transform.lossyScale; g.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                if (mf.sharedMesh.vertexCount <= 24) solids.Add(r);
            }
            Physics.SyncTransforms();
            foreach (var z in Zones) rays += BakeZone(z, mask, solids);
        }
        finally { Object.DestroyImmediate(temp); }
        AssetDatabase.SaveAssets();
        foreach (var g in AssetDatabase.FindAssets("t:Material", new[] { Dir + "/Materials" })) { var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g)); if (m.shader.name != "SnakeRoom/V12Baked") continue; foreach (var z in Zones) if (m.name.EndsWith("_" + z.n)) { Volume(m, z); EditorUtility.SetDirty(m); } }
        Materials(); Debug.Log("[V12] light volumes baked: " + rays + " rays, " + (EditorApplication.timeSinceStartup - t0).ToString("0.0") + " s");
    }

    static int BakeZone(Zone z, int mask, List<Renderer> solids)
    {
        Vector3 size = z.max - z.min; int nx = Mathf.CeilToInt(size.x / z.cell), ny = Mathf.CeilToInt(size.y / z.cell), nz = Mathf.CeilToInt(size.z / z.cell), n = nx * ny * nz; const int J = 4, A = 24;
        var pos = new Vector3[n]; var inside = new bool[n]; var near = new List<Renderer>(); var zb = new Bounds(O + (z.min + z.max) / 2, size); foreach (var s in solids) if (s.bounds.Intersects(zb)) near.Add(s);
        for (int k = 0, i = 0; k < nz; k++) for (int j = 0; j < ny; j++) for (int q = 0; q < nx; q++, i++) pos[i] = O + z.min + new Vector3((q + .5f) * size.x / nx, (j + .5f) * size.y / ny, (k + .5f) * size.z / nz);
        foreach (var s in near) { var mb = s.GetComponent<MeshFilter>().sharedMesh.bounds; if (Mathf.Min(mb.size.x, mb.size.y, mb.size.z) < 1e-3f) continue; var w = s.transform.worldToLocalMatrix; var b = s.bounds; for (int i = 0; i < n; i++) if (!inside[i] && b.Contains(pos[i]) && mb.Contains(w.MultiplyPoint3x4(pos[i]))) inside[i] = true; }
        var cmd = new List<RaycastCommand>(); var own = new List<int>(); var light = new List<int>(); var qp = new QueryParameters(mask, false, QueryTriggerInteraction.Ignore, true); var rnd = new System.Random(5); System.Func<Vector3> R3 = () => new Vector3((float)rnd.NextDouble() * 2 - 1, (float)rnd.NextDouble() * 2 - 1, (float)rnd.NextDouble() * 2 - 1);
        var jit = new Vector3[J]; for (int i = 0; i < J; i++) jit[i] = R3();
        for (int i = 0; i < n; i++) { if (inside[i]) continue; for (int l = 0; l < z.l.Length; l++) { Vector3 lp = O + z.l[l].p; if ((lp - pos[i]).sqrMagnitude > z.l[l].r * z.l[l].r) continue; for (int j = 0; j < J; j++) { Vector3 to = lp + jit[j] * z.l[l].s - pos[i]; float d = to.magnitude; cmd.Add(new RaycastCommand(pos[i], to / Mathf.Max(d, 1e-4f), qp, Mathf.Max(0, d - .06f))); own.Add(i); light.Add(l); } } }
        int nl = cmd.Count; var dirs = new Vector3[A]; for (int i = 0; i < A; i++) { float y = 1 - 2 * (i + .5f) / A, r = Mathf.Sqrt(1 - y * y), a = i * 2.399963f; dirs[i] = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); }
        const float AO = 1.1f; for (int i = 0; i < n; i++) if (!inside[i]) for (int j = 0; j < A; j++) { cmd.Add(new RaycastCommand(pos[i], dirs[j], qp, AO)); own.Add(i); }
        var ca = new NativeArray<RaycastCommand>(cmd.ToArray(), Allocator.TempJob); var ha = new NativeArray<RaycastHit>(cmd.Count, Allocator.TempJob); RaycastCommand.ScheduleBatch(ca, ha, 512, 1).Complete();
        var col = new Vector3[n]; var dir = new Vector3[n]; var ao = new float[n];
        for (int c = 0; c < cmd.Count; c++)
        {
            int i = own[c]; float hd = ha[c].distance; bool hit = ha[c].normal != Vector3.zero;
            if (c < nl) { if (hit) continue; var l = z.l[light[c]]; Vector3 to = O + l.p - pos[i]; float d2 = to.sqrMagnitude, w = Mathf.Clamp01(1 - d2 * d2 / (l.r * l.r * l.r * l.r)); w = w * w / (.55f + d2 * .75f) / J; Vector3 cc = new Vector3(l.c.r, l.c.g, l.c.b) * w; col[i] += cc; dir[i] += to.normalized * (cc.x * .3f + cc.y * .6f + cc.z * .1f); }
            else ao[i] += (hit ? hd / AO : 1f) / A;
        }
        ca.Dispose(); ha.Dispose();
        for (int i = 0; i < n; i++) { float lum = col[i].x * .3f + col[i].y * .6f + col[i].z * .1f; dir[i] = lum > 1e-5f ? dir[i] / lum : Vector3.zero; if (lum <= 1e-5f && ao[i] < .30f) inside[i] = true; ao[i] = Mathf.Clamp01(ao[i] * 1.25f); }
        System.Func<int, int, int, int> I = (x, y, w) => Mathf.Clamp(x, 0, nx - 1) + nx * (Mathf.Clamp(y, 0, ny - 1) + ny * Mathf.Clamp(w, 0, nz - 1));
        // cells inside walls take the light of their open neighbours, so nothing dark bleeds through a surface
        for (int pass = 0; pass < 3; pass++) { var add = new List<int>(); for (int k = 0; k < nz; k++) for (int j = 0; j < ny; j++) for (int q = 0; q < nx; q++) { int i = I(q, j, k); if (!inside[i]) continue; Vector3 c = Vector3.zero, d = Vector3.zero; float o = 0; int cnt = 0; for (int e = 0; e < 27; e++) { int m = I(q + e % 3 - 1, j + e / 3 % 3 - 1, k + e / 9 - 1); if (inside[m]) continue; c += col[m]; d += dir[m]; o += ao[m]; cnt++; } if (cnt > 0) { col[i] = c / cnt; dir[i] = d / cnt; ao[i] = o / cnt; add.Add(i); } } foreach (int i in add) inside[i] = false; }
        // one soft bounce: the light, blurred over about a metre, comes back weaker and without a direction
        var bl = (Vector3[])col.Clone(); int R = Mathf.Max(1, Mathf.RoundToInt(.8f / z.cell));
        for (int ax = 0; ax < 3; ax++) { var tmp = new Vector3[n]; for (int k = 0; k < nz; k++) for (int j = 0; j < ny; j++) for (int q = 0; q < nx; q++) { Vector3 s = Vector3.zero; for (int e = -R; e <= R; e++) s += bl[I(ax == 0 ? q + e : q, ax == 1 ? j + e : j, ax == 2 ? k + e : k)]; tmp[I(q, j, k)] = s / (2 * R + 1); } bl = tmp; }
        var pc = new Color[n]; var pd = new Color[n];
        for (int i = 0; i < n; i++) { Vector3 b = bl[i] * .28f, t = col[i] + b; float k = (t.x + t.y + t.z) > 1e-5f ? (col[i].x + col[i].y + col[i].z) / (t.x + t.y + t.z) : 0; Vector3 d = dir[i] * k; pc[i] = new Color(Mathf.Sqrt(Mathf.Clamp01(t.x / 4)), Mathf.Sqrt(Mathf.Clamp01(t.y / 4)), Mathf.Sqrt(Mathf.Clamp01(t.z / 4)), 1); pd[i] = new Color(d.x * .5f + .5f, d.y * .5f + .5f, d.z * .5f + .5f, ao[i]); }
        SaveVol(z.n + "_col", nx, ny, nz, pc); SaveVol(z.n + "_dir", nx, ny, nz, pd); return cmd.Count;
    }

    static void SaveVol(string n, int x, int y, int z, Color[] p)
    {
        var t = new Texture3D(x, y, z, TextureFormat.RGBA32, false) { name = "Vol_" + n, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; t.SetPixels(p); t.Apply(false);
        string path = Dir + "/Volumes/Vol_" + n + ".asset"; AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(t, path);
    }
}
