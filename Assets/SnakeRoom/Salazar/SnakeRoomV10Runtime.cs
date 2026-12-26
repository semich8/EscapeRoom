using UnityEngine;

/// <summary>
/// V10: some surfaces of the Basilisk room are made while the game runs (the shield's frame, serpents and pedestal decoration), from the shader that
/// SnakeRoomShieldDecor.litShader names. Install All points that field at SnakeRoom/FireLitPBR; this small helper then gives those fresh materials the metal look
/// (bump, soft highlights, reflection). It looks for them a few times in the first seconds, touches each material once (marker _V10Applied) and then switches itself off.
/// Materials that come from the upgraded asset files already carry the marker and are left alone. Nothing but material numbers is changed.
/// </summary>
public class SnakeRoomV10Runtime : MonoBehaviour
{
    [Tooltip("Detail normal map for the metal parts (set by Install All).")]
    public Texture2D metalDetail;

    float m_Next = 0.8f;
    int m_Passes;

    void Update()
    {
        if (m_Passes >= 5) { enabled = false; return; }
        if (Time.time < m_Next) return;
        m_Next = Time.time + 1.5f;
        m_Passes++;
        Apply();
    }

    void Apply()
    {
        int n = 0;
        foreach (var r in GetComponentsInChildren<Renderer>(true))
        {
            if (r == null || r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
            foreach (var m in r.sharedMaterials)
            {
                if (m == null || m.shader == null || m.shader.name != "SnakeRoom/FireLitPBR") continue;
                if (!m.HasProperty("_V10Applied") || m.GetFloat("_V10Applied") > 0.5f) continue;
                if (m.HasProperty("_SelfLight") && m.GetColor("_SelfLight").maxColorComponent > 0.5f) { m.SetFloat("_V10Applied", 1f); continue; }       // glowing parts (the eyes) stay as they are
                if (metalDetail != null && m.HasProperty("_DetailNormal")) m.SetTexture("_DetailNormal", metalDetail);
                m.SetFloat("_DetailMode", 1f);          // mesh UV: the shield turns, the detail turns with it
                m.SetFloat("_DetailUVScale", 3f);
                m.SetFloat("_DetailStrength", 0.35f);
                m.SetFloat("_Smoothness", 0.45f);
                m.SetFloat("_Metallic", 0.85f);
                m.SetFloat("_EnvStrength", 0.3f);
                m.SetFloat("_Cavity", 0.4f);
                m.SetFloat("_V10Applied", 1f);
                n++;
            }
        }
        if (n > 0) Debug.Log("[V10] " + n + " run-time material(s) of the room (shield frame / decoration) got the metal look.");
    }
}
