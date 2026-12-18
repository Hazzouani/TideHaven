using System;
using UnityEngine;

/// <summary>Every sound in the game.</summary>
public enum SfxId
{
    Cast, Splash, Thud, Bite, Hook, ReelTick, Catch, Escape,
    Pickup, Drop, InventoryOpen, InventoryClose, Select,
    Coins, Buy, Error,
    QuestNew, QuestObjective, QuestComplete,
    Footstep, FootstepWood, Board, Leave, Oar,
    EngineLoop, SeaLoop
}

/// <summary>
/// Makes all sounds in code (no audio files needed). Each one is built from sine waves and filtered noise.
/// A real AudioClip dragged into the SoundManager replaces the generated one.
/// </summary>
public static class SfxSynth
{
    const int Rate = 44100;
    const float TwoPi = Mathf.PI * 2f;

    public static AudioClip Make(SfxId id)
    {
        switch (id)
        {
            case SfxId.Cast: return Cast();
            case SfxId.Splash: return Splash(0.7f, 1f, 11);
            case SfxId.Thud: return Thud(90f, 0.25f, 3);
            case SfxId.Bite: return Bite();
            case SfxId.Hook: return Hook();
            case SfxId.ReelTick: return Tick(3200f, 0.025f, 0.6f, 5);
            case SfxId.Catch: return Notes("Catch", new[] { 523.3f, 659.3f, 784f, 1046.5f }, 0.085f, 0.55f, true);
            case SfxId.Escape: return Notes("Escape", new[] { 392f, 293.7f }, 0.16f, 0.35f, false);
            case SfxId.Pickup: return Chirp("Pickup", 520f, 1040f, 0.12f);
            case SfxId.Drop: return Thud(120f, 0.2f, 7);
            case SfxId.InventoryOpen: return Swish("InventoryOpen", 500f, 2200f, 0.16f, 13);
            case SfxId.InventoryClose: return Swish("InventoryClose", 2200f, 500f, 0.14f, 17);
            case SfxId.Select: return Tick(1800f, 0.035f, 0.15f, 19);
            case SfxId.Coins: return Coins(0.65f, 23);
            case SfxId.Buy: return Buy();
            case SfxId.Error: return Error();
            case SfxId.QuestNew: return Bells("QuestNew", new[] { 659.3f, 880f }, 0.13f, 0.7f);
            case SfxId.QuestObjective: return Bells("QuestObjective", new[] { 880f }, 0.1f, 0.6f);
            case SfxId.QuestComplete: return Fanfare();
            case SfxId.Footstep: return Step(29);
            case SfxId.FootstepWood: return Knock("FootstepWood", 190f, 0.12f, 0.6f, 31);
            case SfxId.Board: return Knock("Board", 150f, 0.22f, 1f, 37);
            case SfxId.Leave: return Knock("Leave", 170f, 0.2f, 1f, 41);
            case SfxId.Oar: return Splash(0.55f, 0.7f, 43);
            case SfxId.EngineLoop: return Engine();
            case SfxId.SeaLoop: return Sea();
        }
        return null;
    }

    // ---------- building blocks ----------

    /// <summary>State variable filter: smooth band/low pass for noise.</summary>
    class Filter
    {
        float low, band;
        public float Band(float input, float cutoff, float q = 0.7f)
        {
            float f = 2f * Mathf.Sin(Mathf.PI * Mathf.Clamp(cutoff, 20f, Rate / 6f) / Rate);
            low += f * band;
            float high = input - low - q * band;
            band += f * high;
            return band;
        }
        public float Low(float input, float cutoff) { Band(input, cutoff, 1f); return low; }
    }

    static AudioClip Build(string name, float seconds, Func<int, float, float> sample, float peak = 0.85f)
    {
        int n = Mathf.CeilToInt(seconds * Rate);
        var data = new float[n];
        float max = 0.0001f;
        for (int i = 0; i < n; i++)
        {
            data[i] = sample(i, i / (float)Rate);
            max = Mathf.Max(max, Mathf.Abs(data[i]));
        }
        float gain = peak / max;
        for (int i = 0; i < n; i++) data[i] *= gain;
        // tiny fade at the end so nothing clicks
        int fade = Mathf.Min(n, 200);
        for (int i = 0; i < fade; i++) data[n - 1 - i] *= i / (float)fade;
        var clip = AudioClip.Create("Sfx_" + name, n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static float Noise(System.Random r) => (float)(r.NextDouble() * 2.0 - 1.0);
    static float Tri(float phase) => 1f - 4f * Mathf.Abs(Mathf.Repeat(phase + 0.25f, 1f) - 0.5f);

    // ---------- sounds ----------

    static AudioClip Cast()
    {
        var r = new System.Random(1); var f = new Filter();
        const float d = 0.38f;
        return Build("Cast", d, (i, t) =>
        {
            float x = t / d;
            float env = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Min(1f, x * 1.1f)), 2f);
            return f.Band(Noise(r), Mathf.Lerp(700f, 3200f, x), 0.35f) * env;
        });
    }

    static AudioClip Splash(float d, float bright, int seed)
    {
        var r = new System.Random(seed); var f = new Filter(); var f2 = new Filter();
        var bubbleStart = new float[6]; var bubbleFreq = new float[6];
        for (int b = 0; b < 6; b++) { bubbleStart[b] = 0.03f + (float)r.NextDouble() * d * 0.6f; bubbleFreq[b] = 350f + (float)r.NextDouble() * 500f; }
        return Build("Splash", d, (i, t) =>
        {
            float hit = f.Band(Noise(r), Mathf.Lerp(1400f * bright, 300f, t / d), 0.5f) * Mathf.Exp(-t * 7f) * Mathf.Min(1f, t * 300f);
            float hiss = f2.Band(Noise(r), 4000f * bright, 0.9f) * Mathf.Exp(-t * 18f) * 0.35f;
            float bubbles = 0f;
            for (int b = 0; b < 6; b++)
            {
                float bt = t - bubbleStart[b];
                if (bt < 0f || bt > 0.06f) continue;
                float freq = bubbleFreq[b] * (1f + bt * 12f);
                bubbles += Mathf.Sin(TwoPi * freq * bt) * Mathf.Exp(-bt * 60f) * 0.35f;
            }
            return hit + hiss + bubbles;
        });
    }

    static AudioClip Thud(float freq, float d, int seed)
    {
        var r = new System.Random(seed); var f = new Filter();
        float phase = 0f;
        return Build("Thud", d, (i, t) =>
        {
            phase += freq * (1f + Mathf.Exp(-t * 30f)) / Rate;
            float body = Mathf.Sin(TwoPi * phase) * Mathf.Exp(-t * 22f);
            float click = f.Low(Noise(r), 900f) * Mathf.Exp(-t * 80f) * 0.6f;
            return body + click;
        });
    }

    static AudioClip Bite()
    {
        const float d = 0.4f;
        return Build("Bite", d, (i, t) =>
        {
            float env = Mathf.Exp(-t * 14f) * Mathf.Min(1f, t * 600f);
            return (Mathf.Sin(TwoPi * 1320f * t) + 0.35f * Mathf.Sin(TwoPi * 2640f * t) + 0.15f * Mathf.Sin(TwoPi * 3960f * t)) * env;
        });
    }

    static AudioClip Hook()
    {
        var r = new System.Random(2); var f = new Filter();
        float phase = 0f;
        const float d = 0.28f;
        return Build("Hook", d, (i, t) =>
        {
            float freq = t < 0.07f ? Mathf.Lerp(280f, 1300f, t / 0.07f) : 1300f;
            phase += freq / Rate;
            float zip = Mathf.Sin(TwoPi * phase) * (t < 0.07f ? 1f : Mathf.Exp(-(t - 0.07f) * 30f)) * 0.6f;
            float thump = Mathf.Sin(TwoPi * 85f * t) * Mathf.Exp(-t * 18f) * 0.8f;
            float water = f.Band(Noise(r), 1200f, 0.6f) * Mathf.Exp(-t * 15f) * 0.4f;
            return zip + thump + water;
        });
    }

    static AudioClip Tick(float freq, float d, float noiseAmount, int seed)
    {
        var r = new System.Random(seed); var f = new Filter();
        return Build("Tick", d, (i, t) =>
        {
            float env = Mathf.Exp(-t * 260f);
            return (Mathf.Sin(TwoPi * freq * t) + f.Band(Noise(r), freq * 1.5f, 0.6f) * noiseAmount) * env;
        }, 0.7f);
    }

    /// <summary>Short melody, each note a soft triangle "pluck".</summary>
    static AudioClip Notes(string name, float[] freqs, float step, float tail, bool sparkle)
    {
        float d = step * freqs.Length + tail;
        return Build(name, d, (i, t) =>
        {
            float s = 0f;
            for (int n = 0; n < freqs.Length; n++)
            {
                float nt = t - n * step;
                if (nt < 0f) continue;
                bool last = n == freqs.Length - 1;
                float env = Mathf.Exp(-nt * (last ? 5f : 11f)) * Mathf.Min(1f, nt * 400f);
                s += Tri(freqs[n] * nt) * env * 0.6f;
                if (sparkle) s += Mathf.Sin(TwoPi * freqs[n] * 2f * nt) * env * 0.2f;
            }
            return s;
        });
    }

    /// <summary>Bell-like chime (sine + inharmonic partials).</summary>
    static AudioClip Bells(string name, float[] freqs, float step, float tail)
    {
        float d = step * freqs.Length + tail;
        return Build(name, d, (i, t) =>
        {
            float s = 0f;
            for (int n = 0; n < freqs.Length; n++)
            {
                float nt = t - n * step;
                if (nt < 0f) continue;
                float env = Mathf.Exp(-nt * 4.5f) * Mathf.Min(1f, nt * 800f);
                float f0 = freqs[n];
                s += (Mathf.Sin(TwoPi * f0 * nt) + 0.4f * Mathf.Sin(TwoPi * f0 * 2.01f * nt) * Mathf.Exp(-nt * 6f) + 0.2f * Mathf.Sin(TwoPi * f0 * 3.02f * nt) * Mathf.Exp(-nt * 9f)) * env;
            }
            return s;
        });
    }

    static AudioClip Fanfare()
    {
        float[] arp = { 523.3f, 659.3f, 784f };
        const float step = 0.1f, d = 1.25f;
        float[] chord = { 523.3f, 659.3f, 784f, 1046.5f };
        return Build("QuestComplete", d, (i, t) =>
        {
            float s = 0f;
            for (int n = 0; n < arp.Length; n++)
            {
                float nt = t - n * step;
                if (nt < 0f) continue;
                s += Tri(arp[n] * nt) * Mathf.Exp(-nt * 10f) * Mathf.Min(1f, nt * 400f) * 0.5f;
            }
            float ct = t - arp.Length * step;
            if (ct > 0f)
                foreach (float f0 in chord)
                    s += (Tri(f0 * ct) * 0.35f + Mathf.Sin(TwoPi * f0 * 2f * ct) * 0.1f) * Mathf.Exp(-ct * 2.6f) * Mathf.Min(1f, ct * 300f);
            return s;
        });
    }

    static AudioClip Chirp(string name, float from, float to, float d)
    {
        float phase = 0f;
        return Build(name, d, (i, t) =>
        {
            float x = t / d;
            phase += Mathf.Lerp(from, to, Mathf.Sqrt(x)) / Rate;
            return (Mathf.Sin(TwoPi * phase) + 0.25f * Mathf.Sin(TwoPi * phase * 2f)) * Mathf.Sin(Mathf.PI * x);
        });
    }

    static AudioClip Swish(string name, float from, float to, float d, int seed)
    {
        var r = new System.Random(seed); var f = new Filter();
        return Build(name, d, (i, t) =>
        {
            float x = t / d;
            return f.Band(Noise(r), Mathf.Lerp(from, to, x), 0.3f) * Mathf.Sin(Mathf.PI * x);
        }, 0.6f);
    }

    static AudioClip Coins(float d, int seed)
    {
        var r = new System.Random(seed);
        float[] when = { 0f, 0.055f, 0.12f, 0.16f, 0.235f, 0.3f };
        var pitch = new float[when.Length];
        for (int c = 0; c < when.Length; c++) pitch[c] = 2300f + (float)r.NextDouble() * 900f;
        return Build("Coins", d, (i, t) =>
        {
            float s = 0f;
            for (int c = 0; c < when.Length; c++)
            {
                float ct = t - when[c];
                if (ct < 0f) continue;
                float p = pitch[c];
                float env = Mathf.Exp(-ct * 22f) * Mathf.Min(1f, ct * 2000f);
                s += (Mathf.Sin(TwoPi * p * ct) + 0.6f * Mathf.Sin(TwoPi * p * 1.48f * ct) + 0.35f * Mathf.Sin(TwoPi * p * 2.13f * ct)) * env;
            }
            return s;
        });
    }

    static AudioClip Buy()
    {
        AudioClip coins = Coins(0.45f, 47);
        var cd = new float[coins.samples]; coins.GetData(cd, 0);
        const float d = 1.1f;
        return Build("Buy", d, (i, t) =>
        {
            float s = i < cd.Length ? cd[i] * 0.7f : 0f;
            float bt = t - 0.18f;
            if (bt > 0f)
            {
                float env = Mathf.Exp(-bt * 3.5f) * Mathf.Min(1f, bt * 800f);
                s += (Mathf.Sin(TwoPi * 1046.5f * bt) + 0.7f * Mathf.Sin(TwoPi * 1318.5f * bt) + 0.3f * Mathf.Sin(TwoPi * 2093f * bt)) * env * 0.5f;
            }
            return s;
        });
    }

    static AudioClip Error()
    {
        var f = new Filter();
        const float d = 0.32f;
        return Build("Error", d, (i, t) =>
        {
            bool on = t < 0.1f || (t > 0.15f && t < 0.27f);
            float sq = Mathf.Sign(Mathf.Sin(TwoPi * (t < 0.12f ? 220f : 165f) * t));
            return f.Low(on ? sq : 0f, 1100f);
        }, 0.55f);
    }

    static AudioClip Step(int seed)
    {
        var r = new System.Random(seed); var f = new Filter(); var f2 = new Filter();
        const float d = 0.13f;
        return Build("Footstep", d, (i, t) =>
        {
            float env = Mathf.Min(1f, t * 500f) * Mathf.Exp(-t * 32f);
            return (f.Band(Noise(r), 380f, 0.8f) + f2.Band(Noise(r), 1800f, 1.2f) * 0.25f) * env;
        }, 0.7f);
    }

    static AudioClip Knock(string name, float freq, float d, float weight, int seed)
    {
        var r = new System.Random(seed); var f = new Filter();
        return Build(name, d, (i, t) =>
        {
            float env = Mathf.Min(1f, t * 900f) * Mathf.Exp(-t * 34f / weight);
            float body = Mathf.Sin(TwoPi * freq * t) + 0.5f * Mathf.Sin(TwoPi * freq * 2.7f * t) * Mathf.Exp(-t * 60f);
            return (body + f.Band(Noise(r), 900f, 0.7f) * 0.5f) * env;
        }, 0.75f);
    }

    /// <summary>Loopable: built a bit longer, then the end is cross-faded into the start.</summary>
    static AudioClip Loop(string name, float seconds, Func<float, float> sample, float peak)
    {
        int n = Mathf.RoundToInt(seconds * Rate), xf = Rate / 4;
        var raw = new float[n + xf];
        float max = 0.0001f;
        for (int i = 0; i < raw.Length; i++) { raw[i] = sample(i / (float)Rate); max = Mathf.Max(max, Mathf.Abs(raw[i])); }
        var data = new float[n];
        for (int i = 0; i < n; i++)
        {
            float v = raw[i];
            if (i < xf) { float w = i / (float)xf; v = raw[i] * w + raw[n + i] * (1f - w); }
            data[i] = v * peak / max;
        }
        var clip = AudioClip.Create("Sfx_" + name, n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip Engine()
    {
        var r = new System.Random(53); var f = new Filter(); var f2 = new Filter();
        return Loop("EngineLoop", 1f, t =>
        {
            float chug = 0.6f + 0.4f * Mathf.Sin(TwoPi * 12f * t);   // cylinders
            float tone = 0f;
            for (int h = 1; h <= 6; h++) tone += Mathf.Sin(TwoPi * 48f * h * t) / h;
            float rumble = f.Low(Noise(r), 260f) * 2f + f2.Band(Noise(r), 900f, 1f) * 0.25f;
            return (f.Low(tone, 700f) * 0.7f + rumble) * chug;
        }, 0.7f);
    }

    static AudioClip Sea()
    {
        var r = new System.Random(59); var f = new Filter(); var f2 = new Filter();
        return Loop("SeaLoop", 8f, t =>
        {
            float swell = 0.55f + 0.45f * Mathf.Sin(TwoPi * t / 4f);   // a wave every 4 s
            float wash = f.Low(Noise(r), Mathf.Lerp(350f, 1100f, swell));
            float fizz = f2.Band(Noise(r), 3500f, 1.2f) * 0.15f * swell * swell;
            return (wash + fizz) * swell;
        }, 0.6f);
    }
}
