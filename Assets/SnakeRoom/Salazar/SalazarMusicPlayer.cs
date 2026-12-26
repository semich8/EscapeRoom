using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// The game's ONE central music system (V9). It lives across scene changes (DontDestroyOnLoad: one copy, no duplicate AudioSources) and plays the pieces
/// that YOU put into <see cref="SalazarMusicSettings"/> (nothing is synthesized). The piece changes only when the player really reaches the next stage of the game:
///   Lobby -> Basilisk encounter -> after the Basilisk turned to stone -> corridor and abyss -> treasure room -> (success | failure ending).
/// A stage never goes back during a run, so petrification of the PLAYER, HUD updates, resets and room events never restart a piece.
/// Two audio sources are used: the new piece fades in while the old one fades out (2 - 3 s crossfade), then the old one is stopped, so at most two pieces overlap, and only during a crossfade.
/// Both go to the "Music" group of the audio mixer. Empty field = the previous piece keeps playing. Every change is logged with the event that caused it.
/// The opening and intro scenes are silent here (the opening has only its soft fire sound; the intro has its own effects).
/// </summary>
public class SalazarMusicPlayer : MonoBehaviour
{
    public static SalazarMusicPlayer Instance { get; private set; }

    public float treasureEnterX = 42.9f;                    // corridor coordinates: the treasure room starts here

    public enum Stage { None = 0, Lobby = 1, BasiliskEncounter = 2, PostBasilisk = 3, CorridorAndAbyss = 4, Treasure = 5, Success = 6, Failure = 7 }

    class Voice { public AudioSource src; public float level, target, gain = 1f; }

    Voice[] m_V;
    int m_Cur = -1;                                         // the voice that plays the current piece
    Stage m_Stage = Stage.None;
    string m_PlayingName = "(nothing)";
    bool m_SilentScene = true, m_EndingScene, m_EndingSuccess;
    float m_NextCheck;
    SalazarMusicSettings m_Set;
    SnakeRoomLobby m_Lobby;
    Basilisk m_Basilisk;
    string m_SceneName = "";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Instance = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (Instance != null) return;
        var existing = FindFirstObjectByType<SalazarMusicPlayer>(FindObjectsInactive.Include);
        if (existing != null) { Instance = existing; return; }
        var go = new GameObject("BackgroundMusic");
        DontDestroyOnLoad(go);
        go.AddComponent<SalazarMusicPlayer>();
    }

    /// <summary>The ending scenes ask: is the success / failure piece chosen here? (then they must not play their own music at the same time).</summary>
    public static bool OwnsEnding(bool success)
    {
        var set = Resources.Load<SalazarMusicSettings>("SalazarAudio/SalazarMusicSettings");
        return set != null && (success ? set.successMusic : set.failureMusic) != null;
    }

    Voice MakeVoice()
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.loop = true;
        s.playOnAwake = false;
        s.spatialBlend = 0f;                                 // 2D: straight into the ears
        s.volume = 0f;
        s.ignoreListenerPause = true;
        SalazarBus.Route(s, SalazarBus.Bus.Music);
        return new Voice { src = s };
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }       // never two copies
        Instance = this;
        DontDestroyOnLoad(gameObject);
        m_V = new[] { MakeVoice(), MakeVoice() };
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        Debug.Log("[Music] The music system was created (one copy, survives scene changes, two sources for the crossfade, your own pieces only).");
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (Instance == this) Instance = null;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        string n = scene.name;
        m_SceneName = n;
        m_Lobby = null; m_Basilisk = null;
        m_EndingScene = n.Contains("Ending");
        m_EndingSuccess = n.Contains("Success");
        m_SilentScene = n.Contains("Opening") || n.Contains("Intro");
        m_Set = Resources.Load<SalazarMusicSettings>("SalazarAudio/SalazarMusicSettings");
        if (m_SilentScene)
        {
            SetStage(Stage.None, "scene '" + n + "' is a silent scene (opening / intro)", true);
        }
        else if (m_EndingScene)
        {
            SetStage(m_EndingSuccess ? Stage.Success : Stage.Failure, "the game ended: scene '" + n + "'", true);
        }
        else
        {
            SetStage(Stage.Lobby, "entering the game scene '" + n + "' (the lobby)", true);        // a new run always starts again from the lobby
        }
        m_NextCheck = 0f;
    }

    Stage ComputeStage()
    {
        if (m_SilentScene) return Stage.None;
        if (m_EndingScene) return m_EndingSuccess ? Stage.Success : Stage.Failure;
        Stage st = m_Stage < Stage.Lobby ? Stage.Lobby : m_Stage;                 // stages only go forward
        if (m_Lobby == null) m_Lobby = FindFirstObjectByType<SnakeRoomLobby>(FindObjectsInactive.Include);
        if (m_Basilisk == null) m_Basilisk = FindFirstObjectByType<Basilisk>(FindObjectsInactive.Include);
        bool entered = m_Lobby != null && m_Lobby.HasEntered;
        if (st < Stage.BasiliskEncounter && (entered || (m_Basilisk != null && m_Basilisk.IsAwake))) st = Stage.BasiliskEncounter;
        if (st < Stage.PostBasilisk && m_Basilisk != null && m_Basilisk.IsStone) st = Stage.PostBasilisk;
        if (st < Stage.CorridorAndAbyss && SnakeRoomIceCrossing.Completed) st = Stage.CorridorAndAbyss;
        var cam = Camera.main;
        if (st < Stage.Treasure && cam != null && SalazarPuzzle.Instance != null && SalazarPuzzle.ToCorridor(cam.transform.position).x >= treasureEnterX) st = Stage.Treasure;
        return st;
    }

    string ReasonFor(Stage st)
    {
        switch (st)
        {
            case Stage.BasiliskEncounter: return m_Lobby != null && m_Lobby.HasEntered ? "the player entered the Basilisk room" : "the Basilisk woke up";
            case Stage.PostBasilisk: return "the Basilisk was turned to stone";
            case Stage.CorridorAndAbyss: return "the player left the secrets room (ice crossing completed)";
            case Stage.Treasure: return "the player entered the treasure room";
            default: return st.ToString();
        }
    }

    AudioClip ClipFor(Stage st, out float gain, out bool loop)
    {
        gain = 1f; loop = true;
        if (m_Set == null) return null;
        switch (st)
        {
            case Stage.Lobby: gain = m_Set.lobbyVolume; return m_Set.lobbyMusic;
            case Stage.BasiliskEncounter: gain = m_Set.basiliskEncounterVolume; return m_Set.basiliskEncounterMusic;
            case Stage.PostBasilisk: gain = m_Set.postBasiliskVolume; return m_Set.postBasiliskMusic;
            case Stage.CorridorAndAbyss: gain = m_Set.corridorAndAbyssVolume; return m_Set.corridorAndAbyssMusic;
            case Stage.Treasure: gain = m_Set.treasureVolume; return m_Set.treasureMusic;
            case Stage.Success: gain = m_Set.successVolume; loop = m_Set.successLoop; return m_Set.successMusic;
            case Stage.Failure: gain = m_Set.failureVolume; loop = m_Set.failureLoop; return m_Set.failureMusic;
        }
        return null;
    }

    void SetStage(Stage st, string why, bool force)
    {
        if (!force && st == m_Stage) return;
        Stage old = m_Stage;
        m_Stage = st;
        float gain; bool loop;
        var clip = ClipFor(st, out gain, out loop);
        bool ending = st == Stage.Success || st == Stage.Failure;
        if (st == Stage.None || (clip == null && (ending || force)))
        {
            // silence: a silent scene, or an ending with no piece chosen here (the ending scene may have its own)
            FadeAllOut();
            m_PlayingName = "(nothing)";
            Debug.Log("[Music] " + old + " -> " + st + ": " + why + ". Piece: none (" + (st == Stage.None ? "silent scene" : "no " + st + " music chosen in the settings; nothing carries over from before") + ").");
            return;
        }
        if (clip == null)
        {
            Debug.Log("[Music] " + old + " -> " + st + ": " + why + ". The field for this stage is empty, so the previous piece (" + m_PlayingName + ") keeps playing.");
            return;
        }
        if (m_Cur >= 0 && m_V[m_Cur].src.clip == clip && m_V[m_Cur].target > 0f)
        {
            m_V[m_Cur].gain = gain;
            Debug.Log("[Music] " + old + " -> " + st + ": " + why + ". Same piece as before (" + clip.name + "), it just continues (not restarted).");
            m_PlayingName = clip.name;
            return;
        }
        // the new piece goes to the other source; the current one fades out
        int next = m_Cur == 0 ? 1 : 0;
        var vn = m_V[next];
        if (vn.level > 0.02f && vn.src.isPlaying) Debug.Log("[Music] (a very quick second change: the older fading piece is cut now so that never more than two overlap)");
        vn.src.Stop();
        vn.src.clip = clip;
        vn.src.loop = loop;
        vn.src.time = 0f;
        vn.level = 0f; vn.target = 1f; vn.gain = gain;
        vn.src.volume = 0f;
        vn.src.Play();
        if (m_Cur >= 0) m_V[m_Cur].target = 0f;
        m_Cur = next;
        m_PlayingName = clip.name;
        Debug.Log("[Music] " + old + " -> " + st + ": " + why + ". Now playing \"" + clip.name + "\" (crossfade " + Fade().ToString("0.0") + " s)" + (loop ? ", looping." : ", once."));
    }

    void FadeAllOut()
    {
        foreach (var v in m_V) v.target = 0f;
        m_Cur = -1;
    }

    /// <summary>V9.4: the music pitch from the settings (0.9 - 1.2, default 1). Only these two music sources use it; sound effects are other sources.</summary>
    float Pitch() { return m_Set != null ? Mathf.Clamp(m_Set.musicPitch, 0.9f, 1.2f) : 1f; }

    float Fade() { return m_Set != null ? Mathf.Clamp(m_Set.crossfadeSeconds, 1f, 4f) : 2.5f; }

    void Update()
    {
        if (Time.unscaledTime >= m_NextCheck)
        {
            m_NextCheck = Time.unscaledTime + 0.25f;
            // the Basilisk room's own mood music loop would play on top of the central system: it is switched off (its short effects stay)
            foreach (var ra in FindObjectsByType<SnakeRoomAudio>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (ra.playMusic) { ra.playMusic = false; Debug.Log("[Music] The Basilisk room's own music loop was switched off (the central music plays instead)."); }
            if (!m_SilentScene && !m_EndingScene)
            {
                Stage want = ComputeStage();
                if (want != m_Stage) SetStage(want, ReasonFor(want), false);
            }
        }
        float step = Time.unscaledDeltaTime / Fade();
        foreach (var v in m_V)
        {
            v.level = Mathf.MoveTowards(v.level, v.target, step);
            v.src.volume = v.level * v.gain * SalazarBus.MusicLevel;
            v.src.pitch = Pitch();
            if (v.level <= 0.001f && v.target <= 0f && v.src.isPlaying) v.src.Stop();
        }
    }
}
