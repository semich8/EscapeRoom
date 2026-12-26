using UnityEngine;

/// <summary>
/// V8: the two music pieces that YOU choose (no code editing). The asset "Assets/Resources/SalazarAudio/SalazarMusicSettings" is made by Install All.
/// Click it in the Project window and drag an MP3 / WAV / OGG file into one of the two fields in the Inspector:
///   * Basilisk Music = the Basilisk room, the corridor and the abyss;
///   * Treasure Music = the treasure room.
/// An empty field means: the built-in (synthesized) music plays instead, so the game is never silent.
/// Install All never overwrites the clips you put here.
/// </summary>
[CreateAssetMenu(fileName = "SalazarMusicSettings", menuName = "Basilisk/Salazar music settings")]
public class SalazarMusicSettings : ScriptableObject
{
    [Tooltip("Plays in the Basilisk room, the corridor and the abyss. Empty = the built-in castle music.")]
    public AudioClip basiliskMusic;
    [Range(0f, 1f)] public float basiliskVolume = 1f;
    [Tooltip("Plays in the treasure room. Empty = the built-in treasure music.")]
    public AudioClip treasureMusic;
    [Range(0f, 1f)] public float treasureVolume = 1f;
}
