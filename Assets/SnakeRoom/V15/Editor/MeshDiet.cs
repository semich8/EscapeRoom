// Copied from the course partner's project (Scripts/Editor/Quest/MeshDiet.cs), editor only: makes a mesh lighter for the Quest 2.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SnakeRoomTools
{
    /// <summary>Edge collapse by quadric error. A point is only ever moved onto a neighbour, so every point that stays is an original one: texture places, colours, cloth weights and hand poses remain exact.</summary>
    public static class MeshDiet
    {
        struct Quad
        {
            double xx, xy, xz, xw, yy, yz, yw, zz, zw, ww, sum;
            public double Weight => sum;
            public void Plane(Vector3 n, double d, double w) { double x = n.x, y = n.y, z = n.z; sum += w; xx += w * x * x; xy += w * x * y; xz += w * x * z; xw += w * x * d; yy += w * y * y; yz += w * y * z; yw += w * y * d; zz += w * z * z; zw += w * z * d; ww += w * d * d; }
            public void Add(in Quad q) { sum += q.sum; xx += q.xx; xy += q.xy; xz += q.xz; xw += q.xw; yy += q.yy; yz += q.yz; yw += q.yw; zz += q.zz; zw += q.zw; ww += q.ww; }
            public double At(Vector3 p) { double x = p.x, y = p.y, z = p.z; return xx * x * x + 2 * xy * x * y + 2 * xz * x * z + 2 * xw * x + yy * y * y + 2 * yz * y * z + 2 * yw * y + zz * z * z + 2 * zw * z + ww; }
        }
        class Heap
        {
            (double c, int u, int v, int s)[] a = new (double, int, int, int)[1024]; public int Count;
            public void Push(double c, int u, int v, int s) { if (Count == a.Length) Array.Resize(ref a, Count * 2); int i = Count++; while (i > 0) { int p = (i - 1) >> 1; if (a[p].c <= c) break; a[i] = a[p]; i = p; } a[i] = (c, u, v, s); }
            public (double c, int u, int v, int s) Pop() { var top = a[0]; var x = a[--Count]; int i = 0; while (true) { int k = i * 2 + 1; if (k >= Count) break; if (k + 1 < Count && a[k + 1].c < a[k].c) k++; if (a[k].c >= x.c) break; a[i] = a[k]; i = k; } a[i] = x; return top; }
        }

        /// <summary>Returns a lighter copy, or the mesh itself when it is light enough. Parts (sub-meshes) stay apart.</summary>
        /// <param name="fine">Judge by distance alone, not by area as well: thin things such as window tracery and small columns then keep their shape.</param>
        public static Mesh Slim(Mesh m, int target, bool fine = false)
        {
            int total = 0; for (int s = 0; s < m.subMeshCount; s++) { if (m.GetTopology(s) != MeshTopology.Triangles) return m; total += (int)m.GetIndexCount(s) / 3; } if (total <= target) return m;
            var src = m.vertices; var nor = m.normals; if (nor.Length == 0) { return m; } var uv = new List<Vector4>(); m.GetUVs(0, uv); var col = m.colors32; int nv = src.Length; float size = Mathf.Max(1e-9f, m.bounds.size.magnitude); var c0 = m.bounds.center;
            // wedges: vertices that agree in everything; places: vertices that agree in position
            var place = new int[nv]; var wedge = new int[nv]; var byPos = new Dictionary<Vector3Int, int>(nv); var byAll = new Dictionary<(int, Vector3Int, Vector3Int, int), int>(nv); var P = new List<Vector3>(nv);
            for (int i = 0; i < nv; i++)
            {
                var p = (src[i] - c0) / size; var k = Vector3Int.RoundToInt(p * 200000); if (!byPos.TryGetValue(k, out int id)) { id = P.Count; byPos[k] = id; P.Add(p); } place[i] = id;
                var t = uv.Count > 0 ? uv[i] : Vector4.zero; var kk = (id, Vector3Int.RoundToInt(nor[i] * 30), new Vector3Int(Mathf.RoundToInt(t.x * 4000), Mathf.RoundToInt(t.y * 4000), Mathf.RoundToInt(t.z * 100)), col.Length > 0 ? (col[i].r >> 2) | (col[i].g >> 2) << 8 | (col[i].b >> 2) << 16 : 0); if (!byAll.TryGetValue(kk, out int w)) { w = i; byAll[kk] = i; } wedge[i] = w;
            }
            var tri = new List<int>(total * 3); var part = new List<int>(total); for (int s = 0; s < m.subMeshCount; s++) { var ix = m.GetTriangles(s); for (int i = 0; i < ix.Length; i += 3) { int a = wedge[ix[i]], b = wedge[ix[i + 1]], c = wedge[ix[i + 2]]; if (place[a] == place[b] || place[b] == place[c] || place[a] == place[c]) continue; tri.Add(a); tri.Add(b); tri.Add(c); part.Add(s); } }
            int nt = part.Count, np = P.Count; var T = tri.ToArray(); var dead = new bool[nt]; var gone = new bool[np]; var stamp = new int[np]; var Q = new Quad[np]; var near = new List<int>[np]; for (int i = 0; i < np; i++) near[i] = new List<int>(6);
            var edges = new Dictionary<long, (int n, int a, int b, int part, int tri)>(nt * 2);
            for (int t = 0; t < nt; t++)
            {
                Vector3 a = P[place[T[t * 3]]], b = P[place[T[t * 3 + 1]]], c = P[place[T[t * 3 + 2]]], n = Vector3.Cross(b - a, c - a); float ar = n.magnitude; if (ar > 1e-14f) { n /= ar; double d = -Vector3.Dot(n, a); for (int k = 0; k < 3; k++) Q[place[T[t * 3 + k]]].Plane(n, d, ar); } for (int k = 0; k < 3; k++) near[place[T[t * 3 + k]]].Add(t);
                for (int k = 0; k < 3; k++) { int wa = T[t * 3 + k], wb = T[t * 3 + (k + 1) % 3], pa = place[wa], pb = place[wb]; bool sw = pa > pb; if (sw) { (pa, pb) = (pb, pa); (wa, wb) = (wb, wa); } long key = (long)pa << 32 | (uint)pb; if (edges.TryGetValue(key, out var e)) { bool seam = e.a != wa || e.b != wb || e.part != part[t]; edges[key] = (e.n + 1, e.a, e.b, seam ? -1 : e.part, e.tri); } else edges[key] = (1, wa, wb, part[t], t); }
            }
            foreach (var kv in edges)
            { // open rims and seams get a fence, so outlines stay
                var e = kv.Value; bool rim = e.n == 1, seam = e.part < 0; if (!rim && !seam) continue; int pa = (int)(kv.Key >> 32), pb = (int)(kv.Key & 0xffffffff); int t = e.tri; Vector3 a = P[place[T[t * 3]]], fn = Vector3.Cross(P[place[T[t * 3 + 1]]] - a, P[place[T[t * 3 + 2]]] - a).normalized, ed = P[pb] - P[pa], q = Vector3.Cross(ed, fn); float l = q.magnitude; if (l < 1e-12f) continue; q /= l; double w = ed.sqrMagnitude * (rim ? 8 : 1.5), dd = -Vector3.Dot(q, P[pa]); Q[pa].Plane(q, dd, w); Q[pb].Plane(q, dd, w);
            }
            var heap = new Heap(); void Offer(int u, int v, bool loose) { var q = Q[u]; q.Add(Q[v]); double c = Math.Max(0, q.At(P[v])) / (fine ? Math.Max(1e-12, q.Weight) : 1) + 1e-9 * (P[u] - P[v]).sqrMagnitude; heap.Push(loose ? c * 4 + 1e-9 : c, u, v, stamp[u] + stamp[v]); }
            int left = nt; var map = new Dictionary<int, int>(); var ring = new HashSet<int>();
            for (int pass = 0; pass < 2 && left > target; pass++)
            {
                bool loose = pass == 1; heap.Count = 0; for (int t = 0; t < nt; t++) if (!dead[t]) for (int k = 0; k < 3; k++) { int a = place[T[t * 3 + k]], b = place[T[t * 3 + (k + 1) % 3]]; Offer(a, b, loose); Offer(b, a, loose); }
                while (heap.Count > 0 && left > target)
                {
                    var h = heap.Pop(); int u = h.u, v = h.v; if (gone[u] || gone[v] || h.s != stamp[u] + stamp[v]) continue; map.Clear(); bool joined = false, ok = true;
                    foreach (int t in near[u]) { if (dead[t]) continue; int wu = -1, wv = -1; for (int k = 0; k < 3; k++) { int w = T[t * 3 + k]; if (place[w] == u) wu = w; else if (place[w] == v) wv = w; } if (wu >= 0 && wv >= 0) { joined = true; if (map.TryGetValue(wu, out int had) && had != wv && !loose) { ok = false; break; } map[wu] = wv; } }
                    if (!joined || !ok) continue;
                    foreach (int t in near[u])
                    {
                        if (dead[t]) continue; int ku = -1; bool both = false; for (int k = 0; k < 3; k++) { int p = place[T[t * 3 + k]]; if (p == u) ku = k; else if (p == v) both = true; } if (both || ku < 0) continue; int wu = T[t * 3 + ku];
                        if (!map.ContainsKey(wu))
                        {
                            if (!loose) { ok = false; break; } int best = -1; float bd = 1e9f; foreach (int t2 in near[v]) { if (dead[t2] || part[t2] != part[t]) continue; for (int k = 0; k < 3; k++) { int w = T[t2 * 3 + k]; if (place[w] != v) continue; float d = (nor[w] - nor[wu]).sqrMagnitude + (uv.Count > 0 ? ((Vector2)uv[w] - (Vector2)uv[wu]).sqrMagnitude * 40 + (uv[w].z != uv[wu].z ? 50 : 0) : 0); if (d < bd) { bd = d; best = w; } } } if (best < 0 || bd > 1.2f) { ok = false; break; } map[wu] = best;
                        }
                        Vector3 b = P[place[T[t * 3 + (ku + 1) % 3]]], c = P[place[T[t * 3 + (ku + 2) % 3]]], n0 = Vector3.Cross(b - P[u], c - P[u]), n1 = Vector3.Cross(b - P[v], c - P[v]); float m0 = n0.magnitude, m1 = n1.magnitude; if (m1 < 1e-12f || m0 > 1e-12f && Vector3.Dot(n0, n1) < 0.25f * m0 * m1) { ok = false; break; }
                        float lmax = Mathf.Max((b - P[v]).sqrMagnitude, Mathf.Max((c - P[v]).sqrMagnitude, (b - c).sqrMagnitude)); if (m1 < 0.02f * lmax && m1 / Mathf.Max(lmax, 1e-12f) < 0.5f * m0 / Mathf.Max(1e-12f, Mathf.Max((b - P[u]).sqrMagnitude, (c - P[u]).sqrMagnitude))) { ok = false; break; }
                    }
                    if (!ok) continue; ring.Clear(); gone[u] = true; Q[v].Add(Q[u]);
                    foreach (int t in near[u]) { if (dead[t]) continue; bool both = false; for (int k = 0; k < 3; k++) if (place[T[t * 3 + k]] == v) both = true; if (both) { dead[t] = true; left--; continue; } for (int k = 0; k < 3; k++) if (place[T[t * 3 + k]] == u) T[t * 3 + k] = map[T[t * 3 + k]]; near[v].Add(t); }
                    near[u].Clear(); near[v].RemoveAll(t => dead[t]); stamp[v]++; foreach (int t in near[v]) for (int k = 0; k < 3; k++) { int p = place[T[t * 3 + k]]; if (p != v) ring.Add(p); } foreach (int p in ring) { Offer(p, v, loose); Offer(v, p, loose); }
                }
            }
            var idx = new List<int>[m.subMeshCount]; for (int s = 0; s < idx.Length; s++) idx[s] = new List<int>(); for (int t = 0; t < nt; t++) if (!dead[t]) { idx[part[t]].Add(T[t * 3]); idx[part[t]].Add(T[t * 3 + 1]); idx[part[t]].Add(T[t * 3 + 2]); }
            return Pick(m, idx);
        }

        /// <summary>A new mesh from chosen triangles of an old one, with all the data of the points that are still used.</summary>
        public static Mesh Pick(Mesh m, List<int>[] idx)
        {
            var to = new Dictionary<int, int>(); var keep = new List<int>(); foreach (var l in idx) for (int i = 0; i < l.Count; i++) { if (!to.TryGetValue(l[i], out int n)) { n = keep.Count; to[l[i]] = n; keep.Add(l[i]); } l[i] = n; }
            T[] Sel<T>(T[] a) { if (a == null || a.Length == 0) return null; var r = new T[keep.Count]; for (int i = 0; i < r.Length; i++) r[i] = a[keep[i]]; return r; }
            var o = new Mesh { name = m.name, indexFormat = keep.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; o.SetVertices(Sel(m.vertices)); var nn = Sel(m.normals); if (nn != null) o.SetNormals(nn); var tg = Sel(m.tangents); if (tg != null) o.SetTangents(tg); var cc = Sel(m.colors32); if (cc != null) o.SetColors(cc);
            for (int ch = 0; ch < 4; ch++) { int dim = m.GetVertexAttributeDimension(VertexAttribute.TexCoord0 + ch); if (!m.HasVertexAttribute(VertexAttribute.TexCoord0 + ch)) continue; var l = new List<Vector4>(); m.GetUVs(ch, l); var a = Sel(l.ToArray()); if (dim == 2) { var b = new Vector2[a.Length]; for (int i = 0; i < b.Length; i++) b[i] = a[i]; o.SetUVs(ch, b); } else o.SetUVs(ch, a); }
            var bw = m.boneWeights; if (bw.Length > 0) { o.boneWeights = Sel(bw); o.bindposes = m.bindposes; }
            for (int b = 0; b < m.blendShapeCount; b++) for (int f = 0; f < m.GetBlendShapeFrameCount(b); f++) { var dv = new Vector3[m.vertexCount]; var dn = new Vector3[m.vertexCount]; var dt = new Vector3[m.vertexCount]; m.GetBlendShapeFrameVertices(b, f, dv, dn, dt); o.AddBlendShapeFrame(m.GetBlendShapeName(b), m.GetBlendShapeFrameWeight(b, f), Sel(dv), Sel(dn), null); }
            o.subMeshCount = idx.Length; for (int s = 0; s < idx.Length; s++) o.SetTriangles(idx[s], s, false); o.bounds = m.bounds; return o;
        }
        public static int Tris(Mesh m) { long n = 0; for (int s = 0; s < m.subMeshCount; s++) n += m.GetIndexCount(s) / 3; return (int)n; }
    }
}
