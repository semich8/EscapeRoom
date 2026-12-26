using UnityEngine;

/// <summary>
/// V7: an original piece for the Basilisk room, the corridor and the abyss: slow, mysterious and a little threatening, like an old castle school of magic.
/// Layers: a deep soft drone, slow string-like pads that swell and fade (A minor, F, C, E, A minor, D minor, F, E: one chord every 8 s), a celesta that
/// plays a quiet, sparse melody from the chord tones, a harp that plucks slow arpeggios, a distant deep bell on every chord change and, once in the
/// middle of the piece, a very soft low "heartbeat" swell (a hint of danger, not a rhythm). Pure maths (no Unity calls except Mathf): it can run on a worker thread.
/// 64 seconds, loops without a click (every frequency is a multiple of 1/64 Hz and the ringing tails wrap round the end). It does not copy any existing tune.
/// No beeps, no sirens, no electronic rhythm: only soft decaying tones.
/// </summary>
public static class SalazarCastleMusic
{
    public const int Rate = SalazarFx.SR;
    public const int Seconds = 64;
    const float Tau = 6.2831853f;

    static float Q(float f) { return Mathf.Round(f * 64f) / 64f; }      // a whole number of cycles in 64 s: the loop closes exactly

    public static float[] Data()
    {
        int n = Seconds * Rate;
        var d = new float[n];
        // one chord every 8 s: (bass, pad voices..., high chord tones for the celesta and the harp)
        float[][] pad =
        {
            new[] { 110f, 164.81f, 220f, 261.63f, 329.63f },          // Am
            new[] { 87.31f, 130.81f, 220f, 261.63f, 329.63f },        // F (maj7 colour)
            new[] { 130.81f, 196f, 246.94f, 329.63f },                // C
            new[] { 82.41f, 123.47f, 207.65f, 246.94f, 329.63f },     // E (the dominant: tension)
            new[] { 110f, 164.81f, 220f, 261.63f, 329.63f },          // Am
            new[] { 73.42f, 146.83f, 220f, 293.66f, 349.23f },        // Dm
            new[] { 87.31f, 130.81f, 220f, 261.63f, 349.23f },        // F
            new[] { 82.41f, 123.47f, 207.65f, 246.94f, 311.13f },     // E (G# and D#: a dark ending that leads back to Am)
        };
        float[][] high =
        {
            new[] { 659.26f, 880f, 1046.5f, 1318.5f },
            new[] { 698.46f, 880f, 1046.5f, 1318.5f },
            new[] { 659.26f, 783.99f, 987.77f, 1318.5f },
            new[] { 622.25f, 783.99f, 987.77f, 1318.5f },
            new[] { 659.26f, 880f, 1046.5f, 1318.5f },
            new[] { 587.33f, 698.46f, 880f, 1174.7f },
            new[] { 698.46f, 880f, 1046.5f, 1396.9f },
            new[] { 622.25f, 783.99f, 987.77f, 1244.5f },
        };

        // 1. a deep drone on A1 and E2 (very soft), breathing slowly
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float breath = 0.75f + 0.25f * Mathf.Sin(Tau * t / 16f);
            d[i] += (Mathf.Sin(Tau * Q(55f) * t) * 0.9f + Mathf.Sin(Tau * Q(82.5f) * t) * 0.35f + Mathf.Sin(Tau * Q(110f) * t) * 0.18f) * 0.045f * breath;
        }

        // 2. the pads: each voice swells in and out over a window of about 12 s centred on its chord (neighbours overlap smoothly)
        for (int c = 0; c < pad.Length; c++)
        {
            float centre = c * 8f + 4f;
            for (int v = 0; v < pad[c].Length; v++)
            {
                float f = Q(pad[c][v]);
                float vol = (v == 0 ? 0.075f : 0.05f) / (1f + 0.18f * v);
                int i0 = (int)((centre - 6.5f) * Rate), i1 = (int)((centre + 6.5f) * Rate);
                for (int i = i0; i < i1; i++)
                {
                    float t = i / (float)Rate;
                    float dist = Mathf.Abs(t - centre);
                    float w = dist >= 6.5f ? 0f : 0.5f + 0.5f * Mathf.Cos(Mathf.PI * dist / 6.5f);       // smooth swell
                    float s = Mathf.Sin(Tau * f * t) + 0.5f * Mathf.Sin(Tau * (f + 0.25f) * t) + 0.3f * Mathf.Sin(Tau * f * 2f * t) + 0.12f * Mathf.Sin(Tau * f * 3f * t);
                    d[((i % n) + n) % n] += s * w * vol;
                }
            }
        }

        // 3. the celesta: a quiet, sparse melody (four notes per chord, never in a fixed rhythm), bright bell-like partials, long soft decay
        uint rnd = 7919u;
        float[] times = { 0.6f, 2.4f, 4.3f, 6.1f };
        for (int c = 0; c < high.Length; c++)
            for (int k = 0; k < times.Length; k++)
            {
                rnd = rnd * 1664525u + 1013904223u;
                if (((rnd >> 16) % 100) < 18) continue;                                                // some notes stay silent: the melody breathes
                float f = Q(high[c][(int)((rnd >> 8) % (uint)high[c].Length)]);
                float at = c * 8f + times[k] + ((rnd >> 20) % 50) * 0.01f;
                AddBell(d, n, at, f, 0.05f, 2.6f);
            }

        // 4. the harp: a slow rising arpeggio at the start of every chord (soft plucks, decay about a second)
        for (int c = 0; c < pad.Length; c++)
            for (int k = 0; k < 4; k++)
            {
                float f = Q(pad[c][(k + 1) % pad[c].Length] * (k >= 3 ? 2f : 1f));
                AddPluck(d, n, c * 8f + 0.15f + k * 0.55f, f, 0.06f);
            }

        // 5. a distant deep bell on every chord change (soft), and one low swell in the middle (a hint of danger)
        for (int c = 0; c < 8; c++)
            AddBell(d, n, c * 8f, Q(pad[c][0] * 2f), 0.09f, 5.5f);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float k = Mathf.Clamp01(1f - Mathf.Abs(t - 31f) / 7f);
            if (k <= 0f) continue;
            k = k * k * (3f - 2f * k);
            float beat = 0.55f + 0.45f * Mathf.Sin(Tau * Q(0.8125f) * t);
            d[i] += Mathf.Sin(Tau * Q(55f) * t) * 0.05f * k * beat;
        }

        float m = 0f;
        for (int i = 0; i < n; i++) m = Mathf.Max(m, Mathf.Abs(d[i]));
        if (m > 0.0001f) { float g = 0.62f / m; for (int i = 0; i < n; i++) d[i] *= g; }
        return d;
    }

    static void AddBell(float[] d, int n, float at, float f, float vol, float seconds)
    {
        int i0 = (int)(at * Rate), len = (int)(seconds * Rate);
        for (int j = 0; j < len; j++)
        {
            float t = j / (float)Rate;
            float env = Mathf.Clamp01(t / 0.004f) * Mathf.Exp(-t * 1.5f);
            float s = Mathf.Sin(Tau * f * t) + 0.35f * Mathf.Sin(Tau * f * 2.76f * t) * Mathf.Exp(-t * 2.2f) + 0.2f * Mathf.Sin(Tau * f * 5.4f * t) * Mathf.Exp(-t * 4f);
            d[(i0 + j) % n] += s * env * vol;
        }
    }

    static void AddPluck(float[] d, int n, float at, float f, float vol)
    {
        int i0 = (int)(at * Rate), len = (int)(2.2f * Rate);
        for (int j = 0; j < len; j++)
        {
            float t = j / (float)Rate;
            float env = Mathf.Clamp01(t / 0.003f) * Mathf.Exp(-t * 3.2f);
            float s = Mathf.Sin(Tau * f * t) + 0.45f * Mathf.Sin(Tau * f * 2f * t) * Mathf.Exp(-t * 2f) + 0.2f * Mathf.Sin(Tau * f * 3f * t) * Mathf.Exp(-t * 3f);
            d[(i0 + j) % n] += s * env * vol;
        }
    }
}
