using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// FINAL POLISH V4: real snakes. One continuous tube mesh along a curve: the tail is a thin point, the body is round and thick,
/// then a thinner neck and a wide flat head with a snout and two gold eyes. Saved as mesh assets (cheap: ~700 triangles each, no textures needed).
/// Used for the two snakes on the wheel and the two snake reliefs beside the exit door.
/// </summary>
public static partial class SalazarInstaller
{
    // profile along the snake (u = 0 at the tail tip, 1 at the nose): width and height as a fraction of the body radius
    static readonly float[] SnakeU = { 0f, 0.12f, 0.35f, 0.55f, 0.84f, 0.90f, 0.935f, 0.975f, 1f };
    static readonly float[] SnakeW = { 0.05f, 0.35f, 0.80f, 1.00f, 1.00f, 0.80f, 1.75f, 1.45f, 0.50f };
    static readonly float[] SnakeH = { 0.05f, 0.35f, 0.80f, 1.00f, 1.00f, 0.80f, 1.00f, 0.80f, 0.40f };

    static float Prof(float u, float[] v)
    {
        for (int i = 1; i < SnakeU.Length; i++)
            if (u <= SnakeU[i])
            {
                float k = Mathf.InverseLerp(SnakeU[i - 1], SnakeU[i], u);
                return Mathf.Lerp(v[i - 1], v[i], Mathf.SmoothStep(0f, 1f, k));
            }
        return v[v.Length - 1];
    }

    /// <summary>A tube along a flat curve (the curve's plane is x/y, "out of the plane" is +z). u = 0 is the tail, u = 1 the head.</summary>
    static Mesh MakeSnakeMesh(string name, System.Func<float, Vector3> path, float bodyR, int samples)
    {
        GameEnsure();
        const int S = 10;
        string assetPath = Gen + "/Meshes/" + name + ".asset";
        var pts = new Vector3[samples];
        for (int i = 0; i < samples; i++) pts[i] = path(i / (float)(samples - 1));
        var verts = new List<Vector3>();
        var tris = new List<int>();
        for (int i = 0; i < samples; i++)
        {
            Vector3 t = (pts[Mathf.Min(i + 1, samples - 1)] - pts[Mathf.Max(i - 1, 0)]).normalized;
            Vector3 n = Vector3.Cross(t, Vector3.forward).normalized;
            float u = i / (float)(samples - 1);
            float w = Prof(u, SnakeW) * bodyR, h = Prof(u, SnakeH) * bodyR;
            for (int k = 0; k < S; k++)
            {
                float a = k * Mathf.PI * 2f / S;
                verts.Add(pts[i] + n * (Mathf.Cos(a) * w) + Vector3.forward * (Mathf.Sin(a) * h));
            }
        }
        for (int i = 0; i < samples - 1; i++)
            for (int k = 0; k < S; k++)
            {
                int v00 = i * S + k, v01 = i * S + (k + 1) % S, v10 = (i + 1) * S + k, v11 = (i + 1) * S + (k + 1) % S;
                tris.Add(v00); tris.Add(v10); tris.Add(v01);
                tris.Add(v01); tris.Add(v10); tris.Add(v11);
            }
        // the two ends are closed with a point (tail tip and nose)
        Vector3 t0 = (pts[1] - pts[0]).normalized, t1 = (pts[samples - 1] - pts[samples - 2]).normalized;
        int tail = verts.Count; verts.Add(pts[0] - t0 * bodyR * 0.2f);
        int nose = verts.Count; verts.Add(pts[samples - 1] + t1 * bodyR * 0.25f);
        int last = (samples - 1) * S;
        for (int k = 0; k < S; k++)
        {
            int k2 = (k + 1) % S;
            tris.Add(tail); tris.Add(k); tris.Add(k2);
            tris.Add(nose); tris.Add(last + k2); tris.Add(last + k);
        }
        var mesh = new Mesh { name = name };
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        AssetDatabase.DeleteAsset(assetPath);
        AssetDatabase.CreateAsset(mesh, assetPath);
        return AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
    }

    /// <summary>A snake object: the tube mesh + two gold eyes on the head.</summary>
    static Transform AddSnake(Transform parent, string name, System.Func<float, Vector3> path, float bodyR, Material skin, Material eyes, int samples = 72)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = MakeSnakeMesh("Salazar_" + name + "_Mesh", path, bodyR, samples);
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = skin;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        // eyes on the wide part of the head (u = 0.945), looking along the body
        float ue = 0.945f;
        Vector3 p = path(ue), pn = path(Mathf.Min(1f, ue + 0.01f)), pp = path(ue - 0.01f);
        Vector3 t = (pn - pp).normalized;
        Vector3 n = Vector3.Cross(t, Vector3.forward).normalized;
        float w = Prof(ue, SnakeW) * bodyR, h = Prof(ue, SnakeH) * bodyR;
        foreach (float s in new[] { -1f, 1f })
        {
            var e = Prim(PrimitiveType.Sphere, "Eye" + (s < 0 ? "A" : "B"), go.transform, p + n * (s * w * 0.62f) + Vector3.forward * (h * 0.62f) + t * (bodyR * 0.25f), Vector3.one * bodyR * 0.55f, eyes, false, null);
        }
        return go.transform;
    }
}
