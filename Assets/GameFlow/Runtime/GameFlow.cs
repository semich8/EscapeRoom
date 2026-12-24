// GameFlow.cs - Stage 18: the game's scene flow:  Opening -> room(s) -> Ending_Success / Ending_Fail -> Opening.
// One DontDestroyOnLoad object. Safe to call from anywhere:
//   GameFlow.StartGame()            start a fresh run (from the opening's Start button, or "new game" in an ending)
//   GameFlow.CompleteCurrentRoom()  a room was solved (the Basilisk room does this by itself; the 2nd room must call it)
//   GameFlow.Fail() / Succeed()     end the run (used by the timer and by the test menu)
//   GameFlow.ReturnToMenu()         back to the Opening scene
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameResult { None, Success, Failure }

public class GameFlow : MonoBehaviour
{
    public static GameFlow Instance { get; private set; }
    public static GameFlowConfig Config { get; private set; }
    public static GameResult LastResult { get; private set; }
    /// <summary>Seconds that were left when the run ended (0 after a failure). -1 = no run yet (tests show a sample value).</summary>
    public static float LastTimeLeft { get; private set; } = -1f;
    public static bool RunActive { get; private set; }
    public static bool IsTransitioning { get; private set; }

    // ------------------------------------------------------------ boot
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Instance = null; Config = null; LastResult = GameResult.None; LastTimeLeft = -1f; RunActive = false; IsTransitioning = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() { Ensure(); }

    public static GameFlow Ensure()
    {
        if (Instance != null) return Instance;
        var go = new GameObject("GameFlow");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<GameFlow>();
        return Instance;
    }

    // ------------------------------------------------------------ public API
    public static void StartGame()       { Ensure().BeginRun(); }
    /// <summary>The Start button: plays the intro cinematic (if it exists), which then calls StartGame().</summary>
    public static void PlayIntro()
    {
        var f = Ensure();
        if (!string.IsNullOrEmpty(Config.introScene) && Application.CanStreamedLevelBeLoaded(Config.introScene))
            f.StartTransition(Config.introScene, TransitionKind.Menu);
        else f.BeginRun();
    }
    public static void ReturnToMenu()    { Ensure().StartTransition(Config.openingScene, TransitionKind.Menu); }
    public static void Succeed()         { Ensure().EndRun(GameResult.Success); }
    public static void Fail()            { Ensure().EndRun(GameResult.Failure); }
    /// <summary>Call when the player solved the room they are in (the active scene). Safe to call twice.</summary>
    public static void CompleteCurrentRoom() { Ensure().RoomDone(SceneManager.GetActiveScene().name); }
    public static void CompleteRoom(string sceneName) { Ensure().RoomDone(sceneName); }

    public static void FadeIn(float seconds)  { Ensure().m_Fade.StartFade(0f, seconds); }
    public static void FadeOut(float seconds) { Ensure().m_Fade.StartFade(1f, seconds); }

    /// <summary>Opening / ending scenes call this when they start: no leftovers of a game in progress.</summary>
    public static void PrepareMenuScene()
    {
        Ensure();
        RemoveHud();
        SharedGameTimer.Stop();
    }

    // ------------------------------------------------------------ state
    enum TransitionKind { Menu, Room, Ending }

    readonly HashSet<string> m_Done = new HashSet<string>();
    FadeOverlay m_Fade;
    bool m_RerunBootsOnLoad;
    SnakeRoomController m_HookedRoom;
    float m_NextLookup;
    bool m_TimerSubscribed;
    Coroutine m_PendingExit;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        Config = Resources.Load<GameFlowConfig>("GameFlowConfig");
        if (Config == null) Config = ScriptableObject.CreateInstance<GameFlowConfig>();
        m_Fade = gameObject.AddComponent<FadeOverlay>();
        SceneManager.sceneLoaded += OnSceneLoaded;
        SharedGameTimer.Expired += OnTimerExpired;      // subscribed exactly once; removed in OnDestroy
        m_TimerSubscribed = true;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (m_TimerSubscribed) SharedGameTimer.Expired -= OnTimerExpired;
        UnhookRoom();
        if (Instance == this) Instance = null;
    }

    // ------------------------------------------------------------ run control
    void BeginRun()
    {
        if (IsTransitioning) return;
        m_Done.Clear();
        LastResult = GameResult.None;
        LastTimeLeft = -1f;
        RunActive = false;
        SharedGameTimer.Stop();
        SharedGameTimer.TestAutoStartScene = "";        // the flow starts the timer itself, after the fade-in
        if (Config.roomScenes == null || Config.roomScenes.Length == 0)
        {
            Debug.LogError("[GameFlow] GameFlowConfig.roomScenes is empty.");
            return;
        }
        StartTransition(Config.roomScenes[0], TransitionKind.Room, startTimer: true);
    }

    void RoomDone(string sceneName)
    {
        if (!RunActive || string.IsNullOrEmpty(sceneName) || !m_Done.Add(sceneName)) return;
        Debug.Log("[GameFlow] Room completed: " + sceneName);
        StartCoroutine(AfterRoomDone());
    }

    IEnumerator AfterRoomDone()
    {
        yield return new WaitForSecondsRealtime(Mathf.Max(0f, Config.roomCompleteDelay));
        if (!RunActive) yield break;
        string next = null;
        foreach (var room in Config.roomScenes)
            if (!m_Done.Contains(room)) { next = room; break; }

        if (next == null)
        {
            if (Config.winWhenListedRoomsDone) EndRun(GameResult.Success);
            else Say("הדרך נפתחה!");                       // developer note: the full game ends only when the other room(s) are connected
        }
        else if (Application.CanStreamedLevelBeLoaded(next)) StartTransition(next, TransitionKind.Room);
        else
        {
            Say("הדרך נפתחה!");
            Debug.Log("[GameFlow] The next room '" + next + "' is not in the Build Settings yet.");
        }
    }

    void OnTimerExpired()
    {
        if (!RunActive) return;
        RunActive = false;                               // the failure message is already on the HUD (SharedGameTimer)
        if (m_PendingExit != null) StopCoroutine(m_PendingExit);
        m_PendingExit = StartCoroutine(FailAfterDelay());
    }

    IEnumerator FailAfterDelay()
    {
        yield return new WaitForSecondsRealtime(Mathf.Max(0f, Config.failDelay));
        m_PendingExit = null;
        FinishRun(GameResult.Failure);
    }

    void EndRun(GameResult result)
    {
        if (IsTransitioning) return;
        if (m_PendingExit != null) { StopCoroutine(m_PendingExit); m_PendingExit = null; }
        FinishRun(result);
    }

    void FinishRun(GameResult result)
    {
        LastResult = result;
        LastTimeLeft = result == GameResult.Success ? SharedGameTimer.Remaining : 0f;
        RunActive = false;
        SharedGameTimer.Stop();
        StartTransition(result == GameResult.Success ? Config.endingSuccessScene : Config.endingFailScene, TransitionKind.Ending);
    }

    static void Say(string text)
    {
        if (GameHUD.Instance != null) GameHUD.Instance.ShowMessage(text, 7f);
        else Debug.Log("[GameFlow] " + text);
    }

    // ------------------------------------------------------------ transitions
    void StartTransition(string scene, TransitionKind kind, bool startTimer = false)
    {
        if (IsTransitioning) return;
        if (!Application.CanStreamedLevelBeLoaded(scene))
        {
            Debug.LogError("[GameFlow] Scene '" + scene + "' is not in the Build Settings (run Tools > Basilisk > Flow > D).");
            return;
        }
        StartCoroutine(Transition(scene, kind, startTimer));
    }

    IEnumerator Transition(string scene, TransitionKind kind, bool startTimer)
    {
        IsTransitioning = true;
        m_Fade.StartFade(1f, Config.fadeSeconds);
        yield return new WaitForSecondsRealtime(Config.fadeSeconds + 0.05f);

        UnhookRoom();
        RemoveHud();                                    // its leftovers must not follow us into the next scene
        m_RerunBootsOnLoad = kind == TransitionKind.Room;
        var op = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
        while (op != null && !op.isDone) yield return null;
        yield return null;
        yield return null;

        if (kind != TransitionKind.Room)
        {
            m_Fade.StartFade(0f, Config.fadeSeconds);   // opening / endings fade themselves in too; harmless to repeat
        }
        else
        {
            m_Fade.StartFade(0f, Config.fadeSeconds);
            yield return new WaitForSecondsRealtime(Config.fadeSeconds);
            if (startTimer)
            {
                RunActive = true;
                SharedGameTimer.Begin(Config.timerSeconds);   // <= 0 means the default 10 minutes
            }
            RunActive = RunActive || SharedGameTimer.IsRunning;
        }
        IsTransitioning = false;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!m_RerunBootsOnLoad) return;
        m_RerunBootsOnLoad = false;
        RerunSceneBoots();
    }

    /// <summary>
    /// The room's scripts install themselves with [RuntimeInitializeOnLoadMethod(AfterSceneLoad)], which Unity runs only ONCE,
    /// for the first scene of the app. When the room is loaded later from the Opening, that never happens - so we run the same
    /// methods again here. (Not run again: this class, the timer, and the foveated-rendering switch.)
    /// </summary>
    static void RerunSceneBoots()
    {
        int ran = 0;
        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (asm.GetName().Name != "Assembly-CSharp") continue;
            Type[] types;
            try { types = asm.GetTypes(); } catch (ReflectionTypeLoadException e) { types = Array.FindAll(e.Types, t => t != null); }
            foreach (var type in types)
            {
                if (type == typeof(GameFlow) || type == typeof(SharedGameTimer) || type.Name == "FoveatedRendering") continue;
                foreach (var m in type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    var attr = m.GetCustomAttribute<RuntimeInitializeOnLoadMethodAttribute>();
                    if (attr == null || attr.loadType != RuntimeInitializeLoadType.AfterSceneLoad || m.GetParameters().Length != 0) continue;
                    try { m.Invoke(null, null); ran++; }
                    catch (Exception e) { Debug.LogWarning("[GameFlow] Boot " + type.Name + "." + m.Name + " failed: " + e.Message); }
                }
            }
        }
        Debug.Log("[GameFlow] Room scripts started again after the scene load: " + ran + " boot methods.");
    }

    static void RemoveHud()
    {
        foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t != null && t.name == "HUD_Root" && t.parent == null) Destroy(t.gameObject);
    }

    // ------------------------------------------------------------ the Basilisk room completes by itself
    void Update()
    {
        if (!RunActive || m_HookedRoom != null || Time.unscaledTime < m_NextLookup) return;
        m_NextLookup = Time.unscaledTime + 0.5f;
        var room = SnakeRoomController.Current != null ? SnakeRoomController.Current : FindFirstObjectByType<SnakeRoomController>(FindObjectsInactive.Include);
        if (room == null) return;
        m_HookedRoom = room;
        room.SpellLearned += OnBasiliskSolved;           // unhooked in UnhookRoom (scene change / destroy)
    }

    void OnBasiliskSolved() { CompleteRoom(m_HookedRoom != null ? m_HookedRoom.gameObject.scene.name : "SnakeRoom"); }

    void UnhookRoom()
    {
        if (m_HookedRoom != null) m_HookedRoom.SpellLearned -= OnBasiliskSolved;
        m_HookedRoom = null;
    }

    // ------------------------------------------------------------ fade overlay (follows the head, so it is comfortable in VR)
    class FadeOverlay : MonoBehaviour
    {
        MeshRenderer m_Renderer;
        Material m_Material;
        Transform m_Quad;
        float m_Alpha, m_From, m_To, m_Time, m_Duration;

        void Awake()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(go.GetComponent<Collider>());
            go.name = "FadeQuad";
            go.transform.SetParent(transform, false);
            go.transform.localScale = new Vector3(4f, 4f, 1f);
            m_Quad = go.transform;
            m_Renderer = go.GetComponent<MeshRenderer>();
            m_Renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            m_Renderer.receiveShadows = false;
            var shader = Shader.Find("EscapeRoom/HUDPanel");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            m_Material = new Material(shader) { mainTexture = Texture2D.whiteTexture, color = new Color(0f, 0f, 0f, 0f), renderQueue = 4010 };
            m_Renderer.sharedMaterial = m_Material;
            m_Renderer.enabled = false;
        }

        public void StartFade(float target, float seconds)
        {
            m_From = m_Alpha; m_To = target; m_Time = 0f; m_Duration = Mathf.Max(0.01f, seconds);
        }

        void LateUpdate()
        {
            if (!Mathf.Approximately(m_Alpha, m_To))
            {
                m_Time += Time.unscaledDeltaTime;
                m_Alpha = Mathf.Lerp(m_From, m_To, Mathf.SmoothStep(0f, 1f, m_Time / m_Duration));
                if (m_Time >= m_Duration) m_Alpha = m_To;
                m_Material.color = new Color(0f, 0f, 0f, m_Alpha);
            }
            var cam = Camera.main;
            bool show = m_Alpha > 0.002f && cam != null;
            if (m_Renderer.enabled != show) m_Renderer.enabled = show;
            if (show) m_Quad.SetPositionAndRotation(cam.transform.position + cam.transform.forward * 0.3f, cam.transform.rotation);
        }
    }
}
