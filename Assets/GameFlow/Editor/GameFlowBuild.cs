// GameFlowBuild.cs - architecture builders shared by the installers (editor only): halls, gates, torches, candles, beyond-the-gate.
using UnityEditor;
using UnityEngine;

public static class GameFlowBuild
{
    public class Mats
    {
        public Material stoneSide, stoneEnd, floor, ceiling, marble, flame, wax, door, runeGold, runeRed, shaft, mote, dark;
    }

    public class HallInfo
    {
        public Transform root, leafL, leafR;
        public float halfLen, opening;
    }

    public static Mats MakeMats(string prefix, Color tint, Color flameTint)
    {
        var m = new Mats();
        m.stoneSide = GameFlowKit.Lit(prefix + "_StoneSide", GameFlowKit.Tex("stone_a.png"), tint, new Vector2(5f, 2f), 0.15f);
        m.stoneEnd = GameFlowKit.Lit(prefix + "_StoneEnd", GameFlowKit.Tex("stone_b.png"), tint, new Vector2(3f, 2f), 0.15f);
        m.floor = GameFlowKit.Lit(prefix + "_Floor", GameFlowKit.Tex("chess_floor.png"), tint, new Vector2(3f, 3.5f), 0.45f);
        m.ceiling = GameFlowKit.Lit(prefix + "_Ceiling", GameFlowKit.Tex("ceiling_wood.png"), tint * 0.8f, new Vector2(4f, 4f), 0.2f);
        m.marble = GameFlowKit.Lit(prefix + "_Marble", GameFlowKit.Tex("marble_white.png"), tint, new Vector2(1f, 2f), 0.6f);
        m.door = GameFlowKit.Lit(prefix + "_Door", GameFlowKit.Tex("stone_c.png"), tint * 0.9f, new Vector2(1f, 2f), 0.2f);
        m.wax = GameFlowKit.Lit(prefix + "_Wax", GameFlowKit.Tex("marble_white.png"), new Color(0.95f, 0.88f, 0.72f), Vector2.one, 0.35f, new Color(0.25f, 0.18f, 0.08f));
        m.dark = GameFlowKit.Lit(prefix + "_Dark", GameFlowKit.Tex("stone_c.png"), new Color(0.12f, 0.12f, 0.15f), Vector2.one, 0.1f);
        m.flame = GameFlowKit.Glow(prefix + "_Flame", GameFlowKit.Tex("flame.png"), flameTint, false);
        m.shaft = GameFlowKit.Glow(prefix + "_Shaft", GameFlowKit.Tex("shaft.png"), new Color(1f, 0.85f, 0.55f, 0.4f), false);
        var rune = GameFlowKit.Load<Texture2D>("Assets/SnakeRoom/Generated/Stage6b/Stage6b_IceRune.png");
        var runeTex = rune != null ? (Texture)rune : GameFlowKit.Tex("glow.png");
        m.runeGold = GameFlowKit.Glow(prefix + "_RuneGold", runeTex, new Color(1f, 0.8f, 0.4f, 0.9f), false);
        m.runeRed = GameFlowKit.Glow(prefix + "_RuneRed", runeTex, new Color(1f, 0.22f, 0.15f, 1f), false);
        m.mote = GameFlowKit.Glow(prefix + "_Mote", GameFlowKit.Tex("glow.png"), Color.white, true);
        return m;
    }

    public static void Environment(Color ambient, Color fog, float density)
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = ambient;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = fog;
        RenderSettings.fogDensity = density;
        RenderSettings.skybox = null;
    }

    /// <summary>A stone room. Floor top is y = 0, z runs from -l/2 to +l/2 around `center`. gate = an opening in the far (+z) wall with two sliding stone leaves.</summary>
    public static HallInfo Hall(Transform parent, string name, Vector3 center, float w, float l, float h, Mats m, bool gate, float opening = 2.4f, bool runes = true)
    {
        var info = new HallInfo { halfLen = l * 0.5f, opening = opening };
        var r = GameFlowKit.Empty(name, parent, center);
        info.root = r;
        GameFlowKit.Box("Floor", r, new Vector3(0f, -0.1f, 0f), new Vector3(w, 0.2f, l), m.floor);
        GameFlowKit.Box("Ceiling", r, new Vector3(0f, h + 0.1f, 0f), new Vector3(w, 0.2f, l), m.ceiling);
        GameFlowKit.Box("WallL", r, new Vector3(-w / 2f - 0.15f, h / 2f, 0f), new Vector3(0.3f, h, l + 0.6f), m.stoneSide);
        GameFlowKit.Box("WallR", r, new Vector3(w / 2f + 0.15f, h / 2f, 0f), new Vector3(0.3f, h, l + 0.6f), m.stoneSide);
        GameFlowKit.Box("WallFront", r, new Vector3(0f, h / 2f, -l / 2f - 0.15f), new Vector3(w + 0.6f, h, 0.3f), m.stoneEnd);
        if (!gate)
        {
            GameFlowKit.Box("WallBack", r, new Vector3(0f, h / 2f, l / 2f + 0.15f), new Vector3(w + 0.6f, h, 0.3f), m.stoneEnd);
            return info;
        }
        const float gh = 4.2f;
        float side = (w - opening) / 2f + 0.3f;
        float sx = opening / 2f + side / 2f;
        float z = l / 2f + 0.15f;
        GameFlowKit.Box("WallBackL", r, new Vector3(-sx, h / 2f, z), new Vector3(side, h, 0.3f), m.stoneEnd);
        GameFlowKit.Box("WallBackR", r, new Vector3(sx, h / 2f, z), new Vector3(side, h, 0.3f), m.stoneEnd);
        GameFlowKit.Box("Lintel", r, new Vector3(0f, gh + (h - gh) / 2f, z), new Vector3(opening, h - gh, 0.3f), m.stoneEnd);
        // carved frame (marble) around the opening
        GameFlowKit.Box("FrameL", r, new Vector3(-opening / 2f - 0.25f, gh / 2f, l / 2f - 0.05f), new Vector3(0.5f, gh, 0.5f), m.marble);
        GameFlowKit.Box("FrameR", r, new Vector3(opening / 2f + 0.25f, gh / 2f, l / 2f - 0.05f), new Vector3(0.5f, gh, 0.5f), m.marble);
        GameFlowKit.Box("FrameTop", r, new Vector3(0f, gh + 0.25f, l / 2f - 0.05f), new Vector3(opening + 1.5f, 0.5f, 0.5f), m.marble);
        // the two sliding stone leaves (closed position: each covers half of the opening)
        info.leafL = Leaf("LeafL", r, new Vector3(-opening / 4f, gh / 2f, l / 2f - 0.2f), new Vector3(opening / 2f + 0.1f, gh, 0.2f), m, runes);
        info.leafR = Leaf("LeafR", r, new Vector3(opening / 4f, gh / 2f, l / 2f - 0.2f), new Vector3(opening / 2f + 0.1f, gh, 0.2f), m, runes);
        return info;
    }

    static Transform Leaf(string name, Transform parent, Vector3 pos, Vector3 size, Mats m, bool runes = true)
    {
        var leaf = GameFlowKit.Box(name, parent, pos, size, m.door, false);
        var t = leaf.transform;
        if (!runes) return t;
        // rune on the face (the leaf is scaled, so the rune is parented to an unscaled holder)
        var holder = GameFlowKit.Empty(name + "_Runes", parent, pos);
        holder.SetParent(t, true);
        holder.localScale = new Vector3(1f / size.x, 1f / size.y, 1f / size.z);
        holder.localPosition = new Vector3(0f, 0f, -0.55f);
        GameFlowKit.Quad("RuneGold", holder, new Vector3(0f, 0f, 0f), Vector3.zero, new Vector2(1.0f, 1.0f), m.runeGold);
        var red = GameFlowKit.Quad("RuneRed", holder, new Vector3(0f, 0f, -0.02f), Vector3.zero, new Vector2(1.0f, 1.0f), m.runeRed);
        red.SetActive(false);
        return t;
    }

    /// <summary>Red runes of both leaves (used by the lock animation).</summary>
    public static GameObject[] RedRunes(HallInfo info)
    {
        var list = new System.Collections.Generic.List<GameObject>();
        foreach (var leaf in new[] { info.leafL, info.leafR })
            if (leaf != null) { var r = FindDeep(leaf, "RuneRed"); if (r != null) list.Add(r.gameObject); }
        return list.ToArray();
    }

    public static Transform FindDeep(Transform t, string name)
    {
        if (t.name == name) return t;
        foreach (Transform c in t) { var f = FindDeep(c, name); if (f != null) return f; }
        return null;
    }

    /// <summary>A wall torch: dark bracket, crossed flame quads, optional flickering light.</summary>
    public static Light Torch(Transform parent, Vector3 pos, Mats m, float lightIntensity, Color lightColor)
    {
        var t = GameFlowKit.Empty("Torch", parent, pos);
        GameFlowKit.Box("Bracket", t, new Vector3(0f, -0.1f, 0f), new Vector3(0.08f, 0.5f, 0.08f), m.dark, false);
        var flame = GameFlowKit.Empty("Flame", t, new Vector3(0f, 0.28f, 0f));
        GameFlowKit.Quad("F1", flame, Vector3.zero, Vector3.zero, new Vector2(0.22f, 0.4f), m.flame);
        GameFlowKit.Quad("F2", flame, Vector3.zero, new Vector3(0f, 90f, 0f), new Vector2(0.22f, 0.4f), m.flame);
        var mm = t.gameObject.AddComponent<MagicMotion>();
        mm.bob = Vector3.zero; mm.flame = flame; mm.phase = pos.x * 0.31f + pos.z * 0.17f; mm.flameAmount = 0.18f;
        if (lightIntensity <= 0f) return null;
        var l = GameFlowKit.MakeLight("Light", t, new Vector3(0f, 0.35f, 0.3f), LightType.Point, lightColor, lightIntensity, 6.5f);
        mm.flickerLight = l; mm.flickerAmount = 0.12f;
        return l;
    }

    /// <summary>Torches on both side walls of a hall, every `step` metres. Returns the torch roots from the near end to the far end (left, right, left, ...).</summary>
    public static System.Collections.Generic.List<Transform> Torches(HallInfo hall, float w, float l, Mats m, float step, float lightEvery, float intensity, Color lightColor)
    {
        var list = new System.Collections.Generic.List<Transform>();
        int i = 0;
        for (float z = -l / 2f + step * 0.6f; z < l / 2f - 0.5f; z += step, i++)
        {
            bool light = (i % Mathf.Max(1, Mathf.RoundToInt(lightEvery / step))) == 0;
            Torch(hall.root, new Vector3(-w / 2f + 0.12f, 2.5f, z), m, light ? intensity : 0f, lightColor);
            list.Add(hall.root.GetChild(hall.root.childCount - 1));
            Torch(hall.root, new Vector3(w / 2f - 0.12f, 2.5f, z), m, 0f, lightColor);
            list.Add(hall.root.GetChild(hall.root.childCount - 1));
        }
        return list;
    }

    /// <summary>Pillars, ceiling ribs, carpet strip and moonlit windows, so that the walls are never bare. Pillars sit every `step` metres.</summary>
    public static void Detail(HallInfo hall, float w, float l, float h, Mats m, float step, Material carpet, Material windowMat, Material shaftMat)
    {
        var r = hall.root;
        for (float z = -l / 2f + step * 0.5f; z + step / 2f < l / 2f - 0.6f; z += step)
        {
            foreach (float sx in new[] { -1f, 1f })
            {
                GameFlowKit.Box("Pillar", r, new Vector3(sx * (w / 2f - 0.25f), h / 2f, z + step / 2f), new Vector3(0.5f, h, 0.5f), m.marble);
                GameFlowKit.Box("PillarBase", r, new Vector3(sx * (w / 2f - 0.3f), 0.2f, z + step / 2f), new Vector3(0.7f, 0.4f, 0.7f), m.stoneEnd);
                GameFlowKit.Box("PillarCap", r, new Vector3(sx * (w / 2f - 0.3f), h - 0.2f, z + step / 2f), new Vector3(0.7f, 0.4f, 0.7f), m.stoneEnd);
                // a tall window between two pillars, with a soft shaft of moonlight
                float wz = z;
                GameFlowKit.Quad("Window", r, new Vector3(sx * (w / 2f - 0.01f), 2.9f, wz), new Vector3(0f, sx * 90f, 0f), new Vector2(1.1f, 2.4f), windowMat);
                GameFlowKit.Quad("Shaft", r, new Vector3(sx * (w / 2f - 0.9f), 1.8f, wz), new Vector3(0f, sx * 90f, 0f), new Vector2(1.6f, 3.6f), shaftMat);
            }
            GameFlowKit.Box("Rib", r, new Vector3(0f, h - 0.18f, z + step / 2f), new Vector3(w, 0.36f, 0.45f), m.ceiling);
        }
        GameFlowKit.Quad("Carpet", r, new Vector3(0f, 0.012f, 0f), new Vector3(90f, 0f, 0f), new Vector2(1.6f, l), carpet);
    }

    /// <summary>Floating candles around `center` (they bob and flicker).</summary>
    public static Transform Candles(Transform parent, Vector3 center, int count, float r0, Mats m, float y0 = 2.0f)
    {
        var ring = GameFlowKit.Empty("CandleRing", parent, center);
        for (int i = 0; i < count; i++)
        {
            float ang = (i * (360f / count) + (i % 3) * 5f) * Mathf.Deg2Rad;
            float r = r0 + (i % 3) * 0.6f;
            float y = y0 + ((i * 7) % 9) * 0.16f;
            var c = GameFlowKit.Empty("Candle" + i, ring, new Vector3(Mathf.Sin(ang) * r, y, Mathf.Cos(ang) * r));
            var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.name = "Wax";
            body.transform.SetParent(c, false);
            body.transform.localScale = new Vector3(0.07f, 0.11f, 0.07f);
            body.GetComponent<MeshRenderer>().sharedMaterial = m.wax;
            body.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var flame = GameFlowKit.Empty("Flame", c, new Vector3(0f, 0.2f, 0f));
            GameFlowKit.Quad("F1", flame, Vector3.zero, Vector3.zero, new Vector2(0.10f, 0.18f), m.flame);
            GameFlowKit.Quad("F2", flame, Vector3.zero, new Vector3(0f, 90f, 0f), new Vector2(0.10f, 0.18f), m.flame);
            var mm = c.gameObject.AddComponent<MagicMotion>();
            mm.bob = new Vector3(0f, 0.05f, 0f); mm.bobSpeed = 0.35f + 0.08f * (i % 4); mm.phase = i * 0.37f; mm.flame = flame;
        }
        return ring;
    }

    /// <summary>The world outside the gate: floor, invisible walls, a far backdrop. dawn = bright sunrise, otherwise a dark glow.</summary>
    public static Transform Beyond(Transform parent, Vector3 pos, float w, float len, Mats m, bool dawn)
    {
        var r = GameFlowKit.Empty("Beyond", parent, pos);
        var grass = GameFlowKit.Lit("GF_Outside_Ground", GameFlowKit.Tex("stone_c.png"), dawn ? new Color(0.9f, 0.75f, 0.6f) : new Color(0.15f, 0.12f, 0.2f), new Vector2(3f, 5f), 0.2f);
        GameFlowKit.Box("Ground", r, new Vector3(0f, -0.1f, len / 2f), new Vector3(w, 0.2f, len), grass);
        foreach (float x in new[] { -w / 2f, w / 2f })
            GameFlowKit.Box("InvisibleWall", r, new Vector3(x, 2f, len / 2f), new Vector3(0.3f, 4f, len), grass).GetComponent<MeshRenderer>().enabled = false;
        GameFlowKit.Box("InvisibleEnd", r, new Vector3(0f, 2f, len), new Vector3(w, 4f, 0.3f), grass).GetComponent<MeshRenderer>().enabled = false;
        Texture2D sky = dawn ? DawnTexture() : GameFlowKit.Tex("glow.png");
        var skyMat = GameFlowKit.Unlit(dawn ? "GF_Dawn" : "GF_NightBackdrop", sky, dawn ? Color.white : new Color(0.12f, 0.08f, 0.2f));
        var backdrop = GameFlowKit.Quad("Backdrop", r, new Vector3(0f, 14f, len + 28f), Vector3.zero, new Vector2(140f, 60f), skyMat);
        backdrop.name = "Backdrop";
        return r;
    }

    public static Texture2D DawnTexture()
    {
        const string path = GameFlowKit.Dir + "/Textures/Dawn.png";
        GameFlowKit.EnsureFolder(GameFlowKit.Dir + "/Textures");
        var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (existing != null) return existing;
        var tex = new Texture2D(4, 256, TextureFormat.RGB24, false);
        for (int y = 0; y < 256; y++)
        {
            float v = y / 255f;                                   // 0 = bottom (horizon), 1 = top
            Color horizon = new Color(1f, 0.93f, 0.72f), mid = new Color(1f, 0.68f, 0.5f), top = new Color(0.52f, 0.6f, 0.92f);
            Color c = v < 0.35f ? Color.Lerp(horizon, mid, v / 0.35f) : Color.Lerp(mid, top, (v - 0.35f) / 0.65f);
            for (int x = 0; x < 4; x++) tex.SetPixel(x, y, c);
        }
        tex.Apply();
        System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.mipmapEnabled = false;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    /// <summary>The Deathly Hallows sign built from glowing gold LINES (no texture, no filled surface): an equilateral triangle, the circle
    /// inside it (touching the three sides) and a vertical line from the apex to the middle of the base. The parent must lie flat
    /// (rotated 90 degrees around X); everything between the lines stays see-through.</summary>
    public static void HallowsSign(Transform parent, float R)
    {
        var core = GameFlowKit.Glow("GF_Open_HallowsLine", null, new Color(1f, 0.9f, 0.62f, 1f), true);
        var halo = GameFlowKit.Glow("GF_Open_HallowsHalo", null, new Color(1f, 0.66f, 0.26f, 0.2f), true);
        core.SetFloat("_Cull", 0f); halo.SetFloat("_Cull", 0f);
        EditorUtility.SetDirty(core); EditorUtility.SetDirty(halo);
        float k = Mathf.Sqrt(3f) / 2f;
        var a = new Vector3(0f, R, 0f); var b = new Vector3(-R * k, -R * 0.5f, 0f); var c = new Vector3(R * k, -R * 0.5f, 0f);
        var triangle = new[] { a, b, c };
        var circle = new Vector3[72];
        for (int i = 0; i < circle.Length; i++)
        {
            float ang = i * Mathf.PI * 2f / circle.Length;
            circle[i] = new Vector3(Mathf.Cos(ang) * R * 0.5f, Mathf.Sin(ang) * R * 0.5f, 0f);   // the incircle: radius = R / 2, centre = centre of the triangle
        }
        var line = new[] { a, new Vector3(0f, -R * 0.5f, 0f) };
        var haloRoot = GameFlowKit.Empty("Halo", parent, Vector3.zero);
        var coreRoot = GameFlowKit.Empty("Lines", parent, new Vector3(0f, 0f, -0.002f));
        DrawLine(haloRoot, "Triangle", triangle, true, halo, 0.18f);
        DrawLine(haloRoot, "Circle", circle, true, halo, 0.18f);
        DrawLine(haloRoot, "Line", line, false, halo, 0.18f);
        DrawLine(coreRoot, "Triangle", triangle, true, core, 0.05f);
        DrawLine(coreRoot, "Circle", circle, true, core, 0.05f);
        DrawLine(coreRoot, "Line", line, false, core, 0.05f);
    }

    static void DrawLine(Transform parent, string name, Vector3[] pts, bool loop, Material mat, float width)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = false;
        lr.loop = loop;
        lr.positionCount = pts.Length;
        lr.SetPositions(pts);
        lr.widthMultiplier = width;
        lr.numCornerVertices = 4;
        lr.numCapVertices = 4;
        lr.alignment = LineAlignment.TransformZ;
        lr.textureMode = LineTextureMode.Stretch;
        lr.sharedMaterial = mat;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        lr.startColor = lr.endColor = Color.white;
    }

    static float SegDist(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        return (p - (a + ab * t)).magnitude;
    }

    /// <summary>The XR rig, the interaction manager and the UI event system.</summary>
    public static void PlayerAndPlumbing(Vector3 pos)
    {
        var rig = GameFlowKit.Load<GameObject>(GameFlowKit.RigPrefab);
        if (rig != null)
        {
            var r = (GameObject)PrefabUtility.InstantiatePrefab(rig);
            r.transform.position = pos;
            r.transform.rotation = Quaternion.identity;
        }
        new GameObject("XR Interaction Manager", typeof(UnityEngine.XR.Interaction.Toolkit.XRInteractionManager));
        new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.XR.Interaction.Toolkit.UI.XRUIInputModule));
    }
}
