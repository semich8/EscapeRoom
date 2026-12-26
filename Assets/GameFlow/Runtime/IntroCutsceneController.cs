using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

/// <summary>
/// FINAL POLISH V9: the automatic first-person intro (scene Intro_Cutscene), about 7.5 seconds, with NO input from the player.
/// The corridor is a copy of the REAL entrance lobby of the Basilisk room (same width 3.2 m, height 3.0 m, length 5.3 m, same materials, torches, banners, ribs, beams,
/// white-stone doorframe), built by the installer with the lobby's own builder helpers.
///
/// The camera is moved by a real AnimationClip ("Intro_Cutscene", an Animator on the scene's root object): position, yaw, pitch and roll of the wrapper object
/// "IntroCameraRig", which is the PARENT of the XR rig. Head tracking keeps working inside the wrapper (it only changes the rig's local pose), so the headset does not
/// cancel the animation. The clip also drops the stone door. This script only adds what a clip cannot: sounds, dust, the torches going out, the darkening and the hand-over.
///
///   0.0 - 2.5 s  the camera walks a few steps forward by itself (footsteps, a little head bob)
///   2.5 - 3.0 s  a sudden, heavy stone mechanism grinds BEHIND the player
///   2.9 - 4.0 s  the view turns quickly backward (a small flinch first, a tiny overshoot)
///   4.1 - 4.9 s the stone door falls from the ceiling slot, faster and faster, closing the passage the player came from
///   4.9 s        the slam: deep boom, a puff of dust, a short shake
///   5.2 - 6.4 s  the torches go out, the walls go dark, the screen goes completely black (the candles are NOT lit again in this scene)
///   7.5 s        GameFlow.StartGame(): the real lobby of the Basilisk room, a short fade-in, and only then the 10-minute timer
/// Skip (development): Enter or Space after the first second.
/// </summary>
public class IntroCutsceneController : MonoBehaviour
{
    [Header("Filled in by the installer")]
    public Transform audioParent;
    public Transform cameraRig;                 // the animated wrapper that holds the XR rig
    public Transform slab;                      // the stone door (animated by the clip)
    public Transform doorwayPoint;              // centre of the doorway the door closes (sounds)
    public GameObject[] torchObjects;           // each torch group (flame, halo, pool): switched off when the lights go out
    public GameObject dust;                     // a one-shot puff
    public float length = 7.5f;

    // timeline (seconds) - must match the clip made by the installer
    const float Step1 = 0.45f, StepEvery = 0.55f, WalkEnd = 2.5f;
    const float MechanismAt = 2.5f, DoorSound = 4.0f, ImpactAt = 4.9f;
    const float OutAt = 5.2f, OutStagger = 0.18f, DarkEnd = 6.2f, BlackFadeAt = 5.9f;

    float m_T;
    bool m_Mech, m_Door, m_Impact, m_Out, m_Done, m_Black;
    int m_StepsDone;
    readonly List<Renderer> m_Rends = new List<Renderer>();
    readonly List<Color> m_Base = new List<Color>();
    MaterialPropertyBlock m_Mpb;
    float m_LastK = 1f;

    void Start()
    {
        m_Mpb = new MaterialPropertyBlock();
        GameFlow.PrepareMenuScene();
        var cam = Camera.main;
        Debug.Log("[Intro V9] START scene=" + gameObject.scene.name + "  XR headset=" + XRSettings.isDeviceActive + "  rig wrapper=" + (cameraRig != null ? cameraRig.name : "MISSING") + "  slab=" + (slab != null)
                  + "  torches=" + (torchObjects != null ? torchObjects.Length : 0) + "  camera=" + (cam != null ? cam.name : "NONE")
                  + "  animator=" + (GetComponent<Animator>() != null && GetComponent<Animator>().runtimeAnimatorController != null));
        if (ConsumeDebugFlag()) { m_Done = true; GameFlow.FadeIn(0.5f); Debug.Log("[Intro V9 DEBUG] frozen in the start state."); var a = GetComponent<Animator>(); if (a != null) a.enabled = false; return; }
        DisableLocomotion();
        foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            var m = r.sharedMaterial;
            if (m == null || !m.HasProperty("_BaseColor") || r is ParticleSystemRenderer) continue;
            if (cameraRig != null && r.transform.IsChildOf(cameraRig)) continue;     // V15: the rig is a child of World, so its root was the whole scene and nothing went dark
            m_Rends.Add(r); m_Base.Add(m.GetColor("_BaseColor"));
        }
        if (dust != null) dust.SetActive(false);
        GameFlow.FadeIn(0.8f);
        Debug.Log("[Intro V9] automatic cutscene: " + length.ToString("0.0") + " s, " + m_Rends.Count + " surfaces can be darkened. Enter / Space skips.");
    }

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

    /// <summary>Kept for the installer's debug menu (Edit mode): nothing to change.</summary>
    public void ShowOpenState() { }

    /// <summary>No walking, turning or teleporting during the cutscene (the head tracking itself is not touched).</summary>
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
        var cc = FindFirstObjectByType<CharacterController>();
        if (cc != null && cc.enabled) { cc.enabled = false; off.Add("CharacterController"); }
        Debug.Log("[Intro V9] input / locomotion switched off: " + (off.Count > 0 ? string.Join(", ", off) : "(none found)"));
    }

    void Update()
    {
        if (m_Done) return;
        m_T += Time.deltaTime;
        var kb = Keyboard.current;
        if (kb != null && m_T > 1f && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) { Debug.Log("[Intro V9] skipped by key"); Finish(); return; }

        // footsteps while the camera walks
        while (m_StepsDone < 5 && m_T >= Step1 + m_StepsDone * StepEvery && m_T < WalkEnd + 0.1f)
        {
            var cam = Camera.main;
            PlayAt(GameFlowAudio.Footstep(), cam != null ? cam.transform.position + Vector3.down * 1.4f : transform.position, 0.45f, Random.Range(0.92f, 1.05f), 0.3f);
            m_StepsDone++;
        }
        if (!m_Mech && m_T >= MechanismAt)
        {
            m_Mech = true;
            PlayAt(GameFlowAudio.StoneGrind(), BehindPoint(), 1f, 0.62f, 0.8f);
            PlayAt(GameFlowAudio.Gate(), BehindPoint(), 0.7f, 0.8f, 0.8f);
            Haptic(0.25f, 0.4f);
            Debug.Log("[Intro V9 t=" + m_T.ToString("0.0") + "] a heavy stone mechanism starts behind the player");
        }
        if (!m_Door && m_T >= DoorSound)
        {
            m_Door = true;
            PlayAt(GameFlowAudio.StoneGrind(), BehindPoint(), 1f, 0.85f, 0.8f);
            Debug.Log("[Intro V9 t=" + m_T.ToString("0.0") + "] the stone door starts to fall (the player is facing it)");
        }
        if (!m_Impact && m_T >= ImpactAt)
        {
            m_Impact = true;
            PlayAt(GameFlowAudio.Slam(), BehindPoint(), 1f, 0.72f, 0.7f);
            PlayAt(GameFlowAudio.Thud(), BehindPoint(), 0.8f, 0.6f, 0.7f);
            if (dust != null) { dust.SetActive(false); dust.SetActive(true); }
            Haptic(0.9f, 0.35f);
            Debug.Log("[Intro V9 t=" + m_T.ToString("0.0") + "] SLAM: the door hit the floor (dust, shake)");
        }
        if (m_T >= OutAt)
        {
            if (torchObjects != null)
                for (int i = 0; i < torchObjects.Length; i++)
                    if (torchObjects[i] != null && torchObjects[i].activeSelf && m_T >= OutAt + i * OutStagger) torchObjects[i].SetActive(false);
            if (!m_Out) { m_Out = true; Debug.Log("[Intro V9 t=" + m_T.ToString("0.0") + "] the lights go out (the candles stay out: they are never lit again in this scene)"); }
            SetDark(Mathf.Lerp(1f, 0.0f, Smooth(Mathf.Clamp01((m_T - OutAt) / (DarkEnd - OutAt)))));
        }
        if (!m_Black && m_T >= BlackFadeAt)
        {
            m_Black = true;
            GameFlow.FadeOut(0.6f);                       // completely black, from here straight into the real lobby
            Debug.Log("[Intro V9 t=" + m_T.ToString("0.0") + "] screen goes completely black");
        }
        if (m_T >= length) Finish();
    }

    Vector3 BehindPoint() { return doorwayPoint != null ? doorwayPoint.position : transform.position; }
    static float Smooth(float u) { return u * u * (3f - 2f * u); }

    /// <summary>k = 1: the normal lobby look; 0: black. (The lobby's own shader ignores scene lights, so the tint of every surface is scaled.)</summary>
    void SetDark(float k)
    {
        if (Mathf.Abs(k - m_LastK) < 0.004f) return;
        m_LastK = k;
        for (int i = 0; i < m_Rends.Count; i++)
        {
            var r = m_Rends[i];
            if (r == null) continue;
            r.GetPropertyBlock(m_Mpb);
            var c = m_Base[i];
            m_Mpb.SetColor("_BaseColor", new Color(c.r * k, c.g * k, c.b * k, c.a));
            r.SetPropertyBlock(m_Mpb);
        }
    }

    void PlayAt(AudioClip clip, Vector3 pos, float volume, float pitch, float spatial)
    {
        if (clip == null) return;
        var go = new GameObject("Sfx_" + clip.name);
        go.transform.SetParent(audioParent != null ? audioParent : transform, false);
        go.transform.position = pos;
        var s = go.AddComponent<AudioSource>();
        s.clip = clip; s.volume = volume; s.spatialBlend = spatial; s.minDistance = 3f; s.maxDistance = 30f; s.rolloffMode = AudioRolloffMode.Linear;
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

    /// <summary>Animation event at the end of the clip (and Enter / Space for development): hands over to GameFlow, which loads the real lobby, fades in and then starts the timer.</summary>
    public void OnCutsceneEnd() { Finish(); }

    void Finish()
    {
        if (m_Done) return;
        m_Done = true;
        Debug.Log("[Intro V9] END at t=" + m_T.ToString("0.0") + " -> GameFlow.StartGame() (the real lobby, a short fade-in, then the 10-minute timer). The timer was NOT started before this point.");
        GameFlow.StartGame();
    }
}
