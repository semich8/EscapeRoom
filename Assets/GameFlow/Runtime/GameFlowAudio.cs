using UnityEngine;

/// <summary>
/// Sounds for the opening and the endings. Music: put real files into Assets/GameFlow/Resources/GameFlowAudio/ with the names
/// Music_Opening, Music_Success, Music_Fail (.mp3/.ogg/.wav). They are played in a loop. Nothing is synthesized for music:
/// if the file is missing there is simply no music. Effects reuse the clips that already exist in the project.
/// </summary>
public static class GameFlowAudio
{
    public static AudioClip Music(string name) { return Resources.Load<AudioClip>("GameFlowAudio/" + name); }

    public static AudioClip Click()   { return SnakeRoomUtil.SelectClip(); }               // the wand's own "select" sound
    public static AudioClip Fire()    { return SnakeRoomSynth.FireLoop(); }                 // candle crackle, loops
    public static AudioClip Gate()    { return SnakeRoomSynth.GateGroan(); }                // heavy stone moving
    public static AudioClip Thud()    { return SnakeRoomSynth.ShieldClang(); }              // the lock
    public static AudioClip Win()     { return SnakeRoomSynth.Success(); }
    public static AudioClip Lose()    { return SnakeRoomSynth.Extinguish(); }               // the flames go out

    /// <summary>A 3D source (spatialBlend 1) or 2D (0).</summary>
    public static AudioSource Make(Transform parent, string name, AudioClip clip, bool loop, float volume, bool spatial, float minDistance = 1.5f, float maxDistance = 14f)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var s = go.AddComponent<AudioSource>();
        s.clip = clip;
        s.loop = loop;
        s.volume = volume;
        s.playOnAwake = false;
        s.spatialBlend = spatial ? 1f : 0f;
        s.minDistance = minDistance;
        s.maxDistance = maxDistance;
        s.rolloffMode = AudioRolloffMode.Linear;
        return s;
    }
}
