// SharedGameTimer.cs  -  Stage 17: one countdown timer for the whole game (both escape rooms).
//
// HOW TO CHANGE THE LENGTH:   edit DefaultDurationSeconds below (600 = 10 minutes).
// HOW TO START IT LATER:      from the shared opening scene's Start button call  SharedGameTimer.Begin();
//                             (that also switches the temporary "auto start in SnakeRoom" off).
// HOW TO REACT TO THE END:    SharedGameTimer.Expired += () => { /* load the ending scene */ };
//
// The timer lives on its own DontDestroyOnLoad object, counts in real time (Time.unscaledDeltaTime),
// and never looks at petrification or scene loads, so neither can reset it.
// It installs itself automatically - no scene change and no installer needed.
using System;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SharedGameTimer : MonoBehaviour
{
    // ------------------------------------------------------------ settings (easy to change)
    public const float DefaultDurationSeconds = 600f;   // 10 minutes
    public static string TestAutoStartScene = "SnakeRoom"; // temporary: start by itself in this scene. "" = off (GameFlow sets it to "" and starts the timer itself).
    const float WarnSeconds = 180f;                      // gold -> orange starts here
    const float DangerSeconds = 60f;                     // orange -> red ends here (last minute)
    const float PulseSeconds = 30f;                      // quiet visual pulse in the last 30 s (no sound at all)
    const string FailureText = "הזמן אזל! הקסם דעך, והבריחה נכשלה.";
    // where the badge sits in the view (degrees: yaw right, pitch up). Tasks panel is at (18, 18), spells are low.
    static readonly Vector2 BadgeAngles = new Vector2(-35f, 20f);

    // ------------------------------------------------------------ public API
    public static SharedGameTimer Instance { get; private set; }
    public static event Action Expired;                  // fired once when it reaches 0
    public static event Action<float> Tick;              // remaining seconds, every frame while running

    public static bool IsRunning => Instance != null && Instance.m_Running;
    public static bool HasExpired => Instance != null && Instance.m_Expired;
    public static float Remaining => Instance != null ? Instance.m_Remaining : DefaultDuration();

    /// <summary>Start (or restart) the countdown. seconds &lt;= 0 means the default length.</summary>
    public static void Begin(float seconds = -1f)
    {
        Ensure();
        Instance.m_AutoStartDone = true;
        Instance.m_Duration = seconds > 0f ? seconds : DefaultDuration();
        Instance.m_Remaining = Instance.m_Duration;
        Instance.m_Expired = false;
        Instance.m_Running = true;
    }
    public static void Pause()  { if (Instance != null) Instance.m_Running = false; }
    public static void Resume() { if (Instance != null && !Instance.m_Expired && Instance.m_Remaining > 0f) Instance.m_Running = true; }
    /// <summary>Stops and hides nothing; the display keeps showing the current value.</summary>
    public static void Stop()   { if (Instance != null) Instance.m_Running = false; }
    /// <summary>For tests: jump straight to the end.</summary>
    public static void ExpireNow() { if (Instance != null) { Instance.m_Remaining = 0f; Instance.m_Running = true; } }

    static float DefaultDuration()
    {
#if UNITY_EDITOR
        float t = UnityEditor.EditorPrefs.GetFloat("Basilisk.Timer.TestSeconds", 0f);
        if (t > 0f) return t;   // quick test mode (menu Tools > Basilisk > Timer)
#endif
        return DefaultDurationSeconds;
    }

    // ------------------------------------------------------------ boot
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Expired = null; Tick = null; Instance = null; TestAutoStartScene = "SnakeRoom"; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() { Ensure(); }

    static void Ensure()
    {
        if (Instance != null) return;
        var go = new GameObject("SharedGameTimer");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<SharedGameTimer>();
    }

    // ------------------------------------------------------------ state
    float m_Duration = DefaultDurationSeconds;
    float m_Remaining = DefaultDurationSeconds;
    bool m_Running, m_Expired, m_AutoStartDone;
    Transform m_Badge;
    TextMeshPro m_Text;
    Material m_BgMat, m_RingMat;
    float m_NextLookup;
    int m_LastShownSecond = -1;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Update()
    {
        // Temporary test start: the first time we are inside the Basilisk scene, begin counting.
        if (!m_AutoStartDone && !string.IsNullOrEmpty(TestAutoStartScene) &&
            SceneManager.GetActiveScene().name == TestAutoStartScene)
            Begin();

        if (m_Running)
        {
            m_Remaining = Mathf.Max(0f, m_Remaining - Time.unscaledDeltaTime);
            Tick?.Invoke(m_Remaining);
            if (m_Remaining <= 0f)
            {
                m_Running = false;
                m_Expired = true;
                OnTimeUp();
            }
        }
        UpdateDisplay();
    }

    void OnTimeUp()
    {
        var hud = GameHUD.Instance;
        if (hud != null) hud.ShowUrgent(FailureText, 7f, GameHUD.MessageStyle.Thought);
        Expired?.Invoke();   // later: the ending scene listens here
    }

    // ------------------------------------------------------------ display
    void UpdateDisplay()
    {
        if (GameHUD.Instance == null) return;
        if (m_Badge == null)
        {
            if (Time.unscaledTime < m_NextLookup) return;
            m_NextLookup = Time.unscaledTime + 0.5f;
            BuildBadge();
            if (m_Badge == null) return;
            m_LastShownSecond = -1;
        }

        int secs = Mathf.CeilToInt(m_Remaining);
        if (secs != m_LastShownSecond)
        {
            m_LastShownSecond = secs;
            m_Text.text = (secs / 60) + ":" + (secs % 60).ToString("00");
        }

        Color c = ColorFor(m_Remaining);
        float pulse = 1f;
        if (m_Running && m_Remaining <= PulseSeconds)
            pulse = 0.78f + 0.22f * Mathf.Sin(Time.unscaledTime * 3f); // slow, silent glow
        m_Text.color = new Color(c.r, c.g, c.b, pulse);
        if (m_RingMat != null) m_RingMat.color = new Color(c.r, c.g, c.b, 0.75f * pulse);
    }

    static Color ColorFor(float remaining)
    {
        Color gold = new Color(1f, 0.82f, 0.45f);
        Color orange = new Color(1f, 0.55f, 0.2f);
        Color red = new Color(1f, 0.22f, 0.18f);
        if (remaining >= WarnSeconds) return gold;
        if (remaining >= DangerSeconds) return Color.Lerp(orange, gold, (remaining - DangerSeconds) / (WarnSeconds - DangerSeconds));
        return Color.Lerp(red, orange, remaining / DangerSeconds);
    }

    void BuildBadge()
    {
        var hud = GameHUD.Instance;
        var root = GameObject.Find("HUD_Root");
        if (root == null) return;

        TMP_FontAsset font = GetField<TMP_FontAsset>(hud, "headingFont");
        Material fontMat = GetField<Material>(hud, "headingFontMaterial");
        Material panelMat = GetField<Material>(hud, "panelMaterial");
        float dist = GetFieldValue(hud, "distance", 1.5f);

        var go = new GameObject("SharedTimerBadge");
        m_Badge = go.transform;
        m_Badge.SetParent(root.transform, false);
        var dir = Quaternion.Euler(-BadgeAngles.y, BadgeAngles.x, 0f) * Vector3.forward;   // same maths as GameHUD.Place
        m_Badge.localPosition = dir * dist;
        m_Badge.localRotation = Quaternion.LookRotation(dir, Vector3.up);

        m_BgMat = MakeQuad("Background", GameHUD.CircleTexture(), new Color(0.02f, 0.03f, 0.06f, 0.8f), 3999, panelMat, new Vector2(0.20f, 0.085f));
        m_RingMat = MakeQuad("Ring", GameHUD.RingTexture(0.05f), new Color(1f, 0.82f, 0.45f, 0.75f), 3998, panelMat, new Vector2(0.205f, 0.09f));

        var tgo = new GameObject("Digits");
        tgo.transform.SetParent(m_Badge, false);
        tgo.transform.localPosition = new Vector3(0f, 0f, -0.002f);
        m_Text = tgo.AddComponent<TextMeshPro>();
        if (font != null) m_Text.font = font;
        if (fontMat != null) m_Text.fontSharedMaterial = fontMat;
        m_Text.isRightToLeftText = false;                // digits only
        m_Text.alignment = TextAlignmentOptions.Center;
        m_Text.fontSize = 0.7f;
        m_Text.textWrappingMode = TextWrappingModes.NoWrap;
        m_Text.rectTransform.sizeDelta = new Vector2(0.2f, 0.085f);
        var r = m_Text.GetComponent<MeshRenderer>();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        m_Text.text = "0:00";
    }

    Material MakeQuad(string name, Texture tex, Color color, int queue, Material template, Vector2 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(m_Badge, false);
        var mesh = new Mesh { name = name };
        float w = size.x * 0.5f, h = size.y * 0.5f;
        mesh.vertices = new[] { new Vector3(-w, -h, 0), new Vector3(-w, h, 0), new Vector3(w, h, 0), new Vector3(w, -h, 0) };
        mesh.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
        mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        mesh.RecalculateBounds();
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var rend = go.AddComponent<MeshRenderer>();
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rend.receiveShadows = false;
        var shader = Shader.Find("EscapeRoom/HUDPanel");
        var mat = template != null ? new Material(template) : (shader != null ? new Material(shader) : null);
        if (mat == null) return null;
        mat.mainTexture = tex;
        mat.color = color;
        mat.renderQueue = queue;
        rend.sharedMaterial = mat;
        return mat;
    }

    static T GetField<T>(object o, string name) where T : class
    {
        var f = o.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        return f != null ? f.GetValue(o) as T : null;
    }
    static float GetFieldValue(object o, string name, float fallback)
    {
        var f = o.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        return f != null && f.GetValue(o) is float v ? v : fallback;
    }
}

#if UNITY_EDITOR
// Quick-test menu (works only while pressing Play). Nothing here ends up in a build.
static class SharedGameTimerEditorMenu
{
    const string Key = "Basilisk.Timer.TestSeconds";

    [UnityEditor.MenuItem("Tools/Basilisk/Timer/Quick test ON (45 seconds)")]
    static void On() { UnityEditor.EditorPrefs.SetFloat(Key, 45f); if (Application.isPlaying) SharedGameTimer.Begin(); }

    [UnityEditor.MenuItem("Tools/Basilisk/Timer/Quick test OFF (full 10 minutes)")]
    static void Off() { UnityEditor.EditorPrefs.DeleteKey(Key); if (Application.isPlaying) SharedGameTimer.Begin(); }

    [UnityEditor.MenuItem("Tools/Basilisk/Timer/Restart now")]
    static void Restart() { if (Application.isPlaying) SharedGameTimer.Begin(); }

    [UnityEditor.MenuItem("Tools/Basilisk/Timer/Jump to last 10 seconds")]
    static void Last10() { if (Application.isPlaying && SharedGameTimer.Instance != null) SharedGameTimer.Begin(10f); }

    [UnityEditor.MenuItem("Tools/Basilisk/Timer/Expire now")]
    static void Expire() { if (Application.isPlaying) SharedGameTimer.ExpireNow(); }
}
#endif
