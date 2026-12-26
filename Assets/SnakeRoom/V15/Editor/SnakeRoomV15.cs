using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>V15: dark Gothic lobby with the stone gate of the introduction, near-black chamber, scanned masonry, colourful library, chest table, the partner room's hands, wand and fire sound. Last step of the V13 builder.</summary>
public static partial class SnakeRoomV13
{
    const string D15 = "Assets/SnakeRoom/V15/";
    static int spine;
    /// <summary>Library spines: emerald, royal blue, burgundy, crimson, purple, turquoise, ochre, brown, forest, navy, plum (linear colours).</summary>
    static readonly Color[] Spines = { C(.020f, .230f, .095f), C(.030f, .085f, .420f), C(.250f, .018f, .055f), C(.470f, .030f, .025f), C(.190f, .040f, .330f), C(.015f, .260f, .270f), C(.520f, .270f, .040f), C(.170f, .080f, .035f), C(.045f, .140f, .040f), C(.018f, .040f, .170f), C(.300f, .040f, .190f) };

    static T L<T>(string p) where T : UnityEngine.Object { var a = AssetDatabase.LoadAssetAtPath<T>(p); if (a == null) Debug.LogWarning("[V15] missing " + p); return a; }
    static void Tex15(string f, bool srgb, int max, bool clamp = false)
    {
        var im = AssetImporter.GetAtPath(D15 + "Textures/" + f) as TextureImporter; if (im == null) { Debug.LogWarning("[V15] no " + f); return; } var a = im.GetPlatformTextureSettings("Android"); if (a.overridden && im.maxTextureSize == max && im.sRGBTexture == srgb) return;
        im.sRGBTexture = srgb; im.maxTextureSize = max; im.mipmapEnabled = true; im.anisoLevel = 4; im.wrapMode = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; im.textureCompression = TextureImporterCompression.CompressedHQ; a.overridden = true; a.maxTextureSize = max; a.format = TextureImporterFormat.ASTC_6x6; im.SetPlatformTextureSettings(a); im.SaveAndReimport();
    }
    static Mesh Store(Mesh m, string n) { string p = D15 + "Meshes/" + n + ".asset"; m.name = n; var ex = AssetDatabase.LoadAssetAtPath<Mesh>(p); if (ex != null) { EditorUtility.CopySerialized(m, ex); EditorUtility.SetDirty(ex); return Keep(ex); } AssetDatabase.CreateAsset(m, p); return Keep(m); }
    static void Kill(Transform t) { if (t != null) UnityEngine.Object.DestroyImmediate(t.gameObject); }
    static Material Copy(string n, string from) { var src = L<Material>(from); var m = New(n, src.shader.name); m.CopyPropertiesFromMaterial(src); m.shader = src.shader; m.name = "V13_" + n; EditorUtility.SetDirty(m); return m; }

    static void V15()
    {
        Tex15("medieval_blocks_03_diff_2k.jpg", true, 2048); Tex15("medieval_blocks_03_nor_gl_2k.jpg", false, 2048); Tex15("medieval_blocks_03_arm_2k.jpg", false, 1024); Tex15("V15_writing.png", false, 2048, true); Tex15("V15_skin_a.png", true, 1024); Tex15("V15_skin_n.png", false, 1024); Tex15("V15_skin_m.png", false, 512);
        Step("v15 stone", Stone15); Step("v15 fire", Fire15); Step("v15 lobby", Lobby15); Step("v15 chest", Chest15); Step("v15 book", Book15); Step("v15 hands", Hands15); Step("v15 volumes", Volumes15); Step("v15 sound", Sound15); Step("v15 library", Library15);
    }

    // ------------------------------------------------------------------ chamber
    static void Stone15()
    {
        var w = L<Material>("Assets/SnakeRoom/Materials/Stage6_Wall.mat"); w.SetTexture("_BaseMap", T(D15 + "Textures/medieval_blocks_03_diff_2k.jpg")); w.SetTexture("_DetailNormal", T(D15 + "Textures/medieval_blocks_03_nor_gl_2k.jpg")); w.SetTexture("_MaskMap", T(D15 + "Textures/medieval_blocks_03_arm_2k.jpg")); w.SetFloat("_DetailTiling", 4.4f); w.SetFloat("_DetailStrength", 1.55f); w.SetFloat("_Cavity", 1); w.SetFloat("_Smoothness", .62f); w.SetColor("_BaseColor", C(1.14f, 1.24f, 1.40f)); EditorUtility.SetDirty(w);
        var p = L<Material>("Assets/SnakeRoom/Materials/Stage6_Pillar.mat"); p.SetColor("_BaseColor", C(1.05f, 1.05f, 1.02f)); EditorUtility.SetDirty(p);
        var c = L<Material>("Assets/SnakeRoom/Materials/Stage6_Ceiling.mat"); c.SetColor("_BaseColor", C(.46f, .49f, .52f)); EditorUtility.SetDirty(c);
        var f = L<Material>("Assets/SnakeRoom/Materials/Floor.mat"); f.SetColor("_BaseColor", C(1.05f, 1.12f, 1.22f)); EditorUtility.SetDirty(f);
        foreach (var g in AssetDatabase.FindAssets("t:Material", new[] { "Assets/SnakeRoom" })) { var b = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g)); if (b != null && b.shader.name == "SnakeRoom/V13Basilisk") { b.shader = Shader.Find("Universal Render Pipeline/Unlit"); b.shader = Shader.Find("SnakeRoom/V13Basilisk"); b.EnableKeyword("_SRVOL"); b.SetTexture("_NoiseMap", T(D + "Textures/V13_noise.png")); b.SetTexture("_EnvCube", Env);      // the copied property list knew no noise and no reflection map: the skin and the stone were one flat colour
                b.SetTexture("_StoneMap", T(D15 + "Textures/medieval_blocks_03_diff_2k.jpg")); EditorUtility.SetDirty(b); } }
        // leftovers of the first version: two heaps of low-poly bones, plain blocks. Decoration only (no collider, no script)
        foreach (var n in new[] { "Bones_1", "Bones_2", "Bones_3", "Rubble_1", "Rubble_2" }) { var t = F(room, n); if (t == null) continue; if (t.GetComponentsInChildren<Collider>(true).Length + t.GetComponentsInChildren<MonoBehaviour>(true).Length > 0) { Debug.LogWarning("[V15] " + n + " is not only decoration, kept"); continue; } Kill(t); }
        // Salazar's mouth. The "teeth": stones of the ring round the hidden hole in the wall behind him hung into the open mouth. The flicker: the black box that filled the mouth lay exactly on the floor and cut through the lips and the snake
        Kill(F("V14_Ring_Back")); var ml = F("MouthLiner"); var k = new M13(); k.col = Color.black; const float X = 1.02f, Y0 = -.955f, Y1 = 1.05f, Z0 = -.46f, Z1 = .545f; k.Quad(V(-X, Y0, Z1), V(-X, Y1, Z1), V(X, Y1, Z1), V(X, Y0, Z1), Vector3.back); k.Quad(V(-X, Y0, Z0), V(-X, Y1, Z0), V(-X, Y1, Z1), V(-X, Y0, Z1), Vector3.right); k.Quad(V(X, Y0, Z1), V(X, Y1, Z1), V(X, Y1, Z0), V(X, Y0, Z0), Vector3.left); k.Quad(V(-X, Y1, Z0), V(X, Y1, Z0), V(X, Y1, Z1), V(-X, Y1, Z1), Vector3.down); { var off = ml.InverseTransformPoint(room.TransformPoint(V(0, .96f, 7.44f))); for (int i = 0; i < k.v.Count; i++) k.v[i] += off; } ml.GetComponent<MeshFilter>().sharedMesh = Keep(k.Save("MouthTunnel")); EditorUtility.SetDirty(ml.gameObject);
        var bl = New("Blood", "SnakeRoom/V15Blood"); bl.SetTexture("_BaseMap", T(D15 + "Textures/V15_writing.png")); bl.SetTexture("_NoiseMap", T(D + "Textures/V13_noise.png")); bl.SetColor("_Tint", C(.52f, .030f, .024f));
    }

    static Material Flame15(string n, Color c, Color deep, Color tip, float gain, float hide) { var m = New(n, "SnakeRoom/V13Fire"); m.SetTexture("_BaseMap", T(D + "Textures/V13_noise.png")); m.SetColor("_BaseColor", c); m.SetColor("_Deep", deep); m.SetColor("_Tip", tip); m.SetFloat("_Gain", gain); m.SetFloat("_Core", .8f); m.SetFloat("_Speed", .85f); m.SetFloat("_Ragged", .62f); m.SetFloat("_Cover", .5f); m.SetFloat("_Hide", hide); m.SetFloat("_Billboard", 1); return m; }
    static Mesh fq; static Mesh FlameCard() { if (fq != null) return fq; var m = new Mesh { vertices = new[] { V(-.5f, 0, 0), V(.5f, 0, 0), V(.5f, 1, 0), V(-.5f, 1, 0) }, uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) }, triangles = new[] { 0, 2, 1, 0, 3, 2 }, normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back } }; m.bounds = new Bounds(V(0, .5f, 0), V(1.2f, 1.1f, 1.2f)); return fq = Store(m, "V15_FlameCard"); }
    static Transform Lick(Transform parent, string n, Vector3 lp, float w, float h, Material m) { Kill(parent.Find(n)); var g = new GameObject(n); g.layer = parent.gameObject.layer; g.transform.SetParent(parent, false); g.transform.localPosition = lp; var s = parent.lossyScale; g.transform.localScale = V(w / s.x, h / s.y, w / s.z); g.AddComponent<MeshFilter>().sharedMesh = FlameCard(); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return g.transform; }
    static void Fire15()
    {
        Flame15("FireGreen", C(.010f, .29f, .075f), C(.30f, .34f, .65f), C(.26f, .78f, .10f), .85f, 1); M("FireGreen").SetFloat("_Core", .40f); Flame15("FireOrange", C(1f, .30f, .035f), C(.55f, .16f, .10f), C(1f, .72f, .20f), 1.15f, 1);
        var pu = Flame15("FirePurple", C(.42f, .085f, .95f), C(.45f, .35f, .55f), C(.95f, .48f, 1f), 1.05f, 1); Flame15("FireTorch", C(1f, .30f, .035f), C(.55f, .16f, .10f), C(1f, .72f, .20f), 1.15f, 0);
        var tor = room.GetComponentInChildren<SnakeRoomTorches>(true); if (tor == null) return; foreach (var fx in tor.torches)
        {
            if (fx == null) continue; foreach (var ps in fx.GetComponentsInChildren<ParticleSystem>(true)) { ps.gameObject.SetActive(false); EditorUtility.SetDirty(ps.gameObject); } if (fx.systems != null) fx.systems = new ParticleSystem[0];
            foreach (var r in fx.GetComponentsInChildren<MeshRenderer>(true)) if (!r.name.StartsWith("V15_")) { r.enabled = false; EditorUtility.SetDirty(r); }
            var t = fx.transform; fx.tongues = new[] { Lick(t, "V15_Lick0", V(0, -.03f, 0), .46f, .78f, pu), Lick(t, "V15_Lick1", V(.05f, -.02f, .04f), .36f, .54f, pu) }; fx.swayDegrees = 5; foreach (var fs in room.GetComponentsInChildren<SnakeRoomFireSource>(true)) if (fs.follow == fx) { fs.color = new Color(.60f, .42f, 1f); fs.intensity = 4.2f; EditorUtility.SetDirty(fs); } EditorUtility.SetDirty(fx);
        }
    }

    // ------------------------------------------------------------------ lobby
    public static void GateMesh(out Mesh gate, out Mesh frame, out Mesh wall)
    {
        const float W = 1.02f, H = 2.62f; var m = new M13(); m.sub = 0; m.col = Color.white; System.Random R = new System.Random(6); Func<float> r = () => (float)R.NextDouble();
        // the slab: great dressed blocks in an iron cage, a carved serpent in a ring in the middle (z- = back, z+ = the lobby)
        m.Box(V(0, H / 2, 0), V(W * 2, H, .20f), .010f); float y = 0; int row = 0; while (y < H - .05f) { float h = row % 2 == 0 ? .46f : .40f; if (y + h > H - .15f) h = H - y; float x = -W; int k = 0; while (x < W - .02f) { float w = (row % 2 == 0 ? .68f : (k == 0 ? .34f : .68f)); if (x + w > W - .12f) w = W - x; m.Box(V(x + w / 2, y + h / 2, .108f + r() * .012f), V(w - .022f, h - .022f, .05f), .016f); x += w; k++; } y += h; row++; }
        m.col = C(.82f, .82f, .80f); var ctr = V(0, 1.42f, .150f); m.Ring(ctr, Vector3.forward, .47f, .045f, 56, 9); m.Ring(ctr, Vector3.forward, .385f, .016f, 48, 6); m.Grid(48, 1, (i, j) => ctr + V(Mathf.Cos(i * Mathf.PI / 24) * .46f * j, Mathf.Sin(i * Mathf.PI / 24) * .46f * j, -.012f), (i, j) => new Vector2(i, j), (i, j) => Vector3.forward);
        m.col = C(.95f, .95f, .92f); m.Snake(Path(80, u => ctr + V(.235f * Mathf.Sin(u * 12.0f) * (1 - u * .45f), -.34f + .64f * u, .030f + .012f * Mathf.Sin(u * 24))), .050f, 9, Vector3.forward, C(.80f, .80f, .78f));
        m.sub = 1; foreach (float by in new[] { .34f, 2.30f }) { m.col = M13.Iron * 1.5f; m.Box(V(0, by, .152f), V(W * 2 - .02f, .115f, .026f), .006f); for (int i = 0; i < 11; i++) { m.col = M13.Iron * 2.2f; m.Ball(V(Mathf.Lerp(-W + .08f, W - .08f, i / 10f), by, .168f), V(.020f, .020f, .016f), 8, 5); } }
        foreach (float s in new[] { -1f, 1f }) { m.col = M13.Iron * 1.5f; m.Box(V(s * (W - .075f), H / 2, .148f), V(.095f, H - .06f, .024f), .006f); for (int i = 0; i < 9; i++) if (i != 1 && i != 7) { m.col = M13.Iron * 2.2f; m.Ball(V(s * (W - .075f), .16f + i * .29f, .163f), V(.018f, .018f, .014f), 8, 5); } m.col = M13.Iron * 1.8f; m.Ring(V(s * .60f, 2.10f - .10f, .175f), V(0, .35f, 1), .070f, .011f, 22, 7); }
        m.col = M13.Iron * 1.8f; for (int i = 0; i < 9; i++) m.Cone(V(Mathf.Lerp(-W + .12f, W - .12f, i / 8f), .02f, .05f), Vector3.down, .07f, .028f, 6, Vector3.zero, 2);      // teeth under the edge, sunk in the floor when it is shut
        gate = Keep(m.Save("GateSlab"));
        var f = new M13(); f.col = Color.white; foreach (float s in new[] { -1f, 1f }) { for (int i = 0; i < 6; i++) { float h = H / 6; f.Box(V(s * (W + .115f + (i % 2) * .012f), h * (i + .5f), .10f), V(.25f + (i % 2) * .024f, h - .010f, .24f), .016f); } f.Box(V(s * (W + .12f), .07f, .12f), V(.32f, .14f, .30f), .02f); f.Box(V(s * (W + .10f), H + .02f, .13f), V(.34f, .10f, .30f), .02f); }
        for (int i = 0; i < 7; i++) { float x = (i - 3) * .365f; bool key = i == 3; f.Box(V(x, H + .20f + (key ? .03f : 0), key ? .14f : .10f), V(.355f, key ? .36f : .28f, key ? .30f : .24f), .018f, Quaternion.Euler(0, 0, -(i - 3) * 1.2f)); } f.Box(V(0, H + .375f, .11f), V(2.66f, .07f, .28f), .014f);
        frame = Keep(f.Save("GateFrame"));
        var b = new M13(); b.col = Color.white; foreach (float s in new[] { -1f, 1f }) b.Box(V(s * 1.45f, 1.55f, -.15f), V(.84f, 3.1f, .30f)); b.Box(V(0, 2.89f, -.15f), V(2.2f, .56f, .30f)); b.Box(V(0, -.04f, -.16f), V(2.2f, .09f, .34f)); wall = Keep(b.Save("GateWall"));
    }
    static void Lobby15()
    {
        var lob = room.Find("EntranceLobby"); var g = lob.Find("V12_Visuals"); Mesh gm, fm, wm; GateMesh(out gm, out fm, out wm);
        foreach (var n in new[] { "V12_large_castle_door_frame", "V12_large_castle_door_left", "V12_large_castle_door_right", "V15_BackGate", "V15_Tympanum" }) Kill(g.Find(n));
        var stoneA = L<Material>(V12 + "Materials/V12_LobbyStoneA_Lobby.mat"); var stone = Copy("GateStone", V12 + "Materials/V12_LobbyStoneC_Lobby.mat"); stone.SetFloat("_Mode", 2); stone.SetFloat("_Tile", 1.3f); stone.SetFloat("_UseVC", 1); stone.SetColor("_BaseColor", C(.50f, .52f, .54f)); stone.SetFloat("_Bump", 1.5f); stone.SetFloat("_Grime", .8f);
        var trim = Copy("GateTrim", V12 + "Materials/V12_LobbyStoneC_Lobby.mat"); trim.SetColor("_BaseColor", C(.62f, .63f, .63f)); trim.SetFloat("_Tile", 1.7f); trim.SetFloat("_Bump", 1.35f); trim.SetFloat("_Grime", .5f);
        var iron = New("GateIron", "SnakeRoom/V13Artifact"); iron.CopyPropertiesFromMaterial(LobbyMetal()); iron.name = "V13_GateIron"; iron.SetColor("_BaseColor", C(.17f, .175f, .19f)); iron.SetFloat("_RoughMul", 1.25f); EditorUtility.SetDirty(iron);
        var bg = new GameObject("V15_BackGate").transform; bg.SetParent(g, false); bg.position = room.TransformPoint(V(0, 0, -13.60f)); bg.rotation = room.rotation; Put(bg, "GateWall", wm, stoneA); Put(bg, "GateFrame", fm, trim); var s = Put(bg, "GateSlab", gm, stone, iron); s.transform.localPosition = V(0, 0, -.25f); var wb = lob.Find("WallBack"); if (wb != null) { wb.GetComponent<Renderer>().enabled = false; EditorUtility.SetDirty(wb.gameObject); }
        // the hole above the doorway to the chamber: a stone tympanum with the founder's serpent
        var ty = new M13(); ty.col = Color.white; ty.Box(V(0, .85f, 0), V(3.3f, 1.75f, .10f)); var tym = Keep(ty.Save("Tympanum")); var tr = new M13(); tr.col = Color.white; var c = V(0, .55f, -.07f); tr.Ring(c, Vector3.back, .30f, .035f, 44, 8); tr.Ring(c, Vector3.back, .24f, .012f, 40, 5); tr.Snake(Path(64, u => c + V(.140f * Mathf.Sin(u * 12f) * (1 - u * .45f), -.21f + .40f * u, -.016f)), .031f, 8, Vector3.back, C(.8f, .8f, .78f)); var trm = Keep(tr.Save("TympanumSerpent"));
        var tg = new GameObject("V15_Tympanum").transform; tg.SetParent(g, false); tg.position = room.TransformPoint(V(0, 3.02f, -8.40f)); tg.rotation = room.rotation; Put(tg, "Tympanum", tym, stoneA); Put(tg, "TympanumSerpent", trm, trim);
        // darker, colder stone; the torches burn with the new fire and light small pools
        stoneA.SetColor("_BaseColor", C(.42f, .49f, .60f)); stoneA.SetFloat("_Bump", 1.6f); foreach (var n in new[] { "V12_LobbyStoneC_Lobby", "V12_Trim_Lobby" }) { var m = L<Material>(V12 + "Materials/" + n + ".mat"); m.SetColor("_BaseColor", C(.46f, .51f, .58f)); EditorUtility.SetDirty(m); }
        foreach (var n in new[] { "V12_Vault_Lobby", "V12_LobbyBoard_Lobby", "V12_LobbyBoard_Chamber" }) { var m = L<Material>(V12 + "Materials/" + n + ".mat"); m.SetColor("_BaseColor", n.Contains("Vault") ? C(.36f, .43f, .54f) : C(.34f, .38f, .44f)); EditorUtility.SetDirty(m); } EditorUtility.SetDirty(stoneA);
        var fl = M("FireTorch"); foreach (var n in new[] { -1.25f, 1.25f }) { float z = n < 0 ? -12.4f : -10.2f; string id = "V15_Torch" + (n < 0 ? "L" : "R"); Kill(lob.Find(id)); var h = new GameObject(id).transform; h.SetParent(lob, false); h.position = room.TransformPoint(V(n, 1.93f, z)); Lick(h, "V15_Lick0", Vector3.zero, .42f, .66f, fl); Lick(h, "V15_Lick1", V(.03f, .01f, .05f), .32f, .46f, fl); }
        foreach (Transform t in lob) if (t.name == "Flame" || t.name.StartsWith("Fog")) { var r = t.GetComponent<Renderer>(); if (r != null) { r.enabled = false; EditorUtility.SetDirty(r); } }
    }

    // ------------------------------------------------------------------ chest and its table
    static void Chest15()
    {
        var p = F("ChamberPedestal"); var tr = F("ChamberPedestalTrim"); const float TX = 46.20f, TZ = 6.72f, TOP = .67f; Vector3 b = V(TX, 0, TZ);
        p.position = room.TransformPoint(V(TX, TOP / 2, TZ)); p.localScale = V(1.02f, TOP, .64f); p.GetComponent<Renderer>().enabled = false; tr.GetComponent<Renderer>().enabled = false; EditorUtility.SetDirty(p.gameObject); EditorUtility.SetDirty(tr.gameObject);
        F("SalazarChamber").position = room.TransformPoint(V(TX, TOP, 6.625f)); F("SalazarKey").position = room.TransformPoint(V(TX, TOP + .11f, 6.625f)); F("SalazarIce").position = room.TransformPoint(V(TX, TOP + .14f, 6.625f)); foreach (var n in new[] { "SalazarChamber", "SalazarKey", "SalazarIce" }) EditorUtility.SetDirty(F(n).gameObject);
        var m = new M13(); m.sub = 0; m.col = Color.white; m.Box(V(0, .045f, 0), V(1.06f, .09f, .68f), .016f); m.Box(V(0, .115f, 0), V(.98f, .06f, .60f), .014f); m.Box(V(0, .36f, 0), V(.84f, .46f, .46f), .008f); m.Box(V(0, .600f, 0), V(.96f, .040f, .58f), .012f); m.Box(V(0, .645f, 0), V(1.04f, .050f, .66f), .014f);
        foreach (float x in new[] { -.43f, .43f }) foreach (float z in new[] { -.24f, .24f }) { m.m = Matrix4x4.Translate(V(x, .145f, z)); m.Lathe(new[] { .052f, 0, .052f, .022f, .036f, .034f, .031f, .10f, .034f, .22f, .031f, .34f, .036f, .390f, .050f, .405f, .050f, .435f, 0, .435f }, 14); m.m = Matrix4x4.identity; }
        foreach (float s in new[] { -1f, 1f }) { m.col = C(.62f, .62f, .60f); m.Box(V(0, .36f, s * .232f), V(.62f, .34f, .012f), .004f); m.Box(V(s * .422f, .36f, 0), V(.012f, .34f, .30f), .004f); m.col = Color.white; foreach (float yy in new[] { .205f, .515f }) m.Box(V(0, yy, s * .238f), V(.66f, .026f, .020f), .005f); foreach (float xx in new[] { -.32f, .32f }) m.Box(V(xx, .36f, s * .238f), V(.026f, .33f, .020f), .005f); }
        m.sub = 1; m.col = M13.Bronze; m.Box(V(0, .622f, 0), V(1.00f, .010f, .62f), .002f); foreach (float s in new[] { -1f, 1f }) { m.col = M13.Gold * .9f; m.Snake(Path(70, u => V(-.25f + .50f * u, .36f + .085f * Mathf.Sin(u * 15f), s * .248f)), .015f, 8, V(0, 0, s), M13.Emerald); m.col = M13.Bronze; for (int i = 0; i < 9; i++) m.Ball(V(Mathf.Lerp(-.46f, .46f, i / 8f), .645f, s * .331f), V(.010f, .010f, .006f), 7, 4); m.Gem(V(0, .36f, s * .243f), V(0, 0, s), .030f, .040f, .016f, 10, M13.Emerald); }
        var st = Copy("ChestTable", V12 + "Materials/V12_Salazar_DarkStone_Treasure.mat"); st.SetFloat("_Mode", 0); if (st.HasProperty("_UseVC")) st.SetFloat("_UseVC", 1); st.SetColor("_BaseColor", st.GetColor("_BaseColor") * 1.5f); var par = p.parent; Kill(par.Find("V13_ChestTable")); var g = Put(par, "ChestTable", Keep(m.Save("ChestTable")), st, M("Metal_Treasure")); g.transform.position = room.TransformPoint(b); g.transform.rotation = room.rotation;
    }

    static void Book15()
    {
        var lm = New("PageLeaf", "SnakeRoom/V14Page"); lm.SetTexture("_BaseMap", T(D14 + "Textures/V14_page.png")); lm.SetFloat("_Leaf", 1); lm.SetFloat("_Mirror", 0); var sb = F("GlaciusBook").GetComponentInChildren<SpellBook>(true); var so = new SerializedObject(sb); var mf = so.FindProperty("leaves").objectReferenceValue as MeshFilter; var r = mf.GetComponent<Renderer>(); Debug.Log("[V15] turning pages had " + r.sharedMaterial.name); r.sharedMaterial = lm; EditorUtility.SetDirty(r);
    }

    // ------------------------------------------------------------------ the partner room's hands and wand (read from her project once, then kept here as assets)
    static void Hands15()
    {
        const string Src = "C:/Users/doarm/PartnerRoom_Reference/Assets/_Project/Art/Cinema/Geo/hands.geo"; var rm = AssetDatabase.LoadAssetAtPath<Mesh>(D15 + "Meshes/V15_RightHand.asset"); var lh = AssetDatabase.LoadAssetAtPath<Mesh>(D15 + "Meshes/V15_LeftHand.asset");
        if ((rm == null || lh == null) && File.Exists(Src))
        {
            var P = new Dictionary<string, Vector3[]>(); var N = new Dictionary<string, Vector3[]>(); var U = new Dictionary<string, Vector2[]>(); var I = new Dictionary<string, int[]>();
            using (var b = new BinaryReader(File.OpenRead(Src))) { int n = b.ReadInt32(); for (int k = 0; k < n; k++) { string nm = System.Text.Encoding.UTF8.GetString(b.ReadBytes(b.ReadInt32())); int nv = b.ReadInt32(), ni = b.ReadInt32(); var p = new Vector3[nv]; for (int i = 0; i < nv; i++) p[i] = V(b.ReadSingle(), b.ReadSingle(), b.ReadSingle()); var q = new Vector3[nv]; for (int i = 0; i < nv; i++) q[i] = V(b.ReadSingle(), b.ReadSingle(), b.ReadSingle()); var u = new Vector2[nv]; for (int i = 0; i < nv; i++) { u[i] = new Vector2(b.ReadSingle(), b.ReadSingle()); b.ReadSingle(); b.ReadSingle(); } b.ReadBytes(nv * 20); var t = new int[ni]; for (int i = 0; i < ni; i++) t[i] = b.ReadInt32(); P[nm] = p; N[nm] = q; U[nm] = u; I[nm] = t; } }
            foreach (var nm in P.Keys.ToArray()) { bool rt = nm.StartsWith("Right"); if (!rt && !nm.StartsWith("LeftHand")) continue; float wx = rt ? -.024f : .001f, wy = rt ? .036f : .015f; var p = P[nm]; for (int i = 0; i < p.Length; i++) { float k = Mathf.Clamp01((-.088f - p[i].z) / .030f); if (k > 0) { k = Mathf.Lerp(1, .45f, k); p[i].x = wx + (p[i].x - wx) * k; p[i].y = wy + (p[i].y - wy) * k; } } }      // the stump narrows inside the cuff, so its cut edge never shows
            Func<string, Mesh> mk = nm => { var m = new Mesh { name = nm, vertices = P[nm], normals = N[nm], uv = U[nm], triangles = I[nm] }; return m; }; Action<string> cut = nm => { var p = P[nm]; var t = I[nm]; var o2 = new List<int>(); for (int i = 0; i < t.Length; i += 3) if (p[t[i]].z > -.116f || p[t[i + 1]].z > -.116f || p[t[i + 2]].z > -.116f) { o2.Add(t[i]); o2.Add(t[i + 1]); o2.Add(t[i + 2]); } I[nm] = o2.ToArray(); }; cut("RightHandWand"); cut("LeftHandOpen"); var a = mk("RightHandWand"); a.RecalculateBounds(); rm = Store(SnakeRoomTools.MeshDiet.Slim(a, 6500), "V15_RightHand");
            var o = mk("LeftHandOpen"); foreach (var pose in new[] { "Point", "Fist" }) { var p = P["LeftHand" + pose]; var q = N["LeftHand" + pose]; var dp = new Vector3[p.Length]; var dn = new Vector3[p.Length]; for (int i = 0; i < p.Length; i++) { dp[i] = p[i] - o.vertices[0]; } var ov = P["LeftHandOpen"]; var on = N["LeftHandOpen"]; for (int i = 0; i < p.Length; i++) { dp[i] = p[i] - ov[i]; dn[i] = q[i] - on[i]; } o.AddBlendShapeFrame(pose, 100, dp, dn, null); } o.RecalculateBounds(); lh = Store(SnakeRoomTools.MeshDiet.Slim(o, 6500), "V15_LeftHand");
        }
        string wp = D15 + "Meshes/V15_Wand.asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(wp) == null) { string s = "C:/Users/doarm/PartnerRoom_Reference/Assets/_Project/Art/Meshes/WandMesh.asset"; if (File.Exists(s)) { var full = D15 + "Meshes/tmp_wand.asset"; File.Copy(s, full, true); AssetDatabase.ImportAsset(full); var src = AssetDatabase.LoadAssetAtPath<Mesh>(full); var sl = SnakeRoomTools.MeshDiet.Slim(src, 4500); if (sl == src) sl = UnityEngine.Object.Instantiate(src); Store(sl, "V15_Wand"); AssetDatabase.DeleteAsset(full); } }
        var sk = New("Skin", "SnakeRoom/V13Artifact"); sk.SetTexture("_BaseMap", T(D15 + "Textures/V15_skin_a.png")); sk.SetTexture("_NormalMap", T(D15 + "Textures/V15_skin_n.png")); sk.SetTexture("_MaskMap", T(D15 + "Textures/V15_skin_m.png")); sk.SetFloat("_MapMode", 0); sk.SetFloat("_Mode", 1); sk.SetFloat("_Bump", .8f); sk.SetColor("_BaseColor", C(1.15f, .80f, .64f)); sk.SetFloat("_Metallic", 0); sk.SetFloat("_Macro", 0); sk.SetFloat("_RoughMul", 1.1f); sk.SetFloat("_UseVC", 0); sk.SetFloat("_Diffuse", .20f); sk.SetFloat("_Ambient", 1); sk.SetColor("_AmbCol", C(.50f, .44f, .39f)); sk.SetTexture("_EnvCube", Env); sk.SetFloat("_Env", .15f); sk.SetFloat("_Chamber", 0);
        var wd = New("WandWood", "SnakeRoom/V13Artifact"); wd.CopyPropertiesFromMaterial(sk); wd.name = "V13_WandWood"; wd.SetTexture("_BaseMap", null); wd.SetTexture("_MaskMap", null); wd.SetTexture("_NormalMap", T(D + "Textures/V13_metal.png")); wd.SetFloat("_MapMode", 1); wd.SetFloat("_Mode", 2); wd.SetFloat("_Tile", .22f); wd.SetFloat("_UseVC", 1); wd.SetColor("_BaseColor", C(.62f, .55f, .48f)); wd.SetFloat("_Env", .30f); wd.SetFloat("_Diffuse", .14f); wd.SetFloat("_RoughMul", 1.25f);
        var h = room.GetComponent<SnakeRoomHands>(); if (h == null) { h = room.gameObject.AddComponent<SnakeRoomHands>(); } h.rightHand = rm; h.leftHand = lh; h.wand = AssetDatabase.LoadAssetAtPath<Mesh>(wp); h.skin = sk; h.wandMaterial = wd; h.rightPosition = V(0, 0, .04f); h.rightEuler = Vector3.zero; h.leftPosition = V(0, 0, .02f); h.leftEuler = V(0, 0, 72f); h.rightWrist = V(-.024f, .036f, -.090f); h.leftWrist = V(.001f, .015f, -.090f);
        var ro = New("Robe", "SnakeRoom/V13Artifact"); ro.CopyPropertiesFromMaterial(sk); ro.name = "V13_Robe"; ro.SetTexture("_BaseMap", null); ro.SetTexture("_MaskMap", null); ro.SetTexture("_NormalMap", null); ro.SetColor("_BaseColor", C(.060f, .056f, .085f)); ro.SetFloat("_Env", .05f); ro.SetFloat("_RoughMul", 1.4f); h.robe = ro; EditorUtility.SetDirty(h);
    }

    // ------------------------------------------------------------------ light volumes: graded copies of the baked ones (cooler shadow, no green haze, more contrast)
    static void Volumes15()
    {
        var rep = new Dictionary<Texture, Texture>(); foreach (var z in new[] { "Lobby", "Chamber" })
        {
            var src = AssetDatabase.LoadAllAssetsAtPath(V12 + "Volumes/Vol_" + z + "_col.asset").OfType<Texture3D>().First(); var px = src.GetPixels(); int nx = src.width, ny = src.height, nz = src.depth; bool lob = z == "Lobby";
            for (int i = 0; i < px.Length; i++)
            {
                var c = px[i]; Vector3 l = V(c.r * c.r, c.g * c.g, c.b * c.b) * 4; float lum = l.x * .3f + l.y * .59f + l.z * .11f; float green = Mathf.Clamp01((l.y - Mathf.Max(l.x, l.z * .9f)) / (lum + 1e-4f)); int k = i / (nx * ny);
                if (lob) { float door = Mathf.Clamp01((k / (nz - 1f) - .62f) / .30f); Vector3 cold = V(.55f, .80f, 1.35f) * lum; l = Vector3.Lerp(l, cold, Mathf.Clamp01(green * 2.2f)); l *= Mathf.Lerp(.80f, .22f, door); float near = Mathf.SmoothStep(0, 1, (lum - .38f) / 1.25f); float sc = l.magnitude / (V(lum, lum, lum).magnitude + 1e-5f) * lum; l = Vector3.Lerp(V(.46f, .80f, 1.55f) * sc * .27f, V(1.32f, .86f, .52f) * sc * .95f, near); }
                else { float nr = Mathf.SmoothStep(0, 1, (lum - .30f) / 1.5f); l = Vector3.Lerp(V(.62f, .95f, 1.25f) * lum * .80f, V(1.22f, .92f, .66f) * lum * 1.15f, nr); l /= 1 + Mathf.Max(0, lum - .9f) * .55f; }
                px[i] = new Color(Mathf.Sqrt(Mathf.Clamp01(l.x / 4)), Mathf.Sqrt(Mathf.Clamp01(l.y / 4)), Mathf.Sqrt(Mathf.Clamp01(l.z / 4)), c.a);
            }
            string p = D15 + "Textures/V15_Vol_" + z + ".asset"; var t = AssetDatabase.LoadAssetAtPath<Texture3D>(p); if (t == null || t.width != nx || t.depth != nz) { t = new Texture3D(nx, ny, nz, TextureFormat.RGBA32, false) { wrapMode = src.wrapMode, filterMode = src.filterMode }; AssetDatabase.CreateAsset(t, p); } t.SetPixels(px); t.Apply(false, false); EditorUtility.SetDirty(t); rep[src] = t; rep[t] = t;
        }
        int n = 0; foreach (var g in AssetDatabase.FindAssets("t:Material", new[] { "Assets/SnakeRoom" })) { var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g)); if (m == null || !m.HasProperty("_VolCol")) continue; Texture t; var o = m.GetTexture("_VolCol"); if (o != null && rep.TryGetValue(o, out t)) { m.SetTexture("_VolCol", t); if (t.name.Contains("Lobby") && m.HasProperty("_AmbCol")) m.SetColor("_AmbCol", C(.018f, .025f, .042f)); EditorUtility.SetDirty(m); n++; } } Debug.Log("[V15] graded light on " + n + " materials");
    }

    static void Sound15()
    {
        string p = D15 + "Audio/V15_FireLoop.wav"; var im = (AudioImporter)AssetImporter.GetAtPath(p); if (!im.forceToMono) { im.forceToMono = true; var s = im.defaultSampleSettings; s.loadType = AudioClipLoadType.CompressedInMemory; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = .55f; im.defaultSampleSettings = s; im.SaveAndReimport(); }
        var c = L<AudioClip>(p); Kill(room.Find("V15_FireSounds")); var fs = new GameObject("V15_FireSounds").transform; fs.SetParent(room, false); int k = 0, green = 0;
        foreach (var fx in room.GetComponentsInChildren<SnakeRoomFlameFx>(true)) { bool gr = fx.GetComponentInParent<GreenFlames>(true) != null; if (gr && green++ % 3 != 0) continue; var o = new GameObject("Fire" + k++ + (gr ? "_green" : "")); o.transform.SetParent(fs, false); o.transform.position = fx.transform.position; var q = o.AddComponent<SnakeRoomHearth>(); q.clip = c; q.fx = fx; q.volume = gr ? .16f : .24f; q.near = .8f; q.far = gr ? 6f : 7f; }
        Debug.Log("[V15] fire sounds: " + k); foreach (var n in new[] { "V15_TorchL", "V15_TorchR" }) { var t = F(room, n); if (t == null) continue; var h = t.gameObject.AddComponent<SnakeRoomHearth>(); h.clip = c; h.volume = .20f; h.near = .7f; h.far = 6f; }
    }

    // ------------------------------------------------------------------ library: everything that never moves is drawn in a few big meshes (the old objects stay for their colliders)
    static void Library15()
    {
        var cor = F("MagicCorridor"); Kill(cor.Find("V15_Static")); foreach (var r in cor.GetComponentsInChildren<MeshRenderer>(true)) if (GameObjectUtility.GetStaticEditorFlags(r.gameObject) == StaticEditorFlags.ReflectionProbeStatic) { r.enabled = true; GameObjectUtility.SetStaticEditorFlags(r.gameObject, 0); }
        var by = new Dictionary<Material, List<CombineInstance>>(); var used = new List<MeshRenderer>(); var inv = cor.worldToLocalMatrix;
        foreach (var r in cor.GetComponentsInChildren<MeshRenderer>(false))
        {
            if (!r.enabled || r.GetComponentsInParent<MonoBehaviour>(true).Any(q => q.transform != room && q.transform.IsChildOf(cor) && q.transform != cor && !(q is SalazarPuzzle) && !(q is SalazarAmbience) && !(q is SalazarAbyss)) || r.GetComponentInParent<Animator>() != null || r.name.StartsWith("FloatingBook") || r.name.Contains("Candle") || r.name.Contains("Wax")) continue;
            var f = r.GetComponent<MeshFilter>(); if (f == null || f.sharedMesh == null || r.sharedMaterials.Any(q => q == null || q.renderQueue >= 2450 || (q.HasProperty("_Mode") && q.GetFloat("_Mode") > 1.5f))) continue; if (r.transform.lossyScale.x * r.transform.lossyScale.y * r.transform.lossyScale.z < 0) continue;
            for (int s = 0; s < Mathf.Min(f.sharedMesh.subMeshCount, r.sharedMaterials.Length); s++) { List<CombineInstance> l; var m = r.sharedMaterials[s]; if (!by.TryGetValue(m, out l)) by[m] = l = new List<CombineInstance>(); l.Add(new CombineInstance { mesh = f.sharedMesh, subMeshIndex = s, transform = inv * r.transform.localToWorldMatrix }); } used.Add(r);
        }
        // floating candles: a cluster moves as one, so its wax is one mesh; the two crossed cards of a flame are one mesh too (the flicker works on the flame's own transform)
        int wax = 0; foreach (var cl in cor.GetComponentsInChildren<Transform>(true).Where(q => q.name.StartsWith("CandleCluster")).ToArray())
        {
            Kill(cl.Find("V15_Wax")); var ws = cl.GetComponentsInChildren<MeshRenderer>(true).Where(q => q.name == "Wax").ToArray(); if (ws.Length < 2) continue; var wm = new Mesh(); wm.CombineMeshes(ws.Select(q => new CombineInstance { mesh = q.GetComponent<MeshFilter>().sharedMesh, transform = cl.worldToLocalMatrix * q.transform.localToWorldMatrix }).ToArray(), true, true); var wc = new Mesh { vertices = wm.vertices, normals = wm.normals, tangents = wm.tangents, uv = wm.uv, colors = wm.colors }; wc.triangles = wm.triangles; wc.RecalculateBounds();
            string wp = D15 + "Meshes/V15_Wax" + wax++ + ".asset"; AssetDatabase.DeleteAsset(wp); AssetDatabase.CreateAsset(wc, wp); var wo = new GameObject("V15_Wax"); wo.transform.SetParent(cl, false); wo.AddComponent<MeshFilter>().sharedMesh = wc; var wr = wo.AddComponent<MeshRenderer>(); wr.sharedMaterial = ws[0].sharedMaterial; wr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; wr.receiveShadows = false; foreach (var q in ws) { q.enabled = false; GameObjectUtility.SetStaticEditorFlags(q.gameObject, StaticEditorFlags.ReflectionProbeStatic); EditorUtility.SetDirty(q); }
        }
        Mesh cross = AssetDatabase.LoadAssetAtPath<Mesh>(D15 + "Meshes/V15_CandleCross.asset"); int pairs = 0; foreach (var par in cor.GetComponentsInChildren<Transform>(true).Where(q => q.name.StartsWith("Candle") && q.childCount >= 3).ToArray())
        {
            var fs = par.Cast<Transform>().Where(q => q.name == "Flame" && q.GetComponent<MeshRenderer>() != null).ToArray(); if (fs.Length != 2 || !fs[0].GetComponent<MeshRenderer>().enabled || !fs[1].GetComponent<MeshRenderer>().enabled) continue; var qm = fs[0].GetComponent<MeshFilter>().sharedMesh;
            if (cross == null) { var t = new Mesh(); t.CombineMeshes(fs.Select(q => new CombineInstance { mesh = qm, transform = fs[0].worldToLocalMatrix * q.localToWorldMatrix }).ToArray(), true, true); cross = new Mesh { vertices = t.vertices, normals = t.normals, uv = t.uv, colors = t.colors }; cross.triangles = t.triangles; cross.RecalculateBounds(); AssetDatabase.CreateAsset(cross, D15 + "Meshes/V15_CandleCross.asset"); }
            fs[0].GetComponent<MeshFilter>().sharedMesh = cross; fs[1].GetComponent<MeshRenderer>().enabled = false; EditorUtility.SetDirty(fs[0]); EditorUtility.SetDirty(fs[1].gameObject); pairs++;
        }
        Debug.Log("[V15] candles: " + wax + " wax groups, " + pairs + " flames joined");
        var g = new GameObject("V15_Static").transform; g.SetParent(cor, false); int k = 0, before = used.Sum(q => q.sharedMaterials.Length), after = 0;
        foreach (var kv in by) { foreach (var part in kv.Value.GroupBy(q => Mathf.FloorToInt(cor.TransformPoint(q.transform.MultiplyPoint3x4(q.mesh.bounds.center)).x / 10.5f))) { var m = new Mesh { indexFormat = part.Sum(q => q.mesh.vertexCount) < 65000 ? UnityEngine.Rendering.IndexFormat.UInt16 : UnityEngine.Rendering.IndexFormat.UInt32 }; m.CombineMeshes(part.ToArray(), true, true); if (m.GetIndexCount(0) == 0) { Debug.LogError("[V15] empty merge " + kv.Key.name); return; } var c = new Mesh { indexFormat = m.indexFormat, vertices = m.vertices, normals = m.normals, tangents = m.tangents, uv = m.uv, uv2 = m.uv2, colors = m.colors }; c.triangles = m.triangles; c.RecalculateBounds(); UnityEngine.Object.DestroyImmediate(m); string mp = D15 + "Meshes/V15_Library" + k++ + ".asset"; AssetDatabase.DeleteAsset(mp); AssetDatabase.CreateAsset(c, mp); var sm = c;      // a new asset every time: copying into the old one left its empty copy on the graphics card
            var o = new GameObject(kv.Key.name + "_" + part.Key); o.transform.SetParent(g, false); o.AddComponent<MeshFilter>().sharedMesh = sm; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = kv.Key; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; after++; } }
        foreach (var r in used) { r.enabled = false; GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.ReflectionProbeStatic); EditorUtility.SetDirty(r); } Debug.Log("[V15] library: " + before + " draws became " + after);
    }
}
