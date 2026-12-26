using UnityEngine;

/// <summary>A very small, calm flicker of a torch flame (its height changes a little). Costs almost nothing.</summary>
public class SalazarFlicker : MonoBehaviour
{
    public float amount = 0.1f;
    public float speed = 2.2f;
    Vector3 m_Scale;
    float m_Seed;

    void Awake()
    {
        m_Scale = transform.localScale;
        m_Seed = Random.value * 20f;
    }

    void Update()
    {
        float n = Mathf.PerlinNoise(Time.time * speed, m_Seed);
        transform.localScale = new Vector3(m_Scale.x, m_Scale.y * (1f - amount + 2f * amount * n), m_Scale.z);
    }
}
