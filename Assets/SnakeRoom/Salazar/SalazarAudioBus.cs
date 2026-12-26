using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// Sound buses for the Salazar parts of the game: Music, Ambience, SFX, UI.
///  * If the project has the mixer "Assets/Resources/SalazarAudio/SalazarMixer.mixer" (made by Tools > Basilisk > Final Polish > Audio > Create mixer),
///    every Salazar sound source is routed to the matching group, so the groups can be balanced in Unity's Audio Mixer window (and
///    ducked / muted as one).  Without that file nothing is routed (the sounds still play).
///  * Built-in relative volumes (below) keep the balance without a mixer: music low, ambience lower, effects clear.
///  * Real recordings can replace the synthesized sounds: put an AudioClip named like the synthesized one (e.g. "Salazar_Charge",
///    "Salazar_Music") into Assets/Resources/SalazarAudio/ and it is used instead. No file = the built-in sound.
/// </summary>
public static class SalazarBus
{
    public enum Bus { Music, Ambience, Sfx, Ui }

    public const float MusicLevel = 0.30f;
    /// <summary>V6: the continuous fire/torch crackle loops were unpleasant and are OFF everywhere (the flames stay as pictures). 1 = the old loudness.</summary>
    public const float FireLoopLevel = 0f;
    static AudioClip s_Silent;
    /// <summary>A one-second silent loop (the old fire loop's place, so nothing else has to change).</summary>
    public static AudioClip SilentLoop()
    {
        if (s_Silent == null) { s_Silent = AudioClip.Create("SilentLoop", 22050, 1, 22050, false); s_Silent.SetData(new float[22050], 0); }
        return s_Silent;
    }
    public const float AmbienceLevel = 0.55f;
    public const float SfxLevel = 1.0f;
    public const float UiLevel = 0.8f;

    static AudioMixer s_Mixer;
    static bool s_Tried;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { s_Mixer = null; s_Tried = false; }

    public static AudioMixer Mixer
    {
        get
        {
            if (!s_Tried) { s_Tried = true; s_Mixer = Resources.Load<AudioMixer>("SalazarAudio/SalazarMixer"); }
            return s_Mixer;
        }
    }

    public static float Level(Bus bus)
    {
        switch (bus)
        {
            case Bus.Music: return MusicLevel;
            case Bus.Ambience: return AmbienceLevel;
            case Bus.Ui: return UiLevel;
            default: return SfxLevel;
        }
    }

    /// <summary>Routes the source to its mixer group (when the mixer exists).</summary>
    public static void Route(AudioSource s, Bus bus)
    {
        if (s == null) return;
        var m = Mixer;
        if (m == null) return;
        var groups = m.FindMatchingGroups("Master/" + (bus == Bus.Sfx ? "SFX" : bus.ToString()));
        if (groups != null && groups.Length > 0) s.outputAudioMixerGroup = groups[0];
    }

    /// <summary>A real recording that replaces a built-in sound, if the project has one.</summary>
    public static AudioClip Override(string clipName)
    {
        return Resources.Load<AudioClip>("SalazarAudio/" + clipName);
    }
}
