using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Ending_Success and Ending_Fail. The look is built by the installer (Tools > Basilisk > Flow > C);
/// this script only plays the sounds, writes the remaining time, and handles the two buttons.
/// PC test: Enter = new game, Backspace / Escape = main menu.
/// </summary>
public class EndingSceneController : MonoBehaviour
{
    public bool success = true;
    public TMP_Text timeText;            // the digits only (M:SS, left-to-right)
    public TMP_Text timeLabel;           // the words "זמן שנותר:"
    public Button menuButton;
    public Button newGameButton;
    [Tooltip("The whole panel (text, time, buttons). It appears only after the ending's cinematic part.")]
    public CanvasGroup panelGroup;
    public Canvas[] canvases;
    public float panelAppearAfter = 8f;

    float m_Born;
    bool m_Leaving;
    AudioSource m_Click;

    void Start()
    {
        GameFlow.PrepareMenuScene();                    // no HUD and no timer badge over the ending
        var cam = Camera.main;
        foreach (var c in canvases) if (c != null) c.worldCamera = cam;

        var parent = transform;
        var music = GameFlowAudio.Music(success ? "Music_Success" : "Music_Fail");
        if (music != null && !SalazarMusicPlayer.OwnsEnding(success)) GameFlowAudio.Make(parent, "Music", music, true, 0.5f, false).Play();      // V9: if the success / failure piece is chosen in the music settings, the central player plays it (never two at once)
        var sting = GameFlowAudio.Make(parent, "Sting", success ? GameFlowAudio.Win() : GameFlowAudio.Lose(), false, 0.8f, false);
        sting.PlayDelayed(1.2f);
        if (success)
        {
            var fire = GameFlowAudio.Make(parent, "CandleCrackle", GameFlowAudio.Fire(), true, 0.2f, true, 1.5f, 10f);
            fire.transform.localPosition = new Vector3(0f, 1.5f, 0.5f);
            fire.Play();
        }
        m_Click = GameFlowAudio.Make(parent, "Click", GameFlowAudio.Click(), false, 0.8f, false);

        // The remaining time is shown only after a real win (the real time left when the last room was completed).
        // When this scene is opened on its own for development there is no real time, so the time row is hidden.
        bool realTime = success && GameFlow.LastResult == GameResult.Success && GameFlow.LastTimeLeft >= 0f;
        if (timeText != null)
        {
            timeText.gameObject.SetActive(realTime);
            if (realTime)
            {
                int secs = Mathf.CeilToInt(GameFlow.LastTimeLeft);
                timeText.isRightToLeftText = false;                 // digits always read left-to-right: M:SS
                timeText.text = (secs / 60) + ":" + (secs % 60).ToString("00");
            }
        }
        if (timeLabel != null) timeLabel.gameObject.SetActive(realTime);
        Debug.Log("[Ending] time row " + (realTime ? "shown: " + GameFlow.LastTimeLeft.ToString("0.0") + " s left" : "hidden (no real run)"));

        if (menuButton != null) { menuButton.onClick.RemoveListener(OnMenu); menuButton.onClick.AddListener(OnMenu); }
        if (newGameButton != null) { newGameButton.onClick.RemoveListener(OnNewGame); newGameButton.onClick.AddListener(OnNewGame); }
        if (panelGroup != null) { panelGroup.alpha = 0f; panelGroup.interactable = false; panelGroup.blocksRaycasts = false; }
        m_Born = Time.time;
        GameFlow.FadeIn(2.2f);
    }

    void OnDestroy()
    {
        if (menuButton != null) menuButton.onClick.RemoveListener(OnMenu);
        if (newGameButton != null) newGameButton.onClick.RemoveListener(OnNewGame);
    }

    void Update()
    {
        float since = Time.time - m_Born;
        if (panelGroup != null && since > panelAppearAfter)
        {
            panelGroup.alpha = Mathf.MoveTowards(panelGroup.alpha, 1f, Time.deltaTime * 0.7f);
            bool on = panelGroup.alpha > 0.6f;
            panelGroup.interactable = on;
            panelGroup.blocksRaycasts = on;
        }
        var kb = Keyboard.current;
        if (kb != null && since > panelAppearAfter)
        {
            if (kb.enterKey.wasPressedThisFrame) OnNewGame();
            else if (kb.backspaceKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame) OnMenu();
        }
    }

    void OnMenu()    { if (Leave()) GameFlow.ReturnToMenu(); }
    void OnNewGame() { if (Leave()) GameFlow.StartGame(); }

    bool Leave()
    {
        if (m_Leaving) return false;
        m_Leaving = true;
        if (m_Click != null) m_Click.Play();
        return true;
    }
}
