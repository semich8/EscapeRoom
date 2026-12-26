using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>V9: a soft, slow pulse of the grip bar's colour so the player sees where to hold (it stops while a hand holds it).</summary>
public class SalazarGripPulse : MonoBehaviour
{
    Renderer[] m_R;
    MaterialPropertyBlock m_B;
    static readonly int Base = Shader.PropertyToID("_BaseColor"), Self = Shader.PropertyToID("_SelfLight"), Emis = Shader.PropertyToID("_EmissionColor");
    void Update()
    {
        if (m_R == null) { m_R = GetComponentsInChildren<Renderer>(true); m_B = new MaterialPropertyBlock(); }
        var xr = GetComponent<XRGrabInteractable>();
        float k = xr != null && xr.isSelected ? 1f : 0.72f + 0.28f * Mathf.Sin(Time.time * 2.4f);
        var c = new Color(0.45f, 0.85f, 1f) * k;
        foreach (var r in m_R)
        {
            if (r == null) continue;
            r.GetPropertyBlock(m_B);
            if (r.sharedMaterial != null && r.sharedMaterial.HasProperty(Base)) m_B.SetColor(Base, Color.Lerp(new Color(0.3f, 0.75f, 1f), Color.white, Mathf.Clamp01((k - 0.4f) / 0.6f)));
            if (r.sharedMaterial != null && r.sharedMaterial.HasProperty(Self)) m_B.SetColor(Self, c);
            if (r.sharedMaterial != null && r.sharedMaterial.HasProperty(Emis)) m_B.SetColor(Emis, c * 1.4f);
            r.SetPropertyBlock(m_B);
        }
    }
}
