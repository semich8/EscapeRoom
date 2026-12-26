using UnityEngine;

/// <summary>V14: the pieces of a broken lock crystal. No physics: each piece flies, falls, bounces once and shrinks away; after that everything is switched off.</summary>
public class SalazarShards : MonoBehaviour
{
    const int Count = 14; const float Life = 3.2f;
    readonly Transform[] m_T = new Transform[Count]; readonly Vector3[] m_V = new Vector3[Count], m_Spin = new Vector3[Count]; readonly float[] m_S = new float[Count];
    MeshRenderer m_Dust; Material m_DustMat; float m_Start = -1f, m_Floor;
    static readonly int T0 = Shader.PropertyToID("_T0");

    public static SalazarShards Make(Transform at, Material gem)
    {
        var art = SnakeRoomV13Art.I; if (art == null || art.M("Shard0") == null) return null;
        var g = new GameObject("CrystalShards"); g.transform.SetParent(at, false); var s = g.AddComponent<SalazarShards>();
        for (int i = 0; i < Count; i++) { var p = art.Put(g.transform, "Shard" + (i % 3), gem); s.m_T[i] = p.transform; }
        var dust = art.T("DustPurple"); if (dust != null) { var d = art.Put(g.transform, "Motes", dust); s.m_Dust = d.GetComponent<MeshRenderer>(); s.m_DustMat = s.m_Dust.material; }
        g.SetActive(false); return s;
    }

    void OnDestroy() { if (m_DustMat != null) Destroy(m_DustMat); }

    /// <summary>push = the direction the orb came from.</summary>
    public void Break(Vector3 push, float floorY)
    {
        gameObject.SetActive(true); m_Start = Time.time; m_Floor = floorY + 0.015f; push = Vector3.ClampMagnitude(push, 1f);
        for (int i = 0; i < Count; i++)
        {
            Vector3 d = Random.onUnitSphere; d.y = Mathf.Abs(d.y); m_T[i].gameObject.SetActive(true);
            m_T[i].position = transform.position + new Vector3(d.x * 0.05f, Random.Range(-0.16f, 0.24f), d.z * 0.05f); m_T[i].rotation = Random.rotation;
            m_V[i] = d * Random.Range(0.9f, 2.3f) + push * Random.Range(0.4f, 1.5f); m_Spin[i] = Random.insideUnitSphere * 720f; m_S[i] = Random.Range(0.55f, 1.25f); m_T[i].localScale = Vector3.one * m_S[i];
        }
        if (m_DustMat != null) { m_Dust.enabled = true; m_DustMat.SetFloat(T0, Time.timeSinceLevelLoad); }
    }

    public void Hide() { m_Start = -1f; gameObject.SetActive(false); }

    void Update()
    {
        if (m_Start < 0f) return;
        float age = Time.time - m_Start, dt = Time.deltaTime;
        if (age > Life) { Hide(); return; }
        float k = Mathf.Clamp01((Life - age) / 0.9f);
        for (int i = 0; i < Count; i++)
        {
            m_V[i].y -= 9.81f * dt; Vector3 p = m_T[i].position + m_V[i] * dt;
            if (p.y < m_Floor) { p.y = m_Floor; m_V[i] = new Vector3(m_V[i].x * 0.45f, -m_V[i].y * 0.32f, m_V[i].z * 0.45f); m_Spin[i] *= 0.35f; }
            m_T[i].position = p; m_T[i].Rotate(m_Spin[i] * dt, Space.World); m_T[i].localScale = Vector3.one * (m_S[i] * k);
        }
    }
}
