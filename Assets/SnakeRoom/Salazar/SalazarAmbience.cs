using UnityEngine;

/// <summary>
/// V6: the treasure room no longer has a music or a continuous fire sound of its own.
///  * The music is now one loop for the whole game: see <see cref="SalazarMusicPlayer"/>.
///  * The continuous torch crackle (an unpleasant fire loop) was removed. The flames stay as pictures only.
/// This component is kept (empty) so scenes that already contain it do not lose a script reference.
/// </summary>
public class SalazarAmbience : MonoBehaviour
{
    public float roomEnterX = 42.7f;
    public Vector3[] fireSpots;
    public float fadeSeconds = 3f;
}
