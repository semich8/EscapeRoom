using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

/// <summary>
/// FINAL POLISH V8: the new, simple intro (scene Intro_Cutscene). The corridor looks like the chess lobby of the Basilisk room (same materials, torches, floor).
///   1. WALK    The player stands near the entrance and walks a few steps forward by themself (normal locomotion; in a headset they may also simply walk).
///   2. TRIGGER When the head crosses the trigger plane (3.5 m ahead) a heavy stone slab comes down behind the player: a low grinding sound, the slab drops
///              slowly and then heavily, a deep slam, a puff of dust.  The player's head and the XR camera are NEVER moved or turned: the sound, the dust
///              and the darkness tell the story even if they keep looking forward.
///   3. DARK    The corridor slowly darkens (lights, ambient light, torch glow and flames dim down; a faint ember glow stays so nothing flashes).
///   4. LIGHT   The light slowly returns to the normal lobby lighting.
///   5. START   GameFlow.StartGame(): fade out, load SnakeRoom (its lobby), fade in, and ONLY THEN the shared 10-minute timer starts (GameFlow does this, unchanged).
/// Safety: the slab only falls when the player's head is more than 1.2 m in front of it (it can never close on the player; it stands 3.2 m behind the start point
/// and the trigger is 3.5 m ahead of it). After the trigger, walking and teleporting are switched off (the head tracking is not touched). If the player never
/// crosses the trigger, it fires by itself after 45 s so nobody is stuck. There are no puzzles in this scene, and the timer does not exist yet.
/// Testing on a PC without a headset: W / A / S / D or the arrow keys walk the player forward (when no headset is active), T fires the trigger at once,
/// Enter / Space skips the whole intro (development only).
/// </summary>
public class IntroCutsceneController : MonoBehaviour
{
    [Header("Filled in by the installer")]
    public Transform audioParent;
    public Light mainLight;
    public Transform[] torches;                 // each has children Flame and Glow (V8: the corridor's wall torches)
    public Transform slab;                      // the stone slab, in its CLOSED position (it starts raised by slabRaise)
    public float slabRaise = 4.4f;
    public Transform doorwayPoint;              // centre of the doorway the slab closes (for the distance check and the sounds)
    public Transform triggerPlane;              // the trigger: crossing its +z side fires the sequence
    public Collider slabCollider;
    public GameObject dust;                     // a one-shot puff
    public float length = 8f;                   // (kept for the installer's debug menus)

    // timing after the trigger (seconds)
    const float GrindAt = 0.3f, FallStart = 0.6f, FallEnd = 2.8f;
    const float DarkStart = 3.0f, DarkEnd = 4.6f, DarkHoldEnd = 5.5f, LightEnd = 7.6f, StartAt = 8.4f;
    const float MinDark = 0.06f;
    const float SafeDistance = 1.2f, AutoFireAfter = 45f, PcSpeed = 1.5f;

    static readonly Color Moon = new Color(0.5f, 0.57f, 0.98f);
    static readonly Color Amb = new Color(0.13f, 0.14f, 0.21f);

    enum Phase { Walk, Closing, Dark, Light, Finished }
    Phase m_Phase = Phase.Walk;
    float m_T, m_PhaseT, m_MainBase;
    bool m_Started, m_Done, m_Slammed, m_Grind, m_Fired;
    Color m_FogBase;
    MaterialPropertyBlock m_Mpb;
    readonly List<Renderer> m_Glows = new List<Renderer>();
    readonly List<Color> m_GlowBase = new List<Color>();
    readonly Dictionary<Transform, Vector3> m_GlowScale = new Dictionary<Transform, Vector3>();
    Vector3 m_SlabClosed;

    void Start()
    {
        m_Mpb = new MaterialPropertyBlock();
        GameFlow.PrepareMenuScene();
        var cam = Camera.main;
        Debug.Log("[Intro V8] START scene=" + gameObject.scene.name + "  XR headset=" + XRSettings.isDeviceActive + "  torches=" + (torches != null ? torches.Length : 0)
                  + "  slab=" + (slab != null) + "  trigger=" + (triggerPlane != null) + "  mainLight=" + (mainLight != null) + "  camera=" + (cam != null ? cam.name : "NONE"));
        if (slab != null) m_SlabClosed = slab.localPosition;
        if (mainLight != null) m_MainBase = mainLight.intensity;
        m_FogBase = RenderSettings.fogColor;
        CollectGlows();
        PrepareInitialState();
        m_Started = true;
        if (ConsumeDebugFlag()) { m_Phase = Phase.Finished; m_Done = true; GameFlow.FadeIn(0.5f); Debug.Log("[Intro V8 DEBUG] frozen in the start state."); return; }

        var parent = audioParent != null ? audioParent : transform;
        var music = GameFlowAudio.Music("Music_Intro");
        if (music != null) GameFlowAudio.Make(parent, "Music", music, true, 0.5f, false).Play();
        GameFlow.FadeIn(1.2f);
        Debug.Log("[Intro V8] The player may walk forward. The trigger is at corridor z " + (triggerPlane != null ? triggerPlane.position.z.ToString("0.0") : "?") + ". PC test: W/A/S/D walk, T = trigger, Enter/Space = skip.");
    }

    void CollectGlows()
    {
        m_Glows.Clear(); m_GlowBase.Clear();
        if (torches == null) return;
        foreach (var t in torches)
        {
            if (t == null) continue;
            foreach (var childName in new[] { "Glow", "Flame" })
            {
                var c = t.Find(childName);
                if (c == null) continue;
                foreach (var r in c.GetComponentsInChildren<Renderer>(true))
                {
                    var m = r.sharedMaterial;
                    m_Glows.Add(r);
                    m_GlowBase.Add(m != null && m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white);
                }
            }
            var g = t.Find("Glow");
            if (g != null) m_GlowScale[t] = g.localScale;
        }
    }

    void PrepareInitialState()
    {
        if (slab != null) { var p = m_SlabClosed; p.y += slabRaise; slab.localPosition = p; }
        if (slabCollider != null) slabCollider.enabled = false;
        if (dust != null) dust.SetActive(false);
        if (mainLight != null) { mainLight.color = Moon; mainLight.intensity = m_MainBase > 0f ? m_MainBase : 0.8f; }
        RenderSettings.ambientLight = Amb;
        SetDark(1f);
    }

    /// <summary>Kept for the installer's debug menu (Edit mode): nothing to change, the scene is in its start state.</summary>
    public void ShowOpenState() { }

    // ------------------------------------------------------------------ debug
#if UNITY_EDITOR
    static bool ConsumeDebugFlag()
    {
        bool b = UnityEditor.EditorPrefs.GetBool("GF_IntroDebugOpen", false);
        if (b) UnityEditor.EditorPrefs.SetBool("GF_IntroDebugOpen", false);      // one time only
        return b;
    }
#else
    static bool ConsumeDebugFlag() { return false; }
#endif

    // ------------------------------------------------------------------ locomotion
    /// <summary>After the trigger the player must not walk, turn or teleport (the head tracking is not touched: nothing here moves or rotates the camera).</summary>
    void DisableLocomotion()
    {
        var off = new List<string>();
        foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (mb == null || mb == this || !mb.enabled) continue;
            string n = mb.GetType().Name;
            bool movement = n.EndsWith("Provider") && (n.Contains("Move") || n.Contains("Turn") || n.Contains("Teleport") || n.Contains("Climb") || n.Contains("Jump") || n.Contains("Locomotion"));
            if (movement || n == "LocomotionMediator" || n == "LocomotionSystem") { mb.enabled = false; off.Add(n); }
        }
        Debug.Log("[Intro V8] locomotion switched off for the dark part: " + (off.Count > 0 ? string.Join(", ", off) : "(none found)"));
    }

    // ------------------------------------------------------------------ frame loop
    void Update()
    {
        if (m_Done && m_Phase == Phase.Finished) return;
        float dt = Time.deltaTime;
        m_T += dt;
        var kb = Keyboard.current;
        if (kb != null && m_T > 1.5f && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) { Debug.Log("[Intro V8] skipped by key"); Finish(); return; }

        Flicker();
        var cam = Camera.main;
        switch (m_Phase)
        {
            case Phase.Walk:
                if (cam != null)
                {
                    PcWalk(cam, kb, dt);
                    if (!m_Fired && CrossedTrigger(cam.transform.position)) Fire("the head crossed the trigger plane");
                }
                if (!m_Fired && kb != null && kb.tKey.wasPressedThisFrame) Fire("test key T");
                if (!m_Fired && m_T > AutoFireAfter) Fire("45 s passed without crossing the trigger (safety net)");
                break;
            case Phase.Closing:
                m_PhaseT += dt;
                TickClosing(cam);
                break;
            case Phase.Dark:
            case Phase.Light:
                m_PhaseT += dt;
                TickLight();
                break;
        }
    }

    bool CrossedTrigger(Vector3 head)
    {
        if (triggerPlane == null) return false;
        Vector3 lp = triggerPlane.InverseTransformPoint(head);
        return lp.z >= 0f;
    }

    /// <summary>PC without a headset: W/A/S/D or the arrows move the player (only the XR origin's position; never the camera's rotation).</summary>
    void PcWalk(Camera cam, Keyboard kb, float dt)
    {
        if (kb == null || XRSettings.isDeviceActive) return;
        float f = (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1f : 0f);
        float r = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
        if (Mathf.Approximately(f, 0f) && Mathf.Approximately(r, 0f)) return;
        Transform rig = cam.transform.root;
        Vector3 fwd = cam.transform.forward; fwd.y = 0f; if (fwd.sqrMagnitude < 1e-4f) fwd = rig.forward; fwd.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, fwd);
        Vector3 step = (fwd * f + right * r).normalized * PcSpeed * dt;
        Vector3 next = rig.position + step;
        if (triggerPlane != null)                                  // stay inside the corridor: never out of its walls, never past the far door
        {
            Vector3 lp = triggerPlane.InverseTransformPoint(next);
            if (Mathf.Abs(lp.x) > 1.9f || lp.z > 8.5f) return;
            if (doorwayPoint != null && Vector3.Dot(next - doorwayPoint.position, triggerPlane.forward) < 1.0f) return;
        }
        rig.position = next;
    }

    void Fire(string why)
    {
        if (m_Fired) return;
        m_Fired = true;
        Debug.Log("[Intro V8 t=" + m_T.ToString("0.0") + "] TRIGGER: " + why + ". The stone slab closes behind the player.");
        DisableLocomotion();
        m_Phase = Phase.Closing;
        m_PhaseT = 0f;
    }

    void TickClosing(Camera cam)
    {
        // the slab never closes on the player: it waits while the head is nearer than SafeDistance (this cannot happen with the real distances; it is a safety net)
        if (m_PhaseT >= FallStart && !m_Slammed && cam != null && doorwayPoint != null && triggerPlane != null)
        {
            float ahead = Vector3.Dot(cam.transform.position - doorwayPoint.position, triggerPlane.forward);
            if (ahead < SafeDistance) { m_PhaseT = FallStart; return; }
        }
        if (!m_Grind && m_PhaseT >= GrindAt)
        {
            m_Grind = true;
            var at = doorwayPoint != null ? doorwayPoint.position : transform.position;
            PlayAt(GameFlowAudio.StoneGrind(), at + Vector3.up * 1.2f, 1f, 0.8f);
            Debug.Log("[Intro V8] the stone slab starts to grind down");
        }
        if (slab != null)
        {
            float u = Mathf.Clamp01((m_PhaseT - FallStart) / (FallEnd - FallStart));
            float e = Mathf.Pow(u, 2.4f);                           // slow at first, heavy at the end
            var p = m_SlabClosed; p.y += slabRaise * (1f - e);
            slab.localPosition = p;
            if (u > 0.02f && slabCollider != null && !slabCollider.enabled) slabCollider.enabled = true;
        }
        if (!m_Slammed && m_PhaseT >= FallEnd)
        {
            m_Slammed = true;
            if (slab != null) slab.localPosition = m_SlabClosed;
            var at = doorwayPoint != null ? doorwayPoint.position : transform.position;
            PlayAt(GameFlowAudio.Slam(), at + Vector3.up * 1.0f, 1f, 1f);
            if (dust != null) { dust.SetActive(false); dust.SetActive(true); }
            Haptic(0.7f, 0.25f);
            Debug.Log("[Intro V8] SLAM: the slab is closed. Now the corridor darkens.");
        }
        if (m_Slammed && m_PhaseT >= DarkStart) { m_Phase = Phase.Dark; }
    }

    void TickLight()
    {
        float t = m_PhaseT;
        float k;
        if (t < DarkEnd) k = Mathf.Lerp(1f, MinDark, Smooth(Ramp(t, DarkStart, DarkEnd)));
        else if (t < DarkHoldEnd) k = MinDark;
        else k = Mathf.Lerp(MinDark, 1f, Smooth(Ramp(t, DarkHoldEnd, LightEnd)));
        if (t >= DarkHoldEnd && m_Phase == Phase.Dark) { m_Phase = Phase.Light; Debug.Log("[Intro V8] the light returns slowly"); }
        SetDark(k);
        if (t >= StartAt) Finish();
    }

    static float Ramp(float t, float a, float b) { return Mathf.Clamp01((t - a) / (b - a)); }
    static float Smooth(float u) { return u * u * (3f - 2f * u); }

    /// <summary>k = 1: the normal lobby lighting; k near 0: nearly dark (a faint ember glow of the torches stays).</summary>
    void SetDark(float k)
    {
        if (mainLight != null) mainLight.intensity = (m_MainBase > 0f ? m_MainBase : 0.8f) * k;
        RenderSettings.ambientLight = Amb * k;
        RenderSettings.fogColor = m_FogBase * Mathf.Lerp(0.2f, 1f, k);
        float glow = Mathf.Lerp(0.12f, 1f, k);
        for (int i = 0; i < m_Glows.Count; i++)
        {
            var r = m_Glows[i];
            if (r == null) continue;
            r.GetPropertyBlock(m_Mpb);
            var c = m_GlowBase[i];
            m_Mpb.SetColor("_BaseColor", new Color(c.r * glow, c.g * glow, c.b * glow, c.a * glow));
            r.SetPropertyBlock(m_Mpb);
        }
    }

    void Flicker()
    {
        if (torches == null) return;
        float t = Time.time;
        for (int i = 0; i < torches.Length; i++)
        {
            var tr = torches[i];
            if (tr == null || !m_GlowScale.ContainsKey(tr)) continue;
            var g = tr.Find("Glow");
            if (g != null && g.gameObject.activeSelf) g.localScale = m_GlowScale[tr] * (1f + 0.05f * Mathf.Sin(t * 9f + i * 1.7f));
        }
    }

    // ------------------------------------------------------------------ sound and touch
    void PlayAt(AudioClip clip, Vector3 pos, float volume, float pitch)
    {
        if (clip == null) return;
        var go = new GameObject("Sfx_" + clip.name);
        go.transform.SetParent(audioParent != null ? audioParent : transform, false);
        go.transform.position = pos;
        var s = go.AddComponent<AudioSource>();
        s.clip = clip; s.volume = volume; s.spatialBlend = 0.7f; s.minDistance = 3f; s.maxDistance = 30f; s.rolloffMode = AudioRolloffMode.Linear;
        s.pitch = pitch;
        SalazarBus.Route(s, SalazarBus.Bus.Sfx);
        s.Play();
        Destroy(go, clip.length / Mathf.Max(0.3f, pitch) + 0.5f);
    }

    static void Haptic(float amplitude, float seconds)
    {
        foreach (var node in new[] { XRNode.LeftHand, XRNode.RightHand })
        {
            var dev = InputDevices.GetDeviceAtXRNode(node);
            if (dev.isValid && dev.TryGetHapticCapabilities(out var caps) && caps.supportsImpulse) dev.SendHapticImpulse(0, amplitude, seconds);
        }
    }

    // ------------------------------------------------------------------ end
    /// <summary>Called at the end of the sequence (and by Enter / Space for development): hands over to GameFlow, which loads the room and starts the timer after the fade-in.</summary>
    public void OnCutsceneEnd() { Finish(); }

    void Finish()
    {
        if (m_Done) return;
        m_Done = true;
        m_Phase = Phase.Finished;
        SetDark(1f);
        Debug.Log("[Intro V8] END -> GameFlow.StartGame() (fade out, load SnakeRoom, fade in, then the 10-minute timer starts)");
        GameFlow.StartGame();
    }
}
