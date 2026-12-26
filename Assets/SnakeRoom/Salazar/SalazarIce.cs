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
    public string hintMessage = "הקרח הקסום קופא סביב המפתח. אולי אש תפתור את זה.";
    public float meltSeconds = 2.4f;

    /// <summary>True from the moment the puzzle wants the player to melt it.</summary>
    public bool Armed { get; set; }
    public bool Melted { get; private set; }
    /// <summary>V7: true from the moment Incendio hits until the ice is gone.</summary>
    public bool IsMelting => m_Melting;
    public event System.Action MeltedEvent;

    Vector3 m_ShellScale;
    float m_NextHint;
    bool m_Melting;

    public override bool Targetable { get { return Armed && !Melted; } }

    void Awake()
    {
        if (shell != null) m_ShellScale = shell.localScale;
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
            float s = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
            if (shell != null) shell.localScale = m_ShellScale * Mathf.Max(0.001f, s);
            yield return null;
        }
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
        if (shell != null) { shell.gameObject.SetActive(true); shell.localScale = m_ShellScale; }
        if (shellCollider != null) shellCollider.enabled = true;
        if (glow != null) glow.SetNow(0f);
    }
}
