using UnityEngine;

/// <summary>Gentle looping motion for floating things (candles, motes, glow). Cheap: one sine per object, no allocations.</summary>
public class MagicMotion : MonoBehaviour
{
    public Vector3 bob = new Vector3(0f, 0.06f, 0f);   // metres, each way
    public float bobSpeed = 0.7f;
    public float spinDegreesPerSecond = 0f;            // around Y
    public float phase;                                // set per object so they do not move together
    [Header("Flame / glow flicker (optional)")]
    public Light flickerLight;
    public float flickerAmount = 0.15f;
    public Transform flame;                            // scaled slightly
    public float flameAmount = 0.12f;

    Vector3 m_Start;
    float m_LightBase;
    Vector3 m_FlameBase;

    void Awake()
    {
        m_Start = transform.localPosition;
        if (flickerLight != null) m_LightBase = flickerLight.intensity;
        if (flame != null) m_FlameBase = flame.localScale;
    }

    void Update()
    {
        float t = Time.time * bobSpeed + phase;
        transform.localPosition = m_Start + bob * Mathf.Sin(t * Mathf.PI * 2f);
        if (spinDegreesPerSecond != 0f) transform.Rotate(0f, spinDegreesPerSecond * Time.deltaTime, 0f, Space.Self);
        float n = Mathf.PerlinNoise(Time.time * 3f + phase * 10f, phase) - 0.5f;
        if (flickerLight != null) flickerLight.intensity = m_LightBase * (1f + n * 2f * flickerAmount);
        if (flame != null) flame.localScale = m_FlameBase * (1f + n * 2f * flameAmount);
    }

    /// <summary>The Animator moves some objects; call this after it finished so the loop continues from the new place.</summary>
    public void Rebase() { m_Start = transform.localPosition; }
}
