using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// The Opening scene: story + controls + the Start button. Pressing Start hides every menu element completely and hands over to
/// the intro cinematic (a separate scene, see IntroCutsceneController). Keyboard (Enter / Space) and a mouse click on the button
/// also work - for development only, nothing on screen mentions them.
/// </summary>
public class OpeningSceneController : MonoBehaviour
{
    public Button startButton;
    [Tooltip("Everything that belongs to the menu: title, panels, button. All are hidden when Start is pressed.")]
    public GameObject[] menuObjects;
    public Canvas[] canvases;
    public Transform audioParent;

    AudioSource m_Click, m_Fire;
    bool m_Started;

    void Start()
    {
        GameFlow.PrepareMenuScene();
        var cam = Camera.main;
        foreach (var c in canvases) if (c != null) c.worldCamera = cam;

        var parent = audioParent != null ? audioParent : transform;
        // V9: NO background music in this scene (the old optional Music_Opening file is not played any more). Only the soft fire below.
        SilenceEverythingElse();
        // V8: a gentle fire-and-candles background, for this scene only (the harsh fire loop of the Basilisk room stays removed)
        var fire = GameFlowAudio.Make(parent, "CandleCrackle", GameFlowAudio.SoftFire(), true, 0.45f, true, 3f, 14f);
        fire.spatialBlend = 0.4f;
        fire.transform.localPosition = new Vector3(0f, 1.5f, 0.5f);
        SalazarBus.Route(fire, SalazarBus.Bus.Ambience);
        fire.Play();
        m_Fire = fire;
        Invoke(nameof(AuditAudio), 1.0f);                      // a log line naming every sound that is really playing in this scene
        m_Click = GameFlowAudio.Make(parent, "Click", GameFlowAudio.Click(), false, 0.8f, false);

        if (startButton != null) { startButton.onClick.RemoveListener(OnStartPressed); startButton.onClick.AddListener(OnStartPressed); }
        GameFlow.FadeIn(1.6f);
    }

    /// <summary>V9: stop every other audio source that exists now (including persistent ones such as the central music player) and keep the central player silent in this scene.</summary>
    void SilenceEverythingElse()
    {
        foreach (var a in FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (a != null && a.isPlaying) { Debug.Log("[Opening] stopping a foreign sound: '" + a.name + "' clip=" + (a.clip != null ? a.clip.name : "none")); a.Stop(); }
    }

    void AuditAudio()
    {
        int n = 0;
        foreach (var a in FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (a == null || !a.isPlaying) continue;
            n++;
            bool ours = a == m_Fire || a == m_Click;
            Debug.Log("[Opening] AUDIO: playing '" + a.name + "' (on '" + a.transform.root.name + "') clip=" + (a.clip != null ? a.clip.name : "none") + " volume=" + a.volume.ToString("0.00") + (ours ? "  [expected: the soft fire]" : "  [UNEXPECTED - stopped]"));
            if (!ours) a.Stop();
        }
        Debug.Log("[Opening] AUDIO: " + n + " sound(s) were playing 1 s after the menu opened. Only the soft fire should be one of them.");
    }

    void OnDestroy() { if (startButton != null) startButton.onClick.RemoveListener(OnStartPressed); }

    void Update()
    {
        if (m_Started) return;
        var kb = Keyboard.current;
        if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
            OnStartPressed();
        var mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame && MouseOverButton(mouse.position.ReadValue()))
            OnStartPressed();
    }

    bool MouseOverButton(Vector2 screen)
    {
        var cam = Camera.main;
        if (cam == null || startButton == null) return false;
        var rt = (RectTransform)startButton.transform;
        var plane = new Plane(-rt.forward, rt.position);
        var ray = cam.ScreenPointToRay(screen);
        if (!plane.Raycast(ray, out float d)) return false;
        Vector3 p = rt.InverseTransformPoint(ray.GetPoint(d));
        return rt.rect.Contains(new Vector2(p.x, p.y));
    }

    public void OnStartPressed()
    {
        if (m_Started) return;
        m_Started = true;
        if (m_Click != null) m_Click.Play();
        StartCoroutine(Go());
    }

    IEnumerator Go()
    {
        foreach (var o in menuObjects) if (o != null) o.SetActive(false);     // nothing of the menu stays visible
        if (m_Fire != null)                                    // V9: the fire fades out and stops completely before the intro begins
        {
            float v = m_Fire.volume;
            for (float t = 0f; t < 0.8f; t += Time.deltaTime) { m_Fire.volume = Mathf.Lerp(v, 0f, t / 0.8f); yield return null; }
            m_Fire.Stop();
            Debug.Log("[Opening] the fire sound stopped (going to the intro).");
        }
        GameFlow.PlayIntro();
    }
}
