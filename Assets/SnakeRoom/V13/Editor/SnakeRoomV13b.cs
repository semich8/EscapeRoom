using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static partial class SnakeRoomV13
{
    static readonly Matrix4x4 YtoZ = Matrix4x4.Rotate(Quaternion.Euler(90, 0, 0));

    // ------------------------------------------------------------------ treasure room: wheel, mount, gears, receptacle
    static void Wheel()
    {
        var metal = M("Metal_Treasure"); var face = M("Wheel_Treasure"); var W = F("SalazarWheel"); var MT = F("WheelMount");
        Off(MT, r => !r.name.Contains("Glow") && r.name != "WheelDarkBacking");
        var w = new M13(); const float R = .55f;
        // engraved, domed face
        w.sub = 0; w.col = M13.Bronze * 1.35f; w.Grid(64, 5, (i, j) => { float a = i * Mathf.PI / 32, r = Mathf.Lerp(.10f, R * .955f, j / 5f); return V(Mathf.Cos(a) * r, Mathf.Sin(a) * r, .030f + .012f * Mathf.Cos(r / R * 1.5f)); }, (i, j) => { float a = i * Mathf.PI / 32, r = Mathf.Lerp(.10f, R * .955f, j / 5f); return new Vector2(.5f + Mathf.Cos(a) * r / R / 2.04f, .5f + Mathf.Sin(a) * r / R / 2.04f); }, (i, j) => Vector3.forward);
        w.sub = 1; w.m = YtoZ; w.col = M13.Gold * .85f; w.Lathe(new[] { R * .94f, .028f, R * .95f, .050f, R * .975f, .062f, R * 1.01f, .062f, R * 1.035f, .048f, R * 1.035f, -.03f, R * .9f, -.03f }, 72); w.col = M13.Bronze * 1.2f;
        w.Lathe(new[] { .155f, .036f, .150f, .056f, .128f, .060f, .120f, .074f, .098f, .078f, .090f, .070f }, 40); w.col = M13.Gold; w.Lathe(new[] { .092f, .070f, .088f, .088f, .070f, .096f, .056f, .092f }, 32); w.m = Matrix4x4.identity;
        // ratchet teeth round the rim (it is part of the clockwork)
        for (int i = 0; i < 40; i++) { float a = i * 9f; w.col = M13.Bronze; w.Box(Quaternion.Euler(0, 0, a) * V(R * 1.055f, 0, .004f), V(.034f, .034f, .038f), .006f, Quaternion.Euler(0, 0, a)); }
        for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8 + .2f; w.col = M13.Silver; w.Ball(V(Mathf.Cos(a) * R * .992f, Mathf.Sin(a) * R * .992f, .062f), V(.010f, .010f, .007f), 7, 4); }
        w.Gem(V(0, 0, .086f), Vector3.forward, .056f, .056f, .040f, 12, M13.Emerald); for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; w.col = M13.Gold; w.Tube(new[] { V(Mathf.Cos(a) * .068f, Mathf.Sin(a) * .068f, .088f), V(Mathf.Cos(a) * .058f, Mathf.Sin(a) * .058f, .112f), V(Mathf.Cos(a) * .042f, Mathf.Sin(a) * .042f, .124f) }, u => .006f * (1.1f - .6f * u), 5); }
        // four handles, exactly where the grab colliders are
        for (int k = 0; k < 4; k++)
        {
            w.m = Matrix4x4.TRS(V(k == 0 || k == 3 ? .2828f : -.2828f, k < 2 ? .2828f : -.2828f, 0), Quaternion.Euler(0, 0, 45 + 90 * k + 90), Vector3.one);     // x = along the grip
            w.col = M13.Gold; w.Tube(Path(22, u => { float x = Mathf.Lerp(-.118f, .118f, u); return V(x, 0, .040f + .072f * M13.Pw(Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI), .38f)); }), u => .015f + .007f * M13.Pw(Mathf.Sin(u * Mathf.PI), 2), 10); w.col = C(.12f, .045f, .03f); w.Tube(Path(16, u => V(Mathf.Lerp(-.062f, .062f, u), 0, .111f)), u => .0245f + .0012f * Mathf.Sin(u * 16 * Mathf.PI), 12); w.col = M13.Gold; foreach (float s in new[] { -1f, 1f }) { w.Ring(V(s * .064f, 0, .110f), Vector3.right, .0245f, .005f, 16, 5); var keep = w.m; w.m = keep * Matrix4x4.TRS(V(s * .118f, 0, .034f), Quaternion.Euler(90, 0, 0), Vector3.one); w.col = M13.Bronze; w.Lathe(new[] { .036f, 0, .034f, .010f, .024f, .016f, .018f, .026f }, 16); w.col = M13.Gold; w.m = keep; }
        }
        w.m = Matrix4x4.identity; Put(W, "WheelBody", Keep(w.Save("WheelBody")), face, metal);

        // the mount: iron ring with bronze mouldings, eight emerald settings (the lights of the lock), two serpents that hold it
        var m = new M13(); m.m = Matrix4x4.TRS(V(0, 1.35f, 0), Quaternion.Euler(90, 0, 0), Vector3.one); m.col = M13.Iron; m.Lathe(new[] { 0f, -.075f, .60f, -.070f, .605f, -.055f, .765f, -.050f, .775f, -.03f }, 64); m.col = M13.Bronze; m.Lathe(new[] { .60f, -.062f, .612f, -.044f, .632f, -.040f, .640f, -.050f }, 64); m.Lathe(new[] { .765f, -.05f, .775f, -.012f, .80f, .004f, .85f, .006f, .872f, -.010f, .885f, -.05f, .885f, -.10f }, 72); m.col = M13.Gold; m.Lathe(new[] { .795f, .002f, .803f, .014f, .818f, .016f, .826f, .004f }, 72); m.m = Matrix4x4.identity;
        for (int i = 0; i < 32; i++) { float a = (i + .5f) * Mathf.PI / 16; m.col = M13.Silver * .8f; m.Ball(V(Mathf.Cos(a) * .85f, 1.35f + Mathf.Sin(a) * .85f, .004f), V(.012f, .012f, .009f), 7, 4); }
        for (int i = 0; i < 8; i++) { float a = (22.5f + 45 * i) * Mathf.Deg2Rad; Vector3 p = V(Mathf.Cos(a) * .692f, 1.35f + Mathf.Sin(a) * .692f, -.046f); m.col = M13.Gold; m.m = Matrix4x4.TRS(p, YtoZ.rotation, Vector3.one); m.Lathe(new[] { .066f, -.006f, .064f, .010f, .052f, .020f, .046f, .012f }, 24); m.m = Matrix4x4.identity; for (int k = 0; k < 8; k++) { float b = k * Mathf.PI / 4; m.Ball(p + V(Mathf.Cos(b) * .070f, Mathf.Sin(b) * .070f, .004f), V(.008f, .008f, .006f), 6, 4); } }
        m.col = M13.Bronze * 1.15f; foreach (float s in new[] { -1f, 1f }) m.Snake(Path(70, u => { float a = Mathf.Lerp(-86, 38, u) * Mathf.Deg2Rad; float r = .955f + .045f * Mathf.Sin(u * 15) * (1 - u * .3f); return V(s * Mathf.Cos(a) * r, 1.35f + Mathf.Sin(a) * r, -.02f + .03f * Mathf.Cos(u * 15)); }), .046f, 9, Vector3.forward, M13.Emerald);
        // clockwork plate behind the gears
        m.col = M13.Iron; foreach (var g in new[] { V(-.55f, 2.30f, .40f), V(.05f, 2.37f, .33f) }) { m.m = Matrix4x4.TRS(V(g.x, g.y, 0), YtoZ.rotation, Vector3.one); m.col = M13.Iron; m.Lathe(new[] { 0, -.078f, g.z, -.074f, g.z + .012f, -.055f }, 40); m.col = M13.Bronze; m.Lathe(new[] { g.z, -.074f, g.z + .004f, -.03f, g.z + .022f, -.022f, g.z + .036f, -.04f, g.z + .036f, -.10f }, 40); m.m = Matrix4x4.identity; }
        Put(MT, "WheelMountBody", Keep(m.Save("WheelMountBody")), metal);
        for (int i = 0; i < 8; i++) { var e = F(MT, "Emerald" + i); if (e == null) continue; var g = new M13(); g.Gem(Vector3.zero, Vector3.forward, .048f, .048f, .030f, 8, M13.Emerald); var mesh = Keep(g.Save("RoundEmerald")); float a = (22.5f + 45 * i) * Mathf.Deg2Rad; var o = Put(MT, "Emerald_" + i, mesh, M("Gem_Treasure")); o.transform.localPosition = V(Mathf.Cos(a) * .692f, 1.35f + Mathf.Sin(a) * .692f, -.036f); }
        // gears that really mesh (same module: 0.6048 m between the axles)
        var ga = new M13(); ga.Gear(.352f, .040f, 22, 6, M13.Gold * .8f, M13.Bronze, .042f); Put(F(MT, "GearA"), "GearA", Keep(ga.Save("GearA")), metal); var gb = new M13(); gb.Gear(.288f, .040f, 18, 5, M13.Bronze * 1.2f, M13.Gold * .7f, .036f); var gbo = Put(F(MT, "GearB"), "GearB", Keep(gb.Save("GearB")), metal); gbo.transform.localRotation = Quaternion.Euler(0, 0, 4);

        // the receptacle for the key: a serpent-framed lock on the altar, tilted to the player
        var K = F("KeySocket"); var tr = K.parent; foreach (var n in new[] { "SlotHousing", "SlotPlate", "SlotHole", "SlotHoleRound" }) { var t = F(tr, n); if (t != null) Off(t, r => true); }
        var s0 = new M13(); s0.col = M13.Bronze; s0.Box(V(0, .0f, -.175f), V(.27f, .24f, .10f), .014f); s0.col = M13.Gold * .9f; s0.Box(V(0, 0, -.120f), V(.225f, .195f, .012f), .005f); s0.col = M13.Iron; s0.Box(V(.01f, 0, -.113f), V(.135f, .024f, .006f), .002f); s0.m = Matrix4x4.TRS(V(-.066f, 0, -.116f), YtoZ.rotation, Vector3.one); s0.Lathe(new[] { 0, .006f, .022f, .006f, .023f, 0 }, 20); s0.col = M13.Bronze; s0.Lathe(new[] { .024f, 0, .026f, .010f, .032f, .010f, .034f, 0 }, 24); s0.m = Matrix4x4.identity;
        s0.col = M13.Bronze * 1.2f; foreach (float g in new[] { -1f, 1f }) s0.Snake(Path(44, u => { float a = Mathf.Lerp(-88, 74, u) * Mathf.Deg2Rad; return V(g * Mathf.Cos(a) * .135f, Mathf.Sin(a) * .122f, -.112f + .008f * Mathf.Sin(u * 14)); }), .014f, 8, Vector3.forward, M13.Emerald); s0.Gem(V(0, .096f, -.112f), Vector3.forward, .020f, .020f, .016f, 8, M13.Emerald); s0.col = M13.Silver; foreach (float x in new[] { -1f, 1f }) foreach (float y in new[] { -1f, 1f }) s0.Ball(V(x * .098f, y * .083f, -.114f), V(.009f, .009f, .006f), 7, 4);
        { var ok = K.Find("V13_KeyLock"); if (ok != null) UnityEngine.Object.DestroyImmediate(ok.gameObject); var lk = Put(tr, "KeyLock", Keep(s0.Save("KeyLock")), metal); lk.transform.position = K.position + V(0, .02f, 0); lk.transform.rotation = Quaternion.identity; }
        // the bronze serpents beside the way out (they were plain green tubes)
        var bz = Art("Bronze", "Treasure", C(.36f, .20f, .085f), .85f, 1); bz.SetFloat("_UseVC", 0); int gs = 0; foreach (var r in F("TreasureRoom").GetComponentsInChildren<Renderer>(true)) if (r.enabled && r.sharedMaterial != null && r.sharedMaterial.name.Contains("Emerald") && !r.transform.IsChildOf(W)) { r.sharedMaterial = bz; gs++; EditorUtility.SetDirty(r); } Debug.Log("[V13] door serpents " + gs);
    }

    static void Chest()
    {
        var c = F("SalazarChamber"); var metal = M("Metal_Treasure"); var wood = M("Wood_Treasure"); Off(c, r => !r.name.Contains("Glow") && !r.name.StartsWith("Coin"));
        // V14: a real chest: the hinge lies along the LONG rear edge and the lid opens away from the player. Local front (-x) now looks at the room (-z); depth .43, width .62
        const float KX = .215f / .31f, KZ = .31f / .215f; var wide = Matrix4x4.Scale(V(KX, 1, KZ));
        if (Mathf.Abs(Mathf.DeltaAngle(c.localEulerAngles.y, -90)) > 1)
        {
            foreach (Transform t in c) { if (t.name.StartsWith("V13_") || t.name == "InnerGlow") continue; var lp = t.localPosition; t.localPosition = V(lp.x * KX, lp.y, lp.z * KZ); if (t.name != "Lid" && !t.name.StartsWith("Coin")) { var ls = t.localScale; t.localScale = V(ls.x * KX, ls.y, ls.z * KZ); } EditorUtility.SetDirty(t); }
            c.localRotation = Quaternion.Euler(0, -90, 0); EditorUtility.SetDirty(c);
        }
        // body (front = -x)
        var m = new M13(); m.m = wide; m.sub = 0; float[] ys = { .012f, .070f, .072f, .130f, .132f, .190f, .192f, .222f }; for (int i = 0; i < 4; i++) { float y = (ys[i * 2] + ys[i * 2 + 1]) / 2, h = ys[i * 2 + 1] - ys[i * 2]; foreach (float s in new[] { -1f, 1f }) { m.Box(V(s * .295f, y, 0), V(.030f, h, .43f), .004f); m.Box(V(0, y, s * .200f), V(.58f, h, .030f), .004f); } } m.Box(V(0, .022f, 0), V(.60f, .024f, .41f), .003f);
        m.sub = 1; m.col = M13.Bronze; foreach (float s in new[] { -1f, 1f }) { m.Box(V(s * .299f, .229f, 0), V(.036f, .016f, .446f), .004f); m.Box(V(0, .229f, s * .207f), V(.60f, .016f, .030f), .004f); m.Box(V(s * .300f, .010f, 0), V(.040f, .022f, .452f), .004f); m.Box(V(0, .010f, s * .210f), V(.62f, .022f, .036f), .004f); }
        m.col = M13.Iron * 1.6f; foreach (float z in new[] { -.13f, .13f }) foreach (float s in new[] { -1f, 1f }) { m.Box(V(s * .313f, .12f, z), V(.007f, .21f, .046f), .002f); m.col = M13.Gold; for (int i = 0; i < 4; i++) m.Ball(V(s * .317f, .035f + i * .055f, z), V(.005f, .0085f, .0085f), 6, 4); m.col = M13.Iron * 1.6f; }
        m.col = M13.Bronze; foreach (float x in new[] { -.302f, .302f }) foreach (float z in new[] { -.209f, .209f }) { m.Box(V(x, .115f, z), V(.030f, .215f, .030f), .006f); m.col = M13.Gold; m.Ball(V(x * 1.02f, .0f, z * 1.02f), V(.026f, .018f, .026f), 8, 5); m.col = M13.Bronze; }
        // lock plate with a serpent and an emerald, rings at the sides
        m.col = M13.Gold; m.Box(V(-.319f, .165f, 0), V(.008f, .10f, .085f), .003f); m.col = M13.Bronze * 1.2f; m.Snake(Path(40, u => V(-.327f, .130f + .075f * u, .030f * Mathf.Cos(u * 7.5f) * (1 - u * .5f))), .0085f, 7, Vector3.left, M13.Emerald); foreach (float s in new[] { -1f, 1f }) { m.col = M13.Gold; m.Ring(V(0, .112f, s * .226f), V(0, .25f, s), .040f, .006f, 22, 6); m.Ball(V(0, .152f, s * .222f), V(.016f, .012f, .012f), 8, 5); }
        Put(c, "ChestBody", Keep(m.Save("ChestBody")), wood, metal);
        // lid: a barrel over x; pivot at the hinge (+x edge)
        var lid = F(c, "Lid"); var l = new M13(); l.m = wide; Func<float, float, Vector3> arc = (u, k) => { float a = u * Mathf.PI; return V(-.31f + Mathf.Cos(a) * .312f * k, .004f + Mathf.Sin(a) * .155f * k, 0); }; l.sub = 0;
        for (int i = 0; i < 7; i++) { float u0 = i / 7f + .004f, u1 = (i + 1) / 7f - .004f; for (int q = 0; q < 2; q++) { float a = Mathf.Lerp(u0, u1, q / 2f), b = Mathf.Lerp(u0, u1, (q + 1) / 2f); var z = Vector3.forward * .215f; Vector3 o = arc((a + b) / 2, 1) - V(-.31f, 0, 0); l.Quad(arc(a, 1) - z, arc(b, 1) - z, arc(b, 1) + z, arc(a, 1) + z, o); float a2 = (i + q / 2f) / 7f, b2 = (i + (q + 1) / 2f) / 7f; l.Quad(arc(a2, .955f) - z, arc(b2, .955f) - z, arc(b2, .955f) + z, arc(a2, .955f) + z, -o); l.Quad(arc(a2, .965f) - z, arc(b2, .965f) - z, arc(b2, .965f) + z, arc(a2, .965f) + z, o); } }
        foreach (float s in new[] { -1f, 1f }) for (int i = 0; i < 14; i++) l.Quad(arc(i / 14f, 1) + V(0, 0, s * .214f), arc((i + 1) / 14f, 1) + V(0, 0, s * .214f), V(-.31f, .004f, s * .214f), V(-.31f, .004f, s * .214f), V(0, 0, s));
        l.sub = 1; foreach (float z in new[] { -.13f, .13f }) { l.col = M13.Iron * 1.6f; l.Grid(20, 1, (i, j) => arc(i / 20f, 1.025f) + V(0, 0, z + (j - .5f) * .046f), (i, j) => new Vector2(i, j), (i, j) => arc(i / 20f, 1) - V(-.31f, 0, 0)); l.col = M13.Gold; for (int i = 1; i < 7; i++) l.Ball(arc(i / 7f, 1.03f) + V(0, 0, z), V(.0085f, .0085f, .0085f), 6, 4); }
        l.col = M13.Bronze; foreach (float s in new[] { -1f, 1f }) l.Tube(Path(20, u => arc(u, 1.0f) + V(0, 0, s * .214f)), u => .011f, 7); foreach (float x in new[] { 0f, -.622f }) l.Box(V(x, .010f, 0), V(.022f, .020f, .45f), .004f); l.col = M13.Gold; l.Box(V(-.634f, .0f, 0), V(.010f, .07f, .05f), .003f); l.Gem(V(-.31f, .160f, 0), Vector3.up, .034f, .034f, .018f, 8, M13.Emerald); l.Ring(V(-.31f, .161f, 0), Vector3.up, .038f, .006f, 22, 5);
        Put(lid, "ChestLid", Keep(l.Save("ChestLid")), wood, metal);

        // the key: serpent bow round an emerald, collared shaft, wards
        var key = F("SalazarKey"); Off(key, r => !r.name.Contains("Glow")); var k0 = new M13(); k0.col = M13.Gold; k0.Tube(Path(16, u => V(Mathf.Lerp(-.040f, .140f, u), 0, 0)), u => .0085f, 9); foreach (var x in new[] { -.030f, -.012f, .060f, .136f }) k0.Ring(V(x, 0, 0), Vector3.right, .0095f, .0045f, 14, 5); k0.Ball(V(.148f, 0, 0), V(.012f, .010f, .010f), 9, 6);
        k0.Box(V(.122f, -.026f, 0), V(.013f, .042f, .010f), .002f); k0.Box(V(.098f, -.030f, 0), V(.011f, .050f, .010f), .002f); k0.Box(V(.078f, -.022f, 0), V(.010f, .034f, .010f), .002f); k0.Box(V(.110f, -.046f, 0), V(.036f, .008f, .010f), .002f);
        foreach (float s in new[] { -1f, 1f }) k0.Snake(Path(44, u => { float a = Mathf.Lerp(4, 172, u) * Mathf.Deg2Rad; return V(-.090f + Mathf.Cos(a) * .050f, s * Mathf.Sin(a) * .050f, .0045f * Mathf.Sin(u * 12)); }), .0095f, 8, Vector3.forward, M13.Emerald); foreach (float s in new[] { -1f, 1f }) k0.Gem(V(-.090f, 0, s * .002f), V(0, 0, s), .024f, .024f, .013f, 10, M13.Emerald); k0.Ring(V(-.090f, 0, 0), Vector3.forward, .026f, .0045f, 22, 6); k0.col = M13.Silver; foreach (float a in new[] { 45f, 135f, 225f, 315f }) k0.Tube(new[] { V(-.090f + Mathf.Cos(a * Mathf.Deg2Rad) * .026f, Mathf.Sin(a * Mathf.Deg2Rad) * .026f, 0), V(-.090f + Mathf.Cos(a * Mathf.Deg2Rad) * .046f, Mathf.Sin(a * Mathf.Deg2Rad) * .046f, 0) }, u => .003f, 5);
        Put(key, "Key", Keep(k0.Save("Key")), metal);
        // magic ice: broken natural facets instead of a ball
        var ice = F("SalazarIce"); if (ice != null)
        {
            var sh = new M13(); var R = new System.Random(4); var pts = new Vector3[9, 14]; for (int j = 0; j <= 8; j++) for (int i = 0; i < 14; i++) { float th = (i + (j % 2) * .5f) * Mathf.PI / 7, ph = j * Mathf.PI / 8; float r = .5f * (.84f + (float)R.NextDouble() * .24f); if (j == 0 || j == 8) { r = .47f; } pts[j, i] = V(Mathf.Sin(ph) * Mathf.Cos(th), Mathf.Cos(ph), Mathf.Sin(ph) * Mathf.Sin(th)) * r; }
            sh.col = Color.white; for (int j = 0; j < 8; j++) for (int i = 0; i < 14; i++) { int e = (i + 1) % 14; Vector3 a = pts[j, i], b = pts[j, e], d = pts[j + 1, i], f = pts[j + 1, e]; if (j % 2 == 0) { sh.Face(a, d, b, a + b + d); sh.Face(b, d, f, b + d + f); } else { sh.Face(a, f, b, a + b + f); sh.Face(a, d, f, a + d + f); } } var sm = Keep(sh.Save("IceShell"));
            var ck = new M13(); ck.Crystal(V(0, 0, 0), Quaternion.identity, .32f, .45f, .85f, 6, 8, Color.white); var cm = Keep(ck.Save("IceShard"));
            foreach (var f in ice.GetComponentsInChildren<MeshFilter>(true)) { if (f.name == "IceShell") f.sharedMesh = sm; else if (f.name.StartsWith("IceChunk")) f.sharedMesh = cm; EditorUtility.SetDirty(f); }
        }
    }

    // ------------------------------------------------------------------ cage, crystals, stands
    static void Cage()
    {
        var cage = F("SalazarBookCage"); var root = F(cage, "Cage"); var metal = M("Metal_Chamber"); Off(root, r => true);
        Action<M13, float, float, int> bars = (m, a0, a1, n) =>
        {
            Func<float, float, Vector3> P = (a, y) => V(Mathf.Cos(a) * .55f, y, Mathf.Sin(a) * .55f);
            for (int i = 0; i <= n; i++) { float a = Mathf.Lerp(a0, a1, i / (float)n); bool knot = i % 2 == 0; m.col = M13.Iron * 1.7f; m.Tube(Path(10, u => P(a, .04f + 1.55f * u)), u => .0135f, 6); m.col = M13.Bronze; foreach (float y in new[] { .12f, 1.48f }) m.Ball(P(a, y), V(.021f, .026f, .021f), 7, 5); if (knot) { for (int q = 0; q < 4; q++) { float qq = q * Mathf.PI / 2; m.Tube(Path(8, u => P(a, .68f + .24f * u) + V(Mathf.Cos(qq + u * 6), 0, Mathf.Sin(qq + u * 6)) * (.030f * Mathf.Sin(u * Mathf.PI))), u => .0055f, 4); } } }
            float mid = (a0 + a1) * .5f; m.col = M13.Bronze; foreach (float y in new[] { .06f, .60f, 1.00f, 1.56f }) m.Tube(Path(Mathf.CeilToInt(Mathf.Abs(a1 - a0) * 8), u => P(Mathf.Lerp(a0, a1, u), y)), u => y > .3f && y < 1.3f ? .010f : .015f, 6);
            // scrollwork between the bars
            for (int i = 0; i < n; i++) { float ac = Mathf.Lerp(a0, a1, (i + .5f) / n), hw = Mathf.Abs(a1 - a0) / n * .5f; m.col = M13.Gold * .75f; foreach (float s in new[] { -1f, 1f }) foreach (float yb in new[] { 1.30f, .33f }) m.Tube(Path(14, u => { float th = u * 5.2f, r = .085f * (1 - u * .82f); return P(ac + s * (hw * .06f + (r * Mathf.Sin(th)) * hw / .10f * .9f), yb + (yb > 1 ? 1 : -1) * (.10f - r * Mathf.Cos(th) - .02f)); }), u => .0065f * (1.1f - u * .5f), 4); }
        };
        float al = Mathf.Atan2(.52f, -.19f), ae = Mathf.Atan2(.05f, -.55f); var b0 = new M13(); bars(b0, -al, al, 10);
        // base: stepped, engraved ring
        b0.col = M13.Iron * 1.5f; b0.Lathe(new[] { .70f, 0, .70f, .018f, .675f, .028f, .64f, .030f, .625f, .050f, .52f, .050f, .50f, .035f, 0, .035f }, 48); b0.col = M13.Gold * .8f; b0.Ring(V(0, .030f, 0), Vector3.up, .658f, .009f, 56, 5); for (int i = 0; i < 24; i++) { float a = i * Mathf.PI / 12; b0.Ball(V(Mathf.Cos(a) * .59f, .052f, Mathf.Sin(a) * .59f), V(.013f, .008f, .013f), 6, 4); } Put(root, "CageBack", Keep(b0.Save("CageBack")), metal);
        foreach (string n in new[] { "DoorL", "DoorR" }) { var d = F(root, n); bool L = n == "DoorL"; var m = new M13(); Vector3 lp = root.InverseTransformPoint(d.position); m.m = Matrix4x4.Translate(-lp); if (L) bars(m, al, Mathf.PI - .055f, 4); else bars(m, -al, -Mathf.PI + .055f, 4); m.col = M13.Bronze * 1.2f; float sg = L ? 1 : -1; m.Snake(Path(54, u => { float a = Mathf.PI - (.075f + .05f * Mathf.Sin(u * 13) * (1 - u * .6f)); return V(Mathf.Cos(a) * .572f, .30f + .98f * u, sg * Mathf.Sin(a) * .572f); }), .019f, 8, Vector3.left, M13.Emerald); Put(d, n + "Art", Keep(m.Save("Cage" + n)), metal); }
        // roof: ribs that rise to a serpent finial, open between them
        var cap = F(root, "Cap"); var c = new M13(); c.m = Matrix4x4.Translate(-root.InverseTransformPoint(cap.position)); c.col = M13.Bronze; c.Lathe(new[] { .535f, 1.585f, .575f, 1.590f, .585f, 1.61f, .565f, 1.632f, .54f, 1.632f, .53f, 1.60f, .535f, 1.585f }, 48); for (int i = 0; i < 24; i++) { float a = i * Mathf.PI / 12; c.col = M13.Gold; c.Cone(V(Mathf.Cos(a) * .565f, 1.625f, Mathf.Sin(a) * .565f), Vector3.up, i % 2 == 0 ? .075f : .045f, .012f, 5, Vector3.zero, 2); }
        for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; c.col = M13.Iron * 1.7f; c.Tube(Path(12, u => { float r = .55f * Mathf.Cos(u * 1.42f); float y = 1.62f + .30f * Mathf.Sin(u * 1.5f) + .10f * u * u; return V(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); }), u => .013f, 6); } c.col = M13.Bronze; c.Ring(V(0, 1.80f, 0), Vector3.up, .42f, .009f, 40, 5); c.col = M13.Gold; c.Lathe(new[] { .10f, 1.985f, .115f, 2.00f, .09f, 2.03f, .045f, 2.05f, .035f, 2.08f, .06f, 2.10f, .035f, 2.13f, .0f, 2.135f }, 20); c.col = M13.Bronze * 1.2f; c.Snake(Path(44, u => { float a = u * 11; float r = Mathf.Lerp(.10f, .035f, u); return V(Mathf.Cos(a) * r, 2.02f + .20f * u, Mathf.Sin(a) * r); }), .017f, 7, Vector3.up, M13.Emerald); Put(cap, "CageCap", Keep(c.Save("CageCap")), metal);
        // the magical lock
        var pad = F(root, "Padlock"); var p = new M13(); p.m = Matrix4x4.TRS(V(0, -.03f, 0), Quaternion.Euler(0, 0, 90), Vector3.one); p.col = M13.Gold * .9f; p.Lathe(new[] { 0, -.030f, .085f, -.026f, .098f, -.012f, .098f, .020f, .088f, .036f, .070f, .040f, .066f, .034f, 0, .034f }, 28); p.col = M13.Bronze; p.Ring(V(0, .036f, 0), Vector3.up, .080f, .007f, 28, 5); p.m = Matrix4x4.Translate(V(0, -.03f, 0)); p.Gem(V(-.036f, .022f, 0), Vector3.left, .030f, .030f, .022f, 8, C(.40f, .06f, .62f, 0)); p.col = M13.Iron; p.Box(V(-.036f, -.036f, 0), V(.006f, .040f, .014f), .001f); p.col = M13.Silver * .8f; p.Tube(Path(18, u => { float a = u * Mathf.PI; return V(.0f, .075f + .085f * Mathf.Sin(a), .052f * Mathf.Cos(a)); }), u => .012f, 8); Put(pad, "Padlock", Keep(p.Save("CagePadlock")), metal);

        // crystals
        var cr = new M13(); cr.Crystal(Vector3.zero, Quaternion.identity, .068f, .24f, .28f, 6, 3, Color.white * 1f); for (int i = 0; i < cr.c.Count; i++) cr.c[i] = C(1, 1, 1, 0); var cm = Keep(cr.Save("ThrowCrystal")); var cc = cage.GetComponentInChildren<SalazarCrystal>(true); cc.body.GetComponent<MeshFilter>().sharedMesh = cm; cc.idleMat = M("GemIdle_Chamber"); cc.chargedMat = M("GemCharged_Chamber"); cc.body.sharedMaterial = cc.idleMat; EditorUtility.SetDirty(cc); EditorUtility.SetDirty(cc.body);
        // the three lock crystals are clusters (violet), so they never look like the green one that is thrown
        var lc = new M13(); Color wg = C(1, 1, 1, 0); lc.Crystal(V(0, 0, 0), Quaternion.identity, .062f, .22f, .29f, 6, 11, wg); for (int i = 0; i < 5; i++) { float a = i * 72; lc.Crystal(V(0, -.14f, 0) + Quaternion.Euler(0, a, 0) * V(.045f, 0, 0), Quaternion.Euler(0, a, -(24 + i % 2 * 12)), .032f, .06f, .15f + .04f * (i % 3), 6, 20 + i, wg); } var lm = Keep(lc.Save("LockCrystal")); foreach (var l in cage.GetComponentsInChildren<SalazarLock>(true)) { if (l.body == null) continue; l.body.GetComponent<MeshFilter>().sharedMesh = lm; l.body.sharedMaterial = M("GemLock_Chamber"); l.activeColor = C(.50f, .10f, .85f); l.calmColor = C(.10f, .10f, .12f); EditorUtility.SetDirty(l); EditorUtility.SetDirty(l.body); }
        // stands
        var st = F(cage, "CrystalStand"); Off(st, r => true); var s = new M13(); s.col = M13.Iron * 1.6f; s.Prism(new[] { .27f, 0, .27f, .05f, .24f, .075f, .19f, .08f, .17f, .12f, .0f, .12f }, 8, Mathf.PI / 8); s.col = M13.Bronze; s.Lathe(new[] { .15f, .12f, .12f, .15f, .075f, .19f, .06f, .26f, .058f, .62f, .075f, .70f, .12f, .77f, .185f, .85f, .215f, .895f, .222f, .925f, .205f, .945f, .17f, .948f, .15f, .935f, 0, .930f }, 32); s.col = M13.Gold; s.Ring(V(0, .915f, 0), Vector3.up, .216f, .008f, 40, 5); s.Ring(V(0, .19f, 0), Vector3.up, .080f, .012f, 24, 6); s.Ring(V(0, .67f, 0), Vector3.up, .072f, .011f, 24, 6); s.col = M13.Bronze * 1.2f; s.Snake(Path(60, u => { float a = u * 13.5f + 2.2f; float r = u < .85f ? .078f : .078f + (u - .85f) * 1.05f; return V(Mathf.Cos(a) * r, .16f + .62f * u, Mathf.Sin(a) * r); }), .020f, 8, Vector3.up, M13.Emerald); for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2 + .6f; Vector3 d = V(Mathf.Cos(a), 0, Mathf.Sin(a)); s.col = M13.Gold; s.Tube(Path(8, u => d * Mathf.Lerp(.13f, .075f, u * u) + Vector3.up * (.935f + .07f * u)), u => .010f * (1.1f - u * .6f), 5); } Put(st, "CrystalStand", Keep(s.Save("CrystalStand")), metal);
        var lp0 = new M13(); lp0.col = M13.Iron * 1.6f; lp0.Prism(new[] { .185f, 0, .185f, .04f, .15f, .065f, .11f, .07f, .10f, .11f, 0, .11f }, 6); lp0.col = M13.Bronze; lp0.Lathe(new[] { .085f, .11f, .055f, .15f, .040f, .22f, .036f, .50f, .044f, .54f, .036f, .58f, .040f, .88f, .062f, .95f, .115f, 1.02f, .138f, 1.075f, .130f, 1.095f, .11f, 1.085f, 0, 1.06f }, 24); lp0.col = M13.Gold; foreach (float y in new[] { .20f, .54f, .90f }) lp0.Ring(V(0, y, 0), Vector3.up, .046f, .009f, 20, 5); for (int i = 0; i < 5; i++) { float a = i * Mathf.PI * .4f; Vector3 d = V(Mathf.Cos(a), 0, Mathf.Sin(a)); lp0.Tube(Path(9, u => d * (.125f + .035f * Mathf.Sin(u * 3.1f) - .045f * u) + Vector3.up * (1.07f + .12f * u)), u => .010f * (1.1f - u * .75f), 5); } var lpm = Keep(lp0.Save("LockPost")); for (int i = 0; i < 3; i++) { var t = F(cage, "LockPost_" + i); if (t == null) continue; foreach (Transform ch in t) if (!ch.name.StartsWith("LockCrystal") && !ch.name.StartsWith("V13_")) Off(ch, r => true); Put(t, "LockPostArt", lpm, metal); }
    }

    // ------------------------------------------------------------------ books, shelves, carpet
    static readonly Color[] Reds = { C(.46f, .022f, .034f), C(.33f, .012f, .030f), C(.60f, .038f, .030f), C(.27f, .014f, .036f), C(.42f, .040f, .018f), C(.36f, .155f, .060f), C(.27f, .105f, .040f), C(.030f, .190f, .100f), C(.036f, .080f, .250f) };
    static Mesh BookMesh(string n, Vector3 s, Color cover)
    {
        var m = new M13(); float hx = s.x / 2, hy = s.y / 2, hz = s.z / 2, th = .006f; m.sub = 0; m.col = cover; Vector2 blank = new Vector2(.5f, .85f);
        foreach (float g in new[] { -1f, 1f }) { m.Grid(1, 1, (i, j) => V(Mathf.Lerp(-hx, hx, i), g * hy, Mathf.Lerp(-hz, hz, j)), (i, j) => new Vector2(i, j), (i, j) => V(0, g, 0)); foreach (float q in new[] { -1f, 1f }) m.Grid(1, 1, (i, j) => V(Mathf.Lerp(-hx, hx, i), g * (hy - th * j), q * hz), (i, j) => blank, (i, j) => V(0, 0, q)); m.Grid(1, 1, (i, j) => V(hx, g * (hy - th * j), Mathf.Lerp(-hz, hz, i)), (i, j) => blank, (i, j) => Vector3.right); }
        // rounded spine with raised bands
        m.Grid(8, 24, (i, j) => { float a = Mathf.Lerp(-90, 90, i / 8f) * Mathf.Deg2Rad, z = Mathf.Lerp(-hz, hz, j / 24f); float band = Mathf.Max(0, 1 - Mathf.Abs(Mathf.Repeat(j / 24f * 5f + .5f, 1) - .5f) * 7); return V(-hx - Mathf.Cos(a) * (.014f + .004f * band), Mathf.Sin(a) * (hy + .002f * band), z); }, (i, j) => blank, (i, j) => { float a = Mathf.Lerp(-90, 90, i / 8f) * Mathf.Deg2Rad; return V(-Mathf.Cos(a), Mathf.Sin(a), 0); });
        // the pages: a slightly hollow fore edge, fine layers
        m.sub = 1; int L = 9; for (int k = 0; k < L; k++) { float y0 = Mathf.Lerp(-hy + th, hy - th, k / (float)L), y1 = Mathf.Lerp(-hy + th, hy - th, (k + .82f) / L), q = (k + .5f) / L * 2 - 1; float x = hx - .012f - .006f * (1 - q * q); m.col = C(.52f, .42f, .27f) * (.72f + .28f * ((k * 7) % 5) / 4f); m.Quad(V(x, y0, -hz + .008f), V(x, y0, hz - .008f), V(x, y1, hz - .008f), V(x, y1, -hz + .008f), Vector3.right); foreach (float g in new[] { -1f, 1f }) m.Quad(V(-hx, y0, g * (hz - .008f)), V(x, y0, g * (hz - .008f)), V(x, y1, g * (hz - .008f)), V(-hx, y1, g * (hz - .008f)), V(0, 0, g)); }
        m.sub = 2; foreach (float g in new[] { -1f, 1f }) foreach (float q in new[] { -1f, 1f }) { m.col = M13.Gold * .85f; m.Box(V(hx - .017f, q * (hy - .0005f), g * (hz - .017f)), V(.040f, .007f, .040f), .002f); m.Ball(V(hx - .020f, q * (hy + .004f), g * (hz - .020f)), V(.006f, .004f, .006f), 6, 4); } foreach (float z in new[] { -.45f, .45f }) { m.col = M13.Bronze; m.Box(V(hx - .004f, 0, z * hz), V(.012f, s.y * .96f, .016f), .003f); }
        return Keep(m.Save(n));
    }
    static void Books()
    {
        var cor = F("MagicCorridor"); var lea = M("Leather_Corridor"); lea.SetColor("_EnamelColor", C(.60f, .38f, .11f)); lea.SetFloat("_Tile", .25f); var met = M("Metal_Corridor"); var page = Art("Paper", "Corridor", Color.white, 0, 1.2f); page.SetFloat("_Env", .1f); page.SetTexture("_NormalMap", null); page.SetFloat("_Bump", 0); page.SetFloat("_MapMode", 0);
        var bm = new[] { BookMesh("BookA", V(.26f, .065f, .36f), Reds[0]), BookMesh("BookB", V(.24f, .055f, .34f), C(.05f, .075f, .055f)), BookMesh("BookC", V(.27f, .075f, .37f), Reds[1]), BookMesh("BookD", V(.25f, .06f, .35f), C(.20f, .085f, .03f)) }; int k = 0;
        foreach (Transform t in cor) if (t.name.StartsWith("FloatingBook")) { t.GetComponent<MeshFilter>().sharedMesh = bm[k++ % 4]; t.GetComponent<Renderer>().sharedMaterials = new[] { lea, page, met }; EditorUtility.SetDirty(t.gameObject); }
        // shelves: most spines become wine red, crimson and oxblood
        var done = new Dictionary<Mesh, Mesh>(); foreach (var f in cor.GetComponentsInChildren<MeshFilter>(true))
        {
            var m = f.sharedMesh; if (m != null && m.name.StartsWith("V13_Shelf")) { int vc = m.vertexCount; var orig = AssetDatabase.FindAssets("t:Mesh", new[] { V12 + "Meshes" }).Select(AssetDatabase.GUIDToAssetPath).Where(q0 => q0.Contains("ookcase")).Select(AssetDatabase.LoadAssetAtPath<Mesh>).FirstOrDefault(q0 => q0.vertexCount == vc); if (orig != null) m = orig; }      // always start from the V12 shelf
            if (m == null || !(m.name.StartsWith("V12_Bookcase") || m.name.StartsWith("V12_Case") || f.name.StartsWith("V12_Bookcase"))) continue; Mesh q; if (!done.TryGetValue(m, out q))
            {
                q = UnityEngine.Object.Instantiate(m); var cs = q.colors; var map = new Dictionary<Color, Color>(); var rnd = new System.Random(5); Color wood = new Color(.42f, .27f, .17f), pg = new Color(.34f, .28f, .19f), gd = new Color(.55f, .38f, .13f); Func<Color, Color, bool> same = (a, b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < .02f;
                var cnt = new Dictionary<Color, int>(); foreach (var c in cs) { int z; cnt.TryGetValue(c, out z); cnt[c] = z + 1; }
                for (int i = 0; i < cs.Length; i++) { var c = cs[i]; if (same(c, wood)) { cs[i] = C(.235f, .150f, .095f); continue; } if (cnt[c] > 40 || same(c, wood * .45f) || same(c, pg) || same(c, gd)) continue; Color o; if (!map.TryGetValue(c, out o)) { float lum = c.r + c.g + c.b; double dice = rnd.NextDouble(); o = dice < .97 ? Reds[dice < .60 ? rnd.Next(5) : dice < .82 ? 5 + rnd.Next(2) : dice < .90 ? 7 : 8] * (.75f + (float)rnd.NextDouble() * .75f) : c * .85f; o.a = 1; map[c] = o; } cs[i] = o; } q.colors = cs; string p = D + "Meshes/V13_Shelf" + done.Count + ".asset"; q.name = "V13_Shelf" + done.Count; var ex = AssetDatabase.LoadAssetAtPath<Mesh>(p); if (ex != null) { EditorUtility.CopySerialized(q, ex); q = ex; q.colors = cs; q.UploadMeshData(false); EditorUtility.SetDirty(q); } else AssetDatabase.CreateAsset(q, p); done[m] = q;
            }
            f.sharedMesh = q; EditorUtility.SetDirty(f);
        }
        var cp = AssetDatabase.LoadAssetAtPath<Material>(V12 + "Materials/V12_CorCarpet_Corridor.mat"); if (cp != null) { cp.SetColor("_BaseColor", C(.85f, .30f, .28f)); EditorUtility.SetDirty(cp); } Debug.Log("[V13] shelves " + done.Count + ", carpet " + (cp != null));
        // the spellbook: tooled leather, brass; the pages stay as they are (their writing is separate)
        var gb = F("GlaciusBook"); var lc = M("Leather_Chamber"); lc.SetColor("_BaseColor", C(.13f, .030f, .024f)); lc.SetFloat("_UseVC", 0); lc.SetColor("_EnamelColor", C(.66f, .44f, .14f)); lc.SetFloat("_Tile", .25f); lc.SetFloat("_Mode", 2); foreach (var r in gb.GetComponentsInChildren<Renderer>(true)) if (r.sharedMaterial != null && r.sharedMaterial.name.StartsWith("M_BookCover")) { r.sharedMaterial = lc; EditorUtility.SetDirty(r); }
    }

    // ------------------------------------------------------------------ banners
    static void Banners()
    {
        const float w = .74f, h = 1.62f; var m = new M13(); Func<float, float, Vector3> P = (u, q) => { float x = (u - .5f) * w * (1 - .05f * q * (1 - q)); float fold = .017f * Mathf.Sin(u * 15.5f + .6f) * (.35f + .65f * (1 - q * .55f)) + .010f * Mathf.Sin(u * 31 + q * 2.5f) * (1 - q * .5f) + .022f * q * Mathf.Sin(u * 5 + 1.2f); return V(x, -.045f - h * q - .018f * Mathf.Cos((u - .5f) * 6.28f) * q, .030f + fold); };
        m.sub = 0; m.Grid(30, 22, (i, j) => P(i / 30f, j / 22f), (i, j) => new Vector2(i / 30f, 1 - j / 22f), (i, j) => Vector3.forward);
        m.sub = 1; m.col = C(.10f, .055f, .028f); m.Tube(new[] { V(-w * .56f, 0, .035f), V(0, 0, .035f), V(w * .56f, 0, .035f) }, u => .014f, 10); foreach (float s in new[] { -1f, 1f }) { m.col = M13.Gold; m.Lathe(new[] { 0f, 0f }, 3); m.Ball(V(s * w * .575f, 0, .035f), V(.018f, .024f, .024f), 9, 6); m.Cone(V(s * w * .59f, 0, .035f), V(s, 0, 0), .065f, .015f, 7, Vector3.zero, 3); m.col = M13.Iron * 1.6f; m.Tube(Path(12, u => V(s * w * .36f, .012f + .055f * Mathf.Sin(u * Mathf.PI * .9f), Mathf.Lerp(-.02f, .046f, u))), u => .007f, 6); m.m = Matrix4x4.TRS(V(s * w * .36f, .02f, -.022f), YtoZ.rotation, Vector3.one); m.Lathe(new[] { 0f, .012f, .026f, .010f, .030f, 0f }, 14); m.m = Matrix4x4.identity; }
        m.col = C(.03f, .10f, .06f); for (int i = 0; i < 9; i++) { float x = Mathf.Lerp(-.46f, .46f, i / 8f) * w; m.Tube(Path(6, u => V(x + (u - .5f) * .03f, .012f * Mathf.Sin(u * Mathf.PI * 2) - .004f - (u < .05f || u > .95f ? .045f : 0), .035f + .018f * Mathf.Cos(u * Mathf.PI * 2) + 0)), u => .006f, 4); }
        // bullion fringe and two tassels
        m.col = C(.42f, .27f, .085f); for (int i = 0; i < 46; i++) { float u = (i + .5f) / 46f; var p = P(u, .995f); m.Quad(p + V(-.0062f, 0, .001f), p + V(.0062f, 0, .001f), p + V(.0045f, -.052f, .004f), p + V(-.0045f, -.052f, .004f), Vector3.forward); }
        foreach (float s in new[] { -1f, 1f }) { float x = s * w * .53f; m.Tube(new[] { V(x, -.01f, .040f), V(x + s * .004f, -.12f, .045f), V(x, -.22f, .045f) }, u => .0035f, 5); m.m = Matrix4x4.Translate(V(x, -.33f, .045f)); m.Lathe(new[] { .020f, 0, .024f, .03f, .013f, .085f, .017f, .10f, .010f, .115f, 0, .118f }, 10); m.m = Matrix4x4.identity; }
        var mesh = Keep(m.Save("Banner")); int n = 0;
        foreach (var f in room.GetComponentsInChildren<MeshFilter>(true)) if (f.name == "V12_Banner") { string z = f.transform.position.x > 40 ? "Treasure" : "Lobby"; f.sharedMesh = mesh; f.GetComponent<Renderer>().sharedMaterials = new[] { Cloth(z), z == "Lobby" ? LobbyMetal() : M("Metal_Treasure") }; EditorUtility.SetDirty(f.gameObject); n++; } Debug.Log("[V13] banners " + n);
    }
    static Material Cloth(string z) { var c = New("Banner_" + z, "SnakeRoom/V12Baked"); c.CopyPropertiesFromMaterial(AssetDatabase.LoadAssetAtPath<Material>(V12 + "Materials/V12_Cloth_" + z + ".mat")); c.name = "V13_Banner_" + z; c.SetTexture("_BaseMap", T(D + "Textures/V13_banner.png")); c.SetTextureScale("_BaseMap", Vector2.one); c.SetTexture("_NormalMap", null); c.SetTexture("_MaskMap", null); c.SetFloat("_Mode", 1); c.SetFloat("_Tile", 1); c.SetFloat("_Bump", 0); c.SetFloat("_UseVC", 0); c.SetFloat("_Metallic", 0); c.SetFloat("_Macro", 0); c.SetFloat("_Grime", 0); c.SetFloat("_Cull", 0); c.SetColor("_BaseColor", Color.white * .82f); c.SetFloat("_Ambient", 1.6f); return c; }
    static Material LobbyMetal() { var ex = mats.FirstOrDefault(q => q.name == "V13_Metal_Lobby"); return ex != null ? ex : Art("Metal", "Lobby", Color.white, .85f, 1); }

    static void Water()
    {
        var wc = F("WaterChannel"); var w = F(wc, "Water").GetComponent<Renderer>(); var m = New("Water", "SnakeRoom/V13Water"); m.SetTexture("_BaseMap", T(D + "Textures/V13_noise.png")); m.SetTexture("_EnvCube", Env); Vol(m, "Corridor"); var s = AssetDatabase.FindAssets("V12_CorStoneDark_Corridor t:Material", new[] { V12 + "Materials" }).Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<Material>).FirstOrDefault(); if (s != null) m.SetTexture("_BedMap", s.GetTexture("_BaseMap")); else Debug.LogWarning("[V13] no bed texture");
        var b = w.bounds; m.SetVector("_BoxMin", new Vector4(b.min.x, b.min.z)); m.SetVector("_BoxMax", new Vector4(b.max.x, b.max.z)); m.SetFloat("_Depth", .5f); m.SetColor("_BaseColor", C(.012f, .060f, .066f)); w.sharedMaterial = m; EditorUtility.SetDirty(w);
        // stone kerbs with a wet lip along both banks
        var k = new M13(); foreach (float x in new[] { -.84f, .84f }) for (int i = 0; i < 9; i++) { float z = -2.5f + (i + .5f) * 5f / 9; k.Box(V(x + .004f * ((i * 5) % 3), .004f, z), V(.13f, .052f + .006f * ((i * 7) % 3), 5f / 9 - .008f), .012f); }
        var tr = AssetDatabase.LoadAssetAtPath<Material>(V12 + "Materials/V12_Trim_Corridor.mat"); Put(wc, "Kerb", Keep(k.Save("Kerb")), tr);
    }

    static void Chamber()
    {
        var rb = F("Rubble_1"); if (rb != null) { rb.gameObject.SetActive(false); EditorUtility.SetDirty(rb.gameObject); }      // a plain block that stood between the stand and the cage
        int n = 0; foreach (var d in room.GetComponentsInChildren<Transform>(true)) if (d.name.StartsWith("PillarDecor_")) { Off(d, r => r.name == "Ring" || r.name == "CoiledSnake" || r.name.StartsWith("Coil")); n++; } Debug.Log("[V13] pillars " + n);
    }

    /// <summary>The texts of the scripts win over old copies saved in the scene.</summary>
    static void Texts()
    {
        int n = 0; foreach (var ty in new[] { typeof(SnakeRoomQuests), typeof(ShieldTarget), typeof(SnakeRoomStage8), typeof(SalazarCage), typeof(SalazarIce), typeof(SalazarPuzzle), typeof(SalazarWheel), typeof(SalazarLever), typeof(SalazarAbyss), typeof(SalazarShieldGrab), typeof(SnakeRoomFreezable) })
        {
            string path = AssetDatabase.FindAssets(ty.Name + " t:MonoScript", new[] { "Assets/SnakeRoom" }).Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => p.EndsWith("/" + ty.Name + ".cs")); if (path == null) continue; string src = System.IO.File.ReadAllText(path);
            foreach (var c in room.GetComponentsInChildren(ty, true)) foreach (System.Text.RegularExpressions.Match x in System.Text.RegularExpressions.Regex.Matches(src, "public string (\\w+) = \"([^\"]*)\";")) { var f = ty.GetField(x.Groups[1].Value); if (f == null) continue; string v = x.Groups[2].Value; if ((string)f.GetValue(c) != v) { f.SetValue(c, v); n++; EditorUtility.SetDirty((UnityEngine.Object)c); } }
        }
        Debug.Log("[V13] texts updated: " + n);
    }
}
