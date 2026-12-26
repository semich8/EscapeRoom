using System.Collections;
using UnityEngine;

/// <summary>
/// The magic ice that holds Salazar's key. It is a "spell target" like the room's fire bowl: the wand's INCENDIO melts it
/// (SnakeRoomSpellInput hands the spell id to whatever the wand points at). While it is armed, any other spell only makes a short hint.
/// The ice shrinks and the key is released (the puzzle then frees the key so it can be grabbed). No particles, no heavy transparency.
/// </summary>
public class SalazarIce : SpellTarget
{
    public Transform shell;
    public Collider shellCollider;
    public SalazarGlow glow;
    public string hintMessage = "הקרח קסום. אש תמיס אותו.";
    public float meltSeconds = 4.2f;

    /// <summary>True from the moment the puzzle wants the player to melt it.</summary>
    public bool Armed { get; set; }
    public bool Melted { get; private set; }
    /// <summary>V7: true from the moment Incendio hits until the ice is gone.</summary>
    public bool IsMelting => m_Melting;
    public event System.Action MeltedEvent;

    Material m_Ice; MeshRenderer m_Steam, m_Drops; Material m_SteamMat, m_DropMat;
    static readonly int MeltId = Shader.PropertyToID("_Melt"), LevelId = Shader.PropertyToID("_Level");
    Vector3 m_ShellScale;
    float m_NextHint;
    bool m_Melting;

    public override bool Targetable { get { return Armed && !Melted; } }

    void Awake()
    {
        if (shell != null) m_ShellScale = shell.localScale;
        meltSeconds = Mathf.Max(meltSeconds, 4.2f);
        if (shell == null) return;
        // one shared copy of the ice material for all pieces, so the melt is one number
        foreach (var r in shell.GetComponentsInChildren<MeshRenderer>(true)) if (r.sharedMaterial != null && r.sharedMaterial.HasProperty(MeltId)) { if (m_Ice == null) m_Ice = new Material(r.sharedMaterial); r.sharedMaterial = m_Ice; }
        var art = SnakeRoomV13Art.I;
        if (art != null && art.M("Motes") != null && art.T("Steam") != null)
        {
            m_Steam = art.Put(transform, "Motes", art.T("Steam")).GetComponent<MeshRenderer>(); m_SteamMat = m_Steam.material; m_Steam.enabled = false;
            m_Drops = art.Put(transform, "Motes", art.T("Drops")).GetComponent<MeshRenderer>(); m_DropMat = m_Drops.material; m_Drops.enabled = false;
        }
    }

    void OnDestroy() { if (m_Ice != null) Destroy(m_Ice); if (m_SteamMat != null) Destroy(m_SteamMat); if (m_DropMat != null) Destroy(m_DropMat); }

    void Wet(float level)
    {
        if (m_Steam == null) return;
        bool on = level > 0.01f; m_Steam.enabled = on; m_Drops.enabled = on; m_SteamMat.SetFloat(LevelId, level); m_DropMat.SetFloat(LevelId, level);
    }

    public override void OnSpell(string spellId)
    {
        if (!Armed || Melted || m_Melting) return;
        if (spellId == "incendio")
        {
            StartCoroutine(Melt());
        }
        else if (Time.time >= m_NextHint)
        {
            m_NextHint = Time.time + 8f;
            SalazarFx.Play(transform.position, SalazarFx.Denied(), 0.5f);
            SnakeRoomUtil.Say(hintMessage, 5f);
        }
    }

    IEnumerator Melt()
    {
        m_Melting = true;
        SalazarFx.Play(transform.position, SalazarFx.Open(), 0.9f);
        if (Wand.Instance != null) Wand.Instance.Sparkle(new Color(0.75f, 0.92f, 1f), 30);
        if (glow != null) glow.Set(1f);
        Debug.Log("[Salazar] The ice is melting (Incendio).");
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.3f, meltSeconds);
            // first it turns clear and wet, then it sinks and shrinks (lower and wider at first), the last bit goes quickly
            float q = Mathf.Clamp01(t), s = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((q - 0.12f) / 0.88f)), h = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((q - 0.05f) / 0.88f));
            if (m_Ice != null) m_Ice.SetFloat(MeltId, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(q * 2.2f)));
            if (shell != null) shell.localScale = new Vector3(m_ShellScale.x * Mathf.Max(0.001f, s), m_ShellScale.y * Mathf.Max(0.001f, h), m_ShellScale.z * Mathf.Max(0.001f, s));
            Wet(Mathf.Clamp01(q * 6f) * Mathf.Clamp01((1f - q) * 5f));
            yield return null;
        }
        Wet(0f);
        if (shell != null) shell.gameObject.SetActive(false);
        if (shellCollider != null) shellCollider.enabled = false;
        if (glow != null) glow.Set(0f);
        Melted = true;
        m_Melting = false;
        MeltedEvent?.Invoke();
    }

    /// <summary>Editor test: melt it as if Incendio had hit it.</summary>
    public void DebugMelt() { OnSpell("incendio"); }

    /// <summary>Frozen again (the room was reset).</summary>
    public void ResetIce()
    {
        StopAllCoroutines();
        Melted = false;
        m_Melting = false;
        Armed = false;
        Wet(0f); if (m_Ice != null) m_Ice.SetFloat(MeltId, 0f);
        if (shell != null) { shell.gameObject.SetActive(true); shell.localScale = m_ShellScale; }
        if (shellCollider != null) shellCollider.enabled = true;
        if (glow != null) glow.SetNow(0f);
    }
}
