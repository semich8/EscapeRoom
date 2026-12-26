using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// The game's ONE central music system (V7). It lives across scene changes (DontDestroyOnLoad: one copy, never restarted, no duplicate AudioSources) and
/// plays two loops, with a gradual crossfade (about 2.5 s) between them:
///   * CASTLE music (mysterious, magical, a little threatening; <see cref="SalazarCastleMusic"/>): the Basilisk room, the corridor and the abyss;
///   * TREASURE music (the calm loop, <see cref="SalazarFx.MusicData"/>): only from the moment the player is inside the treasure room.
/// The opening / intro / ending scenes have their own music and sounds: the player is silent there (nothing plays in parallel).
/// Both loops are routed to the "Music" group of the audio mixer when the mixer exists. A new room of the team simply continues the castle music.
/// Petrification, resets and room events do not touch it.
/// </summary>
public class SalazarMusicPlayer : MonoBehaviour
{
    public static SalazarMusicPlayer Instance { get; private set; }

    public float crossfadeSeconds = 2.5f;
    public float treasureEnterX = 42.9f;                    // corridor coordinates: the treasure room starts here

    enum Zone { Silent, Castle, Treasure }

    AudioSource m_Castle, m_Treasure;
    Task<float[]> m_CastleTask, m_TreasureTask;
    float m_CastleLevel, m_TreasureLevel, m_CastleGain = 1f, m_TreasureGain = 1f;
    Zone m_Zone = Zone.Silent, m_Logged = Zone.Silent;
    bool m_SilentScene = true;
    float m_NextRoomCheck;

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

    AudioSource MakeSource(string name)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.loop = true;
        s.playOnAwake = false;
        s.spatialBlend = 0f;                                 // 2D: straight into the ears
        s.volume = 0f;
        s.ignoreListenerPause = true;
        SalazarBus.Route(s, SalazarBus.Bus.Music);
        return s;
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }       // never two copies
        Instance = this;
        DontDestroyOnLoad(gameObject);
        m_Castle = MakeSource("Castle");
        m_Treasure = MakeSource("Treasure");
        // V8: the two pieces you may choose yourself: first the settings asset (drag a file into its field), then a file named BasiliskMusic / TreasureMusic in Resources/SalazarAudio,
        // and only if there is none, the built-in (synthesized) music as a fallback, so the game is never silent.
        var settings = Resources.Load<SalazarMusicSettings>("SalazarAudio/SalazarMusicSettings");
        AudioClip bas = settings != null ? settings.basiliskMusic : null;
        if (bas == null) bas = SalazarBus.Override("BasiliskMusic");
        AudioClip tre = settings != null ? settings.treasureMusic : null;
        if (tre == null) tre = SalazarBus.Override("TreasureMusic");
        m_CastleGain = settings != null ? settings.basiliskVolume : 1f;
        m_TreasureGain = settings != null ? settings.treasureVolume : 1f;
        if (bas != null) { m_Castle.clip = bas; Debug.Log("[Music] Basilisk music: YOUR file \"" + bas.name + "\"."); }
        else { m_CastleTask = Task.Run(() => SalazarCastleMusic.Data()); Debug.Log("[Music] Basilisk music: no file chosen, the built-in music is the fallback."); }     // made from maths on worker threads (no hitch)
        if (tre == null) tre = SalazarFx.MusicClip(null);    // an older drop-in recording named Salazar_Music, if the project has one
        else Debug.Log("[Music] Treasure music: YOUR file \"" + tre.name + "\".");
        if (tre != null) m_Treasure.clip = tre;
        else { m_TreasureTask = Task.Run(() => SalazarFx.MusicData()); Debug.Log("[Music] Treasure music: no file chosen, the built-in music is the fallback."); }
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        Debug.Log("[Music] The music system was created (one copy, survives scene changes, two loops: castle + treasure).");
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (Instance == this) Instance = null;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        string n = scene.name;
        m_SilentScene = n.Contains("Opening") || n.Contains("Intro") || n.Contains("Ending");        // these scenes have their own music
        Debug.Log("[Music] Scene '" + n + "': " + (m_SilentScene ? "silent (this scene has its own music)" : "game music"));
    }

    Zone WantedZone()
    {
        if (m_SilentScene) return Zone.Silent;
        var cam = Camera.main;
        var puzzle = SalazarPuzzle.Instance;
        if (cam != null && puzzle != null && SalazarPuzzle.ToCorridor(cam.transform.position).x >= treasureEnterX) return Zone.Treasure;
        return Zone.Castle;
    }

    void Update()
    {
        if (m_Castle.clip == null && m_CastleTask != null && m_CastleTask.IsCompleted)
        {
            if (!m_CastleTask.IsFaulted)
            {
                var c = AudioClip.Create("Castle_Music", m_CastleTask.Result.Length, 1, SalazarCastleMusic.Rate, false);
                c.SetData(m_CastleTask.Result, 0);
                m_Castle.clip = c;
            }
            else Debug.LogWarning("[Music] The castle music could not be made: " + m_CastleTask.Exception?.GetBaseException().Message);
            m_CastleTask = null;
        }
        if (m_Treasure.clip == null && m_TreasureTask != null && m_TreasureTask.IsCompleted)
        {
            if (!m_TreasureTask.IsFaulted) m_Treasure.clip = SalazarFx.MusicClip(m_TreasureTask.Result);
            else Debug.LogWarning("[Music] The treasure music could not be made: " + m_TreasureTask.Exception?.GetBaseException().Message);
            m_TreasureTask = null;
        }

        if (Time.unscaledTime >= m_NextRoomCheck)
        {
            m_NextRoomCheck = Time.unscaledTime + 3f;
            // the Basilisk room has its own mood music loop (calm / tense / victory). With one central music system two loops would play at the same time,
            // so the room's loop is switched off (its short sound effects and the success piece stay).
            foreach (var ra in FindObjectsByType<SnakeRoomAudio>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (ra.playMusic) { ra.playMusic = false; Debug.Log("[Music] The Basilisk room's own music loop was switched off (the central music plays instead)."); }
        }
        m_Zone = WantedZone();
        if (m_Zone != m_Logged) { m_Logged = m_Zone; Debug.Log("[Music] Zone: " + m_Zone + " (crossfade " + crossfadeSeconds.ToString("0.0") + " s)."); }
        float step = Time.unscaledDeltaTime / Mathf.Max(0.3f, crossfadeSeconds);
        // a loop that is not ready yet cannot be the target: the other one keeps playing until it is
        float castleWant = m_Zone == Zone.Castle || (m_Zone == Zone.Treasure && m_Treasure.clip == null) ? 1f : 0f;
        float treasureWant = m_Zone == Zone.Treasure && m_Treasure.clip != null ? 1f : 0f;
        if (m_Castle.clip == null) castleWant = 0f;
        m_CastleLevel = Mathf.MoveTowards(m_CastleLevel, castleWant, step);
        m_TreasureLevel = Mathf.MoveTowards(m_TreasureLevel, treasureWant, step);
        Apply(m_Castle, m_CastleLevel * m_CastleGain);
        Apply(m_Treasure, m_TreasureLevel * m_TreasureGain);
    }

    static void Apply(AudioSource s, float level)
    {
        if (s.clip == null) return;
        s.volume = level * SalazarBus.MusicLevel;
        if (level > 0.001f && !s.isPlaying) s.Play();
        else if (level <= 0.001f && s.isPlaying) s.Pause();          // paused, not stopped: it continues where it was
    }
}
