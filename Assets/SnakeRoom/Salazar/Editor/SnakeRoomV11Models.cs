using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// V11 mesh builders (real geometry made by code, the way the reference project makes its models with scripts): chamfered boxes, turned (lathe) shapes, toothed gears and rings.
/// All meshes are written once to Assets/SnakeRoom/V11/Meshes (never overwritten: the name contains the size they were made for) and re-used.
/// They are built in the UNIT space of Unity's own cube / cylinder (cube: -0.5..0.5, cylinder: radius 0.5, height -1..1) and sized with the object's scale in metres, so
/// a bevel or a tooth has the same real size (in metres) whatever the scale of the object is.
/// </summary>
public static class SnakeRoomV11Models
{
    public const string MeshDir = "Assets/SnakeRoom/V11/Meshes";
    public const string Prefix = "V11_";

    static void EnsureDir()
    {
        if (!AssetDatabase.IsValidFolder("Assets/SnakeRoom/V11")) AssetDatabase.CreateFolder("Assets/SnakeRoom", "V11");
        if (!AssetDatabase.IsValidFolder(MeshDir)) AssetDatabase.CreateFolder("Assets/SnakeRoom/V11", "Meshes");
    }

    public static Mesh LoadOrCreate(string name, System.Func<Mesh> build)
    {
        EnsureDir();
        string path = MeshDir + "/" + name + ".asset";
        var m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (m != null) return m;
        m = build();
        if (m == null) return null;
        m.name = name;
        AssetDatabase.CreateAsset(m, path);
        return AssetDatabase.LoadAssetAtPath<Mesh>(path);
    }

    // ------------------------------------------------------------------ builder helper

    sealed class B
    {
        public List<Vector3> v = new List<Vector3>(); public List<Vector3> n = new List<Vector3>(); public List<Vector2> uv = new List<Vector2>(); public List<int> t = new List<int>();

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 nrm, Vector2 ua, Vector2 ub, Vector2 uc)
        {
            int s = v.Count;
            v.Add(a); v.Add(b); v.Add(c); n.Add(nrm); n.Add(nrm); n.Add(nrm); uv.Add(ua); uv.Add(ub); uv.Add(uc);
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), nrm) >= 0f) { t.Add(s); t.Add(s + 1); t.Add(s + 2); } else { t.Add(s); t.Add(s + 2); t.Add(s + 1); }
        }

        // smooth-shaded triangle (per-vertex normals); winding fixed by the average normal
        public void TriS(Vector3 a, Vector3 b, Vector3 c, Vector3 na, Vector3 nb, Vector3 nc, Vector2 ua, Vector2 ub, Vector2 uc)
        {
            int s = v.Count;
            v.Add(a); v.Add(b); v.Add(c); n.Add(na); n.Add(nb); n.Add(nc); uv.Add(ua); uv.Add(ub); uv.Add(uc);
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), na + nb + nc) >= 0f) { t.Add(s); t.Add(s + 1); t.Add(s + 2); } else { t.Add(s); t.Add(s + 2); t.Add(s + 1); }
        }

        public Mesh Done()
        {
            var m = new Mesh();
            if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }
    }

    // ------------------------------------------------------------------ chamfered box (unit cube space)

    /// <summary>A unit cube whose edges and corners are cut at 45 degrees. size = the object's scale in metres, bevel = the chamfer in metres.</summary>
    public static Mesh BevelBox(Vector3 size, float bevelM)
    {
        float hx = Mathf.Clamp(bevelM / Mathf.Max(size.x, 1e-4f), 0.002f, 0.45f), hy = Mathf.Clamp(bevelM / Mathf.Max(size.y, 1e-4f), 0.002f, 0.45f), hz = Mathf.Clamp(bevelM / Mathf.Max(size.z, 1e-4f), 0.002f, 0.45f);
        float[] h = { hx, hy, hz };
        var b = new B();
        // main faces
        for (int a = 0; a < 3; a++)
            for (int s = -1; s <= 1; s += 2)
            {
                int p = (a + 1) % 3, q = (a + 2) % 3;
                Vector3 nrm = Axis(a) * s;
                float ep = 0.5f - h[p], eq = 0.5f - h[q];
                Vector3 c00 = P(a, s * 0.5f, p, -ep, q, -eq), c10 = P(a, s * 0.5f, p, ep, q, -eq), c11 = P(a, s * 0.5f, p, ep, q, eq), c01 = P(a, s * 0.5f, p, -ep, q, eq);
                b.Tri(c00, c10, c11, nrm, new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1));
                b.Tri(c00, c11, c01, nrm, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 1));
            }
        // edge chamfers
        for (int a = 0; a < 3; a++)
        {
            int bb = (a + 1) % 3, c = (a + 2) % 3;
            for (int sa = -1; sa <= 1; sa += 2)
                for (int sb = -1; sb <= 1; sb += 2)
                {
                    Vector3 nrm = (Axis(a) * (sa / h[a]) + Axis(bb) * (sb / h[bb])).normalized;
                    float ec = 0.5f - h[c];
                    Vector3 p0 = P(a, sa * 0.5f, bb, sb * (0.5f - h[bb]), c, -ec), p1 = P(a, sa * 0.5f, bb, sb * (0.5f - h[bb]), c, ec);
                    Vector3 p2 = P(a, sa * (0.5f - h[a]), bb, sb * 0.5f, c, ec), p3 = P(a, sa * (0.5f - h[a]), bb, sb * 0.5f, c, -ec);
                    b.Tri(p0, p1, p2, nrm, new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1));
                    b.Tri(p0, p2, p3, nrm, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 1));
                }
        }
        // corner triangles
        for (int sx = -1; sx <= 1; sx += 2)
            for (int sy = -1; sy <= 1; sy += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    Vector3 nrm = new Vector3(sx / hx, sy / hy, sz / hz).normalized;
                    var a0 = new Vector3(sx * 0.5f, sy * (0.5f - hy), sz * (0.5f - hz));
                    var a1 = new Vector3(sx * (0.5f - hx), sy * 0.5f, sz * (0.5f - hz));
                    var a2 = new Vector3(sx * (0.5f - hx), sy * (0.5f - hy), sz * 0.5f);
                    b.Tri(a0, a1, a2, nrm, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1));
                }
        return b.Done();
    }

    static Vector3 Axis(int i) { return i == 0 ? Vector3.right : (i == 1 ? Vector3.up : Vector3.forward); }
    static Vector3 P(int a, float va, int b, float vb, int c, float vc) { var r = Vector3.zero; r[a] = va; r[b] = vb; r[c] = vc; return r; }

    // ------------------------------------------------------------------ turned (lathe) shape (unit cylinder space)

    /// <summary>
    /// Revolves a profile (x = radius multiplier in unit space where 0.5 is the full cylinder radius, y = height in unit space -1..1). The profile must start on the axis at the bottom, go out along the bottom,
    /// up the side(s) and come back to the axis at the top. Every profile edge is a hard-shaded band, so each step and chamfer catches the light.
    /// </summary>
    public static Mesh Turned(List<Vector2> prof, int seg)
    {
        var b = new B();
        float cum = 0f;
        for (int i = 0; i + 1 < prof.Count; i++)
        {
            Vector2 p0 = prof[i], p1 = prof[i + 1];
            Vector2 e = p1 - p0;
            float len = e.magnitude;
            if (len < 1e-5f) continue;
            Vector2 nn = new Vector2(e.y, -e.x) / len;               // outward for bottom -> top travel
            for (int j = 0; j < seg; j++)
            {
                float a0 = j * Mathf.PI * 2f / seg, a1 = (j + 1) * Mathf.PI * 2f / seg;
                Vector3 q00 = Rev(p0, a0), q01 = Rev(p0, a1), q10 = Rev(p1, a0), q11 = Rev(p1, a1);
                Vector3 n0 = new Vector3(nn.x * Mathf.Cos(a0), nn.y, nn.x * Mathf.Sin(a0)).normalized, n1 = new Vector3(nn.x * Mathf.Cos(a1), nn.y, nn.x * Mathf.Sin(a1)).normalized;
                float u0 = j / (float)seg * 3f, u1 = (j + 1) / (float)seg * 3f;
                b.TriS(q00, q01, q11, n0, n1, n1, new Vector2(u0, cum), new Vector2(u1, cum), new Vector2(u1, cum + len));
                b.TriS(q00, q11, q10, n0, n1, n0, new Vector2(u0, cum), new Vector2(u1, cum + len), new Vector2(u0, cum + len));
            }
            cum += len;
        }
        return b.Done();
    }

    static Vector3 Rev(Vector2 p, float a) { return new Vector3(p.x * Mathf.Cos(a), p.y, p.x * Mathf.Sin(a)); }

    /// <summary>A cylinder with chamfered top and bottom rims. size = object scale in metres.</summary>
    public static List<Vector2> ChamferProfile(Vector3 size, float chamferM)
    {
        float cx = Mathf.Clamp(chamferM / Mathf.Max(size.x, 1e-4f), 0.01f, 0.25f);           // unit radius is 0.5 for world radius size.x/2*... (0.5 * size.x metres)
        float cy = Mathf.Clamp(chamferM / Mathf.Max(size.y, 1e-4f), 0.01f, 0.45f);
        return new List<Vector2> { new Vector2(0, -1), new Vector2(0.5f - cx, -1), new Vector2(0.5f, -1 + cy), new Vector2(0.5f, 1 - cy), new Vector2(0.5f - cx, 1), new Vector2(0, 1) };
    }

    /// <summary>Profile given in fractions: each entry = (t along the height 0..1, radius as a multiple of the full radius). Entry 0 must have radius 0 (bottom centre), the last radius 0 (top centre).</summary>
    public static List<Vector2> FromFractions(float[,] tr)
    {
        var l = new List<Vector2>();
        for (int i = 0; i < tr.GetLength(0); i++) l.Add(new Vector2(0.5f * tr[i, 1], -1f + 2f * tr[i, 0]));
        return l;
    }

    /// <summary>Baluster / turned post: foot ring, vase, knuckle, vase, neck ring.</summary>
    public static readonly float[,] Baluster =
    {
        { 0.00f, 0.00f }, { 0.00f, 0.92f }, { 0.03f, 0.92f }, { 0.05f, 1.08f }, { 0.09f, 1.08f }, { 0.11f, 0.70f }, { 0.26f, 0.62f }, { 0.36f, 0.85f }, { 0.44f, 1.02f }, { 0.48f, 1.12f }, { 0.52f, 1.12f },
        { 0.56f, 1.02f }, { 0.64f, 0.85f }, { 0.74f, 0.62f }, { 0.89f, 0.70f }, { 0.91f, 1.08f }, { 0.95f, 1.08f }, { 0.97f, 0.92f }, { 1.00f, 0.92f }, { 1.00f, 0.00f }
    };

    /// <summary>Wrought-iron bar: plain rod with a ring collar at each end and a knuckle in the middle.</summary>
    public static readonly float[,] Bar =
    {
        { 0.00f, 0.00f }, { 0.00f, 1.9f }, { 0.04f, 1.9f }, { 0.04f, 1.15f }, { 0.47f, 1.0f }, { 0.47f, 1.9f }, { 0.53f, 1.9f }, { 0.53f, 1.0f }, { 0.96f, 1.15f }, { 0.96f, 1.9f }, { 1.00f, 1.9f }, { 1.00f, 0.00f }
    };

    /// <summary>Footed plinth (cage / crystal / lock stand foot).</summary>
    public static readonly float[,] Foot =
    {
        { 0.00f, 0.00f }, { 0.00f, 1.00f }, { 0.20f, 1.00f }, { 0.20f, 0.86f }, { 0.50f, 0.62f }, { 0.78f, 0.52f }, { 1.00f, 0.50f }, { 1.00f, 0.00f }
    };

    /// <summary>A shallow dish (cup that holds a crystal).</summary>
    public static readonly float[,] Dish =
    {
        { 0.00f, 0.00f }, { 0.00f, 0.50f }, { 0.20f, 0.70f }, { 0.60f, 1.00f }, { 0.78f, 1.00f }, { 0.78f, 0.80f }, { 0.64f, 0.45f }, { 0.32f, 0.40f }, { 0.00f, 0.46f }, { 0.00f, 0.00f }
    };

    // ------------------------------------------------------------------ gothic column (profile in metres, converted for the object's own scale)

    /// <summary>Base plinth with steps, slightly swollen shaft, neck ring, flared capital and square-ish abacus ring. sizeX = object scale x (diameter in metres / 1), sizeY = object scale y (half height in metres).</summary>
    public static Mesh Column(float sx, float sy)
    {
        float H = 2f * sy, R = 0.5f * sx;                     // total height and shaft radius in metres
        float baseH = Mathf.Min(0.42f, H * 0.12f), capH = Mathf.Min(0.55f, H * 0.14f);
        float k = R / 0.35f;                                   // everything below was drawn for R = 0.35 m
        var pm = new List<Vector2>
        {
            new Vector2(0f, 0f), new Vector2(0.52f * k, 0f), new Vector2(0.52f * k, baseH * 0.40f), new Vector2(0.46f * k, baseH * 0.52f), new Vector2(0.46f * k, baseH * 0.72f), new Vector2(0.40f * k, baseH * 0.82f),
            new Vector2(0.38f * k, baseH), new Vector2(R * 1.02f, baseH + 0.03f), new Vector2(R * 1.04f, H * 0.5f), new Vector2(R, H - capH - 0.06f), new Vector2(R * 1.12f, H - capH - 0.05f), new Vector2(R * 1.12f, H - capH - 0.01f),
            new Vector2(R * 1.0f, H - capH), new Vector2(R * 1.30f, H - capH * 0.62f), new Vector2(R * 1.52f, H - capH * 0.30f), new Vector2(R * 1.52f, H - capH * 0.12f), new Vector2(R * 1.62f, H - capH * 0.12f), new Vector2(R * 1.62f, H), new Vector2(0f, H)
        };
        var up = new List<Vector2>();
        foreach (var p in pm) up.Add(new Vector2(p.x / sx, p.y / sy - 1f));
        return Turned(up, 32);
    }

    // ------------------------------------------------------------------ toothed gear / ring (unit cylinder space)

    /// <summary>
    /// A flat gear (or plain disc / ring) in the unit cylinder: radius up to 0.5, height -1..1. teeth = 0 gives a plain circle. rInUnit = 0 gives a solid disc, otherwise a ring with a hole.
    /// toothDepthUnit = depth of a tooth in unit radius (the tips stay at 0.5).
    /// </summary>
    public static Mesh Gear(int teeth, float rInUnit, float toothDepthUnit)
    {
        var outline = new List<Vector2>();
        float tip = 0.5f, root = 0.5f - (teeth > 0 ? toothDepthUnit : 0f);
        if (teeth <= 0)
        {
            for (int i = 0; i < 48; i++) { float a = i * Mathf.PI * 2f / 48f; outline.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * root); }
        }
        else
        {
            float w = Mathf.PI * 2f / teeth;
            float[] f = { 0.00f, 0.14f, 0.46f, 0.60f };
            float[] r = { root, tip, tip, root };
            for (int i = 0; i < teeth; i++)
                for (int k = 0; k < 4; k++) { float a = (i + f[k]) * w; outline.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r[k]); }
        }
        var b = new B();
        int M = outline.Count;
        for (int i = 0; i < M; i++)
        {
            Vector2 a = outline[i], c = outline[(i + 1) % M];
            Vector3 a3 = new Vector3(a.x, 0, a.y), c3 = new Vector3(c.x, 0, c.y);
            Vector2 e = c - a; Vector3 sideN = new Vector3(e.y, 0, -e.x).normalized;
            b.Tri(a3 + Vector3.up, c3 + Vector3.up, c3 - Vector3.up, sideN, new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
            b.Tri(a3 + Vector3.up, c3 - Vector3.up, a3 - Vector3.up, sideN, new Vector2(0, 1), new Vector2(1, 0), new Vector2(0, 0));
            Vector3 ai = rInUnit > 0f ? new Vector3(a.normalized.x, 0, a.normalized.y) * rInUnit : Vector3.zero;
            Vector3 ci = rInUnit > 0f ? new Vector3(c.normalized.x, 0, c.normalized.y) * rInUnit : Vector3.zero;
            Vector2 ua = a + Vector2.one * 0.5f, uc = c + Vector2.one * 0.5f, uai = new Vector2(ai.x, ai.z) + Vector2.one * 0.5f, uci = new Vector2(ci.x, ci.z) + Vector2.one * 0.5f;
            foreach (float y in new[] { 1f, -1f })
            {
                Vector3 up = new Vector3(0, y, 0);
                if (rInUnit > 0f)
                {
                    b.Tri(a3 + up, c3 + up, ci + up, up, ua, uc, uci);
                    b.Tri(a3 + up, ci + up, ai + up, up, ua, uci, uai);
                }
                else b.Tri(a3 + up, c3 + up, up, up, ua, uc, Vector2.one * 0.5f);
            }
            if (rInUnit > 0f)
            {
                Vector3 inN = -new Vector3(a.normalized.x, 0, a.normalized.y);
                b.Tri(ai + Vector3.up, ci + Vector3.up, ci - Vector3.up, inN, new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
                b.Tri(ai + Vector3.up, ci - Vector3.up, ai - Vector3.up, inN, new Vector2(0, 1), new Vector2(1, 0), new Vector2(0, 0));
            }
        }
        return b.Done();
    }

    // ------------------------------------------------------------------ torch (real size, own object)

    /// <summary>An old iron wall torch in metres: spike, stem with wrapped bands, flared cup with a dark bowl. Fitted to the original torch body (yMin..yMax, rMax).</summary>
    public static Mesh Torch(float yMin, float yMax, float rMax)
    {
        float H = Mathf.Max(0.3f, yMax - yMin);
        float cupR = Mathf.Clamp(rMax * 1.15f, 0.05f, 0.16f), stemR = Mathf.Clamp(rMax * 0.45f, 0.012f, 0.03f);
        System.Func<float, float> Y = t => yMin + H * t;
        var p = new List<Vector2>
        {
            new Vector2(0f, Y(0f)), new Vector2(stemR * 0.55f, Y(0.02f)), new Vector2(stemR, Y(0.10f)), new Vector2(stemR * 1.0f, Y(0.28f)),
            new Vector2(stemR * 1.7f, Y(0.29f)), new Vector2(stemR * 1.7f, Y(0.33f)), new Vector2(stemR, Y(0.34f)), new Vector2(stemR, Y(0.40f)),
            new Vector2(stemR * 1.7f, Y(0.41f)), new Vector2(stemR * 1.7f, Y(0.45f)), new Vector2(stemR, Y(0.46f)), new Vector2(stemR, Y(0.62f)),
            new Vector2(stemR * 2.2f, Y(0.64f)), new Vector2(stemR * 2.2f, Y(0.68f)), new Vector2(stemR * 1.2f, Y(0.70f)),
            new Vector2(cupR * 0.78f, Y(0.80f)), new Vector2(cupR, Y(0.93f)), new Vector2(cupR * 1.06f, Y(0.97f)), new Vector2(cupR * 1.06f, Y(1.0f)),
            new Vector2(cupR * 0.82f, Y(1.0f)), new Vector2(cupR * 0.74f, Y(0.93f)), new Vector2(0f, Y(0.90f))
        };
        return Turned(p, 20);
    }
}
