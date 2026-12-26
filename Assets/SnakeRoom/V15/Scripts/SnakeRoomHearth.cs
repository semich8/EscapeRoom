using UnityEngine;

/// <summary>V15: the soft crackle of one burning thing (the partner room's fireplace loop). 3D, quiet, in the Ambience group; fades in and out, starts at its own place in the loop, silent while its flame object is off.</summary>
public class SnakeRoomHearth : MonoBehaviour
{
    public AudioClip clip;
    [Range(0f, 1f)] public float volume = 0.22f;
    public float near = 0.8f, far = 7f;
    [Tooltip("Optional: the flame. The sound fades out when it is switched off.")] public GameObject flame;
    [Tooltip("Optional: a flame that can be put out; the sound follows its size.")] public SnakeRoomFlameFx fx;
    AudioSource m_Src;

    void Start()
    {
        if (clip == null) { enabled = false; return; }
        m_Src = gameObject.AddComponent<AudioSource>();
        m_Src.playOnAwake = false; m_Src.clip = clip; m_Src.loop = true; m_Src.spatialBlend = 1f; m_Src.dopplerLevel = 0f; m_Src.volume = 0f; m_Src.priority = 180;
        m_Src.rolloffMode = AudioRolloffMode.Linear; m_Src.minDistance = near; m_Src.maxDistance = far; m_Src.time = Random.value * (clip.length - 0.2f); m_Src.pitch = Random.Range(0.95f, 1.04f);
        SalazarBus.Route(m_Src, SalazarBus.Bus.Ambience);
    }

    void Update()
    {
        bool burning = (flame == null || flame.activeInHierarchy) && (fx == null || (fx.gameObject.activeInHierarchy && fx.Level > 0.15f)); var cam = Camera.main;
        bool close = cam != null && (cam.transform.position - transform.position).sqrMagnitude < far * far * 1.2f;
        m_Src.volume = Mathf.MoveTowards(m_Src.volume, burning && close ? volume : 0f, Time.deltaTime * 0.6f);
        if (m_Src.volume > 0.001f) { if (!m_Src.isPlaying) m_Src.Play(); }
        else if (m_Src.isPlaying) m_Src.Pause();
    }
}
