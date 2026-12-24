using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// The Opening scene: menu (story + controls + "התחל משחק" button), then a short cutscene played by the Animator,
/// then GameFlow.StartGame(). The player's head is never moved: the cutscene animates the WORLD around the player.
/// PC test: Enter or Space presses Start (press again during the cutscene to skip it); a mouse click on the button also works.
/// </summary>
public class OpeningSceneController : MonoBehaviour
{
    public Button startButton;
    public CanvasGroup[] menuGroups;
    public Animator cutsceneAnimator;
    public float cutsceneSeconds = 13f;
    public Transform audioParent;
    public Canvas[] canvases;

    AudioSource m_Music, m_Click, m_Sting;
    bool m_Started, m_Finished;
    float m_StartTime;

    void Start()
    {
        GameFlow.PrepareMenuScene();
        var cam = Camera.main;
        foreach (var c in canvases) if (c != null) c.worldCamera = cam;

        var parent = audioParent != null ? audioParent : transform;
        var music = GameFlowAudio.Music("Music_Opening");
        if (music != null) { m_Music = GameFlowAudio.Make(parent, "Music", music, true, 0.5f, false); m_Music.Play(); }
        var fire = GameFlowAudio.Make(parent, "CandleCrackle", GameFlowAudio.Fire(), true, 0.22f, true, 1.5f, 10f);
        fire.transform.localPosition = new Vector3(0f, 1.5f, 0.5f);
        fire.Play();
        m_Click = GameFlowAudio.Make(parent, "Click", GameFlowAudio.Click(), false, 0.8f, false);

        if (startButton != null) { startButton.onClick.RemoveListener(OnStartPressed); startButton.onClick.AddListener(OnStartPressed); }
        GameFlow.FadeIn(1.6f);
    }

    void OnDestroy() { if (startButton != null) startButton.onClick.RemoveListener(OnStartPressed); }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
        {
            if (!m_Started) OnStartPressed();
            else if (Time.time - m_StartTime > 1.5f) FinishCutscene();     // skip
        }
        var mouse = Mouse.current;
        if (!m_Started && mouse != null && mouse.leftButton.wasPressedThisFrame && MouseOverButton(mouse.position.ReadValue()))
            OnStartPressed();
    }

    bool MouseOverButton(Vector2 screen)
    {
        var cam = Camera.main;
        if (cam == null || startButton == null) return false;
        var rt = (RectTransform)startButton.transform;
        var corners = new Vector3[4];
        rt.GetWorldCorners(corners);
        // A world-space rectangle: intersect the mouse ray with the button's plane.
        var plane = new Plane(rt.forward * -1f, rt.position);
        var ray = cam.ScreenPointToRay(screen);
        if (!plane.Raycast(ray, out float d)) return false;
        Vector3 p = rt.InverseTransformPoint(ray.GetPoint(d));
        return rt.rect.Contains(new Vector2(p.x, p.y));
    }

    public void OnStartPressed()
    {
        if (m_Started) return;
        m_Started = true;
        m_StartTime = Time.time;
        if (m_Click != null) m_Click.Play();
        if (startButton != null) startButton.interactable = false;
        StartCoroutine(CutsceneRoutine());
    }

    IEnumerator CutsceneRoutine()
    {
        // 1. the menu panels fade away (0.7 s)
        float t = 0f;
        while (t < 0.7f)
        {
            t += Time.deltaTime;
            foreach (var g in menuGroups) if (g != null) g.alpha = 1f - Mathf.Clamp01(t / 0.7f);
            yield return null;
        }
        foreach (var g in menuGroups) if (g != null) { g.alpha = 0f; g.gameObject.SetActive(false); }

        // 2. the cutscene (Animator; it calls OnCutsceneEnd at its last frame; the timeout is only a safety net)
        if (cutsceneAnimator == null || cutsceneAnimator.runtimeAnimatorController == null) { FinishCutscene(); yield break; }
        cutsceneAnimator.SetTrigger("Play");
        float wait = 0f;
        while (!m_Finished && wait < cutsceneSeconds + 3f) { wait += Time.deltaTime; yield return null; }
        FinishCutscene();
    }

    /// <summary>Called by the last frame of the cutscene animation (an Animation Event).</summary>
    public void OnCutsceneEnd() { FinishCutscene(); }

    void FinishCutscene()
    {
        if (m_Finished) return;
        m_Finished = true;
        StopAllCoroutines();
        StartCoroutine(GoToGame());
    }

    IEnumerator GoToGame()
    {
        if (m_Music != null)
        {
            float v = m_Music.volume;
            for (float t = 0f; t < 1f; t += Time.deltaTime) { m_Music.volume = Mathf.Lerp(v, 0f, t); yield return null; }
        }
        GameFlow.StartGame();                          // fades to black, loads the first room, fades in, starts the timer
    }
}
