using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Intro cinematic (scene Intro_Cutscene, about 11 s). The player stands in a dim antechamber in front of a big framed "window".
/// The window shows a separate cinematic camera that flies down a corridor to an ancient stone gate; the gate opens, the camera
/// passes through, and the gate closes and locks behind it. The player's own head is never moved.
/// The Animator (built by the installer) animates the camera, the gate and the lights and calls OnCutsceneEnd at the end.
/// Enter / Space skips (development only).
/// </summary>
public class IntroCutsceneController : MonoBehaviour
{
    public Canvas[] canvases;
    public Transform audioParent;
    public float length = 11f;
    [Header("Sound times (seconds)")]
    public float gateOpenSoundAt = 3.0f;
    public float gateCloseSoundAt = 8.1f;
    public float lockThudAt = 9.2f;

    bool m_Done;
    float m_Born;

    void Start()
    {
        GameFlow.PrepareMenuScene();
        var cam = Camera.main;
        foreach (var c in canvases) if (c != null) c.worldCamera = cam;
        m_Born = Time.time;
        var parent = audioParent != null ? audioParent : transform;
        var music = GameFlowAudio.Music("Music_Intro");
        if (music != null) GameFlowAudio.Make(parent, "Music", music, true, 0.5f, false).Play();
        var fire = GameFlowAudio.Make(parent, "Crackle", GameFlowAudio.Fire(), true, 0.18f, false);
        fire.Play();
        StartCoroutine(Sounds(parent));
        GameFlow.FadeIn(1.2f);
    }

    IEnumerator Sounds(Transform parent)
    {
        var groan = GameFlowAudio.Make(parent, "GateGroan", GameFlowAudio.Gate(), false, 0.7f, false);
        var thud = GameFlowAudio.Make(parent, "Thud", GameFlowAudio.Thud(), false, 0.9f, false);
        yield return new WaitForSeconds(gateOpenSoundAt);
        groan.Play();
        yield return new WaitForSeconds(gateCloseSoundAt - gateOpenSoundAt);
        groan.Play();
        yield return new WaitForSeconds(lockThudAt - gateCloseSoundAt);
        thud.Play();
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb != null && Time.time - m_Born > 1.5f && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) OnCutsceneEnd();
        if (!m_Done && Time.time - m_Born > length + 4f) OnCutsceneEnd();      // safety net
    }

    /// <summary>Animation Event at the last frame.</summary>
    public void OnCutsceneEnd()
    {
        if (m_Done) return;
        m_Done = true;
        GameFlow.StartGame();
    }
}
