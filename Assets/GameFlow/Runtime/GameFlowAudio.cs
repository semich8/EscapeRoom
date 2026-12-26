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
    public static AudioClip Fire()    { return SalazarBus.FireLoopLevel > 0f ? SnakeRoomSynth.FireLoop() : SalazarBus.SilentLoop(); }   // V6: the continuous crackle is off (silent loop in its place)
    public static AudioClip Gate()    { return SnakeRoomSynth.GateGroan(); }                // heavy stone moving
    public static AudioClip Thud()    { return SnakeRoomSynth.ShieldClang(); }              // the lock
    public static AudioClip Win()     { return SnakeRoomSynth.Success(); }
    public static AudioClip Lose()    { return SnakeRoomSynth.Extinguish(); }               // the flames go out


    // ------------------------------------------------------------------------------------------------------------
    // Sound effects of the intro (the project has no sound files, so they are synthesized once and cached).
    // They are effects, not music. Real files can replace them: Resources/GameFlowAudio/Sfx_StoneGrind, Sfx_Slam, Sfx_Bolt,
    // Sfx_Shimmer, Sfx_Ignite (if such a file exists it is used instead of the synthesized sound).
    // ------------------------------------------------------------------------------------------------------------
    const int SR = 24000;
    static AudioClip s_Grind, s_Slam, s_Bolt, s_Shimmer, s_Ignite, s_Step;

    static AudioClip Finish(string name, float[] d)
    {
        float peak = 0.0001f;
        for (int i = 0; i < d.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(d[i]));
        float k = 0.85f / peak;
        for (int i = 0; i < d.Length; i++) d[i] *= k;
        var clip = AudioClip.Create(name, d.Length, 1, SR, false);
        clip.SetData(d, 0);
        return clip;
    }

    /// <summary>A heavy stone gate dragging open: low rumble, stick-and-slip scraping and grit. About 3.2 s.</summary>
    public static AudioClip StoneGrind()
    {
        if (s_Grind != null) return s_Grind;
        var file = Music("Sfx_StoneGrind"); if (file != null) return s_Grind = file;
        float len = 3.2f; int n = (int)(len * SR); var d = new float[n];
        var rnd = new System.Random(11);
        float lp1 = 0f, lp2 = 0f, grit = 0f, ph = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float env = Mathf.Clamp01(t / 0.3f) * Mathf.Clamp01((len - t) / 0.6f);
            float white = (float)(rnd.NextDouble() * 2.0 - 1.0);
            lp1 += (white - lp1) * 0.05f;
            lp2 += (lp1 - lp2) * 0.25f;
            float stick = 0.5f + 0.5f * Mathf.Sin(t * 6.2832f * (6.5f + 1.5f * Mathf.Sin(t * 1.3f)));
            stick *= stick;
            ph += 6.2832f * (40f + 7f * Mathf.Sin(t * 0.9f)) / SR;
            float rumble = Mathf.Sin(ph) * (0.6f + 0.4f * stick);
            if (rnd.NextDouble() < 0.004) grit = 0.4f + (float)rnd.NextDouble() * 0.6f;
            grit *= 0.984f;
            d[i] = env * (lp2 * 9f * (0.35f + stick) + rumble * 0.55f + white * grit * 0.45f);
        }
        return s_Grind = Finish("StoneGrind", d);
    }

    /// <summary>A massive stone slab hitting its frame: deep thump, crack, a short metallic ring and a rumbling tail. About 1.9 s.</summary>
    public static AudioClip Slam()
    {
        if (s_Slam != null) return s_Slam;
        var file = Music("Sfx_Slam"); if (file != null) return s_Slam = file;
        float len = 1.9f; int n = (int)(len * SR); var d = new float[n];
        var rnd = new System.Random(23);
        float ph = 0f, lpA = 0f, lpB = 0f, lpC = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float white = (float)(rnd.NextDouble() * 2.0 - 1.0);
            ph += 6.2832f * (34f + 90f * Mathf.Exp(-t * 16f)) / SR;
            float thump = Mathf.Sin(ph) * Mathf.Exp(-t * 4.2f);
            lpA += (white - lpA) * 0.3f;
            float crack = lpA * Mathf.Exp(-t * 11f) * 1.1f;
            float ring = (Mathf.Sin(6.2832f * 312f * t) * 0.10f + Mathf.Sin(6.2832f * 497f * t) * 0.07f + Mathf.Sin(6.2832f * 811f * t) * 0.04f) * Mathf.Exp(-t * 3.4f);
            lpB += (white - lpB) * 0.04f; lpC += (lpB - lpC) * 0.2f;
            float tail = lpC * 7f * Mathf.Exp(-t * 1.7f) * Mathf.Clamp01(t / 0.05f);
            d[i] = thump * 1.2f + crack + ring + tail * 0.5f;
        }
        return s_Slam = Finish("Slam", d);
    }

    /// <summary>Two heavy iron bolts sliding into place (two clacks). About 0.7 s.</summary>
    public static AudioClip Bolt()
    {
        if (s_Bolt != null) return s_Bolt;
        var file = Music("Sfx_Bolt"); if (file != null) return s_Bolt = file;
        float len = 0.7f; int n = (int)(len * SR); var d = new float[n];
        var rnd = new System.Random(5);
        float prev = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float white = (float)(rnd.NextDouble() * 2.0 - 1.0);
            float hp = white - prev; prev = white;
            float v = 0f;
            for (int c = 0; c < 2; c++)
            {
                float u = t - (c == 0 ? 0f : 0.22f);
                if (u < 0f) continue;
                float f = c == 0 ? 1650f : 1150f;
                v += (hp * 0.35f + Mathf.Sin(6.2832f * f * u) * 0.5f) * Mathf.Exp(-u * 75f);
                v += Mathf.Sin(6.2832f * (c == 0 ? 150f : 110f) * u) * Mathf.Exp(-u * 24f) * 0.9f;
            }
            d[i] = v;
        }
        return s_Bolt = Finish("Bolt", d);
    }

    /// <summary>A rising magical shimmer (soft airy noise and glittering high tones). About 2.6 s.</summary>
    public static AudioClip Shimmer()
    {
        if (s_Shimmer != null) return s_Shimmer;
        var file = Music("Sfx_Shimmer"); if (file != null) return s_Shimmer = file;
        float len = 2.6f; int n = (int)(len * SR); var d = new float[n];
        var rnd = new System.Random(41);
        float prev = 0f, sp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float u = t / len;
            float env = Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.8f)); env *= env;
            float white = (float)(rnd.NextDouble() * 2.0 - 1.0);
            float air = (white - prev) * 0.35f; prev = white;
            float glide = 1f + 0.35f * u;
            float tones = 0f;
            float[] fr = { 880f, 1320f, 1760f, 2640f };
            for (int k = 0; k < fr.Length; k++)
                tones += Mathf.Sin(6.2832f * fr[k] * glide * t + k) * (0.5f + 0.5f * Mathf.Sin(6.2832f * (3f + k) * t + k * 1.7f)) * (0.10f / (1 + k * 0.4f));
            if (rnd.NextDouble() < 0.0015) sp = 1f;
            sp *= 0.992f;
            d[i] = env * (air * (0.4f + u) + tones) + sp * Mathf.Sin(6.2832f * 3520f * t) * 0.12f * env;
        }
        return s_Shimmer = Finish("Shimmer", d);
    }

    /// <summary>One soft footstep on a stone floor (dull thud and a little scuff). About 0.3 s.</summary>
    public static AudioClip Footstep()
    {
        if (s_Step != null) return s_Step;
        var file = Music("Sfx_Footstep"); if (file != null) return s_Step = file;
        float len = 0.3f; int n = (int)(len * SR); var d = new float[n];
        var rnd = new System.Random(3);
        float lp = 0f, ph = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float white = (float)(rnd.NextDouble() * 2.0 - 1.0);
            lp += (white - lp) * 0.18f;
            ph += 6.2832f * (95f - 40f * Mathf.Min(1f, t * 8f)) / SR;
            d[i] = Mathf.Sin(ph) * Mathf.Exp(-t * 28f) + lp * Mathf.Exp(-t * 20f) * 0.9f;
        }
        return s_Step = Finish("Footstep", d);
    }

    /// <summary>A torch catching fire: a soft whoosh and a few crackles. About 0.6 s.</summary>
    public static AudioClip Ignite()
    {
        if (s_Ignite != null) return s_Ignite;
        var file = Music("Sfx_Ignite"); if (file != null) return s_Ignite = file;
        float len = 0.6f; int n = (int)(len * SR); var d = new float[n];
        var rnd = new System.Random(77);
        float lp = 0f, crack = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float u = t / len;
            float white = (float)(rnd.NextDouble() * 2.0 - 1.0);
            lp += (white - lp) * (0.06f + 0.5f * u);
            float env = Mathf.Clamp01(t / 0.05f) * Mathf.Exp(-t * 5f);
            if (rnd.NextDouble() < 0.01) crack = 0.8f;
            crack *= 0.93f;
            d[i] = lp * env * 2.2f + white * crack * 0.25f * (1f - u);
        }
        return s_Ignite = Finish("Ignite", d);
    }

    static AudioClip s_SoftFire;

    /// <summary>
    /// V9: a gentle, natural fire-and-candles background for the OPENING scene only (the harsh fire loop that was removed from the Basilisk room stays removed; Fire() is still silent).
    /// V8 ROOT CAUSE of "annoying music": the little crackles were made of SINE tones (1.2 - 3.8 kHz) and a 170 Hz sine "pop", so the ear heard random musical beeps.
    /// Now there is no tone at all: a very soft low rustle of filtered noise that breathes slowly, plus crackles made only of very short bursts of NOISE (1 - 9 ms),
    /// at random moments and random strength (many tiny ones, now and then a bigger snap, sometimes two or three close together). Nothing is periodic; the clip is 40 s long.
    /// A real recording can replace it: put an AudioClip named Sfx_OpeningFire into Assets/GameFlow/Resources/GameFlowAudio/.
    /// </summary>
    public static AudioClip SoftFire()
    {
        if (s_SoftFire != null) return s_SoftFire;
        var file = Music("Sfx_OpeningFire"); if (file != null) return s_SoftFire = file;
        float len = 40f; int n = (int)(len * SR); var d = new float[n];
        var rnd = new System.Random(77031);
        float b0 = 0f, b1 = 0f, b2 = 0f;
        float burst = 0f, burstDecay = 0.99f, prevWhite = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float white = (float)(rnd.NextDouble() * 2.0 - 1.0);
            b0 += (white - b0) * 0.02f;                              // very soft low rustle (air moving through embers): noise through a gentle low-pass
            b1 += (b0 - b1) * 0.10f;
            b2 += (white - b2) * 0.20f;                              // a little more "air" on top
            float breath = 0.5f + 0.22f * Mathf.Sin(t * 6.2832f * 0.07f) + 0.14f * Mathf.Sin(t * 6.2832f * 0.19f + 1.3f) + 0.08f * Mathf.Sin(t * 6.2832f * 0.43f + 0.4f);
            float bed = (b1 * 7.0f + (b2 - b1) * 0.12f) * breath;
            // crackles: random moments (about 3 a second on average), most tiny, a few stronger; sometimes a small cluster
            if (rnd.NextDouble() < 3.0 / SR)
            {
                double r = rnd.NextDouble();
                float amp = (float)(r * r * r) * 0.9f + 0.04f;            // many weak ones, few strong ones
                burst = Mathf.Max(burst, amp);
                burstDecay = 1f - 1f / (SR * (0.001f + (float)rnd.NextDouble() * 0.008f));      // 1 - 9 ms
                if (rnd.NextDouble() < 0.25) burst += 0.1f * amp;
            }
            burst *= burstDecay;
            float hp = white - prevWhite; prevWhite = white;           // bright, dry, short: a "tick", not a note
            float crack = hp * 0.5f * burst;
            d[i] = bed * 0.5f + crack * 0.9f;
        }
        float lpF = 0f;
        for (int i = 0; i < n; i++) { lpF += (d[i] - lpF) * 0.6f; d[i] = lpF; }      // soften the sharpest edge
        // soft ends and a crossfade of the loop seam (the last 0.8 s fade into the first 0.8 s), so no click and no audible repeat point
        int seam = (int)(0.8f * SR);
        for (int i = 0; i < seam; i++)
        {
            float k2 = i / (float)seam;
            d[i] = d[i] * k2 + d[n - seam + i] * (1f - k2);
        }
        n -= seam; var e = new float[n]; System.Array.Copy(d, e, n); d = e;
        float peak = 0.0001f;
        for (int i = 0; i < n; i++) peak = Mathf.Max(peak, Mathf.Abs(d[i]));
        float k = 1.1f / peak;                                       // the bed gets a comfortable level; the rare strong crackles are rounded off softly (tanh), never harsh
        for (int i = 0; i < n; i++) d[i] = (float)System.Math.Tanh(d[i] * k) * 0.6f;
        var clip = AudioClip.Create("OpeningSoftFire", n, 1, SR, false);
        clip.SetData(d, 0);
        return s_SoftFire = clip;
    }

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
