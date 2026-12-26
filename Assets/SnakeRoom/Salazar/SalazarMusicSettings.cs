using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// V9: the music pieces that YOU choose (no code editing, nothing is synthesized any more).
/// The asset "Assets/Resources/SalazarAudio/SalazarMusicSettings" is made once by Install All. Click it in the Project window and drag an MP3 / WAV / OGG file
/// into any field of the Inspector. Install All never overwrites or clears the files you put here.
///
/// The piece changes when the player really reaches the next stage (and never goes back to an earlier one during the same run):
///   1. Lobby Music               - the player stands in the entrance lobby;
///   2. Basilisk Encounter Music  - the player has entered the Basilisk room / the Basilisk is awake;
///   3. Post Basilisk Music       - the Basilisk was turned to stone (until the player leaves the secrets room);
///   4. Corridor And Abyss Music  - the player left the secrets room: the magic corridor, the falling stones and the abyss;
///   5. Treasure Music            - the player is inside the treasure room;
///   6. Success Music / 7. Failure Music - the whole game ended (the success / failure ending scene; NOT merely the end of this room).
/// Each piece loops until the next stage begins (the two ending pieces play once, unless you tick their "Loop" box).
/// An EMPTY field: the previous piece simply keeps playing (an empty Success / Failure field leaves that ending without music from here).
/// </summary>
[CreateAssetMenu(fileName = "SalazarMusicSettings", menuName = "Basilisk/Salazar music settings")]
public class SalazarMusicSettings : ScriptableObject
{
    [Header("1. Lobby")]
    public AudioClip lobbyMusic;
    [Range(0f, 1f)] public float lobbyVolume = 1f;

    [Header("2. Basilisk encounter")]
    [FormerlySerializedAs("basiliskMusic")] public AudioClip basiliskEncounterMusic;
    [FormerlySerializedAs("basiliskVolume")] [Range(0f, 1f)] public float basiliskEncounterVolume = 1f;

    [Header("3. After the Basilisk turned to stone")]
    public AudioClip postBasiliskMusic;
    [Range(0f, 1f)] public float postBasiliskVolume = 1f;

    [Header("4. Corridor and abyss (after leaving the secrets room)")]
    public AudioClip corridorAndAbyssMusic;
    [Range(0f, 1f)] public float corridorAndAbyssVolume = 1f;

    [Header("5. Treasure room")]
    public AudioClip treasureMusic;
    [Range(0f, 1f)] public float treasureVolume = 1f;

    [Header("6. Success ending (the whole game)")]
    public AudioClip successMusic;
    [Range(0f, 1f)] public float successVolume = 1f;
    public bool successLoop = false;

    [Header("7. Failure ending (the whole game)")]
    public AudioClip failureMusic;
    [Range(0f, 1f)] public float failureVolume = 1f;
    public bool failureLoop = false;

    [Header("Crossfade")]
    [Range(1f, 4f)] public float crossfadeSeconds = 2.5f;
}
