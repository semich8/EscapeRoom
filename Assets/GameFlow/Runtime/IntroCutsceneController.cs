using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

/// <summary>
/// Intro cinematic (scene Intro_Cutscene, about 12 s + loading). The player is completely passive; everything happens in the world
/// around them (no screen, no text, no signs):
///   0-3 s    a moonlit Hogwarts corridor with burning torches; the end wall looks like plain stone
///   3-6 s    a small golden ball of light appears in front of the player and drifts, with a faint glowing trail, to the wall;
///            a gentle magical sound as it arrives
///   6-9 s    a real part of the wall slides aside (heavy stones), a warm light shines out of the secret passage, the ball floats
///            inside and vanishes in the depth
///   9-12 s   slow fade to black; short footsteps, a stone door slams and a bolt locks
///   12+ s    GameFlow loads SnakeRoom while the screen is still black, waits until it is ready, fades in to the lobby and only
///            then starts the timer.
/// The player's head is never moved. The sequence is a timeline in code (no animation asset). Locomotion is switched off for the
/// time of the cutscene (head tracking is untouched). Every key moment writes an "[Intro]" line to the Console (temporary).
/// The torches are lit with glowing quads, because the "Performance" URP asset (Low quality / Quest) switches additional lights
/// off; only the directional light is real. Enter / Space skips (development only).
/// </summary>
public class IntroCutsceneController : MonoBehaviour
{
    [Header("Filled in by the installer (C1)")]
    public Transform audioParent;
    public float length = 13.7f;
    public Light mainLight;
    public Transform[] corridorTorches;         // each has children Flame and Glow
    public Transform[] passageTorches;          // hidden behind the wall until it opens
    public Transform slab;                      // the part of the wall that slides aside
    public float openDistance = 2.5f;
    public Renderer passageMist;                // warm glow in the opening
    public GameObject slabDust;
    public Transform orb;                       // the ball of light (children: Core, Halo, Trail)
    public GameObject orbTrail;

    // timing (seconds)
    const float OrbAppear = 3.0f, OrbAtWall = 6.2f, ChimeAt = 5.0f;
    const float OpenStart = 6.0f, OpenEnd = 8.0f, OrbEnters = 7.6f, OrbGone = 9.6f;     // the opening stays visible from 8.0 to 11.0 s
    const float FadeAt = 11.0f, FadeLen = 2.6f;
    static readonly float[] StepTimes = { 11.4f, 11.9f, 12.35f, 12.8f };
    const float DoorAt = 13.2f, BoltAt = 13.4f;

    static readonly Color Moon = new Color(0.5f, 0.57f, 0.98f), Warm = new Color(1f, 0.74f, 0.45f);
    static readonly Color Amb = new Color(0.13f, 0.14f, 0.21f);
    static readonly Color MistTint = new Color(1f, 0.74f, 0.4f);

    class CueItem { public float t; public string tag; public Action act; public bool done; }
    readonly List<CueItem> m_Cues = new List<CueItem>();
    readonly Dictionary<Transform, Vector3> m_GlowBase = new Dictionary<Transform, Vector3>();
    MaterialPropertyBlock m_Mpb;
    bool m_Done, m_Frozen, m_Started;
    float m_T;
    float m_SlabX0;
    Vector3 m_OrbStart;
    Transform m_SlabAudio;
    Renderer[] m_OrbRenderers;

    void Start()
    {
        m_Mpb = new MaterialPropertyBlock();
        GameFlow.PrepareMenuScene();
        var cam = Camera.main;
        Debug.Log("[Intro] START  scene=" + gameObject.scene.name + "  XR headset=" + XRSettings.isDeviceActive +
                  "  render pipeline=" + (QualitySettings.renderPipeline != null ? QualitySettings.renderPipeline.name : "built-in") +
                  "  corridor torches=" + (corridorTorches != null ? corridorTorches.Length : 0) + "  slab=" + (slab != null) +
                  "  orb=" + (orb != null) + "  mainLight=" + (mainLight != null) + "  camera=" + (cam != null ? cam.name : "NONE"));
        DisableLocomotion();

        if (slab != null) m_SlabX0 = slab.localPosition.x;
        if (orb != null) { m_OrbStart = orb.position; m_OrbRenderers = orb.GetComponentsInChildren<Renderer>(true); }
        m_Started = true;
        PrepareInitialState();
        if (ConsumeDebugFlag())
        {
            m_Frozen = true;
            ShowOpenState();
            Debug.Log("[Intro DEBUG] frozen with the wall fully open: slab x=" + (slab != null ? slab.localPosition.x.ToString("0.00") : "?") + " (closed was " + m_SlabX0.ToString("0.00") + ")");
            GameFlow.FadeIn(0.5f);
            return;
        }

        var parent = audioParent != null ? audioParent : transform;
        var go = new GameObject("SlabAudio");
        go.transform.SetParent(parent, false);
        go.transform.position = slab != null ? new Vector3(0f, 2f, slab.position.z) : new Vector3(0f, 2f, 9f);
        m_SlabAudio = go.transform;

        var music = GameFlowAudio.Music("Music_Intro");
        if (music != null) GameFlowAudio.Make(parent, "Music", music, true, 0.5f, false).Play();
        GameFlowAudio.Make(parent, "Crackle", GameFlowAudio.Fire(), true, 0.18f, false).Play();
        BuildCues();
        GameFlow.FadeIn(1.2f);
    }

    /// <summary>The player must not walk, turn or teleport during the cutscene. Only the movement components are switched off;
    /// the headset tracking (the head and the hands) is not touched. The scene is unloaded afterwards, so nothing needs restoring.</summary>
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
        Debug.Log("[Intro] locomotion switched off: " + (off.Count > 0 ? string.Join(", ", off) : "(none found)"));
    }

    void PrepareInitialState()
    {
        if (corridorTorches != null) foreach (var t in corridorTorches) SetTorch(t, true);
        if (passageTorches != null) foreach (var t in passageTorches) SetTorch(t, true);   // hidden behind the stone until it moves
        if (slabDust != null) slabDust.SetActive(false);
        if (passageMist != null) passageMist.gameObject.SetActive(false);
        if (orb != null) orb.gameObject.SetActive(false);
        if (mainLight != null) { mainLight.color = Moon; mainLight.intensity = 0.8f; }
        RenderSettings.ambientLight = Amb;
    }

    void SetTorch(Transform t, bool on)
    {
        if (t == null) return;
        SetChild(t, "Flame", on);
        SetChild(t, "Light", on);
        var g = t.Find("Glow");
        if (g == null) return;
        if (!m_GlowBase.ContainsKey(t)) m_GlowBase[t] = g.localScale;
        g.gameObject.SetActive(on);
    }

    static void SetChild(Transform t, string name, bool on)
    {
        var c = t.Find(name);
        if (c != null) c.gameObject.SetActive(on);
    }

    // ------------------------------------------------------------------ debug: look at the opened wall without waiting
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

    /// <summary>Puts the scene into the state "wall fully open, warm light, ball of light inside the passage" (used by the debug menu).</summary>
    public void ShowOpenState()
    {
        if (m_Mpb == null) m_Mpb = new MaterialPropertyBlock();
        float x0 = m_Started ? m_SlabX0 : 0f;
        if (slab != null) { var p = slab.localPosition; p.x = x0 + openDistance; slab.localPosition = p; }
        if (passageMist != null) { passageMist.gameObject.SetActive(true); Tint(passageMist, MistTint, 0.45f); }
        if (passageTorches != null) foreach (var t in passageTorches) SetTorch(t, true);
        if (orb != null)
        {
            orb.gameObject.SetActive(true);
            orb.position = new Vector3(0f, 1.55f, (slab != null ? slab.position.z : 9f) + 2.5f);
            orb.localScale = Vector3.one;
        }
        if (mainLight != null) mainLight.color = Color.Lerp(Moon, Warm, 0.5f);
    }

    // ------------------------------------------------------------------ one-shot events (sound, switching things on, log lines)
    void BuildCues()
    {
        AddCue(0.05f, "0-3 s: moonlit corridor, torches burning, plain stone wall", null);
        AddCue(ChimeAt, "gentle magical sound (the light is about to reach the wall)", () => PlayAt(GameFlowAudio.Shimmer(), m_SlabAudio.position, 0.45f, false));
        AddCue(OrbAppear, "3-6 s: GOLDEN BALL OF LIGHT appears and drifts towards the wall", () =>
        {
            if (orb != null) { orb.position = m_OrbStart; orb.gameObject.SetActive(true); }
            if (orbTrail != null) orbTrail.SetActive(true);
        });
        AddCue(OrbAtWall, "the light reaches the wall", null);
        AddCue(OpenStart, "6-9 s: PART OF THE STONE WALL SLIDES ASIDE (heavy stones)", () =>
        {
            var g = GameFlowAudio.Make(m_SlabAudio, "Grind", GameFlowAudio.StoneGrind(), false, 1f, true, 3f, 30f);
            g.Play();
            if (slabDust != null) slabDust.SetActive(true);
            if (passageMist != null) passageMist.gameObject.SetActive(true);
        });
        AddCue(OpenEnd, "the secret passage is open, warm light shines out", () => { if (slabDust != null) slabDust.SetActive(false); });
        AddCue(OrbEnters, "the ball floats into the passage", null);
        AddCue(OrbGone, "the ball vanishes in the depth", () => { if (orb != null) orb.gameObject.SetActive(false); });
        AddCue(FadeAt, "9-12 s: FADE TO BLACK (entering the passage; the head is not moved)", () => GameFlow.FadeOut(FadeLen));
        for (int i = 0; i < StepTimes.Length; i++)
        {
            int n = i;
            AddCue(StepTimes[i], "footstep " + (n + 1), () => Footstep(n));
        }
        AddCue(DoorAt, "STONE DOOR SLAMS behind the player", () => PlayBehind(GameFlowAudio.Slam(), 1f, 1f));
        AddCue(BoltAt, "BOLT LOCKS", () => PlayBehind(GameFlowAudio.Bolt(), 1f, 1f));
        AddCue(length, "END -> GameFlow loads SnakeRoom in the black, then fades in", () => OnCutsceneEnd());
    }

    void AddCue(float t, string tag, Action a) { m_Cues.Add(new CueItem { t = t, tag = tag, act = a }); }

    void Footstep(int n)
    {
        var cam = Camera.main;
        if (cam == null) return;
        var p = cam.transform.position; p.y = 0.05f; p += cam.transform.right * ((n % 2 == 0) ? -0.15f : 0.15f);
        PlayAt(GameFlowAudio.Footstep(), p, 0.7f, false, 0.92f + 0.05f * n);
    }

    void PlayBehind(AudioClip clip, float volume, float pitch)
    {
        var cam = Camera.main;
        Vector3 f = cam != null ? cam.transform.forward : Vector3.forward; f.y = 0f;
        if (f.sqrMagnitude < 1e-4f) f = Vector3.forward;
        var p = (cam != null ? cam.transform.position : Vector3.zero) - f.normalized * 3f + Vector3.up * 0.5f;
        PlayAt(clip, p, volume, false, pitch);
    }

    void PlayAt(AudioClip clip, Vector3 pos, float volume, bool lowPitch, float pitch = 1f)
    {
        if (clip == null) return;
        var go = new GameObject("Sfx_" + clip.name);
        go.transform.SetParent(audioParent != null ? audioParent : transform, false);
        go.transform.position = pos;
        var s = go.AddComponent<AudioSource>();
        s.clip = clip; s.volume = volume; s.spatialBlend = 0.6f; s.minDistance = 3f; s.maxDistance = 30f; s.rolloffMode = AudioRolloffMode.Linear;
        s.pitch = lowPitch ? 0.62f : pitch;
        s.Play();
        Destroy(go, clip.length / Mathf.Max(0.3f, s.pitch) + 0.5f);
    }

    // ------------------------------------------------------------------ every frame
    void Update()
    {
        m_T += Time.deltaTime;
        var kb = Keyboard.current;
        if (!m_Frozen && kb != null && m_T > 1.5f && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) { Debug.Log("[Intro] skipped by key"); OnCutsceneEnd(); return; }
        if (m_Done || m_Frozen) return;

        for (int i = 0; i < m_Cues.Count; i++)
        {
            var c = m_Cues[i];
            if (!c.done && m_T >= c.t)
            {
                c.done = true;
                Debug.Log("[Intro t=" + m_T.ToString("0.00") + "] " + c.tag);
                if (c.act != null) c.act();
                if (m_Done) return;
            }
        }
        Evaluate(m_T);
        if (m_T > length + 4f) { Debug.LogWarning("[Intro] safety net: the end cue did not fire"); OnCutsceneEnd(); }
    }

    static float Ramp(float t, float a, float b) { return Mathf.Clamp01((t - a) / (b - a)); }
    static float Smooth(float u) { return u * u * (3f - 2f * u); }

    void LateUpdate()
    {
        // the ball of light always faces the viewer
        var cam = Camera.main;
        if (orb == null || cam == null || !orb.gameObject.activeSelf) return;
        foreach (var r in m_OrbRenderers)
            if (r != null && r.name != "Trail") r.transform.rotation = Quaternion.LookRotation(r.transform.position - cam.transform.position);
    }

    void Evaluate(float t)
    {
        // torch glows flicker gently
        Flicker(corridorTorches, t);
        Flicker(passageTorches, t);

        // the wall slab
        if (slab != null)
        {
            var p = slab.localPosition; p.x = m_SlabX0 + openDistance * Smooth(Ramp(t, OpenStart, OpenEnd)); slab.localPosition = p;
        }
        // warm light shining out of the opened passage
        if (passageMist != null && passageMist.gameObject.activeSelf)
            Tint(passageMist, MistTint, 0.45f * Smooth(Ramp(t, OpenStart, OpenEnd)) * (1f + 0.06f * Mathf.Sin(t * 3f)));
        if (mainLight != null) mainLight.color = Color.Lerp(Moon, Color.Lerp(Moon, Warm, 0.5f), Smooth(Ramp(t, OpenStart, OpenEnd)));

        // the ball of light: appears, drifts to the wall, waits for it to open, floats inside and vanishes
        if (orb != null && orb.gameObject.activeSelf)
        {
            float wallZ = slab != null ? slab.position.z - 0.45f : 8.5f;
            Vector3 pos;
            if (t < OrbAtWall)
            {
                float u = Smooth(Ramp(t, OrbAppear, OrbAtWall));
                pos = Vector3.Lerp(m_OrbStart, new Vector3(0f, 1.6f, wallZ), u);
                pos.y += 0.12f * Mathf.Sin((t - OrbAppear) * 2.2f);
                pos.x += 0.18f * Mathf.Sin((t - OrbAppear) * 1.5f) * (1f - u);
            }
            else if (t < OrbEnters)
            {
                pos = new Vector3(0f, 1.6f + 0.05f * Mathf.Sin(t * 3f), wallZ);
            }
            else
            {
                float u = Ramp(t, OrbEnters, OrbGone);
                pos = new Vector3(0f, 1.55f, Mathf.Lerp(wallZ, wallZ + 8f, u * u * 0.5f + u * 0.5f));
            }
            orb.position = pos;
            float s = Smooth(Ramp(t, OrbAppear, OrbAppear + 0.6f)) * (1f - Smooth(Ramp(t, OrbEnters + 0.25f, OrbGone)));
            orb.localScale = Vector3.one * Mathf.Max(0.001f, s * (1f + 0.07f * Mathf.Sin(t * 8f)));
        }
    }

    void Flicker(Transform[] arr, float t)
    {
        if (arr == null) return;
        for (int i = 0; i < arr.Length; i++)
        {
            var tr = arr[i];
            if (tr == null || !m_GlowBase.ContainsKey(tr)) continue;
            var g = tr.Find("Glow");
            if (g != null && g.gameObject.activeSelf) g.localScale = m_GlowBase[tr] * (1f + 0.06f * Mathf.Sin(t * 9f + i * 1.7f));
        }
    }

    void Tint(Renderer r, Color baseColor, float alpha)
    {
        if (r == null) return;
        r.GetPropertyBlock(m_Mpb);
        var c = baseColor; c.a = Mathf.Max(0f, alpha);
        m_Mpb.SetColor("_BaseColor", c);
        r.SetPropertyBlock(m_Mpb);
    }

    /// <summary>Called by the timeline at the end (and by Enter / Space for development).</summary>
    public void OnCutsceneEnd()
    {
        if (m_Done) return;
        m_Done = true;
        Debug.Log("[Intro] OnCutsceneEnd -> GameFlow.StartGame()");
        GameFlow.StartGame();
    }
}
