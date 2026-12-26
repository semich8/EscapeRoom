using System.Threading.Tasks;
using UnityEngine;

/// <summary>
/// The treasure room's sound: a calm, magical music loop (2D, straight into the ears, so it does not move when the head turns) that fades in when the
/// player enters the room and fades out when they leave, plus the quiet crackle of the torches (3D, from the room). The music is made from maths on a
/// background thread while the player is still far away (no hitch on the headset). A real recording named "Salazar_Music" in
/// Assets/Resources/SalazarAudio replaces it. Sources are routed to the Music / Ambience groups of the Salazar mixer when that exists.
/// </summary>
public class SalazarAmbience : MonoBehaviour
{
    public float roomEnterX = 42.7f;                    // corridor coordinates: the music starts inside the treasure room
    public Vector3[] fireSpots;                         // local positions (relative to this object) of the torch crackle
    public float fadeSeconds = 3f;

    AudioSource m_Music;
    Task<float[]> m_Task;
    bool m_Made;
    float m_Level;
    AudioSource[] m_Fire;

    void Start()
    {
        m_Task = Task.Run(() => SalazarFx.MusicData());
        var clip = SalazarFx.MusicClip(null);           // a real file, if there is one
        if (clip != null) m_Made = true;
        m_Music = MakeMusic(clip);
        if (fireSpots != null)
        {
            m_Fire = new AudioSource[fireSpots.Length];
            var fire = SnakeRoomSynth.FireLoop();
            for (int i = 0; i < fireSpots.Length; i++)
            {
                m_Fire[i] = SalazarFx.MakeLoop(transform, "TorchCrackle_" + i, fire, 0.22f);
                m_Fire[i].transform.localPosition = fireSpots[i];
                m_Fire[i].maxDistance = 7f;
                m_Fire[i].time = Random.value * 3f;
                m_Fire[i].Play();
            }
        }
    }

    AudioSource MakeMusic(AudioClip clip)
    {
        var go = new GameObject("SalazarMusic");
        go.transform.SetParent(transform, false);
        var s = go.AddComponent<AudioSource>();
        s.clip = clip;
        s.loop = true;
        s.playOnAwake = false;
        s.spatialBlend = 0f;
        s.volume = 0f;
        SalazarBus.Route(s, SalazarBus.Bus.Music);
        return s;
    }

    void Update()
    {
        if (!m_Made && m_Task != null && m_Task.IsCompleted)
        {
            m_Made = true;
            if (!m_Task.IsFaulted) m_Music.clip = SalazarFx.MusicClip(m_Task.Result);
            else Debug.LogWarning("[Salazar] The music could not be made: " + m_Task.Exception?.GetBaseException().Message);
        }
        var cam = Camera.main;
        bool inRoom = cam != null && SalazarPuzzle.ToCorridor(cam.transform.position).x >= roomEnterX;
        float target = inRoom && m_Music.clip != null ? 1f : 0f;
        m_Level = Mathf.MoveTowards(m_Level, target, Time.deltaTime / Mathf.Max(0.2f, fadeSeconds));
        m_Music.volume = m_Level * SalazarBus.MusicLevel;
        if (m_Level > 0.001f && !m_Music.isPlaying && m_Music.clip != null) m_Music.Play();
        else if (m_Level <= 0.001f && m_Music.isPlaying) m_Music.Pause();
    }
}
