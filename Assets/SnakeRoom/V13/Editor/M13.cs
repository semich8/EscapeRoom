using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>V13 mesh builder: smooth lofts, turned shapes, tubes, gears, facetted gems and engraved plates. Vertex colour = metal colour, alpha 0 = gemstone.</summary>
public class M13
{
    public List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
    public List<Vector2> uv = new List<Vector2>(), uv2 = new List<Vector2>();
    public List<Color> c = new List<Color>();
    public List<List<int>> t = new List<List<int>> { new List<int>() };
    public Color col = Color.white; public float kind; public int sub; public Matrix4x4 m = Matrix4x4.identity;
    public static readonly Color Bronze = new Color(.40f, .235f, .10f), Gold = new Color(.80f, .53f, .20f), Silver = new Color(.74f, .72f, .67f), Iron = new Color(.13f, .125f, .125f), Dark = new Color(.10f, .075f, .055f), Emerald = new Color(.02f, .46f, .17f, 0), Wood = new Color(.20f, .10f, .05f);

    public static float Pw(float a, float b) { return a < 0 && b != Mathf.Round(b) ? 0 : Mathf.Pow(a, b); }
    int Add(Vector3 p, Vector3 nn, Vector2 u) { v.Add(m.MultiplyPoint3x4(p)); n.Add(m.MultiplyVector(nn).normalized); uv.Add(u); uv2.Add(new Vector2(0, kind)); c.Add(col); return v.Count - 1; }
    void Tri(int a, int b, int d) { while (t.Count <= sub) t.Add(new List<int>()); Vector3 g = Vector3.Cross(v[b] - v[a], v[d] - v[a]); if (g.sqrMagnitude < 1e-16f) return; if (Vector3.Dot(g, n[a] + n[b] + n[d]) < 0) { int q = b; b = d; d = q; } t[sub].Add(a); t[sub].Add(b); t[sub].Add(d); }

    /// <summary>Smooth sheet of nu x nv cells; r = roughly outward direction (only for the side it faces).</summary>
    public void Grid(int nu, int nv, Func<int, int, Vector3> p, Func<int, int, Vector2> u, Func<int, int, Vector3> r)
    {
        int s = v.Count, t0; while (t.Count <= sub) t.Add(new List<int>()); t0 = t[sub].Count;
        for (int j = 0; j <= nv; j++) for (int i = 0; i <= nu; i++) Add(p(i, j), r(i, j), u(i, j));
        for (int j = 0; j < nv; j++) for (int i = 0; i < nu; i++) { int a = s + j * (nu + 1) + i, b = a + 1, d = a + nu + 1, e = d + 1; if (Vector3.Distance(v[a], v[e]) < Vector3.Distance(v[b], v[d])) { Tri(a, b, e); Tri(a, e, d); } else { Tri(a, b, d); Tri(b, e, d); } }
        var acc = new Dictionary<Vector3Int, Vector3>(); Func<Vector3, Vector3Int> K = q => new Vector3Int(Mathf.RoundToInt(q.x * 20000), Mathf.RoundToInt(q.y * 20000), Mathf.RoundToInt(q.z * 20000));
        var L = t[sub]; for (int k = t0; k < L.Count; k += 3) { Vector3 a = v[L[k]], b = v[L[k + 1]], d = v[L[k + 2]]; var g = Vector3.Cross(b - a, d - a).normalized; for (int q = 0; q < 3; q++) { Vector3 o = v[L[k + q]], e1 = v[L[k + (q + 1) % 3]] - o, e2 = v[L[k + (q + 2) % 3]] - o; var key = K(o); Vector3 w; acc.TryGetValue(key, out w); acc[key] = w + g * Vector3.Angle(e1, e2); } }
        for (int k = s; k < v.Count; k++) { Vector3 w; if (acc.TryGetValue(K(v[k]), out w) && w.sqrMagnitude > 1e-8f) n[k] = w.normalized; }
    }
    public void Face(Vector3 a, Vector3 b, Vector3 d, Vector3 outw) { Vector3 g = Vector3.Cross(b - a, d - a).normalized; if (Vector3.Dot(g, outw) < 0) g = -g; int i = Add(a, g, new Vector2(a.x, a.y)); Add(b, g, new Vector2(b.x, b.y)); Add(d, g, new Vector2(d.x, d.y)); Tri(i, i + 1, i + 2); }
    public void Quad(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Vector3 outw) { Vector3 g = Vector3.Cross(b - a, d - a); if (g.sqrMagnitude < 1e-14f) g = Vector3.Cross(d - a, e - a); g.Normalize(); if (Vector3.Dot(g, outw) < 0) g = -g; int i = Add(a, g, new Vector2(0, 0)); Add(b, g, new Vector2(1, 0)); Add(d, g, new Vector2(1, 1)); Add(e, g, new Vector2(0, 1)); Tri(i, i + 1, i + 2); Tri(i, i + 2, i + 3); }
    /// <summary>Box with cut edges.</summary>
    public void Box(Vector3 ce, Vector3 s, float bev = 0, Quaternion? rot = null)
    {
        var q = rot ?? Quaternion.identity; Vector3 h = s * .5f; bev = Mathf.Min(bev, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * .9f);
        for (int ax = 0; ax < 3; ax++) foreach (float sg in new[] { -1f, 1f })
            {
                int a1 = (ax + 1) % 3, a2 = (ax + 2) % 3; Func<float, float, float, Vector3> P = (d, x, y) => { Vector3 o = Vector3.zero; o[ax] = sg * (h[ax] - d); o[a1] = x; o[a2] = y; return ce + q * o; };
                Vector3 N = Vector3.zero; N[ax] = sg; N = q * N; float x1 = h[a1] - bev, y1 = h[a2] - bev; Quad(P(0, -x1, -y1), P(0, x1, -y1), P(0, x1, y1), P(0, -x1, y1), N);
                if (bev > 0) { Vector3 e1 = Vector3.zero; e1[a1] = 1; e1 = q * e1; foreach (float g in new[] { -1f, 1f }) Quad(P(0, g * x1, -y1), P(0, g * x1, y1), P(bev, g * h[a1], y1), P(bev, g * h[a1], -y1), N + e1 * g); }
            }
    }
    /// <summary>Turned shape about y: prof = (radius, height)...; edges sharper than 40 degrees stay sharp.</summary>
    public void Lathe(float[] prof, int seg, float sq = 0)
    {
        int k = prof.Length / 2; var pn = new Vector2[k]; for (int i = 0; i + 1 < k; i++) { Vector2 e = new Vector2(prof[i * 2 + 2] - prof[i * 2], prof[i * 2 + 3] - prof[i * 2 + 1]); pn[i] = new Vector2(e.y, -e.x).normalized; }
        float len = 0;
        for (int i = 0; i + 1 < k; i++)
        {
            Vector2 a = pn[i], b = pn[i]; if (i > 0 && Vector2.Angle(pn[i - 1], pn[i]) < 42) a = (pn[i - 1] + pn[i]).normalized; if (i + 2 < k && Vector2.Angle(pn[i + 1], pn[i]) < 42) b = (pn[i + 1] + pn[i]).normalized;
            float r0 = prof[i * 2], y0 = prof[i * 2 + 1], r1 = prof[i * 2 + 2], y1 = prof[i * 2 + 3], l1 = len + new Vector2(r1 - r0, y1 - y0).magnitude; int s = v.Count;
            for (int j = 0; j <= seg; j++) { float an = j * Mathf.PI * 2 / seg + sq; Vector3 d = new Vector3(Mathf.Cos(an), 0, Mathf.Sin(an)); Add(d * r0 + Vector3.up * y0, d * a.x + Vector3.up * a.y, new Vector2(j / (float)seg, len)); Add(d * r1 + Vector3.up * y1, d * b.x + Vector3.up * b.y, new Vector2(j / (float)seg, l1)); }
            for (int j = 0; j < seg; j++) { int q = s + j * 2; Tri(q, q + 1, q + 3); Tri(q, q + 3, q + 2); }
            len = l1;
        }
    }
    /// <summary>The same with flat sides (octagonal plinths, facetted cups).</summary>
    public void Prism(float[] prof, int seg, float turn = 0)
    {
        for (int i = 0; i + 3 < prof.Length; i += 2) for (int j = 0; j < seg; j++) { float a = j * Mathf.PI * 2 / seg + turn, b = (j + 1) * Mathf.PI * 2 / seg + turn; Vector3 da = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), db = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)); Vector2 e = new Vector2(prof[i + 2] - prof[i], prof[i + 3] - prof[i + 1]); Vector3 o = (da + db).normalized * e.y - Vector3.up * e.x; Vector3 p0 = da * prof[i] + Vector3.up * prof[i + 1], p1 = db * prof[i] + Vector3.up * prof[i + 1], p2 = db * prof[i + 2] + Vector3.up * prof[i + 3], p3 = da * prof[i + 2] + Vector3.up * prof[i + 3]; if (prof[i] < 1e-4f) Face(p0, p2, p3, o); else Quad(p0, p1, p2, p3, o); }
    }
    public void Tube(IList<Vector3> p, Func<float, float> r, int seg, float flat = 1, Vector3? up = null)
    {
        int k = p.Count; var X = new Vector3[k]; var Y = new Vector3[k]; Vector3 d0 = (p[1] - p[0]).normalized; Vector3 rf = up ?? (Mathf.Abs(d0.y) > .9f ? Vector3.right : Vector3.up); Vector3 px = Vector3.Cross(d0, rf).normalized;
        for (int i = 0; i < k; i++) { Vector3 d = (p[Mathf.Min(i + 1, k - 1)] - p[Mathf.Max(i - 1, 0)]).normalized; if (up.HasValue) px = Vector3.Cross(d, up.Value).normalized; else px = (px - d * Vector3.Dot(px, d)).normalized; X[i] = px; Y[i] = Vector3.Cross(px, d).normalized; }
        Grid(seg, k - 1, (i, j) => { float a = i * Mathf.PI * 2 / seg; float q = Mathf.Max(r(j / (k - 1f)), .0001f); return p[j] + X[j] * (Mathf.Cos(a) * q) + Y[j] * (Mathf.Sin(a) * q * flat); }, (i, j) => new Vector2(i / (float)seg, j / (k - 1f) * 4), (i, j) => { float a = i * Mathf.PI * 2 / seg; return X[j] * Mathf.Cos(a) + Y[j] * Mathf.Sin(a); });
    }
    /// <summary>Ring about 'axis'.</summary>
    public void Ring(Vector3 o, Vector3 axis, float R, float r, int seg, int sides, float a0 = 0, float a1 = 360)
    {
        axis.Normalize(); Vector3 x = Vector3.Cross(axis, Mathf.Abs(axis.y) > .9f ? Vector3.forward : Vector3.up).normalized, y = Vector3.Cross(axis, x); Func<int, Vector3> D = j => { float a = Mathf.Lerp(a0, a1, j / (float)seg) * Mathf.Deg2Rad; return x * Mathf.Cos(a) + y * Mathf.Sin(a); };
        Grid(sides, seg, (i, j) => { float b = i * Mathf.PI * 2 / sides; return o + D(j) * (R + Mathf.Cos(b) * r) + axis * (Mathf.Sin(b) * r); }, (i, j) => new Vector2(i / (float)sides, j / 4f), (i, j) => { float b = i * Mathf.PI * 2 / sides; return D(j) * Mathf.Cos(b) + axis * Mathf.Sin(b); });
    }
    public void Ball(Vector3 o, Vector3 s, int a = 10, int b = 6) { Grid(a, b, (i, j) => { float th = i * Mathf.PI * 2 / a, ph = j * Mathf.PI / b; return o + Vector3.Scale(s, new Vector3(Mathf.Sin(ph) * Mathf.Cos(th), Mathf.Cos(ph), Mathf.Sin(ph) * Mathf.Sin(th))); }, (i, j) => new Vector2(i / (float)a, j / (float)b), (i, j) => { float th = i * Mathf.PI * 2 / a, ph = j * Mathf.PI / b; return new Vector3(Mathf.Sin(ph) * Mathf.Cos(th), Mathf.Cos(ph), Mathf.Sin(ph) * Mathf.Sin(th)); }); }
    /// <summary>Cut stone lying in the plane of 'nrm': table, crown and girdle.</summary>
    public void Gem(Vector3 o, Vector3 nrm, float rx, float ry, float h, int seg, Color g, Vector3? upv = null)
    {
        var old = col; col = g; nrm.Normalize(); Vector3 y = upv ?? (Mathf.Abs(nrm.y) > .9f ? Vector3.forward : Vector3.up); Vector3 x = Vector3.Cross(y, nrm).normalized; y = Vector3.Cross(nrm, x); Func<float, float, float, Vector3> P = (j, k, z) => { float a = j * Mathf.PI * 2 / seg; return o + x * (Mathf.Cos(a) * rx * k) + y * (Mathf.Sin(a) * ry * k) + nrm * z; };
        for (int j = 0; j < seg; j++) { Vector3 ou = P(j + .5f, 1, 0) - o; Face(o + nrm * h, P(j - .5f, .55f, h), P(j + .5f, .55f, h), nrm); Face(P(j - .5f, .55f, h), P(j + .5f, .55f, h), P(j, .86f, h * .62f), nrm + ou); Face(P(j, .86f, h * .62f), P(j + 1, .86f, h * .62f), P(j + .5f, .55f, h), nrm + ou); Quad(P(j, .86f, h * .62f), P(j + 1, .86f, h * .62f), P(j + 1, 1, 0), P(j, 1, 0), nrm + ou * 9); }
        col = old;
    }
    /// <summary>Natural crystal point: six-sided, a little irregular, along +y from -h to +h.</summary>
    public void Crystal(Vector3 o, Quaternion q, float r, float h0, float h1, int seg, int seed, Color g)
    {
        var old = col; col = g; var R = new System.Random(seed); Func<float> f = () => (float)R.NextDouble(); var A = new Vector3[seg]; var B = new Vector3[seg]; var D = new Vector3[seg]; Vector3 tip = o + q * new Vector3((f() - .5f) * r * .5f, h1, (f() - .5f) * r * .5f), bot = o + q * new Vector3(0, -h0, 0);
        for (int j = 0; j < seg; j++) { float a = (j + (f() - .5f) * .35f) * Mathf.PI * 2 / seg, k = .85f + f() * .3f; Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r; A[j] = o + q * (d * .78f * k - Vector3.up * h0 * (.55f + f() * .15f)); B[j] = o + q * (d * k + Vector3.up * h1 * (f() * .15f)); D[j] = o + q * (d * .72f * k + Vector3.up * h1 * (.55f + f() * .16f)); }
        for (int j = 0; j < seg; j++) { int k = (j + 1) % seg; Vector3 u = (B[j] + B[k]) * .5f - o; Face(bot, A[j], A[k], u); Quad(A[j], A[k], B[k], B[j], u); Quad(B[j], B[k], D[k], D[j], u); Face(D[j], D[k], tip, u); }
        col = old;
    }
    /// <summary>Snake body with a real head shape at the end of the path (neck, wide jaw, snout), jewelled eyes.</summary>
    public void Snake(IList<Vector3> p, float r, int seg, Vector3 up, Color eye)
    {
        Tube(p, u => { if (u < .86f) return r * Mathf.Lerp(.12f, 1f, Mathf.Clamp01(u * 2.6f)); float k = (u - .86f) / .14f; var c0 = new AnimationCurve(new Keyframe(0, .95f), new Keyframe(.18f, .72f), new Keyframe(.5f, 1.45f), new Keyframe(.72f, 1.2f), new Keyframe(.93f, .62f), new Keyframe(1, .05f)); return r * c0.Evaluate(k); }, seg, .86f, up);
        int e = Mathf.RoundToInt((p.Count - 1) * .955f); Vector3 d = (p[e] - p[e - 1]).normalized, x = Vector3.Cross(d, up).normalized, y = Vector3.Cross(x, d); foreach (float s in new[] { -1f, 1f }) { var o = col; col = eye; Ball(p[e] + x * (s * r * .82f) + y * (r * .62f * (Vector3.Dot(y, up) > 0 ? 1 : -1)), Vector3.one * r * .26f, 6, 4); col = o; }
    }
    /// <summary>Spur gear in the xy plane, front at +z: trapezoid teeth, chamfer, rim, tapered arms, hub.</summary>
    public void Gear(float R, float th, int teeth, int arms, Color rim, Color arm, float bore)
    {
        var old = col; float r0 = R - th * 1.9f; Func<float, float, float, Vector3> P = (a, r, z) => new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z); float st = Mathf.PI * 2 / teeth, z1 = th * .5f; float ri = r0 * .80f; col = rim;
        for (int i = 0; i < teeth; i++)
        {
            float a = i * st; float[] an = { a - st * .5f, a - st * .27f, a - st * .13f, a + st * .13f, a + st * .27f, a + st * .5f }; float[] rr = { r0, r0, R, R, r0, r0 };
            for (int k = 0; k < 5; k++) { Vector3 o = P((an[k] + an[k + 1]) / 2, 1, 0); if (k == 1) o = P(an[k] - 1.2f, 1, 0); if (k == 3) o = P(an[k] + 1.2f, 1, 0); float ch = .004f; Quad(P(an[k], rr[k], -z1), P(an[k + 1], rr[k + 1], -z1), P(an[k + 1], rr[k + 1], z1 - ch), P(an[k], rr[k], z1 - ch), o); Quad(P(an[k], rr[k], z1 - ch), P(an[k + 1], rr[k + 1], z1 - ch), P(an[k + 1], rr[k + 1] - ch, z1), P(an[k], rr[k] - ch, z1), o * .4f + Vector3.forward); Quad(P(an[k], rr[k] - ch, z1), P(an[k + 1], rr[k + 1] - ch, z1), P(an[k + 1], ri * 1.03f, z1), P(an[k], ri * 1.03f, z1), Vector3.forward); }
        }
        var keep = m; m = m * Matrix4x4.Rotate(Quaternion.Euler(90, 0, 0)); col = rim; Lathe(new[] { ri, -z1, ri, z1 * .4f, ri * 1.03f, z1 }, 40); 
        col = arm; Lathe(new[] { bore * 2.3f, -z1, bore * 2.3f, z1 * 1.2f, bore * 2.1f, z1 * 1.5f, bore * 1.5f, z1 * 1.5f, bore * 1.4f, z1 * 1.9f, bore, z1 * 2.2f, 0, z1 * 2.3f }, 20); m = keep;
        for (int i = 0; i < arms; i++) { float a = i * Mathf.PI * 2 / arms; Vector3 d = P(a, 1, 0), s = P(a + Mathf.PI / 2, 1, 0); float w0 = bore * .95f, w1 = bore * .62f; Vector3 A = d * bore * 1.8f, B = d * (ri + .004f); float z = z1 * .55f; Quad(A - s * w0, A + s * w0, B + s * w1, B - s * w1, Vector3.zero + Vector3.forward); foreach (float g in new[] { -1f, 1f }) Quad(A + s * w0 * g, B + s * w1 * g, B + s * w1 * g * 1.25f - Vector3.forward * th, A + s * w0 * g * 1.25f - Vector3.forward * th, s * g + Vector3.forward * .3f); for (int q = 0; q < v.Count; q++) { } if (z == 0) return; }
        col = old;
    }
    public void Cone(Vector3 o, Vector3 d, float len, float r, int seg, Vector3 bend, int rows = 4) { var p = new List<Vector3>(); for (int i = 0; i <= rows; i++) { float q = i / (float)rows; p.Add(o + d * (len * q) + bend * (len * q * q)); } Tube(p, q => r * M13.Pw(1 - q, .8f) + .0004f, seg); }
    public void Rivets(int k, Func<float, Vector3> p, Vector3 nrm, float r) { for (int i = 0; i < k; i++) Ball(p(i / (float)k), new Vector3(r, r, r) - new Vector3(Mathf.Abs(nrm.x), Mathf.Abs(nrm.y), Mathf.Abs(nrm.z)) * r * .4f, 7, 4); }

    public Mesh Save(string name, bool tangents = false, bool colours = true)
    {
        string path = "Assets/SnakeRoom/V13/Meshes/V13_" + name + ".asset"; var a = AssetDatabase.LoadAssetAtPath<Mesh>(path); bool nw = a == null; if (nw) a = new Mesh(); a.Clear(); a.name = "V13_" + name; if (v.Count > 65000) a.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        for (int i = 0; i < c.Count; i++) { var q = c[i]; q.a = q.a < .01f ? 0 : 1; c[i] = q; } a.SetVertices(v); a.SetNormals(n); a.SetUVs(0, uv); if (tangents) a.SetUVs(1, uv2); if (colours) a.SetColors(c); a.subMeshCount = t.Count; for (int i = 0; i < t.Count; i++) a.SetTriangles(t[i], i); if (tangents) a.RecalculateTangents(); a.RecalculateBounds(); a.Optimize();
        if (nw) AssetDatabase.CreateAsset(a, path); EditorUtility.SetDirty(a); return a;
    }
}
