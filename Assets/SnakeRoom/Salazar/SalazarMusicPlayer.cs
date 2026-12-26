using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// V6: ONE background music for the whole game (the calm loop that used to play only in the treasure room).
/// It starts by itself when the first scene is loaded (the opening scene), lives across scene changes (DontDestroyOnLoad, so it never restarts and
/// there is never a second copy) and loops without a gap. Taking a new room into the game needs no work: the player lives on.
/// In the ending scenes it is lowered, so the ending sounds can be heard. It is routed to the "Music" group of the audio mixer when the mixer exists.
/// The petrification (or any room event) does not touch it.
/// </summary>
public class SalazarMusicPlayer : MonoBehaviour
{
    public static SalazarMusicPlayer Instance { get; private set; }

    public float fadeInSeconds = 4f;
    public float fadeSeconds = 2f;
    [Range(0f, 1f)] public float endingLevel = 0.25f;

    AudioSource m_Source;
    Task<float[]> m_Task;
    bool m_ClipSet;
    float m_Level, m_Target = 1f;
    string m_Scene = "";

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

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }       // never two copies
        Instance = this;
        DontDestroyOnLoad(gameObject);
        m_Source = gameObject.AddComponent<AudioSource>();
        m_Source.loop = true;
        m_Source.playOnAwake = false;
        m_Source.spatialBlend = 0f;                          // 2D: straight into the ears
        m_Source.volume = 0f;
        m_Source.ignoreListenerPause = true;
        SalazarBus.Route(m_Source, SalazarBus.Bus.Music);
        var real = SalazarFx.MusicClip(null);                // a real recording, if the project has one
        if (real != null) { m_Source.clip = real; m_ClipSet = true; }
        else m_Task = Task.Run(() => SalazarFx.MusicData()); // otherwise made from maths on a worker thread (no hitch)
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        Debug.Log("[Music] Background music created (one copy, survives scene changes).");
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (Instance == this) Instance = null;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        m_Scene = scene.name;
        bool ending = false;
        var cfg = GameFlow.Config;
        if (cfg != null && (scene.name == cfg.endingSuccessScene || scene.name == cfg.endingFailScene)) ending = true;
        m_Target = ending ? endingLevel : 1f;
        Debug.Log("[Music] Scene '" + scene.name + "': music level " + m_Target.ToString("0.00") + " (the loop is not restarted).");
    }

    void Update()
    {
        if (!m_ClipSet && m_Task != null && m_Task.IsCompleted)
        {
            if (!m_Task.IsFaulted) { m_Source.clip = SalazarFx.MusicClip(m_Task.Result); m_ClipSet = m_Source.clip != null; }
            else { Debug.LogWarning("[Music] The music could not be made: " + m_Task.Exception?.GetBaseException().Message); m_Task = null; }
        }
        if (!m_ClipSet) return;
        float speed = m_Level < m_Target ? 1f / Mathf.Max(0.2f, fadeInSeconds) : 1f / Mathf.Max(0.2f, fadeSeconds);
        m_Level = Mathf.MoveTowards(m_Level, m_Target, Time.unscaledDeltaTime * speed);
        m_Source.volume = m_Level * SalazarBus.MusicLevel;
        if (!m_Source.isPlaying) m_Source.Play();
    }
}
