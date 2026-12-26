using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>V13 "Premium visual polish": builds the art of the interactive objects and puts it into the open SnakeRoom scene. Safe to run again. Touches only the SnakeRoom object.</summary>
public static partial class SnakeRoomV13
{
    const string D = "Assets/SnakeRoom/V13/", V12 = "Assets/SnakeRoom/V12/";
    static Transform room; static readonly Vector3 O = new Vector3(0, -100, 0);
    static readonly List<Mesh> meshes = new List<Mesh>(); static readonly List<Material> mats = new List<Material>();
    static Color C(float r, float g, float b, float a = 1) { return new Color(r, g, b, a); }

    [MenuItem("Tools/Basilisk/V13/Build everything (this scene)")]
    public static void Build()
    {
        var rc = UnityEngine.Object.FindFirstObjectByType<SnakeRoomController>(FindObjectsInactive.Include); if (rc == null || EditorApplication.isPlaying) { Debug.LogError("[V13] open SnakeRoom, not in Play Mode"); return; }
        room = rc.transform; meshes.Clear(); mats.Clear(); Import(); Materials();
        Step("shield", Shield); Step("stand", Stand); Step("layout", Layout); Step("basilisk", Snake); Step("fire", Fire); Step("wheel", Wheel); Step("chest", Chest); Step("cage", Cage); Step("books", Books); Step("banners", Banners); Step("water", Water); Step("chamber", Chamber); Step("texts", Texts); Step("v14", V14); Step("v15", V15);
        var art = room.GetComponent<SnakeRoomV13Art>(); if (art == null) art = room.gameObject.AddComponent<SnakeRoomV13Art>(); art.meshes = meshes.Distinct().ToArray(); art.materials = mats.Distinct().ToArray(); EditorUtility.SetDirty(art);
        AssetDatabase.SaveAssets(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(room.gameObject.scene); Debug.Log("[V13] built: " + meshes.Count + " meshes, " + mats.Count + " materials.");
    }
    static void Step(string n, Action a) { try { a(); } catch (Exception e) { Debug.LogError("[V13] step " + n + ": " + e); } }
    static Mesh Keep(Mesh m) { meshes.Add(m); return m; }
    static Texture2D T(string p) { var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p); if (t == null) Debug.LogWarning("[V13] no texture " + p); return t; }

    static void Import()
    {
        foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { D + "Textures", "Assets/SnakeRoom/V14/Textures" }).Select(AssetDatabase.GUIDToAssetPath).Concat(new[] { "Assets/SnakeRoom/Resources/V13_ice.png" }))
        {
            var im = AssetImporter.GetAtPath(g) as TextureImporter; if (im == null) continue; bool srgb = g.EndsWith("V13_banner.png") || g.EndsWith("_page.png") || g.EndsWith("_painting.png") || g.EndsWith("_a.png"); int max = g.Contains("noise") ? 256 : g.Contains("metal.png") || g.Contains("ice") || g.Contains("Models") ? 512 : 1024;
            if (im.sRGBTexture == srgb && im.maxTextureSize == max && im.mipmapEnabled && im.GetPlatformTextureSettings("Android").overridden) continue;
            im.textureType = TextureImporterType.Default; im.sRGBTexture = srgb; im.maxTextureSize = max; im.mipmapEnabled = true; im.anisoLevel = 4; im.npotScale = TextureImporterNPOTScale.None; im.alphaIsTransparency = false; im.wrapMode = g.Contains("banner") || g.Contains("_page") || g.Contains("_painting") || g.Contains("_flake") || g.Contains("shield") || g.Contains("wheel") || g.Contains("book.png") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            im.textureCompression = TextureImporterCompression.CompressedHQ; var a = im.GetPlatformTextureSettings("Android"); a.overridden = true; a.maxTextureSize = max; a.format = TextureImporterFormat.ASTC_5x5; im.SetPlatformTextureSettings(a); im.SaveAndReimport();
        }
        string cp = D + "Textures/V13_env.cubemap"; if (AssetDatabase.LoadAssetAtPath<Cubemap>(cp) != null) return;
        const int S = 64; var cube = new Cubemap(S, TextureFormat.RGBA32, true); var L = new[] { new Vector4(.5f, .75f, .4f, .06f), new Vector4(-.7f, .5f, .3f, .05f), new Vector4(.2f, .35f, -.9f, .05f), new Vector4(-.3f, .9f, -.4f, .10f), new Vector4(.9f, .1f, -.2f, .03f), new Vector4(-.6f, .15f, -.7f, .03f) };
        for (int f = 0; f < 6; f++) { var px = new Color[S * S]; for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) { float u = (x + .5f) / S * 2 - 1, w = 1 - (y + .5f) / S * 2; Vector3 d = f == 0 ? new Vector3(1, w, -u) : f == 1 ? new Vector3(-1, w, u) : f == 2 ? new Vector3(u, 1, -w) : f == 3 ? new Vector3(u, -1, w) : f == 4 ? new Vector3(u, w, 1) : new Vector3(-u, w, -1); d.Normalize(); float b = Mathf.Lerp(.05f, .34f, Mathf.SmoothStep(0, 1, d.y * .5f + .5f)); b *= .75f + .35f * Mathf.Sin(d.x * 7 + 1) * Mathf.Sin(d.z * 6) * (1 - Mathf.Abs(d.y)); float h = 0; foreach (var l in L) h += Mathf.Exp((Vector3.Dot(d, ((Vector3)l).normalized) - 1) / (l.w * l.w * 4)); px[y * S + x] = new Color(b + h, b * .98f + h * .92f, b * .95f + h * .78f, 1); } cube.SetPixels(px, (CubemapFace)f); }
        cube.Apply(true); cube.filterMode = FilterMode.Trilinear; AssetDatabase.CreateAsset(cube, cp);
    }

    static Material New(string n, string sh) { string p = D + "Materials/V13_" + n + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (m == null) { m = new Material(Shader.Find(sh)); AssetDatabase.CreateAsset(m, p); } m.shader = Shader.Find(sh); m.name = "V13_" + n; mats.Add(m); EditorUtility.SetDirty(m); return m; }
    static Cubemap Env { get { return AssetDatabase.LoadAssetAtPath<Cubemap>(D + "Textures/V13_env.cubemap"); } }
    static readonly Dictionary<string, Bounds> Z = new Dictionary<string, Bounds>();

    /// <summary>Copies the light volume of a zone from one of its V12 materials.</summary>
    static void Vol(Material m, string zone)
    {
        var s = AssetDatabase.FindAssets("t:Material", new[] { V12 + "Materials" }).Select(AssetDatabase.GUIDToAssetPath).Where(q => q.EndsWith("_" + zone + ".mat")).Select(AssetDatabase.LoadAssetAtPath<Material>).FirstOrDefault(q => q.HasProperty("_VolCol") && q.GetTexture("_VolCol") != null); if (s == null) { Debug.LogWarning("[V13] no volume " + zone); return; }
        m.SetTexture("_VolCol", s.GetTexture("_VolCol")); m.SetTexture("_VolDir", s.GetTexture("_VolDir")); m.SetVector("_VolMin", s.GetVector("_VolMin")); m.SetVector("_VolInv", s.GetVector("_VolInv")); if (m.HasProperty("_AmbCol")) m.SetColor("_AmbCol", s.GetColor("_AmbCol"));
    }
    static Material Art(string n, string zone, Color c, float metal, float rough, string engrave = null, float eng = 1.4f)
    {
        var m = New(n + "_" + zone, "SnakeRoom/V13Artifact"); m.SetTexture("_BaseMap", null); m.SetTexture("_MaskMap", null); m.SetTexture("_NormalMap", T(D + "Textures/V13_metal.png")); m.SetFloat("_MapMode", 1); m.SetFloat("_Mode", 2); m.SetFloat("_Tile", .5f); m.SetFloat("_Bump", .55f);
        m.SetColor("_BaseColor", c); m.SetFloat("_Metallic", metal); m.SetFloat("_RoughMul", rough); m.SetFloat("_UseVC", 1); m.SetFloat("_Macro", 0); m.SetFloat("_Grime", 0); m.SetFloat("_Pit", 0); m.SetFloat("_FloorY", O.y); m.SetFloat("_Ambient", 2.2f); m.SetFloat("_Diffuse", 1.15f); m.SetFloat("_Cull", 2); m.SetTexture("_EnvCube", Env); m.SetFloat("_Env", 1.5f); m.SetFloat("_GemGlow", 1.2f); m.SetColor("_SelfLight", Color.black); m.SetColor("_Emit", Color.clear);
        m.SetFloat("_Chamber", zone == "Chamber" ? 1 : 0); if (metal > .5f) { m.SetColor("_BaseColor", zone == "Chamber" ? C(.66f, .60f, .52f) : C(.86f, .79f, .70f)); m.SetFloat("_Bump", .32f); m.SetFloat("_RoughMul", rough * .72f); m.SetFloat("_Env", zone == "Chamber" ? 2.2f : 2.4f); m.SetFloat("_Diffuse", zone == "Chamber" ? .95f : .72f); } if (engrave != null) { m.SetTexture("_EngraveMap", T(D + "Textures/" + engrave)); m.SetFloat("_Engrave", eng); m.SetColor("_EnamelColor", C(.006f, .085f, .042f)); } else m.SetFloat("_Engrave", 0);
        Vol(m, zone); return m;
    }
    static void Materials()
    {
        foreach (string z in new[] { "Chamber", "Treasure", "Corridor" }) Art("Metal", z, Color.white, .85f, 1);
        Art("Shield", "Chamber", Color.white, .9f, .9f, "V13_shield.png", 1.7f); Art("Wheel", "Treasure", Color.white, .9f, .95f, "V13_wheel.png", 1.7f);
        foreach (string z in new[] { "Chamber", "Corridor" }) { var b = Art("Leather", z, Color.white, 0, 1, "V13_book.png", 1.5f); b.SetFloat("_Metallic", 0); b.SetFloat("_Env", .8f); }
        foreach (string z in new[] { "Treasure" }) { var w = Art("Wood", z, Color.white, 0, 1.1f); var s = AssetDatabase.LoadAssetAtPath<Material>(V12 + "Materials/V12_Salazar_Wood_" + z + ".mat"); if (s != null) { w.SetTexture("_BaseMap", s.GetTexture("_BaseMap")); w.SetTexture("_NormalMap", s.GetTexture("_NormalMap")); w.SetTexture("_MaskMap", s.GetTexture("_MaskMap")); w.SetFloat("_MapMode", 0); w.SetColor("_BaseColor", s.GetColor("_BaseColor") * 1.2f); w.SetFloat("_Tile", .7f); w.SetFloat("_Bump", 1); w.SetFloat("_UseVC", 0); w.SetFloat("_Env", .5f); } }
        var idle = Art("GemIdle", "Chamber", C(.05f, .55f, .24f), 0, .4f); idle.SetFloat("_GemGlow", .9f); var ch = Art("GemCharged", "Chamber", C(.22f, 1f, .5f), 0, .4f); ch.SetFloat("_GemGlow", 3.2f); ch.SetColor("_SelfLight", C(.5f, 1.4f, .8f)); var lk = Art("GemLock", "Chamber", C(.5f, .08f, .75f), 0, .4f); lk.SetFloat("_GemGlow", 1.6f); foreach (var g in new[] { idle, ch, lk }) g.SetFloat("_Bump", 0);
        var gt = Art("Gem", "Treasure", Color.white, 0, .4f); gt.SetFloat("_GemGlow", .9f);
        var st = New("Stone_Chamber", "SnakeRoom/FireLitPBR"); st.CopyPropertiesFromMaterial(AssetDatabase.LoadAssetAtPath<Material>("Assets/SnakeRoom/Materials/Stage6_Pillar.mat")); st.name = "V13_Stone_Chamber"; if (st.HasProperty("_FadeDuration")) st.SetFloat("_FadeDuration", .01f); EditorUtility.SetDirty(st);
        foreach (var f in new[] { new { n = "FireGreen", c = C(.12f, .95f, .30f), d = C(.15f, .45f, .55f) }, new { n = "FireOrange", c = C(1f, .42f, .09f), d = C(.55f, .22f, .15f) } }) { var m = New(f.n, "SnakeRoom/V13Fire"); m.SetTexture("_BaseMap", T(D + "Textures/V13_noise.png")); m.SetColor("_BaseColor", f.c); m.SetColor("_Deep", f.d); m.SetFloat("_Gain", .95f); }
        var bz = Art("Bronze", "Chamber", Color.white, .85f, .85f); bz.SetColor("_BaseColor", C(1f, .84f, .62f)); bz.SetFloat("_Diffuse", 1.1f); bz.SetFloat("_Env", 3.3f); bz.SetFloat("_Bump", .55f); bz.SetFloat("_Macro", .55f);
        var ml = Art("Malachite", "Chamber", C(.034f, .150f, .088f), 0, .55f); ml.SetFloat("_UseVC", 0); ml.SetFloat("_Bump", .10f); ml.SetFloat("_Env", 1.8f); ml.SetFloat("_Diffuse", 1.3f);
        var gz = New("Gaze", "SnakeRoom/V13Gaze"); gz.SetTexture("_BaseMap", T(D + "Textures/V13_noise.png")); gz.SetFloat("_Gain", 3.2f);
        var ey = New("Eye", "SnakeRoom/V13Eye"); ey.SetTexture("_BaseMap", T(D + "Textures/V13_noise.png")); ey.SetColor("_Color", C(1f, .80f, .09f)); ey.SetFloat("_Slit", .13f);
    }

    // ------------------------------------------------------------------ helpers
    static Transform F(Transform r, string n) { foreach (var t in r.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t; return null; }
    static Transform F(string n) { var t = F(room, n); if (t == null) Debug.LogWarning("[V13] not found: " + n); return t; }
    static Material M(string n) { return mats.First(q => q.name == "V13_" + n); }
    static GameObject Put(Transform parent, string mesh, Mesh m, params Material[] ms)
    {
        var old = parent.Find("V13_" + mesh); if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
        var g = new GameObject("V13_" + mesh); g.layer = parent.gameObject.layer; g.transform.SetParent(parent, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = ms; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off; return g;
    }
    static void Off(Transform t, Func<Renderer, bool> which) { foreach (var r in t.GetComponentsInChildren<Renderer>(true)) if (!r.name.StartsWith("V13_") && which(r)) { r.enabled = false; EditorUtility.SetDirty(r); } }
    static List<Vector3> Path(int k, Func<float, Vector3> f) { var l = new List<Vector3>(); for (int i = 0; i <= k; i++) l.Add(f(i / (float)k)); return l; }
    static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }

    // ------------------------------------------------------------------ shield (x across, y = towards the viewer, z up; drawn for a mirror disc of radius .45)
    static float Rad(Vector2 d)
    {
        // heater outline: wide shoulders, soft top corners, long curved point
        Func<float, float> half = z => z > .62f ? .735f - M13.Pw((z - .62f) / .20f, 3) * .06f : z > .1f ? .735f : .735f * M13.Pw(Mathf.Max(0, 1 - M13.Pw((.1f - z) / 1.36f, 1.75f)), .82f);
        float lo = .1f, hi = 1.6f; for (int i = 0; i < 26; i++) { float r = (lo + hi) * .5f; Vector2 p = d * r; float top = .80f + .035f * Mathf.Cos(p.x * 4.3f); bool ins = p.y < top && p.y > -1.26f && Mathf.Abs(p.x) < half(p.y); if (ins) lo = r; else hi = r; } return lo;
    }
    static void Shield()
    {
        var m = new M13(); const int N = 108; var R = new float[N + 1]; for (int i = 0; i <= N; i++) { float a = i * Mathf.PI * 2 / N; R[i] = Rad(new Vector2(Mathf.Cos(a), Mathf.Sin(a))); }
        foreach (float s in new[] { 1f, -1f })
        {
            Func<int, float, float, Vector3> P = (i, q, h) => { float a = i * Mathf.PI * 2 / N; float r = Mathf.LerpUnclamped(.53f, Mathf.Max(R[i], .58f), q); return V(Mathf.Cos(a) * r, s * h, Mathf.Sin(a) * r); }; Func<int, int, Vector3> up = (i, j) => V(0, s, 0);
            // engraved field, gently domed
            float[] q0 = { .10f, .3f, .55f, .8f, .885f }, h0 = { .050f, .058f, .056f, .048f, .042f }; m.sub = 0; m.col = M13.Silver;
            m.Grid(N, 4, (i, j) => P(i, q0[j], h0[j]), (i, j) => { var p = P(i, q0[j], 0); return new Vector2((p.x + .75f) / 1.5f, (p.z + 1.30f) / 2.2f); }, up);
            m.sub = 1; float[] q1 = { .87f, .885f, .91f, .95f, .985f, 1.0f, 1.0f }, h1 = { .040f, .060f, .072f, .074f, .062f, .036f, 0f }; m.col = M13.Bronze; m.Grid(N, 6, (i, j) => P(i, q1[j], h1[j]), (i, j) => new Vector2(i, j), (i, j) => j > 3 ? P(i, 1, 0) * .7f + up(i, j) : up(i, j));
            // stepped bezel round the mirror
            float[] rb = { .505f, .515f, .528f, .548f, .562f, .574f }, hb = { .044f, .072f, .080f, .078f, .064f, .050f }; m.col = M13.Gold * .9f; m.Grid(72, 5, (i, j) => { float a = i * Mathf.PI * 2 / 72; return V(Mathf.Cos(a) * rb[j], s * hb[j], Mathf.Sin(a) * rb[j]); }, (i, j) => new Vector2(i, j), up);
            m.col = M13.Gold; m.Ring(V(0, s * .079f, 0), Vector3.up, .538f, .0065f, 72, 5); m.col = M13.Silver; for (int i = 0; i < 24; i++) { float a = (i + .5f) * Mathf.PI / 12; m.Ball(V(Mathf.Cos(a) * .563f, s * .066f, Mathf.Sin(a) * .563f), V(.0085f, .006f, .0085f), 6, 4); }
            m.col = M13.Silver * .85f; for (int i = 0; i < 28; i++) { int k = Mathf.RoundToInt((i + .5f) * N / 28f) % N; var p = P(k, .945f, .074f); m.Ball(p, V(.0145f, .010f, .0145f), 8, 4); }
            m.col = M13.Dark; m.Grid(64, 1, (i, j) => { float a = i * Mathf.PI / 32, r = j == 0 ? .44f : .515f; return V(Mathf.Cos(a) * r, s * .002f, Mathf.Sin(a) * r); }, (i, j) => new Vector2(i, j), up);      // closes the gap round the mirror
            // emerald in the point, held by claws
            Vector3 g = V(0, s * .062f, -.80f), nn = V(0, s, 0); m.Gem(g + nn * .004f, nn, .052f, .072f, .036f, 10, M13.Emerald, Vector3.forward); m.col = M13.Gold; m.m = Matrix4x4.TRS(g, Quaternion.identity, V(1, 1, 1.36f)); m.Ring(Vector3.zero, Vector3.up, .056f, .009f, 24, 6); m.m = Matrix4x4.identity; foreach (float a in new[] { 45f, 135f, 225f, 315f }) { float c = Mathf.Cos(a * Mathf.Deg2Rad), z = Mathf.Sin(a * Mathf.Deg2Rad); m.Tube(new[] { g + V(c * .064f, 0, z * .086f), g + V(c * .056f, s * .024f, z * .076f), g + V(c * .040f, s * .034f, z * .056f) }, u => .0065f * (1.1f - u * .6f), 5); }
        }
        Keep(m.Save("ShieldBody"));
    }

    // ------------------------------------------------------------------ stand, aiming grip, brazier (front = -z, the player's side)
    static readonly Color Br = C(.27f, .150f, .062f), Go = C(.72f, .47f, .15f);
    static void Stand()
    {
        // the shield's point stands in a low bronze cup (its rim is 0.50 m high), so nothing of the stand cuts through the shield
        var s = new M13(); float t8 = Mathf.PI / 8; s.Prism(new[] { .84f, 0, .84f, .09f, .80f, .13f, .66f, .13f, .66f, .22f, .62f, .26f, .46f, .26f, .44f, .30f, .36f, .33f, .36f, .38f, 0, .38f }, 8, t8); Keep(s.Save("StandStone"));
        var m = new M13(); m.col = Br; m.Prism(new[] { .815f, .118f, .822f, .135f, .80f, .142f, .78f, .134f }, 8, t8); m.Prism(new[] { .635f, .248f, .642f, .265f, .62f, .272f, .60f, .262f }, 8, t8);
        m.Lathe(new[] { .345f, .345f, .37f, .355f, .375f, .375f, .345f, .39f, .335f, .41f, .36f, .435f, .40f, .455f, .408f, .475f, .39f, .495f, .365f, .505f, .345f, .50f }, 44); m.col = M13.Dark; m.Lathe(new[] { .345f, .50f, .31f, .43f, .27f, .395f, .0f, .385f }, 36); m.col = Go; m.Ring(V(0, .465f, 0), Vector3.up, .406f, .009f, 48, 6); for (int i = 0; i < 20; i++) { float a = i * Mathf.PI / 10; m.Ball(V(Mathf.Cos(a) * .378f, .502f, Mathf.Sin(a) * .378f), V(.012f, .008f, .012f), 7, 4); }
        // two serpents lie round the cup and raise their heads towards the player
        m.col = Br * 1.15f; for (int k = 0; k < 2; k++) { float sg = k == 0 ? 1 : -1; m.Snake(Path(70, u => { float w = Mathf.Min(u / .82f, 1); float a = (-90 + sg * (24 + 205 * (1 - w))) * Mathf.Deg2Rad; float rr = Mathf.Lerp(.55f, .47f, w) + .022f * Mathf.Sin(w * 17) + (u > .82f ? (u - .82f) * .7f : 0); return V(Mathf.Cos(a) * rr, .285f + .012f * Mathf.Sin(w * 9) + (u > .82f ? Mathf.Sin((u - .82f) / .18f * 2.1f) * .13f : 0), Mathf.Sin(a) * rr); }), .032f, 9, Vector3.up, M13.Emerald); }
        for (int k = 0; k < 4; k++) { var q = Quaternion.Euler(0, k * 90, 0); m.m = Matrix4x4.Rotate(q); m.col = Go; float zf = -.66f * Mathf.Cos(t8); m.Gem(V(0, .178f, zf), Vector3.back, .034f, .024f, .018f, 8, M13.Emerald); m.m = m.m * Matrix4x4.TRS(V(0, .178f, zf), Quaternion.identity, V(1.35f, 1, 1)); m.Ring(Vector3.zero, Vector3.back, .029f, .006f, 20, 5); m.m = Matrix4x4.Rotate(q); foreach (float g in new[] { -1f, 1f }) m.Tube(Path(16, u => V(g * (.055f + .13f * u), .178f + .018f * Mathf.Sin(u * 7), zf - .003f)), u => .007f * (1.1f - u), 5); }
        m.m = Matrix4x4.identity; m.col = Go; for (int k = 0; k < 8; k++) { var q = Quaternion.Euler(0, k * 45, 0); m.m = Matrix4x4.Rotate(q); float zf2 = -.84f * Mathf.Cos(t8); for (int i = 0; i < 3; i++) { m.col = i == 1 ? Go : Br; m.Ball(V((i - 1) * .20f, .050f, zf2), V(.026f, .020f, .010f), 8, 4); } } m.m = Matrix4x4.identity; Keep(m.Save("StandMetal"));
        var gl = new M13(); gl.Ring(V(0, .505f, 0), Vector3.up, .352f, .007f, 44, 5); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4 + Mathf.PI / 8; Vector3 d = V(Mathf.Cos(a), 0, Mathf.Sin(a)); gl.Gem(d * .352f + Vector3.up * .412f, d, .020f, .014f, .012f, 6, Color.white); } for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; Vector3 d = V(Mathf.Cos(a), 0, Mathf.Sin(a)); gl.Gem(d * .84f * .924f + Vector3.up * .055f, d, .040f, .012f, .008f, 6, Color.white); } Keep(gl.Save("StandGlow"));
        var fl = new M13(); fl.Ring(V(0, .010f, 0), Vector3.up, .99f, .010f, 56, 4); for (int i = 0; i < 24; i++) { float a = i * Mathf.PI / 12; Vector3 d = V(Mathf.Cos(a), 0, Mathf.Sin(a)); fl.Gem(d * 1.05f + Vector3.up * .004f, Vector3.up, i % 3 == 0 ? .012f : .007f, i % 3 == 0 ? .04f : .02f, .005f, 4, Color.white, d); } Keep(fl.Save("StandFloorGlow"));
        // the cradle that holds the shield: a slim ring with two rearing serpents (axis = the shield's face direction, y)
        var cr = new M13(); cr.col = Br; cr.Ring(Vector3.zero, Vector3.up, .86f, .020f, 64, 7); cr.col = Go; for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; Vector3 d = V(Mathf.Cos(a), 0, Mathf.Sin(a)); cr.Ring(d * .86f, Vector3.Cross(d, Vector3.up), .022f, .006f, 14, 4); } cr.col = Br * 1.2f; foreach (float sg in new[] { -1f, 1f }) cr.Snake(Path(48, u => { float a = u * 5.4f; float th = (-60 + 150 * u) * Mathf.Deg2Rad; float r = .86f + .036f * Mathf.Cos(a * 3); return V(sg * Mathf.Cos(th) * r, .036f * Mathf.Sin(a * 3), Mathf.Sin(th) * r); }), .021f, 7, Vector3.up, M13.Emerald); cr.col = Br; foreach (float sg in new[] { -1f, 1f }) cr.Tube(Path(16, u => V(sg * Mathf.Lerp(.30f, .20f, u), .14f * u * .6f, -.81f - .24f * u)), u => .020f, 8); Keep(cr.Save("StandCradle"));

        // the grip: x = across, z = towards the player. 3.6 cm thick, 24 cm of free grip, 7 cm of room behind it for the knuckles
        var g0 = new M13(); g0.col = C(.16f, .055f, .030f); g0.Tube(Path(24, u => V(Mathf.Lerp(-.125f, .125f, u), 0, 0)), u => .0165f + .0022f * Mathf.Sin(u * Mathf.PI) + .0011f * Mathf.Sin(u * 24 * Mathf.PI), 12); foreach (float sg in new[] { -1f, 1f })
        {
            var q = Quaternion.Euler(0, 0, -90 * sg); g0.col = Go; g0.m = Matrix4x4.TRS(V(sg * .125f, 0, 0), q, Vector3.one); g0.Lathe(new[] { .017f, 0, .025f, .003f, .027f, .010f, .022f, .015f, .024f, .021f, .019f, .028f }, 18); g0.m = Matrix4x4.identity;
            g0.col = Br * 1.2f; g0.Snake(Path(40, u => u < .55f ? V(sg * (.262f + .018f * Mathf.Sin(u * 8)), -.012f, -.16f + .20f * u / .55f * .8f) : V(sg * Mathf.Lerp(.265f, .145f, Mathf.SmoothStep(0, 1, (u - .55f) / .45f)), -.012f + .012f * (u - .55f) / .45f, .0f + .034f * Mathf.Sin((u - .55f) / .45f * Mathf.PI))), .017f, 9, Vector3.up, M13.Emerald);
        }
        Keep(g0.Save("Grip"));
        // the arms: x real, y 0..-1 (stretched to the drop), z 0..-1 (stretched to the distance)
        var ar = new M13(); ar.col = Br; foreach (float sg in new[] { -1f, 1f }) { ar.Tube(Path(20, u => V(sg * Mathf.Lerp(.262f, .20f, u), -Mathf.SmoothStep(0, 1, u), -.12f - u * .92f)), u => .015f + .004f * u, 9); } Keep(ar.Save("GripArms"));

        // brazier: wide bronze basin on three serpents
        var b = new M13(); b.col = Br; b.Lathe(new[] { 0f, .80f, .10f, .80f, .13f, .83f, .11f, .87f, .20f, .92f, .40f, .99f, .57f, 1.09f, .67f, 1.20f, .71f, 1.29f, .76f, 1.32f, .79f, 1.345f, .785f, 1.375f, .74f, 1.385f, .70f, 1.36f }, 44); b.col = M13.Dark; b.Lathe(new[] { .70f, 1.36f, .64f, 1.25f, .50f, 1.12f, .30f, 1.05f, 0, 1.03f }, 32); b.col = Go; b.Ring(V(0, 1.305f, 0), Vector3.up, .735f, .013f, 56, 6); b.Ring(V(0, 1.18f, 0), Vector3.up, .663f, .010f, 56, 6);
        for (int i = 0; i < 20; i++) { float a = i * Mathf.PI / 10; Vector3 d = V(Mathf.Cos(a), 0, Mathf.Sin(a)); b.col = Go * .8f; b.Gem(d * .695f + Vector3.up * 1.243f, (d - Vector3.up * .55f).normalized, .030f, .034f, .012f, 6, i % 2 == 0 ? Go * .75f : Br); }
        for (int k = 0; k < 3; k++) { b.m = Matrix4x4.Rotate(Quaternion.Euler(0, k * 120 + 25, 0)); b.col = Br * 1.1f; b.Snake(Path(46, u => { float y = Mathf.Lerp(.035f, 1.30f, M13.Pw(u, 1.05f)); float r = .56f - .34f * Mathf.Sin(Mathf.Clamp01(u * 1.12f) * Mathf.PI) * (u < .5f ? 1 : .92f) + (u > .6f ? (u - .6f) * .82f : 0); return V(r, y, .05f * Mathf.Sin(u * 9)); }), .046f, 9, Vector3.right, M13.Emerald); b.col = Br; b.Lathe(new[] { 0f, 0f }, 3); b.Ball(V(.57f, .03f, 0), V(.075f, .035f, .055f), 10, 6); }
        b.m = Matrix4x4.identity; b.col = Br; b.Lathe(new[] { .24f, .40f, .27f, .415f, .24f, .43f, .21f, .415f, .24f, .40f }, 28); Keep(b.Save("Brazier"));
    }

    static void Layout()
    {
        Action<string, Vector3> mv = (n, to) => { var p = F("Pillar_" + n); var d = F("PillarDecor_" + n); if (p == null) return; Vector3 dl = O + to - p.position; dl.y = 0; p.position += dl; if (d != null) d.position += dl; EditorUtility.SetDirty(p); };
        mv("1", V(-4f, 0, -.8f)); mv("2", V(6.9f, 0, -6.7f));
        foreach (var s in room.GetComponentsInChildren<SnakeRoomStage8>(true)) { s.bowlSpot = new Vector2(-3f, .9f); EditorUtility.SetDirty(s); }
    }

    // ------------------------------------------------------------------ the Basilisk's head (same places for hinge, eyes and neck as before; +z = snout)
    static float Cv(float z, params float[] k) { for (int i = 0; i + 3 < k.Length; i += 2) if (z <= k[i + 2]) { float u = Mathf.Clamp01((z - k[i]) / (k[i + 2] - k[i])); float p0 = k[Mathf.Max(i - 1, 1)], p1 = k[i + 1], p2 = k[i + 3], p3 = k[Mathf.Min(i + 5, k.Length - 1)]; return .5f * (2 * p1 + (p2 - p0) * u + (2 * p0 - 5 * p1 + 4 * p2 - p3) * u * u + (3 * p1 - p0 - 3 * p2 + p3) * u * u * u); } return k[k.Length - 1]; }
    static float HW(float z) { return Cv(z, -1.28f, .57f, -.95f, .60f, -.6f, .71f, -.25f, .80f, .05f, .79f, .35f, .69f, .65f, .575f, .95f, .47f, 1.2f, .365f, 1.36f, .25f, 1.44f, .12f, 1.47f, .02f); }
    static float HT(float z) { return Cv(z, -1.28f, .57f, -.95f, .60f, -.6f, .64f, -.25f, .67f, .1f, .66f, .4f, .60f, .7f, .50f, .95f, .37f, 1.2f, .26f, 1.36f, .15f, 1.44f, .03f, 1.47f, -.08f); }
    static float HL(float z) { return Cv(z, -1.28f, 0f, -.95f, -.02f, -.6f, -.06f, -.25f, -.12f, .1f, -.17f, .4f, -.17f, .7f, -.14f, .95f, -.14f, 1.2f, -.17f, 1.36f, -.19f, 1.47f, -.17f); }
    static void Snake()
    {
        var bas = UnityEngine.Object.FindFirstObjectByType<Basilisk>(FindObjectsInactive.Include); var head = F(bas.transform, "Head"); const float Len = 3.6f;
        const int NU = 54, NV = 60; var pr = new System.Random(77); var pc = new List<Vector3>(); for (int k = 0; k < 150; k++) pc.Add(V(Mathf.Lerp(-86, 86, (float)pr.NextDouble()), Mathf.Lerp(-1.2f, 1.40f, (float)pr.NextDouble()), .7f + .6f * (float)pr.NextDouble())); Func<int, float> zz = j => { float q = j / (float)NV; return Mathf.Lerp(-1.30f, 1.47f, 1 - M13.Pw(1 - q, 1.25f)); }; var m = new M13();
        Func<float, float, Vector3> skull = (a, z) =>
        {
            // a: -90 (left lip) .. 0 (top) .. +90 (right lip)
            float r = a * Mathf.Deg2Rad, w = HW(z), t = HT(z), l = HL(z), cs = Mathf.Cos(r), sn = Mathf.Sin(r); float bx = z > -.7f ? Mathf.SmoothStep(0, 1, (z + .7f) / .7f) : 0; float ex = Mathf.Lerp(1, .74f, bx); float x = Mathf.Sign(sn) * M13.Pw(Mathf.Abs(sn), ex) * w, y = l + M13.Pw(cs, Mathf.Lerp(1, .86f, bx)) * (t - l);
            float A = Mathf.Abs(a); Func<float, float, float, float, float> G = (za, aa, sz, sa) => Mathf.Exp(-M13.Pw((z - za) / sz, 2) - M13.Pw((A - aa) / sa, 2)); Vector3 o = V(sn, cs, 0);
            float d = .105f * Mathf.Exp(-M13.Pw((A - (44 - (z - .75f) * 10)) / 9f, 2)) * Mathf.SmoothStep(0, 1, (z - .05f) / .45f) * Mathf.SmoothStep(0, 1, (1.22f - z) / .35f);   // heavy brow
            d -= .115f * G(.83f, 65, .17f, 13); d += .055f * G(.70f, 88, .42f, 9);      // eye socket, upper lip
            d -= .060f * G(1.02f, 0, .30f, 20) * 1f; d += .055f * G(1.28f, 0, .13f, 32); d -= .13f * G(1.330f, 45, .042f, 9); d += .03f * G(1.27f, 47, .05f, 14);   // bridge, nose, nostrils
            d -= .05f * G(.35f, 22, .30f, 9) - .035f * G(.1f, 0, .5f, 8); d += .07f * G(-.28f, 74, .28f, 20); d -= .045f * G(.28f, 72, .15f, 16);   // furrows of the skull, jaw muscle, pit behind the eye
            // V14: heavy bony plates: every plate a low dome with a groove round it, no two alike; big on the crown, small on the snout and cheeks
            float d1 = 9, d2 = 9; foreach (var pp in pc) { float dx = (a - pp.x) / 13f, dz = (z - pp.y) / .165f; float q = Mathf.Sqrt(dx * dx + dz * dz) * pp.z; if (q < d1) { d2 = d1; d1 = q; } else if (q < d2) d2 = q; }
            float plate = Mathf.SmoothStep(0, 1, Mathf.Clamp01((d2 - d1) * 2.2f)); d += (.040f * plate - .024f) * Mathf.Clamp01((1.40f - z) * 5) * Mathf.Clamp01((90 - A) / 9f) * Mathf.Clamp01((z + 1.25f) * 4);
            d += .020f * Mathf.Exp(-M13.Pw((A - 82) / 6f, 2)) * (Mathf.Abs(Mathf.Sin(z * 13f)) - .4f) * Mathf.Clamp01(z + .4f);      // lip scales
            return V(x, y, z) + o * d;
        };
        Vector3 tip = V(0, HL(1.47f) + .035f, 1.50f);
        m.kind = 0; m.Grid(NU, NV, (i, j) => j == NV ? tip : skull(Mathf.Lerp(-90, 90, i / (float)NU), zz(j)), (i, j) => new Vector2(Mathf.Lerp(-.36f, .36f, i / (float)NU) * Mathf.Clamp(HW(zz(j)) / HW(.55f), .10f, 1), -zz(j) / Len), (i, j) => { float a = Mathf.Lerp(-90, 90, i / (float)NU) * Mathf.Deg2Rad; return V(Mathf.Sin(a), Mathf.Cos(a) + .01f, zz(j) > 1.3f ? .8f : 0); });
        // underside: throat behind the hinge, roof of the mouth in front of it
        Func<int, int, Vector3> und = (i, j) => { if (j == NV) return tip; float z = zz(j), u = i / 14f * 2 - 1; var e = skull(u < 0 ? -90 : 90, z); float w = Mathf.Abs(e.x), dp = Cv(z, -1.3f, .57f, -.95f, .55f, -.6f, .46f, -.4f, .20f, -.2f, -.03f, .1f, -.10f, .9f, -.09f, 1.35f, -.05f, 1.47f, 0f); return V(Mathf.Sin(u * Mathf.PI * .5f) * w, e.y - Mathf.Cos(u * Mathf.PI * .5f) * dp, z); };
        for (int part = 0; part < 2; part++) { int j0 = part == 0 ? 0 : 15, jn = part == 0 ? 15 : NV - 15; m.kind = part; m.Grid(14, jn, (i, j) => und(i, j + j0), (i, j) => new Vector2(Mathf.Lerp(.64f, .36f, i / 14f), -zz(j + j0) / Len), (i, j) => V((i / 14f * 2 - 1) * .5f, -1, 0)); }
        // crown of horned scales along the brows and the back of the skull
        m.kind = 0; Action<float, float, float, float> horn = (a, z, len, r) => { var p = skull(a, z); float q = a * Mathf.Deg2Rad; var o = V(Mathf.Sin(q), Mathf.Cos(q), 0); m.Cone(p - o * r * .6f, (o * .55f + V(0, .1f, -1f)).normalized, len, r, 8, o * .30f + Vector3.up * .12f, 5); };
        foreach (float s in new[] { -1f, 1f }) { for (int i = 0; i < 7; i++) { float q = i / 6f; horn(s * Mathf.Lerp(43, 62, q), Mathf.Lerp(.72f, -.72f, q), Mathf.Lerp(.15f, .40f, Mathf.Sin(q * 2.2f)), Mathf.Lerp(.042f, .072f, Mathf.Sin(q * 2.4f))); } for (int i = 0; i < 4; i++) horn(s * 20, -.10f - i * .24f, .15f + i * .035f, .045f); for (int i = 0; i < 3; i++) horn(s * 84, -.22f - i * .20f, .20f + i * .05f, .046f); } for (int i = 0; i < 5; i++) horn(.01f, .18f - i * .28f, .10f + i * .035f, .040f);
        // teeth: two long folding fangs, two rows of needles
        m.kind = 2; foreach (float s in new[] { -1f, 1f })
        {
            var f0 = skull(s * 90, 1.04f); m.Cone(f0 + V(-s * .055f, .05f, 0), V(s * .03f, -1, .16f).normalized, .50f, .046f, 9, V(0, 0, -.42f), 7); var f1 = skull(s * 90, .84f); m.Cone(f1 + V(-s * .06f, .04f, 0), V(0, -1, .10f).normalized, .27f, .030f, 7, V(0, 0, -.3f), 5);
            for (int i = 0; i < 11; i++) { float z = Mathf.Lerp(-.02f, 1.36f, i / 10f); if (Mathf.Abs(z - 1.04f) < .07f || Mathf.Abs(z - .84f) < .05f) continue; var p = skull(s * 90, z); m.Cone(p + V(-s * .05f, .03f, 0), V(0, -1, .05f), .10f + .05f * Mathf.Sin(i * 2.1f + 1), .018f, 6, V(0, 0, -.3f), 3); }
            m.kind = 1; var g0 = skull(s * 90, 1.04f); m.Ball(g0 + V(-s * .055f, .0f, 0), V(.062f, .055f, .085f), 9, 6); m.kind = 2;
        }
        var sk = m.Save("BasiliskSkull", true, false);

        // lower jaw: space of the hinge (0,-.14,-.5): z runs from -.25 to 1.90
        var w0 = new M13(); Func<float, float> JW = z => { float zw = z - .5f; return HW(Mathf.Max(zw, -.62f)) * Mathf.Lerp(.99f, .93f, Mathf.Clamp01(z)) ; }; Func<int, float> zj = j => Mathf.Lerp(-.30f, 1.93f, 1 - M13.Pw(1 - j / 36f, 1.2f)); Func<float, float> JD = z => Cv(z, -.30f, .43f, 0f, .42f, .3f, .36f, .7f, .27f, 1.2f, .18f, 1.6f, .125f, 1.85f, .07f, 1.93f, .01f), JY = z => Cv(z, -.30f, .06f, 0f, .02f, .4f, -.03f, .8f, -.02f, 1.3f, -.005f, 1.6f, .01f, 1.93f, .02f);
        w0.kind = 0; w0.Grid(28, 36, (i, j) => { float z = zj(j), a = Mathf.Lerp(-90, 90, i / 28f) * Mathf.Deg2Rad; float x = Mathf.Sign(Mathf.Sin(a)) * M13.Pw(Mathf.Abs(Mathf.Sin(a)), .72f) * JW(z), y = JY(z) - M13.Pw(Mathf.Cos(a), .85f) * JD(z); y += .03f * Mathf.Exp(-M13.Pw(a * Mathf.Rad2Deg / 9, 2)) * Mathf.Clamp01(z); return V(x, y, z); }, (i, j) => new Vector2(Mathf.Lerp(.72f, .28f, i / 28f), -zj(j) / Len), (i, j) => { float a = Mathf.Lerp(-90, 90, i / 28f) * Mathf.Deg2Rad; return V(Mathf.Sin(a), -Mathf.Cos(a) - .01f, zj(j) > 1.8f ? .8f : 0); });
        w0.kind = 1; w0.Grid(16, 36, (i, j) => { float z = zj(j), u = i / 16f * 2 - 1; float x = u * JW(z); float rim = M13.Pw(Mathf.Abs(u), 6); return V(x, JY(z) - (1 - rim) * JD(z) * .42f + .018f * rim, z); }, (i, j) => new Vector2(i / 16f * .3f, zj(j) / Len), (i, j) => Vector3.up);
        w0.kind = 2; foreach (float s in new[] { -1f, 1f }) for (int i = 0; i < 12; i++) { float z = Mathf.Lerp(.42f, 1.84f, i / 11f); bool big = i == 9; w0.Cone(V(s * JW(z) * .93f, JY(z) - .02f, z), V(-s * .06f, 1, .05f), big ? .24f : .095f + .045f * Mathf.Sin(i * 1.9f), big ? .030f : .017f, big ? 8 : 6, V(0, 0, -.28f), big ? 5 : 3); }
        var jw = w0.Save("BasiliskJaw", true, false);

        var mat = New("Basilisk", "SnakeRoom/V13Basilisk"); var os = AssetDatabase.LoadAssetAtPath<Material>("Assets/SnakeRoom/Materials/SnakeScales.mat"); mat.CopyPropertiesFromMaterial(os); mat.name = "V13_Basilisk"; mat.SetTexture("_BumpMap", T("Assets/SnakeRoom/V14/Textures/V14_scales.png")); mat.SetTexture("_NoiseMap", T(D + "Textures/V13_noise.png")); mat.SetTexture("_EnvCube", Env); mat.SetFloat("_BumpScale", 1.45f); mat.SetColor("_BackColor", C(.016f, .021f, .014f)); mat.SetColor("_SideColor", C(.070f, .076f, .036f)); mat.SetColor("_BellyColor", C(.215f, .180f, .105f)); mat.SetFloat("_Rep", 2); foreach (var k in os.shaderKeywords) mat.EnableKeyword(k); mat.EnableKeyword("_SRVOL"); mat.SetTextureScale("_BaseMap", Vector2.one);
        mat.SetColor("_BaseColor", Color.white); if (mat.HasProperty("_Tint")) mat.SetColor("_Tint", Color.white); mat.SetColor("_SelfLight", C(.012f, .015f, .010f)); mat.SetColor("_FleshColor", C(.16f, .035f, .040f)); mat.SetColor("_BoneColor", C(.62f, .55f, .40f)); mat.SetFloat("_Gloss", .42f); mat.SetFloat("_GlossPower", 38);
        F(head, "Skull").GetComponent<MeshFilter>().sharedMesh = sk; F(head, "Jaw").GetComponent<MeshFilter>().sharedMesh = jw;
        int n = 0; foreach (var r in room.GetComponentsInChildren<Renderer>(true)) { var ms = r.sharedMaterials; bool c = false; for (int i = 0; i < ms.Length; i++) if (ms[i] == os) { ms[i] = mat; c = true; n++; } if (c) { r.sharedMaterials = ms; EditorUtility.SetDirty(r); } }
        foreach (var mb in room.GetComponentsInChildren<MonoBehaviour>(true)) { if (mb == null) continue; var so = new SerializedObject(mb); var it = so.GetIterator(); bool c = false; while (it.NextVisible(true)) if (it.propertyType == SerializedPropertyType.ObjectReference && it.objectReferenceValue == os) { it.objectReferenceValue = mat; c = true; n++; } if (c) so.ApplyModifiedPropertiesWithoutUndo(); }
        Debug.Log("[V13] basilisk skin on " + n + " places; skull " + sk.triangles.Length / 3 + " tris, jaw " + jw.triangles.Length / 3);
        foreach (var e in new[] { bas.eyeLeft, bas.eyeRight }) { float s = e == bas.eyeLeft ? -1 : 1; e.localPosition = V(s * .425f, .185f, .83f); e.localScale = Vector3.one * .235f; e.localRotation = Quaternion.Euler(-4, s * 52, 0); e.GetComponent<Renderer>().sharedMaterial = M("Eye"); Off(e, r => r.name == "Pupil"); EditorUtility.SetDirty(e); }
        bas.beamMaterial = M("Gaze"); EditorUtility.SetDirty(bas);
    }

    static Mesh FlameQuad() { var m = new M13(); m.Quad(V(-.5f, 0, 0), V(.5f, 0, 0), V(.5f, 1, 0), V(-.5f, 1, 0), Vector3.forward); var a = m.Save("FlameQuad"); a.bounds = new Bounds(V(0, .5f, 0), V(1.2f, 1.1f, 1.2f)); return a; }
    static void Fire()
    {
        var q = FlameQuad(); foreach (var fx in room.GetComponentsInChildren<SnakeRoomFlameFx>(true))
        {
            bool green = fx.name.StartsWith("Stage6b_GreenFlame"), bowl = fx.name == "Stage6b_Flame"; if (!green && !bowl) continue; int i = 0;
            foreach (var t in fx.tongues) { if (t == null) continue; var r = t.GetComponent<Renderer>(); if (i < (bowl ? 4 : 2)) { t.GetComponent<MeshFilter>().sharedMesh = q; r.sharedMaterial = M(green ? "FireGreen" : "FireOrange"); r.enabled = true; float k = green ? 1.35f : 1.0f; if (!t.name.EndsWith("_13")) { t.localScale = V(t.localScale.x * 1.55f * k, t.localScale.y * 1.12f, t.localScale.z * 1.55f * k); t.name += "_13"; } } else r.enabled = false; i++; EditorUtility.SetDirty(t); EditorUtility.SetDirty(r); }
        }
    }
}
