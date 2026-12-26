using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>V12 mesh builder: Gothic parts as light geometry (pointed ribs, vaults, clustered columns, bookshelves, cloth). Room coordinates, metres.</summary>
public class V12Mesh
{
    public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
    public readonly List<Vector2> uv = new List<Vector2>();
    public readonly List<Color> c = new List<Color>();
    public readonly List<int> t = new List<int>();
    public Color col = Color.white;

    int Add(Vector3 p, Vector3 nn, Vector2 u) { v.Add(p); n.Add(nn); uv.Add(u); c.Add(col); return v.Count - 1; }

    /// <summary>Quad a-b-c-d; it is wound so that it faces 'face'.</summary>
    public void Quad(Vector3 a, Vector3 b, Vector3 cc, Vector3 d, Vector3 face) { Quad(a, b, cc, d, face, face, face, face); }

    public void Quad(Vector3 a, Vector3 b, Vector3 cc, Vector3 d, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd)
    {
        Vector3 g = Vector3.Cross(b - a, cc - a); if (g.sqrMagnitude < 1e-14f) g = Vector3.Cross(cc - a, d - a);
        int i = Add(a, na.normalized, new Vector2(0, 0)); Add(b, nb.normalized, new Vector2(1, 0)); Add(cc, nc.normalized, new Vector2(1, 1)); Add(d, nd.normalized, new Vector2(0, 1));
        if (Vector3.Dot(g, na + nb + nc + nd) >= 0) { t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3); }
        else { t.Add(i); t.Add(i + 2); t.Add(i + 1); t.Add(i); t.Add(i + 3); t.Add(i + 2); }
    }

    public void Box(Vector3 ce, Vector3 s) { Box(ce, s, Quaternion.identity); }

    public void Box(Vector3 ce, Vector3 s, Quaternion q)
    {
        Vector3 x = q * Vector3.right * s.x * .5f, y = q * Vector3.up * s.y * .5f, z = q * Vector3.forward * s.z * .5f;
        Quad(ce + x - y - z, ce + x + y - z, ce + x + y + z, ce + x - y + z, x); Quad(ce - x - y - z, ce - x + y - z, ce - x + y + z, ce - x - y + z, -x);
        Quad(ce + y - x - z, ce + y + x - z, ce + y + x + z, ce + y - x + z, y); Quad(ce - y - x - z, ce - y + x - z, ce - y + x + z, ce - y - x + z, -y);
        Quad(ce + z - x - y, ce + z + x - y, ce + z + x + y, ce + z - x + y, z); Quad(ce - z - x - y, ce - z + x - y, ce - z + x + y, ce - z - x + y, -z);
    }

    /// <summary>Turned shape: prof = (radius, height) from bottom to top.</summary>
    public void Lathe(Vector3 o, float[] prof, int seg)
    {
        for (int k = 0; k + 3 < prof.Length; k += 2)
        {
            float r0 = prof[k], y0 = prof[k + 1], r1 = prof[k + 2], y1 = prof[k + 3];
            float sl = Mathf.Atan2(r0 - r1, y1 - y0);
            for (int i = 0; i < seg; i++)
            {
                float a = i * Mathf.PI * 2 / seg, b = (i + 1) * Mathf.PI * 2 / seg;
                Vector3 da = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), db = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b));
                Vector3 na = da * Mathf.Cos(sl) + Vector3.up * Mathf.Sin(sl), nb = db * Mathf.Cos(sl) + Vector3.up * Mathf.Sin(sl);
                Quad(o + da * r0 + Vector3.up * y0, o + db * r0 + Vector3.up * y0, o + db * r1 + Vector3.up * y1, o + da * r1 + Vector3.up * y1, na, nb, nb, na);
            }
        }
    }

    public static void Curve(float a, float h, float th, out float x, out float y) { x = a * Mathf.Cos(th); y = h * (Mathf.Sin(th) * .66f + .34f * th / (Mathf.PI * .5f)); }

    /// <summary>One side after the other of a pointed arch: x from +a over the apex to -a.</summary>
    public static List<Vector2> Arch(float a, float h, int half)
    {
        var l = new List<Vector2>();
        for (int i = 0; i <= half; i++) { float x, y; Curve(a, h, Mathf.PI * .5f * i / half, out x, out y); l.Add(new Vector2(x, y)); }
        for (int i = half - 1; i >= 0; i--) l.Add(new Vector2(-l[i].x, l[i].y));
        return l;
    }

    /// <summary>Sweeps a moulded rib along a path. inward = towards the room (where the moulding shows), side = across the rib.</summary>
    public void Rib(List<Vector3> path, List<Vector3> inward, Vector3 side, float width, float depth)
    {
        // half profile: (across, depth into the room): a chamfered rib with a roll on its nose
        float w = width * .5f;
        var p = new[] { new Vector2(-w, -.02f), new Vector2(-w, depth * .35f), new Vector2(-w * .55f, depth * .55f), new Vector2(-w * .5f, depth * .8f), new Vector2(-w * .22f, depth), new Vector2(w * .22f, depth), new Vector2(w * .5f, depth * .8f), new Vector2(w * .55f, depth * .55f), new Vector2(w, depth * .35f), new Vector2(w, -.02f) };
        for (int i = 0; i + 1 < path.Count; i++)
            for (int k = 0; k + 1 < p.Length; k++)
            {
                Vector3 s0 = Side(path, i, inward[i], side), s1 = Side(path, i + 1, inward[i + 1], side);
                Vector2 e = p[k + 1] - p[k]; Vector2 en = new Vector2(-e.y, e.x);
                Vector3 n0 = s0 * en.x + inward[i] * en.y, n1 = s1 * en.x + inward[i + 1] * en.y;
                Quad(path[i] + s0 * p[k].x + inward[i] * p[k].y, path[i] + s0 * p[k + 1].x + inward[i] * p[k + 1].y, path[i + 1] + s1 * p[k + 1].x + inward[i + 1] * p[k + 1].y, path[i + 1] + s1 * p[k].x + inward[i + 1] * p[k].y, n0, n0, n1, n1);
            }
    }

    static Vector3 Side(List<Vector3> path, int i, Vector3 inn, Vector3 hint)
    {
        Vector3 d = path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)];
        Vector3 s = Vector3.Cross(d, inn).normalized; return Vector3.Dot(s, hint) < 0 ? -s : s;
    }

    /// <summary>Pointed arch rib. centre = middle of the springing line, across = unit vector along the span, zShift = how far it wanders along 'along' (diagonal vault ribs).</summary>
    public void ArchRib(Vector3 centre, Vector3 across, Vector3 along, float a, float h, float width, float depth, float zShift, int half)
    {
        var path = new List<Vector3>(); var inn = new List<Vector3>(); var pts = Arch(a, h, half);
        for (int i = 0; i < pts.Count; i++)
        {
            path.Add(centre + across * pts[i].x + Vector3.up * pts[i].y + along * (zShift * (pts[i].x / a)));
            Vector2 d = pts[Mathf.Min(i + 1, pts.Count - 1)] - pts[Mathf.Max(i - 1, 0)];
            Vector2 nn = new Vector2(-d.y, d.x).normalized; if (nn.y > 0 || (Mathf.Abs(nn.y) < .02f && nn.x * pts[i].x > 0)) nn = -nn;
            inn.Add((across * nn.x + Vector3.up * nn.y).normalized);
        }
        Rib(path, inn, along, width, depth);
    }

    /// <summary>Pointed barrel vault seen from below, with its two end walls (above the springing line).</summary>
    public void Vault(Vector3 c0, Vector3 across, Vector3 along, float len, float a, float h, int half, bool ends)
    {
        var p = Arch(a, h, half);
        for (int i = 0; i + 1 < p.Count; i++)
        {
            Vector3 p0 = c0 + across * p[i].x + Vector3.up * p[i].y, p1 = c0 + across * p[i + 1].x + Vector3.up * p[i + 1].y;
            Vector3 mid = c0 + Vector3.up * (h * .2f);
            Vector3 e = p1 - p0, nn = Vector3.Cross(e, along).normalized; if (Vector3.Dot(nn, mid - p0) < 0) nn = -nn;
            Quad(p0, p1, p1 + along * len, p0 + along * len, nn);
            if (ends)
            {
                Quad(p0, p1, new Vector3(p1.x, c0.y, p1.z), new Vector3(p0.x, c0.y, p0.z), along);
                Vector3 l = along * len; Quad(p0 + l, p1 + l, new Vector3(p1.x, c0.y, p1.z) + l, new Vector3(p0.x, c0.y, p0.z) + l, -along);
            }
        }
    }

    /// <summary>Column: square plinth, turned base, main shaft with four thin shafts, leafy flare, square abacus.</summary>
    public void Column(Vector3 o, float r, float h, bool cluster, int seg)
    {
        float k = r / .5f;
        Box(o + Vector3.up * .11f * k, new Vector3(r * 2.7f, .22f * k, r * 2.7f)); Box(o + Vector3.up * .27f * k, new Vector3(r * 2.45f, .1f * k, r * 2.45f));
        float s = cluster ? r * .74f : r * .86f;
        Lathe(o, new[] { r * 1.2f, .32f * k, r * 1.24f, .38f * k, r * 1.18f, .45f * k, r * 1.0f, .5f * k, r * 1.02f, .56f * k, s, .64f * k, s * .98f, h - .72f * k, s * 1.12f, h - .7f * k, s * 1.12f, h - .64f * k, s, h - .62f * k, s * 1.05f, h - .5f * k, r * 1.3f, h - .24f * k, r * 1.32f, h - .2f * k }, seg);
        if (cluster) for (int i = 0; i < 4; i++)
            {
                float a = (i + .5f) * Mathf.PI * .5f; Vector3 q = o + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r * .82f; float q0 = r * .2f;
                Lathe(q, new[] { q0 * 1.5f, .5f * k, q0 * 1.5f, .6f * k, q0, .68f * k, q0, h - .7f * k, q0 * 1.5f, h - .66f * k, q0 * 1.7f, h - .3f * k }, 8);
            }
        Box(o + Vector3.up * (h - .12f * k), new Vector3(r * 2.75f, .16f * k, r * 2.75f)); Box(o + Vector3.up * (h - .02f * k), new Vector3(r * 2.5f, .06f * k, r * 2.5f));
    }

    /// <summary>A real bookcase, w x h x d, back at z = 0, open side at +z. Colours are in the vertices.</summary>
    public void Bookcase(float w, float h, float d, int seed)
    {
        var rnd = new System.Random(seed); System.Func<float> R = () => (float)rnd.NextDouble();
        Color wood = new Color(.42f, .27f, .17f); col = wood * .45f;
        Quad(new Vector3(-w / 2, 0, .03f), new Vector3(w / 2, 0, .03f), new Vector3(w / 2, h, .03f), new Vector3(-w / 2, h, .03f), Vector3.forward);
        col = wood;
        foreach (float sx in new[] { -1f, 1f }) { Box(new Vector3(sx * (w / 2 - .045f), h / 2, d / 2), new Vector3(.09f, h, d)); Box(new Vector3(sx * (w / 2 - .045f), h / 2, d + .015f), new Vector3(.055f, h - .5f, .03f)); }
        Box(new Vector3(0, .12f, d / 2 + .02f), new Vector3(w, .24f, d + .04f)); Box(new Vector3(0, .27f, d / 2 + .01f), new Vector3(w, .05f, d + .07f));
        Box(new Vector3(0, h - .11f, d / 2 + .02f), new Vector3(w, .22f, d + .04f)); Box(new Vector3(0, h - .24f, d / 2 + .02f), new Vector3(w, .04f, d + .08f)); Box(new Vector3(0, h - .01f, d / 2 + .03f), new Vector3(w + .02f, .05f, d + .12f));
        float y0 = .3f, y1 = h - .26f; int rows = Mathf.Max(3, Mathf.RoundToInt((y1 - y0) / .42f)); float rh = (y1 - y0) / rows;
        var pal = new[] { new Color(.24f, .07f, .05f), new Color(.10f, .15f, .10f), new Color(.09f, .11f, .17f), new Color(.27f, .17f, .09f), new Color(.17f, .10f, .06f), new Color(.30f, .24f, .15f), new Color(.13f, .12f, .11f), new Color(.20f, .06f, .08f) };
        for (int r = 0; r < rows; r++)
        {
            float y = y0 + r * rh; col = wood; if (r > 0) Box(new Vector3(0, y - .015f, d / 2 - .01f), new Vector3(w - .16f, .03f, d - .04f));
            float x = -w / 2 + .1f, end = w / 2 - .1f;
            while (x < end - .02f)
            {
                if (R() < .05f) { x += .05f + R() * .12f; continue; }
                float bw = Mathf.Min(.022f + R() * .042f, end - x), bh = rh * (.6f + R() * .26f), bd = d * (.55f + R() * .25f); float lean = R() < .06f ? .1f : 0f;
                Color b = pal[rnd.Next(pal.Length)] * (.75f + R() * .7f); col = b;
                float z = .06f + bd; Vector3 up = new Vector3(lean * bh, bh, 0), o = new Vector3(x, y, 0);
                Vector3 l0 = o + new Vector3(.001f, 0, z - .008f), m0 = o + new Vector3(bw * .5f, 0, z + .004f), r0 = o + new Vector3(bw - .001f, 0, z - .008f);
                Vector3 nl = new Vector3(-.55f, 0, 1), nr = new Vector3(.55f, 0, 1);
                Quad(l0, m0, m0 + up, l0 + up, nl, Vector3.forward, Vector3.forward, nl); Quad(m0, r0, r0 + up, m0 + up, Vector3.forward, nr, nr, Vector3.forward);
                col = new Color(.34f, .28f, .19f); Vector3 bk = Vector3.back * bd * .6f; Quad(l0 + up, r0 + up, r0 + up + bk, l0 + up + bk, Vector3.up);
                if (R() < .45f) { col = new Color(.55f, .38f, .13f); foreach (float f in new[] { .16f, .82f }) { Vector3 g = up * f + Vector3.forward * .003f, g2 = up * (f + .025f) + Vector3.forward * .003f; Quad(l0 + g, m0 + g, m0 + g2, l0 + g2, nl); Quad(m0 + g, r0 + g, r0 + g2, m0 + g2, nr); } }
                x += bw + (lean > 0 ? lean * bh : .001f);
            }
        }
        col = Color.white;
    }

    /// <summary>Closed book lying flat, size s, centred.</summary>
    public void Book(Vector3 s, Color cover)
    {
        col = cover; float th = s.y * .12f; Box(new Vector3(0, s.y / 2 - th / 2, 0), new Vector3(s.x, th, s.z)); Box(new Vector3(0, -s.y / 2 + th / 2, 0), new Vector3(s.x, th, s.z)); Box(new Vector3(-s.x / 2 + th / 2, 0, 0), new Vector3(th * 1.6f, s.y * .98f, s.z));
        col = new Color(.62f, .52f, .36f); Box(new Vector3(-s.x * .01f, 0, 0), new Vector3(s.x * .94f, s.y * .78f, s.z * .95f));
        col = new Color(.6f, .42f, .15f); foreach (float x in new[] { -1f, 1f }) foreach (float z in new[] { -1f, 1f }) Box(new Vector3(x * s.x * .46f, 0, z * s.z * .46f), new Vector3(s.x * .1f, s.y * 1.03f, s.z * .1f)); Box(Vector3.zero, new Vector3(s.x * .3f, s.y * 1.02f, s.x * .3f), Quaternion.Euler(0, 45, 0)); col = Color.white;
    }

    /// <summary>Hanging cloth with folds and a swallow tail; top edge centred at the origin, faces +z.</summary>
    public void Banner(float w, float h, Color cloth, Color trim)
    {
        int nx = 18, ny = 10; System.Func<int, int, Vector3> P = (i, j) => { float u = i / (float)nx, q = j / (float)ny; float tail = Mathf.Abs(u - .5f) * 2; float len = h * (.84f + .16f * tail); return new Vector3((u - .5f) * w * (1 - .05f * q), -q * len, .035f + Mathf.Sin(u * 19f + q * 1.3f) * .022f * (.35f + q)); };
        for (int i = 0; i < nx; i++) for (int j = 0; j < ny; j++)
            {
                col = (i == 0 || i == nx - 1 || j == ny - 1 || j == 0) ? trim : cloth; Vector3 a = P(i, j), b = P(i + 1, j), cc = P(i + 1, j + 1), d = P(i, j + 1);
                System.Func<int, int, Vector3> N = (x, y) => { Vector3 g = P(Mathf.Min(x + 1, nx), y) - P(Mathf.Max(x - 1, 0), y); return new Vector3(-g.z, 0, g.x).normalized; };
                Quad(a, b, cc, d, N(i, j), N(i + 1, j), N(i + 1, j + 1), N(i, j + 1));
            }
        col = trim; var path = new List<Vector3>(); for (int k = 0; k <= 26; k++) { float q = k / 26f; path.Add(new Vector3(Mathf.Sin(q * 9.2f) * w * .2f * (1.1f - q * .7f), -h * (.62f - .42f * q), .075f)); }
        Tube(path, .021f, .007f, 6); Box(path[26] + new Vector3(.0f, .02f, .0f), new Vector3(.05f, .075f, .03f), Quaternion.Euler(0, 0, 30)); col = new Color(.22f, .15f, .08f); Tube(new List<Vector3> { new Vector3(-w * .56f, .01f, .04f), new Vector3(w * .56f, .01f, .04f) }, .02f, .02f, 8); col = Color.white;
    }

    public void Tube(List<Vector3> p, float r0, float r1, int seg)
    {
        for (int i = 0; i + 1 < p.Count; i++)
        {
            Vector3 d0 = (p[i + 1] - p[Mathf.Max(i - 1, 0)]).normalized, d1 = (p[Mathf.Min(i + 2, p.Count - 1)] - p[i]).normalized; Vector3 rf = Mathf.Abs(d0.y) > .9f ? Vector3.right : Vector3.up;
            Vector3 x0 = Vector3.Cross(d0, rf).normalized, y0 = Vector3.Cross(x0, d0), x1 = Vector3.Cross(d1, rf).normalized, y1 = Vector3.Cross(x1, d1); float a0 = Mathf.Lerp(r0, r1, i / (float)(p.Count - 1)), a1 = Mathf.Lerp(r0, r1, (i + 1) / (float)(p.Count - 1));
            for (int k = 0; k < seg; k++) { float a = k * Mathf.PI * 2 / seg, b = (k + 1) * Mathf.PI * 2 / seg; Vector3 na = x0 * Mathf.Cos(a) + y0 * Mathf.Sin(a), nb = x0 * Mathf.Cos(b) + y0 * Mathf.Sin(b), ma = x1 * Mathf.Cos(a) + y1 * Mathf.Sin(a), mb = x1 * Mathf.Cos(b) + y1 * Mathf.Sin(b); Quad(p[i] + na * a0, p[i] + nb * a0, p[i + 1] + mb * a1, p[i + 1] + ma * a1, na, nb, mb, ma); }
        }
    }

    /// <summary>Iron wall torch: back plate at the origin on the wall, basket reaching out along +z, flame seat at (0, .18, .3).</summary>
    public void Sconce()
    {
        Box(new Vector3(0, -.05f, .012f), new Vector3(.11f, .42f, .024f)); Box(new Vector3(0, .13f, .02f), new Vector3(.15f, .05f, .03f)); Box(new Vector3(0, -.24f, .02f), new Vector3(.15f, .05f, .03f));
        var p = new List<Vector3>(); for (int i = 0; i <= 8; i++) { float q = i / 8f; p.Add(new Vector3(0, -.2f + .02f * q + .17f * q * q, .03f + .27f * Mathf.Sin(q * Mathf.PI * .5f))); } Tube(p, .018f, .014f, 7);
        Vector3 o = new Vector3(0, 0, .3f); Lathe(o, new[] { .0f, -.04f, .035f, -.03f, .05f, .0f, .085f, .06f, .09f, .08f, .075f, .08f, .04f, .03f, 0f, .03f }, 12);
        for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); Tube(new List<Vector3> { o + d * .085f + Vector3.up * .06f, o + d * .115f + Vector3.up * .14f, o + d * .1f + Vector3.up * .22f }, .008f, .005f, 5); }
        for (int ring = 0; ring < 2; ring++) { var rr = new List<Vector3>(); for (int i = 0; i <= 16; i++) { float a = i * Mathf.PI / 8; rr.Add(o + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (ring == 0 ? .112f : .1f) + Vector3.up * (ring == 0 ? .14f : .215f)); } Tube(rr, .007f, .007f, 5); }
    }

    public Mesh Save(string name)
    {
        var m = new Mesh { name = name }; if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds();
        MeshUtility.Optimize(m);
        string p = SnakeRoomV12.Dir + "/Meshes/" + name + ".asset"; var old = AssetDatabase.LoadAssetAtPath<Mesh>(p);
        if (old != null) { Object.DestroyImmediate(m); old.Clear(); old.indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16; old.SetVertices(v); old.SetNormals(n); old.SetUVs(0, uv); old.SetColors(c); old.SetTriangles(t, 0); old.RecalculateBounds(); MeshUtility.Optimize(old); EditorUtility.SetDirty(old); return old; }
        AssetDatabase.CreateAsset(m, p); return m;
    }
}
