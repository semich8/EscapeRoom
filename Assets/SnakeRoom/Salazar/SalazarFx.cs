using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;

/// <summary>
/// "The Legacy of Salazar" (the puzzle after the ice crossing) - small helpers shared by all its parts:
///  * every sound is made from maths (no audio files in the project), cached, and played as a 3D sound (spatialBlend 1) at the object that makes it;
///  * a short buzz on the controller that is nearest to the object;
///  * SalazarHold: while the player holds any puzzle object, the wand's own trigger is switched off, so pressing the trigger
///    on the stone (to charge it) never casts a spell, and the wand works again the moment the object is let go.
/// Nothing here changes the room, the spells or the HUD.
/// </summary>
public static class SalazarFx
{
    public const int SR = 22050;
    const float Tau = 6.2831853f;

    static AudioClip s_Charge, s_Hit, s_Open, s_Close, s_Key, s_Clunk, s_Done, s_Denied, s_Hum, s_Clack;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        s_Charge = s_Hit = s_Open = s_Close = s_Key = s_Clunk = s_Done = s_Denied = s_Hum = s_Clack = null;
        s_Ignite = s_Placed = s_Rise = null;
        s_Set = null; s_SetTried = false;
    }

    static AudioClip s_Ignite, s_Placed, s_Rise;
    static SalazarMusicSettings s_Set;
    static bool s_SetTried;

    static SalazarMusicSettings Settings()
    {
        if (!s_SetTried || s_Set == null) { s_SetTried = true; s_Set = Resources.Load<SalazarMusicSettings>("SalazarAudio/SalazarMusicSettings"); }
        return s_Set;
    }

    static AudioClip Finish(string name, float[] d, float peak)
    {
        float m = 0f;
        for (int i = 0; i < d.Length; i++) m = Mathf.Max(m, Mathf.Abs(d[i]));
        if (m > 0.0001f)
        {
            float g = peak / m;
            for (int i = 0; i < d.Length; i++) d[i] *= g;
        }
        var real = SalazarBus.Override("Salazar_" + name);      // a real recording in Resources/SalazarAudio replaces the built-in sound
        if (real != null) return real;
        var c = AudioClip.Create("Salazar_" + name, d.Length, 1, SR, false);
        c.SetData(d, 0);
        return c;
    }

    // ---------------------------------------------------------------- the sounds

    /// <summary>The stone charging up: a rising shimmer with sparkles. 1.3 s.</summary>
    public static AudioClip Charge()
    {
        if (s_Charge != null) return s_Charge;
        // A soft crystal chime: four small bell notes (a gentle rising arpeggio of a major chord), each a few ringing partials that fade away on
        // their own. No siren, no beeping, no tremolo, no steadily rising tone.
        float len = 1.5f; int n = (int)(len * SR); var d = new float[n];
        float[] notes = { 1046.5f, 1318.5f, 1568f, 2093f };          // C6 E6 G6 C7
        float[] start = { 0f, 0.07f, 0.14f, 0.22f };
        float[] vol = { 0.5f, 0.42f, 0.38f, 0.3f };
        float[] partial = { 1f, 2.76f, 5.4f };                       // bell-like (not whole multiples)
        float[] pv = { 1f, 0.35f, 0.12f };
        for (int k = 0; k < notes.Length; k++)
        {
            int i0 = (int)(start[k] * SR);
            for (int i = i0; i < n; i++)
            {
                float t = (i - i0) / (float)SR;
                float att = Mathf.Clamp01(t / 0.004f);
                float s = 0f;
                for (int p = 0; p < partial.Length; p++)
                    if (notes[k] * partial[p] < 9000f)
                        s += Mathf.Sin(Tau * notes[k] * partial[p] * t) * pv[p] * Mathf.Exp(-t * (3.2f + 2.5f * p));
                d[i] += s * att * vol[k] * 0.55f;
            }
        }
        return s_Charge = Finish("Charge", d, 0.8f);
    }

    /// <summary>The target ringing like a bell, with a soft thud under it. 1.1 s.</summary>
    public static AudioClip Hit()
    {
        if (s_Hit != null) return s_Hit;
        float len = 1.1f; int n = (int)(len * SR); var d = new float[n];
        float[] fr = { 523f, 784f, 1318f, 1976f };
        float[] am = { 1f, 0.7f, 0.45f, 0.25f };
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR, s = 0f;
            for (int k = 0; k < fr.Length; k++)
                s += am[k] * Mathf.Sin(Tau * fr[k] * t) * Mathf.Exp(-t * (2.2f + k * 1.6f));
            float thud = Mathf.Sin(Tau * (70f + 40f * Mathf.Exp(-t * 30f)) * t) * Mathf.Exp(-t * 14f);
            d[i] = s * 0.45f + thud * 0.6f;
        }
        return s_Hit = Finish("Hit", d, 0.85f);
    }

    static AudioClip s_Shatter;
    /// <summary>V14: a crystal bursts: a sharp crack, a spray of glassy pings and falling splinters. 1.5 s.</summary>
    public static AudioClip Shatter()
    {
        if (s_Shatter != null) return s_Shatter;
        int n = (int)(1.5f * SR); var d = new float[n]; var rnd = new System.Random(41);
        for (int i = 0; i < n; i++) { float t = i / (float)SR; float w = (float)rnd.NextDouble() * 2f - 1f; d[i] = w * Mathf.Exp(-t * 38f) * 0.9f + w * Mathf.Exp(-t * 7f) * 0.10f + Mathf.Sin(Tau * 95f * t) * Mathf.Exp(-t * 22f) * 0.6f; }
        for (int k = 0; k < 34; k++)
        {
            float at = 0.01f + Mathf.Pow((float)rnd.NextDouble(), 1.7f) * 1.0f, f = 1900f + (float)rnd.NextDouble() * 4600f, a = 0.26f * (1f - at * 0.65f) * (0.4f + (float)rnd.NextDouble()), dec = 16f + (float)rnd.NextDouble() * 34f; int s0 = (int)(at * SR);
            for (int i = s0; i < n; i++) { float t = (i - s0) / (float)SR; float e = Mathf.Exp(-t * dec); if (e < 0.002f) break; d[i] += a * e * (Mathf.Sin(Tau * f * t) + 0.5f * Mathf.Sin(Tau * f * 1.51f * t)); }
        }
        return s_Shatter = Finish("Shatter", d, 0.9f);
    }

    /// <summary>The magic chamber opening: a low stone rumble, a creak and a bright chime at the end. 1.9 s.</summary>
    public static AudioClip Open()
    {
        if (s_Open != null) return s_Open;
        float len = 1.9f; int n = (int)(len * SR); var d = new float[n];
        var rnd = new System.Random(8);
        float lp = 0f, ph = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float env = Mathf.Clamp01(t / 0.2f) * Mathf.Clamp01((1.5f - t) / 0.4f);
            float white = (float)(rnd.NextDouble() * 2.0 - 1.0);
            lp += (white - lp) * 0.05f;
            ph += Tau * (150f + 40f * Mathf.Sin(t * 7f)) / SR;
            float creak = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 18f), 2f);
            float s = env * (lp * 5f * (0.4f + creak) + Mathf.Sin(ph) * 0.25f * creak);
            float c = t - 1.25f;
            if (c > 0f)
                s += (Mathf.Sin(Tau * 880f * c) * Mathf.Exp(-c * 3.5f) * 0.5f + Mathf.Sin(Tau * 1320f * c) * Mathf.Exp(-c * 4.5f) * 0.3f);
            d[i] = s;
        }
        return s_Open = Finish("Open", d, 0.8f);
    }

    /// <summary>The chamber closing: a short rumble and a dull thud. 1.0 s.</summary>
    public static AudioClip Close()
    {
        if (s_Close != null) return s_Close;
        float len = 1.0f; int n = (int)(len * SR); var d = new float[n];
        var rnd = new System.Random(9);
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float white = (float)(rnd.NextDouble() * 2.0 - 1.0);
            lp += (white - lp) * 0.06f;
            float rumble = lp * 4f * Mathf.Clamp01(t / 0.1f) * Mathf.Clamp01((0.7f - t) / 0.3f);
            float tt = t - 0.65f;
            float thud = tt > 0f ? Mathf.Sin(Tau * 60f * tt) * Mathf.Exp(-tt * 16f) : 0f;
            d[i] = rumble * 0.6f + thud;
        }
        return s_Close = Finish("Close", d, 0.8f);
    }

    /// <summary>The key sliding into its socket: a metal click and two clear chimes. 0.8 s.</summary>
    public static AudioClip Key()
    {
        if (s_Key != null) return s_Key;
        float len = 0.8f; int n = (int)(len * SR); var d = new float[n];
        var rnd = new System.Random(3);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float click = (float)(rnd.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 220f) * 0.8f;
            float c = t - 0.03f;
            float chime = c > 0f ? (Mathf.Sin(Tau * 1568f * c) * Mathf.Exp(-c * 5f) * 0.5f + Mathf.Sin(Tau * 2093f * c) * Mathf.Exp(-c * 7f) * 0.35f) : 0f;
            d[i] = click + chime;
        }
        return s_Key = Finish("Key", d, 0.85f);
    }

    /// <summary>A heavy mechanical clunk (a lock letting go, a lever reaching its end). 0.6 s.</summary>
    public static AudioClip Clunk()
    {
        if (s_Clunk != null) return s_Clunk;
        float len = 0.6f; int n = (int)(len * SR); var d = new float[n];
        var rnd = new System.Random(12);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float thunk = Mathf.Sin(Tau * 55f * t) * Mathf.Exp(-t * 12f);
            float noise = (float)(rnd.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 60f) * 0.6f;
            float ring = Mathf.Sin(Tau * 410f * t) * Mathf.Exp(-t * 18f) * 0.25f;
            d[i] = thunk + noise + ring;
        }
        return s_Clunk = Finish("Clunk", d, 0.9f);
    }

    /// <summary>The puzzle is solved: a warm, rising chord with a long tail. 2.4 s.</summary>
    public static AudioClip Done()
    {
        if (s_Done != null) return s_Done;
        float len = 2.4f; int n = (int)(len * SR); var d = new float[n];
        float[] fr = { 261.6f, 329.6f, 392f, 523.3f };
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR, s = 0f;
            for (int k = 0; k < fr.Length; k++)
            {
                float on = Mathf.Clamp01((t - k * 0.12f) / 0.15f);
                s += Mathf.Sin(Tau * fr[k] * t) * on * Mathf.Exp(-Mathf.Max(0f, t - 0.5f) * 1.3f) * (0.5f - k * 0.05f);
            }
            d[i] = s;
        }
        return s_Done = Finish("Done", d, 0.85f);
    }

    /// <summary>"Not yet": two short, dull, falling tones. 0.4 s.</summary>
    public static AudioClip Denied()
    {
        if (s_Denied != null) return s_Denied;
        float len = 0.4f; int n = (int)(len * SR); var d = new float[n];
        float ph = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR, u = t / len;
            float f = 190f - 70f * u;
            ph += Tau * f / SR;
            float gate = (t < 0.17f || t > 0.2f) ? 1f : 0f;
            float env = Mathf.Clamp01(t / 0.01f) * Mathf.Clamp01((len - t) / 0.12f);
            float s = Mathf.Sin(ph) + 0.3f * Mathf.Sin(ph * 2f);
            d[i] = s * env * gate;
        }
        return s_Denied = Finish("Denied", d, 0.7f);
    }

    /// <summary>The soft hum of a charged stone. Loops without a click (every wave fits whole times into 2 s).</summary>
    public static AudioClip Hum()
    {
        if (s_Hum != null) return s_Hum;
        float len = 2f; int n = (int)(len * SR); var d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float trem = 0.7f + 0.3f * Mathf.Sin(Tau * 1f * t);
            d[i] = (Mathf.Sin(Tau * 220f * t) * 0.5f + Mathf.Sin(Tau * 330f * t) * 0.3f + Mathf.Sin(Tau * 440f * t) * 0.12f) * trem;
        }
        return s_Hum = Finish("Hum", d, 0.6f);
    }

    /// <summary>A short stony knock (the stone bouncing). 0.15 s.</summary>
    public static AudioClip Clack()
    {
        if (s_Clack != null) return s_Clack;
        float len = 0.15f; int n = (int)(len * SR); var d = new float[n];
        var rnd = new System.Random(21);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float noise = (float)(rnd.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 90f);
            float tone = Mathf.Sin(Tau * 240f * t) * Mathf.Exp(-t * 40f) * 0.6f;
            d[i] = noise * 0.5f + tone;
        }
        return s_Clack = Finish("Clack", d, 0.6f);
    }

    // ---------------------------------------------------------------- music (built-in, calm and magical; a real file can replace it)

    public const int MusicSeconds = 32;

    /// <summary>The samples of the treasure room's music loop. Pure maths, no Unity calls: it is safe to run on a background thread. 32 s, loops without a click.</summary>
    public static float[] MusicData()
    {
        int n = MusicSeconds * SR;
        var d = new float[n];
        // four slow chords in D dorian, 8 s each: Dm9, Bb maj7, Gm9, A7sus. Every frequency is a multiple of 1/32 Hz, so the loop closes exactly.
        float[][] chords =
        {
            new[] { 73.4f, 146.8f, 174.6f, 220f, 329.6f },
            new[] { 58.3f, 174.6f, 220f, 293.7f, 349.2f },
            new[] { 49f, 116.5f, 146.8f, 220f, 293.7f },
            new[] { 55f, 164.8f, 196f, 293.7f, 329.6f },
        };
        for (int c = 0; c < chords.Length; c++)
        {
            float center = c * 8f + 4f;
            for (int v = 0; v < chords[c].Length; v++)
            {
                float f = Mathf.Round(chords[c][v] * 32f) / 32f;
                float vol = 0.09f / (1f + 0.25f * v);
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)SR;
                    float dist = Mathf.Abs(t - center);
                    dist = Mathf.Min(dist, MusicSeconds - dist);
                    if (dist > 6.2f) continue;
                    float w = dist <= 3.2f ? 1f : 0.5f + 0.5f * Mathf.Cos(Mathf.PI * Mathf.Clamp01((dist - 3.2f) / 3f));
                    float s = Mathf.Sin(Tau * f * t) + 0.55f * Mathf.Sin(Tau * (f + 0.5f) * t) + 0.22f * Mathf.Sin(Tau * f * 2f * t);
                    d[i] += s * w * vol;
                }
            }
        }
        // soft bells (a quiet, sparse melody on D dorian), their ringing tails wrap around the end of the loop
        float[] scale = { 587.3f, 659.3f, 698.5f, 784f, 880f, 987.8f, 1046.5f, 1174.7f };
        uint rnd = 12345u;
        float[] partial = { 1f, 2.76f, 5.4f };
        float[] pv = { 1f, 0.3f, 0.1f };
        for (int beat = 0; beat < MusicSeconds * 2; beat++)             // a chance every half second
        {
            rnd = rnd * 1664525u + 1013904223u;
            if ((rnd >> 16) % 100 >= 38) continue;
            float f = scale[(int)((rnd >> 8) % (uint)scale.Length)];
            int i0 = (int)(beat * 0.5f * SR);
            int len = (int)(3.4f * SR);
            for (int j = 0; j < len; j++)
            {
                float t = j / (float)SR;
                float env = Mathf.Clamp01(t / 0.006f) * Mathf.Exp(-t * 1.9f);
                float s = 0f;
                for (int p = 0; p < 3; p++) s += Mathf.Sin(Tau * f * partial[p] * t) * pv[p] * Mathf.Exp(-t * 1.2f * p);
                d[(i0 + j) % n] += s * env * 0.07f;
            }
        }
        float m = 0f;
        for (int i = 0; i < n; i++) m = Mathf.Max(m, Mathf.Abs(d[i]));
        if (m > 0.0001f) { float g = 0.7f / m; for (int i = 0; i < n; i++) d[i] *= g; }
        return d;
    }

    /// <summary>Makes the clip from the samples (on the main thread). A real "Salazar_Music" in Resources/SalazarAudio replaces it.</summary>
    public static AudioClip MusicClip(float[] data)
    {
        var real = SalazarBus.Override("Salazar_Music");
        if (real != null) return real;
        if (data == null) return null;
        var c = AudioClip.Create("Salazar_Music", data.Length, 1, SR, false);
        c.SetData(data, 0);
        return c;
    }

    // ---------------------------------------------------------------- V9.4: three soft, natural effects (your own clips in SalazarMusicSettings replace them)

    /// <summary>The bowl catches fire (Incendio): ONE short soft whoosh with a few small pops. Played once, from the bowl, never a loop.</summary>
    public static AudioSource PlayFireIgnition(Vector3 position)
    {
        var st = Settings();
        if (st != null && st.fireIgnitionClip != null) return Play(position, st.fireIgnitionClip, st.fireIgnitionVolume);
        return Play(position, FireIgnition(), st != null ? st.fireIgnitionVolume : 1f);
    }

    /// <summary>The shield settles in its place: a heavy, dull metal set-down with a short soft ring.</summary>
    public static AudioSource PlayShieldPlaced(Vector3 position)
    {
        var st = Settings();
        if (st != null && st.shieldPlacedClip != null) return Play(position, st.shieldPlacedClip, st.shieldPlacedVolume);
        return Play(position, ShieldPlaced(), st != null ? st.shieldPlacedVolume : 1f);
    }

    /// <summary>The book, stand and cage rise: old stone grinding upwards. The built-in sound is exactly as long as the rise (2.8 s) plus a short settling tail.</summary>
    public static AudioSource PlayStoneRise(Vector3 position)
    {
        var st = Settings();
        if (st != null && st.bookRiseClip != null) return Play(position, st.bookRiseClip, st.bookRiseVolume);
        return Play(position, StoneRise(), st != null ? st.bookRiseVolume : 1f);
    }

    static float Soft(System.Random rnd, ref float a, ref float b, float k)
    {
        float white = (float)(rnd.NextDouble() * 2.0 - 1.0);
        a += (white - a) * k;
        b += (a - b) * k;                      // two soft filters in a row: no hiss, a warm "air" sound
        return b;
    }

    static AudioClip FireIgnition()
    {
        if (s_Ignite != null) return s_Ignite;
        float len = 1.7f; int n = (int)(len * SR); var d = new float[n];
        var rnd = new System.Random(21);
        float a = 0f, b = 0f, pop = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float env = Mathf.Clamp01(t / 0.09f) * Mathf.Exp(-t * 2.4f);                       // quick soft swell, then the flame settles
            float k = Mathf.Lerp(0.30f, 0.06f, Mathf.Clamp01(t / 0.9f));                        // the air gets darker as it dies away
            float whoosh = Soft(rnd, ref a, ref b, k) * env * 9f;
            float woomp = Mathf.Sin(Tau * Mathf.Lerp(80f, 46f, Mathf.Clamp01(t / 0.25f)) * t) * Mathf.Exp(-t * 7f) * 0.45f * Mathf.Clamp01(t / 0.02f);
            if (t < 1.0f && rnd.NextDouble() < 0.0006 * (1f - t)) pop = 0.5f;                  // a few small embers popping
            pop *= 0.985f;
            float crackle = (float)(rnd.NextDouble() * 2.0 - 1.0) * pop * 0.12f;
            d[i] = whoosh + woomp + crackle;
        }
        FadeEnd(d, 0.25f);
        return s_Ignite = Finish("FireIgnition", d, 0.8f);
    }

    static AudioClip ShieldPlaced()
    {
        if (s_Placed != null) return s_Placed;
        float len = 1.5f; int n = (int)(len * SR); var d = new float[n];
        var rnd = new System.Random(33);
        float a = 0f, b = 0f;
        float[] f = { 310f, 537f, 811f, 1180f }, amp = { 0.20f, 0.13f, 0.08f, 0.045f }, dec = { 3.2f, 4.5f, 6f, 8f };
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float thud = Mathf.Sin(Tau * 62f * t) * Mathf.Exp(-t * 13f) * 0.9f;
            float impact = Soft(rnd, ref a, ref b, 0.22f) * Mathf.Exp(-t * 40f) * 7f;
            float s = thud + impact;
            float t2 = t - 0.17f;                                                               // it settles: a second, smaller set-down
            if (t2 > 0f) s += Mathf.Sin(Tau * 70f * t2) * Mathf.Exp(-t2 * 16f) * 0.32f;
            for (int p = 0; p < f.Length; p++) s += Mathf.Sin(Tau * f[p] * t) * Mathf.Exp(-t * dec[p]) * amp[p] * Mathf.Clamp01(t / 0.004f);
            d[i] = s;
        }
        FadeEnd(d, 0.2f);
        return s_Placed = Finish("ShieldPlaced", d, 0.85f);
    }

    static AudioClip StoneRise()
    {
        if (s_Rise != null) return s_Rise;
        float rise = 2.8f, len = rise + 0.5f; int n = (int)(len * SR); var d = new float[n];
        var rnd = new System.Random(45);
        float a = 0f, b = 0f, c = 0f, e = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float env = Mathf.Clamp01(t / 0.35f) * Mathf.Clamp01((rise - t) / 0.55f + 0.0f);          // swells in, grinds, slows down at the top
            if (t > rise) env = Mathf.Exp(-(t - rise) * 14f) * 0.25f;
            float rumble = Soft(rnd, ref a, ref b, 0.025f) * 14f;                                   // deep stone rumble
            float white = (float)(rnd.NextDouble() * 2.0 - 1.0);
            c += (white - c) * 0.18f; e += (c - e) * 0.18f;
            float grit = (c - e) * 3.2f;                                                             // a little grit
            float grind = 0.55f + 0.45f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(Tau * (4.2f + 0.9f * Mathf.Sin(t * 1.7f)) * t), 2f);       // slow stone-on-stone pulsing
            float hum = Mathf.Sin(Tau * 41f * t) * 0.28f;
            float s = (rumble + grit * grind + hum) * env;
            float k1 = t - 0.12f, k2 = t - 1.4f, k3 = t - rise;                                       // dull stone knocks: start, middle, and the final settling
            if (k1 > 0f) s += Mathf.Sin(Tau * 58f * k1) * Mathf.Exp(-k1 * 12f) * 0.35f;
            if (k2 > 0f) s += Mathf.Sin(Tau * 52f * k2) * Mathf.Exp(-k2 * 13f) * 0.25f;
            if (k3 > 0f) s += Mathf.Sin(Tau * 48f * k3) * Mathf.Exp(-k3 * 11f) * 0.55f;
            d[i] = s;
        }
        FadeEnd(d, 0.3f);
        return s_Rise = Finish("StoneRise", d, 0.85f);
    }

    static void FadeEnd(float[] d, float seconds)
    {
        int m = Mathf.Min(d.Length, (int)(seconds * SR));
        for (int i = 0; i < m; i++) d[d.Length - 1 - i] *= i / (float)m;
    }

    // ---------------------------------------------------------------- playing

    /// <summary>Plays a clip once, from a point in the room (3D) or straight into the ears (2D).</summary>
    public static AudioSource Play(Vector3 position, AudioClip clip, float volume = 1f, bool spatial = true)
    {
        if (clip == null) return null;
        var go = new GameObject("SalazarSfx");
        go.transform.position = position;
        var s = go.AddComponent<AudioSource>();
        s.clip = clip;
        s.volume = Mathf.Clamp01(volume * SalazarBus.SfxLevel);
        s.playOnAwake = false;
        SalazarBus.Route(s, SalazarBus.Bus.Sfx);
        s.spatialBlend = spatial ? 1f : 0f;
        s.minDistance = 1.5f;
        s.maxDistance = 16f;
        s.rolloffMode = AudioRolloffMode.Linear;
        s.Play();
        Object.Destroy(go, clip.length + 0.3f);
        return s;
    }

    /// <summary>A looping 3D source that belongs to an object (not started).</summary>
    public static AudioSource MakeLoop(Transform parent, string name, AudioClip clip, float volume)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var s = go.AddComponent<AudioSource>();
        s.clip = clip;
        s.loop = true;
        s.volume = volume * SalazarBus.AmbienceLevel;
        s.playOnAwake = false;
        SalazarBus.Route(s, SalazarBus.Bus.Ambience);
        s.spatialBlend = 1f;
        s.minDistance = 0.8f;
        s.maxDistance = 9f;
        s.rolloffMode = AudioRolloffMode.Linear;
        return s;
    }

    /// <summary>A short buzz on the controller that is nearest to the given point.</summary>
    public static void Haptic(Vector3 near, float amplitude, float duration)
    {
        var players = Object.FindObjectsByType<HapticImpulsePlayer>(FindObjectsSortMode.None);
        HapticImpulsePlayer best = null;
        float bestD = float.MaxValue;
        foreach (var p in players)
        {
            if (p == null) continue;
            float d = (p.transform.position - near).sqrMagnitude;
            if (d < bestD) { bestD = d; best = p; }
        }
        if (best != null) best.SendHapticImpulse(amplitude, duration);
    }
}

/// <summary>
/// While the player holds any object of the puzzle, the wand's input (trigger = cast, B = spell menu) is off. When the last object is
/// let go the wand is switched on again - but only if this class was the one that switched it off (a cutscene that has switched the
/// wand off for its own reasons is never overridden).
/// </summary>
public static class SalazarHold
{
    static int s_Count;
    static bool s_WeDisabled;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { s_Count = 0; s_WeDisabled = false; }

    public static int Count => s_Count;

    public static void Begin()
    {
        s_Count++;
        var wand = Wand.Instance;
        if (wand != null && !s_WeDisabled && wand.InputEnabled)
        {
            wand.SetInputEnabled(false);
            s_WeDisabled = true;
        }
    }

    public static void End()
    {
        s_Count = Mathf.Max(0, s_Count - 1);
        if (s_Count > 0) return;
        if (s_WeDisabled)
        {
            var wand = Wand.Instance;
            if (wand != null) wand.SetInputEnabled(true);
            s_WeDisabled = false;
        }
    }
}
