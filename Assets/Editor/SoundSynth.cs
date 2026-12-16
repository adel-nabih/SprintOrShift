using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// EDITOR-ONLY: generates the few sounds the downloaded CC0 packs don't have,
/// and writes them as normal .wav files to Assets/Audio/Generated.
///   heartbeat   - a "lub-dub" thump (played on every StressEffects beat)
///   breath_in / breath_out - shaped noise, for the player's breathing
///   whoosh      - near-miss rush of air
///   scrape_loop - stone grinding, loops (the Watcher moving)
///   rain_loop   - steady rain with drips, loops (Neon Rain)
///   hum_loop    - fluorescent light hum, loops (Night Shift)
/// Menu: Sprint or Shift > Generate Sounds. The level builder also runs it when files are missing.
/// </summary>
public static class SoundSynth
{
    const int Rate = 44100;
    public const string Dir = "Assets/Audio/Generated";

    [MenuItem("Sprint or Shift/Generate Sounds")]
    public static void GenerateAll() => Generate(force: true);

    public static void Generate(bool force)
    {
        Directory.CreateDirectory(Dir);
        Make("heartbeat", force, Heartbeat);
        Make("breath_in", force, () => Breath(0.55f, inhale: true));
        Make("breath_out", force, () => Breath(0.65f, inhale: false));
        Make("whoosh", force, Whoosh);
        Make("scrape_loop", force, Scrape);
        Make("rain_loop", force, Rain);
        Make("hum_loop", force, Hum);
        Make("freeze", force, Freeze);
        for (int i = 1; i <= 3; i++) { int seed = i; Make($"splash_{i}", force, () => Splash(seed)); }
        Make("pool_loop", force, PoolAmbience);
        Make("stomp", force, Stomp);
        Make("screech", force, Screech);
        Make("growl_loop", force, Growl);
        Make("hotel_loop", force, HotelAmbience);
        Make("hell_loop", force, HellAmbience);
        AssetDatabase.Refresh();
    }

    static void Make(string name, bool force, System.Func<float[]> build)
    {
        string path = $"{Dir}/{name}.wav";
        if (!force && File.Exists(path)) return;
        WriteWav(path, build());
    }

    // ---------------------------------------------------------------- SOUNDS

    static float[] Heartbeat()
    {
        var s = new float[(int)(Rate * 0.6f)];
        void Thump(float start, float amp, float freq)
        {
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate - start;
                if (t < 0f) continue;
                float env = Mathf.Exp(-t * 22f) * Mathf.Clamp01(t * 400f);
                float f = freq * (1f + Mathf.Exp(-t * 30f)); // pitch drops like a real thump
                s[i] += amp * env * Mathf.Sin(2f * Mathf.PI * f * t);
            }
        }
        Thump(0f, 1f, 52f);     // lub
        Thump(0.2f, 0.7f, 60f); // dub
        return Normalize(s, 0.95f);
    }

    static float[] Breath(float seconds, bool inhale)
    {
        var rng = new System.Random(inhale ? 1 : 2);
        var s = new float[(int)(Rate * seconds)];
        var hiss = new Bandpass(inhale ? 1800f : 1300f, 0.8f);
        var body = new Bandpass(inhale ? 700f : 500f, 1.2f);
        for (int i = 0; i < s.Length; i++)
        {
            float t = i / (float)s.Length;
            // Inhale swells then stops; exhale starts strong and trails off.
            float env = inhale ? Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.8f)) : Mathf.Pow(1f - t, 1.6f) * Mathf.Clamp01(t * 12f);
            float n = (float)rng.NextDouble() * 2f - 1f;
            s[i] = env * (hiss.Process(n) * 0.6f + body.Process(n) * 0.5f);
        }
        return Normalize(s, 0.8f);
    }

    static float[] Whoosh()
    {
        var rng = new System.Random(3);
        var s = new float[(int)(Rate * 0.9f)];
        var filter = new Bandpass(400f, 1.5f);
        for (int i = 0; i < s.Length; i++)
        {
            float t = i / (float)s.Length;
            filter.SetFrequency(Mathf.Lerp(300f, 2600f, Mathf.Sin(Mathf.PI * t))); // sweep up and back down
            float env = Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.6f));
            s[i] = env * filter.Process((float)rng.NextDouble() * 2f - 1f);
        }
        return Normalize(s, 0.9f);
    }

    /// <summary>A cold downward "dmmm" with a glassy shimmer: the Watcher locking in place.</summary>
    static float[] Freeze()
    {
        var rng = new System.Random(7);
        var s = new float[(int)(Rate * 0.8f)];
        var shimmer = new Bandpass(5000f, 2f);
        float phase = 0f;
        for (int i = 0; i < s.Length; i++)
        {
            float t = i / (float)Rate;
            float freq = Mathf.Lerp(320f, 70f, Mathf.Sqrt(t / 0.8f));
            phase += 2f * Mathf.PI * freq / Rate;
            float env = Mathf.Exp(-t * 4f) * Mathf.Clamp01(t * 200f);
            float tone = Mathf.Sin(phase) + 0.3f * Mathf.Sin(phase * 2.01f);
            float glass = shimmer.Process((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 9f);
            s[i] = env * (tone * 0.8f + glass * 0.6f);
        }
        return Normalize(s, 0.9f);
    }

    /// <summary>A wading step: a short burst of filtered noise with a watery "plop" on top.</summary>
    static float[] Splash(int seed)
    {
        var rng = new System.Random(40 + seed);
        var s = new float[(int)(Rate * 0.45f)];
        var body = new Bandpass(900f + seed * 150f, 0.9f);
        var hiss = new Bandpass(3200f, 0.7f);
        float plopFreq = 350f + seed * 60f;
        for (int i = 0; i < s.Length; i++)
        {
            float t = i / (float)Rate;
            float n = (float)rng.NextDouble() * 2f - 1f;
            float env = Mathf.Exp(-t * 9f) * Mathf.Clamp01(t * 300f);
            float plop = Mathf.Sin(2f * Mathf.PI * plopFreq * t * (1f + t * 4f)) * Mathf.Exp(-t * 25f);
            s[i] = env * (body.Process(n) * 0.8f + hiss.Process(n) * 0.4f) + plop * 0.5f;
        }
        return Normalize(s, 0.85f);
    }

    /// <summary>
    /// Pool hall ambience, loops: a low filtration hum, water lapping, and slow,
    /// echoing drips at irregular times.
    /// </summary>
    static float[] PoolAmbience()
    {
        var rng = new System.Random(50);
        var s = new float[Rate * 8];
        var lap = new Bandpass(220f, 0.6f);
        float echoDelay = 0.23f;
        int delay = (int)(Rate * echoDelay);
        for (int i = 0; i < s.Length; i++)
        {
            float t = i / (float)Rate;
            float n = (float)rng.NextDouble() * 2f - 1f;
            // Lapping: low noise swelling slowly (whole cycles in 8 s so it loops).
            float swell = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * t / 4f);
            s[i] += lap.Process(n) * 0.35f * (0.4f + 0.6f * swell);
            // Filtration pump hum.
            s[i] += 0.06f * Mathf.Sin(2f * Mathf.PI * 60f * t) + 0.03f * Mathf.Sin(2f * Mathf.PI * 120f * t);
        }
        // Drips: high plinks with a falling pitch, each echoed twice off the tiles.
        foreach (float at in new[] { 0.6f, 1.9f, 2.25f, 3.7f, 5.1f, 5.5f, 6.8f })
        {
            int start = (int)(Rate * at);
            float freq = 1200f + (float)rng.NextDouble() * 900f;
            for (int echo = 0; echo < 3; echo++)
            {
                float gain = 0.5f * Mathf.Pow(0.4f, echo);
                for (int j = 0; j < Rate / 5; j++)
                {
                    int k = (start + echo * delay + j) % s.Length;
                    float t = j / (float)Rate;
                    s[k] += gain * Mathf.Sin(2f * Mathf.PI * freq * t * (1f - t * 1.5f)) * Mathf.Exp(-t * 30f);
                }
            }
        }
        return Normalize(s, 0.7f);
    }

    static float[] Scrape()
    {
        var rng = new System.Random(4);
        var s = new float[Rate * 2];
        var low = new Bandpass(180f, 2f);
        var grit = new Bandpass(1100f, 3f);
        for (int i = 0; i < s.Length; i++)
        {
            float t = i / (float)Rate;
            float n = (float)rng.NextDouble() * 2f - 1f;
            float judder = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 7f * t) * Mathf.Sin(2f * Mathf.PI * 0.5f * t);
            float crackle = rng.NextDouble() < 0.002 ? 1f : 0f;
            s[i] = judder * (low.Process(n) * 0.9f + grit.Process(n) * 0.25f) + crackle * 0.3f;
        }
        return Normalize(MakeSeamless(s, 0.25f), 0.8f);
    }

    static float[] Rain()
    {
        var rng = new System.Random(5);
        var s = new float[Rate * 6];
        var hiss = new Bandpass(3500f, 0.5f);
        var patter = new Bandpass(1200f, 1f);
        float drip = 0f, dripFreq = 0f, dripT = 0f;
        for (int i = 0; i < s.Length; i++)
        {
            float n = (float)rng.NextDouble() * 2f - 1f;
            float v = hiss.Process(n) * 0.35f + patter.Process(n) * 0.25f;

            // Occasional heavier drops hitting puddles.
            if (rng.NextDouble() < 0.0004) { drip = 0.5f; dripFreq = 900f + (float)rng.NextDouble() * 1500f; dripT = 0f; }
            if (drip > 0.001f)
            {
                dripT += 1f / Rate;
                v += drip * Mathf.Sin(2f * Mathf.PI * dripFreq * dripT * (1f + dripT * 6f));
                drip *= 0.9985f;
            }
            s[i] = v;
        }
        return Normalize(MakeSeamless(s, 0.5f), 0.7f);
    }

    static float[] Hum()
    {
        var rng = new System.Random(6);
        var s = new float[Rate * 4];
        for (int i = 0; i < s.Length; i++)
        {
            float t = i / (float)Rate;
            // Mains hum: 50 Hz with harmonics (whole cycles in 4 s, so it loops cleanly).
            float v = 0.45f * Mathf.Sin(2f * Mathf.PI * 50f * t)
                    + 0.35f * Mathf.Sin(2f * Mathf.PI * 100f * t)
                    + 0.15f * Mathf.Sin(2f * Mathf.PI * 150f * t)
                    + 0.14f * Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 100f * t))  // ballast buzz
                    + 0.04f * Mathf.Sin(2f * Mathf.PI * 1000f * t)             // faint tube whine
                    + 0.02f * Mathf.Sin(2f * Mathf.PI * 3150f * t);
            // The buzz swells and sags once per loop, so it never sounds perfectly steady.
            v *= 0.8f + 0.2f * Mathf.Sin(2f * Mathf.PI * 0.25f * t);
            v += ((float)rng.NextDouble() * 2f - 1f) * 0.02f;
            s[i] = v;
        }
        return Normalize(s, 0.5f);
    }

    // --------------------------------------------------------------- HELPERS

    /// <summary>Crossfades the end into the start so the clip loops without a click.</summary>
    static float[] MakeSeamless(float[] s, float fadeSeconds)
    {
        int fade = (int)(Rate * fadeSeconds);
        var result = new float[s.Length - fade];
        for (int i = 0; i < result.Length; i++) result[i] = s[i];
        for (int i = 0; i < fade; i++)
        {
            float k = i / (float)fade;
            result[i] = s[i] * k + s[result.Length + i] * (1f - k);
        }
        return result;
    }

    /// <summary>Makes a seamless loop: the extra tail is cross-faded into the start.</summary>
    static float[] Loop(float[] s, int tail)
    {
        int n = s.Length - tail;
        var o = new float[n];
        System.Array.Copy(s, o, n);
        for (int i = 0; i < tail; i++)
        {
            float k = i / (float)tail;
            o[i] = s[i] * k + s[n + i] * (1f - k);
        }
        return o;
    }

    /// <summary>
    /// The jumpscare scream: a stack of detuned, distorted sawtooth voices that
    /// shriek up and then wobble down, over a burst of noise and a sub-bass hit.
    /// </summary>
    static float[] Screech()
    {
        var rng = new System.Random(70);
        float length = 1.35f;
        var s = new float[(int)(Rate * length)];
        float[] detune = { 1f, 1.013f, 0.987f, 1.5f, 2.02f, 0.5f };
        var phases = new float[detune.Length];
        var hiss = new Bandpass(3500f, 0.6f);
        var throat = new Bandpass(1400f, 1.2f);
        float sub = 0f;
        for (int i = 0; i < s.Length; i++)
        {
            float t = i / (float)Rate;
            // Pitch: shoots up in 60 ms, screams, then sags and wobbles.
            float rise = Mathf.Clamp01(t / 0.06f);
            float f = Mathf.Lerp(260f, 820f, rise) * (1f - 0.35f * Mathf.Clamp01((t - 0.5f) / 0.8f))
                      * (1f + 0.06f * Mathf.Sin(2f * Mathf.PI * 13f * t));
            float voice = 0f;
            for (int v = 0; v < detune.Length; v++)
            {
                phases[v] += f * detune[v] / Rate;
                voice += ((phases[v] % 1f) * 2f - 1f) * (v < 3 ? 0.35f : 0.18f);
            }
            float n = (float)rng.NextDouble() * 2f - 1f;
            float env = Mathf.Clamp01(t * 80f) * Mathf.Clamp01((length - t) / 0.35f);
            float x = throat.Process(voice) * 2.2f + voice * 0.35f + hiss.Process(n) * 0.9f * Mathf.Exp(-t * 2.5f);
            sub += 2f * Mathf.PI * (45f + 60f * Mathf.Exp(-t * 12f)) / Rate;
            x += Mathf.Sin(sub) * 0.9f * Mathf.Exp(-t * 4f);
            s[i] = (float)System.Math.Tanh(x * 2.5f) * env; // hard distortion
        }
        return Normalize(s, 0.98f);
    }

    /// <summary>The Watcher's weight hitting the floor: a sub-bass thump with a pitch drop and a dull knock.</summary>
    static float[] Stomp()
    {
        var rng = new System.Random(60);
        var s = new float[(int)(Rate * 0.7f)];
        var knock = new Bandpass(140f, 0.8f);
        float phase = 0f;
        for (int i = 0; i < s.Length; i++)
        {
            float t = i / (float)Rate;
            float freq = 38f + 70f * Mathf.Exp(-t * 18f);
            phase += 2f * Mathf.PI * freq / Rate;
            float n = (float)rng.NextDouble() * 2f - 1f;
            s[i] = Mathf.Sin(phase) * Mathf.Exp(-t * 5f) * Mathf.Clamp01(t * 400f)
                 + knock.Process(n) * 1.6f * Mathf.Exp(-t * 22f);
        }
        return Normalize(s, 0.95f);
    }

    /// <summary>Ragged, wet breathing with a growl in it (in, out, a catch), loops every 3.2 s.</summary>
    static float[] Growl()
    {
        var rng = new System.Random(61);
        int tail = Rate / 4;
        var s = new float[(int)(Rate * 3.2f) + tail];
        var throat = new Bandpass(260f, 1.4f);
        var rasp = new Bandpass(1100f, 2f);
        for (int i = 0; i < s.Length; i++)
        {
            float t = i / (float)Rate;
            float cycle = (t % 3.2f) / 3.2f;
            // In-breath (0-0.35), hold, long out-breath (0.45-0.95).
            float env = cycle < 0.35f ? Mathf.Sin(cycle / 0.35f * Mathf.PI) * 0.6f
                      : cycle > 0.45f && cycle < 0.95f ? Mathf.Sin((cycle - 0.45f) / 0.5f * Mathf.PI) : 0f;
            float n = (float)rng.NextDouble() * 2f - 1f;
            float flutter = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 23f * t) * Mathf.Sin(2f * Mathf.PI * 7f * t);
            float growl = Mathf.Sin(2f * Mathf.PI * 58f * t + Mathf.Sin(2f * Mathf.PI * 3f * t)) * 0.35f;
            bool outBreath = cycle > 0.45f;
            s[i] = env * (throat.Process(n) * 1.5f * flutter + rasp.Process(n) * 0.35f + (outBreath ? growl * flutter : 0f));
        }
        return Normalize(Loop(s, tail), 0.9f);
    }

    /// <summary>
    /// Haunted hotel room tone: a low building hum, air in the vents, wood creaking
    /// somewhere and, very faintly, a few notes of an out-of-tune waltz from far away.
    /// </summary>
    static float[] HotelAmbience()
    {
        var rng = new System.Random(62);
        int tail = Rate / 2;
        var s = new float[Rate * 12 + tail];
        var air = new Bandpass(400f, 0.5f);
        for (int i = 0; i < s.Length; i++)
        {
            float t = i / (float)Rate;
            float n = (float)rng.NextDouble() * 2f - 1f;
            s[i] = air.Process(n) * 0.12f + 0.05f * Mathf.Sin(2f * Mathf.PI * 50f * t) + 0.025f * Mathf.Sin(2f * Mathf.PI * 100.4f * t);
        }
        // Creaks: a squeaky narrow-band rub, rising then falling.
        foreach (float at in new[] { 2.1f, 7.4f, 10.2f })
        {
            var rub = new Bandpass(700f, 6f);
            int start = (int)(at * Rate), len = (int)(0.9f * Rate);
            for (int j = 0; j < len; j++)
            {
                float t = j / (float)Rate;
                rub.SetFrequency(500f + 500f * Mathf.Sin(t / 0.9f * Mathf.PI));
                float n = (float)rng.NextDouble() * 2f - 1f;
                float grain = rng.NextDouble() < 0.08 ? 1f : 0.2f;
                s[start + j] += rub.Process(n) * grain * 0.9f * Mathf.Sin(t / 0.9f * Mathf.PI);
            }
        }
        // A far-off waltz: bell-like notes, slightly flat, with a long echo.
        float[] notes = { 392f, 466f, 523f, 466f, 392f, 349f, 370f };
        for (int k = 0; k < notes.Length; k++)
        {
            float freq = notes[k] * 0.985f;
            int start = (int)((0.5f + k * 0.75f) * Rate);
            for (int echo = 0; echo < 3; echo++)
            for (int j = 0; j < Rate * 2; j++)
            {
                int idx = start + echo * (int)(0.31f * Rate) + j;
                if (idx >= s.Length) break;
                float t = j / (float)Rate;
                float bell = Mathf.Sin(2f * Mathf.PI * freq * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * freq * 2.76f * t) * Mathf.Exp(-t * 6f);
                s[idx] += bell * 0.06f * Mathf.Pow(0.45f, echo) * Mathf.Exp(-t * 2.2f);
            }
        }
        return Normalize(Loop(s, tail), 0.6f);
    }

    /// <summary>Hell: a deep rumble, fire crackling everywhere and distant voices moaning.</summary>
    static float[] HellAmbience()
    {
        var rng = new System.Random(63);
        int tail = Rate / 2;
        var s = new float[Rate * 10 + tail];
        var rumble = new Bandpass(45f, 0.7f);
        var roar = new Bandpass(300f, 0.4f);
        for (int i = 0; i < s.Length; i++)
        {
            float t = i / (float)Rate;
            float n = (float)rng.NextDouble() * 2f - 1f;
            float swell = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * t / 5f);
            s[i] = rumble.Process(n) * 2.2f * swell + roar.Process(n) * 0.12f;
            // Crackle: sparse sharp clicks.
            if (rng.NextDouble() < 0.0016) s[i] += ((float)rng.NextDouble() - 0.5f) * 1.2f;
        }
        // Moans: a voice-like buzz sliding down through a vowel filter.
        foreach (float at in new[] { 1.0f, 4.3f, 6.6f })
        {
            var vowel = new Bandpass(650f, 3f);
            var vowel2 = new Bandpass(1100f, 4f);
            int start = (int)(at * Rate), len = (int)(2.4f * Rate);
            float phase = 0f, pitch = 150f + (float)rng.NextDouble() * 60f;
            for (int j = 0; j < len && start + j < s.Length; j++)
            {
                float t = j / (float)Rate;
                float f = pitch * (1f - 0.3f * t / 2.4f) * (1f + 0.02f * Mathf.Sin(2f * Mathf.PI * 5f * t));
                phase += f / Rate;
                float saw = (phase % 1f) * 2f - 1f;
                float env = Mathf.Sin(t / 2.4f * Mathf.PI);
                s[start + j] += (vowel.Process(saw) + vowel2.Process(saw) * 0.5f) * env * 0.35f;
            }
        }
        return Normalize(Loop(s, tail), 0.7f);
    }

    static float[] Normalize(float[] s, float peak)
    {
        float max = 0.0001f;
        foreach (float v in s) max = Mathf.Max(max, Mathf.Abs(v));
        for (int i = 0; i < s.Length; i++) s[i] = s[i] / max * peak;
        return s;
    }

    /// <summary>Simple band-pass filter (RBJ biquad).</summary>
    class Bandpass
    {
        float b0, b1, b2, a1, a2, x1, x2, y1, y2;
        readonly float q;
        public Bandpass(float freq, float q) { this.q = q; SetFrequency(freq); }
        public void SetFrequency(float freq)
        {
            float w = 2f * Mathf.PI * freq / Rate, alpha = Mathf.Sin(w) / (2f * q), a0 = 1f + alpha;
            b0 = alpha / a0; b1 = 0f; b2 = -alpha / a0;
            a1 = -2f * Mathf.Cos(w) / a0; a2 = (1f - alpha) / a0;
        }
        public float Process(float x)
        {
            float y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
            x2 = x1; x1 = x; y2 = y1; y1 = y;
            return y;
        }
    }

    static void WriteWav(string path, float[] samples)
    {
        using var w = new BinaryWriter(File.Create(path));
        int bytes = samples.Length * 2;
        w.Write("RIFF".ToCharArray()); w.Write(36 + bytes); w.Write("WAVE".ToCharArray());
        w.Write("fmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)1);
        w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16);
        w.Write("data".ToCharArray()); w.Write(bytes);
        foreach (float v in samples) w.Write((short)(Mathf.Clamp(v, -1f, 1f) * short.MaxValue));
    }
}
