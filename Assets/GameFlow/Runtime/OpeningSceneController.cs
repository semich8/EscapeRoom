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

    AudioSource m_Music, m_Click;
    bool m_Started;

    void Start()
    {
        GameFlow.PrepareMenuScene();
        var cam = Camera.main;
        foreach (var c in canvases) if (c != null) c.worldCamera = cam;

        var parent = audioParent != null ? audioParent : transform;
        var music = GameFlowAudio.Music("Music_Opening");
        if (music != null) { m_Music = GameFlowAudio.Make(parent, "Music", music, true, 0.5f, false); m_Music.Play(); }
        // V8: a gentle fire-and-candles background, for this scene only (the harsh fire loop of the Basilisk room stays removed)
        var fire = GameFlowAudio.Make(parent, "CandleCrackle", GameFlowAudio.SoftFire(), true, 0.45f, true, 3f, 14f);
        fire.spatialBlend = 0.4f;
        fire.transform.localPosition = new Vector3(0f, 1.5f, 0.5f);
        SalazarBus.Route(fire, SalazarBus.Bus.Ambience);
        fire.Play();
        m_Click = GameFlowAudio.Make(parent, "Click", GameFlowAudio.Click(), false, 0.8f, false);

        if (startButton != null) { startButton.onClick.RemoveListener(OnStartPressed); startButton.onClick.AddListener(OnStartPressed); }
        GameFlow.FadeIn(1.6f);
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
        if (m_Music != null)
        {
            float v = m_Music.volume;
            for (float t = 0f; t < 0.8f; t += Time.deltaTime) { m_Music.volume = Mathf.Lerp(v, 0f, t / 0.8f); yield return null; }
        }
        GameFlow.PlayIntro();
    }
}
