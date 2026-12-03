using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tổng hợp âm thanh môi trường (gió, chim, dế, nước nhỏ giọt, tiếng vang đền cổ...) bằng code,
/// nên không cần thêm file âm thanh. Mỗi clip dài vài giây và được nối vòng mượt.
/// </summary>
public static class ProceduralAmbience
{
    private const int SampleRate = 22050;
    private const float LoopSeconds = 12f;
    private const float LoopBlendSeconds = 1.5f;

    private static readonly Dictionary<LandTheme, AudioClip> cache = new Dictionary<LandTheme, AudioClip>();

    public static AudioClip Get(LandTheme theme)
    {
        if (theme == LandTheme.None || theme == LandTheme.MainMenu) return null;
        if (cache.TryGetValue(theme, out AudioClip clip) && clip != null) return clip;

        float[] data = Build(theme);
        clip = AudioClip.Create($"Ambience_{theme}", data.Length, 1, SampleRate, false);
        clip.SetData(data, 0);
        cache[theme] = clip;
        return clip;
    }

    private static AudioClip heartbeat;

    /// <summary>Tiếng tim đập "thình thịch" (1 nhịp ~0.85s) dùng khi người chơi sắp hết máu.</summary>
    public static AudioClip Heartbeat
    {
        get
        {
            if (heartbeat != null) return heartbeat;
            int length = Mathf.RoundToInt(0.85f * SampleRate);
            float[] data = new float[length];
            AddThump(data, 0f, 0.9f);
            AddThump(data, 0.2f, 0.65f);
            heartbeat = AudioClip.Create("Heartbeat", length, 1, SampleRate, false);
            heartbeat.SetData(data, 0);
            return heartbeat;
        }
    }

    private static void AddThump(float[] buffer, float start, float amplitude)
    {
        int from = Mathf.RoundToInt(start * SampleRate);
        int length = Mathf.RoundToInt(0.18f * SampleRate);
        for (int i = 0; i < length && from + i < buffer.Length; i++)
        {
            float seconds = (float)i / SampleRate;
            float freq = Mathf.Lerp(75f, 42f, seconds / 0.18f);
            float envelope = Mathf.Min(1f, seconds / 0.006f) * Mathf.Exp(-seconds * 24f);
            buffer[from + i] += Mathf.Sin(2f * Mathf.PI * freq * seconds) * amplitude * envelope;
        }
    }

    private static float[] Build(LandTheme theme)
    {
        int total = Mathf.RoundToInt((LoopSeconds + LoopBlendSeconds) * SampleRate);
        float[] buffer = new float[total];
        System.Random rng = new System.Random(1337 + (int)theme);

        switch (theme)
        {
            case LandTheme.ForestStart:
                AddWind(buffer, rng, 0.10f, 0.004f, 0.15f);
                AddBirdSongs(buffer, rng, 9, 0.16f);
                break;
            case LandTheme.DarkForest:
                AddWind(buffer, rng, 0.14f, 0.003f, 0.1f);
                AddCrickets(buffer, rng, 0.035f);
                AddOwlHoots(buffer, rng, 2, 0.18f);
                break;
            case LandTheme.AncientCave:
                AddWind(buffer, rng, 0.12f, 0.0015f, 0.05f);
                AddDrips(buffer, rng, 11, 0.22f);
                break;
            case LandTheme.GuardianBattlefield:
                AddWind(buffer, rng, 0.2f, 0.006f, 0.22f);
                AddHowl(buffer, rng, 0.06f);
                break;
            case LandTheme.CursedTemple:
                AddDrone(buffer, new[] { 55f, 82.4f, 110.5f, 164.8f }, 0.05f);
                AddWind(buffer, rng, 0.06f, 0.002f, 0.08f);
                AddChimes(buffer, rng, 4, 0.05f, new[] { 293.7f, 349.2f, 415.3f, 440f, 587.3f });
                break;
            case LandTheme.TreasureSanctum:
                AddWind(buffer, rng, 0.08f, 0.004f, 0.12f);
                AddChimes(buffer, rng, 10, 0.06f, new[] { 523.3f, 587.3f, 659.3f, 784f, 880f, 1046.5f });
                break;
        }

        return MakeSeamless(buffer);
    }

    // Trộn đoạn đuôi vào đầu clip để vòng lặp không bị "click".
    private static float[] MakeSeamless(float[] buffer)
    {
        int loopSamples = Mathf.RoundToInt(LoopSeconds * SampleRate);
        int blend = buffer.Length - loopSamples;
        float[] output = new float[loopSamples];
        for (int i = 0; i < loopSamples; i++) output[i] = buffer[i];
        for (int i = 0; i < blend; i++)
        {
            float t = (float)i / blend;
            output[i] = output[i] * t + buffer[loopSamples + i] * (1f - t);
        }

        float peak = 0.0001f;
        for (int i = 0; i < output.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(output[i]));
        float gain = peak > 0.9f ? 0.9f / peak : 1f;
        for (int i = 0; i < output.Length; i++) output[i] *= gain;
        return output;
    }

    private static float NextFloat(System.Random rng) => (float)rng.NextDouble();

    private static void AddWind(float[] buffer, System.Random rng, float amplitude, float smoothing, float gustDepth)
    {
        float brown = 0f;
        float lowpass = 0f;
        for (int i = 0; i < buffer.Length; i++)
        {
            float white = NextFloat(rng) * 2f - 1f;
            brown = Mathf.Clamp(brown + white * 0.02f, -1f, 1f) * 0.998f;
            lowpass += (brown - lowpass) * (smoothing * 40f);
            float t = (float)i / SampleRate;
            float gust = 1f - gustDepth + gustDepth * (0.5f + 0.5f * Mathf.Sin(t * 0.45f) * Mathf.Sin(t * 0.17f + 1.3f));
            buffer[i] += lowpass * amplitude * 6f * gust;
        }
    }

    private static void AddBirdSongs(float[] buffer, System.Random rng, int phrases, float amplitude)
    {
        for (int p = 0; p < phrases; p++)
        {
            float start = NextFloat(rng) * LoopSeconds;
            int notes = 2 + rng.Next(4);
            float baseFreq = 2200f + NextFloat(rng) * 1800f;
            float pan = 0.6f + NextFloat(rng) * 0.4f;
            for (int n = 0; n < notes; n++)
            {
                float noteStart = start + n * (0.09f + NextFloat(rng) * 0.06f);
                float duration = 0.05f + NextFloat(rng) * 0.06f;
                float sweep = (NextFloat(rng) - 0.3f) * 1600f;
                AddTone(buffer, noteStart, duration, baseFreq, baseFreq + sweep, amplitude * pan, 0.01f);
            }
        }
    }

    private static void AddCrickets(float[] buffer, System.Random rng, float amplitude)
    {
        float chirpPeriod = 0.9f;
        for (float start = 0f; start < LoopSeconds + LoopBlendSeconds; start += chirpPeriod + NextFloat(rng) * 0.4f)
        {
            int pulses = 3 + rng.Next(3);
            for (int p = 0; p < pulses; p++)
                AddTone(buffer, start + p * 0.045f, 0.03f, 4600f, 4500f, amplitude, 0.005f);
        }
    }

    private static void AddOwlHoots(float[] buffer, System.Random rng, int count, float amplitude)
    {
        for (int c = 0; c < count; c++)
        {
            float start = 1f + c * (LoopSeconds / count) + NextFloat(rng) * 2f;
            AddTone(buffer, start, 0.28f, 390f, 360f, amplitude, 0.06f);
            AddTone(buffer, start + 0.42f, 0.5f, 380f, 330f, amplitude * 0.85f, 0.1f);
        }
    }

    private static void AddDrips(float[] buffer, System.Random rng, int count, float amplitude)
    {
        for (int d = 0; d < count; d++)
        {
            float start = NextFloat(rng) * LoopSeconds;
            float freq = 900f + NextFloat(rng) * 900f;
            float amp = amplitude * (0.5f + NextFloat(rng) * 0.5f);
            // Tiếng giọt nước + 2 lần vọng lại trong hang.
            AddTone(buffer, start, 0.14f, freq * 1.6f, freq, amp, 0.002f);
            AddTone(buffer, start + 0.19f, 0.14f, freq * 1.6f, freq, amp * 0.35f, 0.002f);
            AddTone(buffer, start + 0.41f, 0.14f, freq * 1.6f, freq, amp * 0.12f, 0.002f);
        }
    }

    private static void AddHowl(float[] buffer, System.Random rng, float amplitude)
    {
        float phase = 0f;
        float offset = NextFloat(rng) * 10f;
        for (int i = 0; i < buffer.Length; i++)
        {
            float t = (float)i / SampleRate;
            float freq = 180f + 90f * Mathf.Sin(t * 0.6f + offset) + 30f * Mathf.Sin(t * 1.7f);
            phase += 2f * Mathf.PI * freq / SampleRate;
            float envelope = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 0.38f + offset), 3f);
            buffer[i] += Mathf.Sin(phase) * amplitude * envelope;
        }
    }

    private static void AddDrone(float[] buffer, float[] frequencies, float amplitude)
    {
        for (int i = 0; i < buffer.Length; i++)
        {
            float t = (float)i / SampleRate;
            float sum = 0f;
            for (int f = 0; f < frequencies.Length; f++)
            {
                float detune = 1f + 0.003f * Mathf.Sin(t * (0.2f + f * 0.07f));
                sum += Mathf.Sin(2f * Mathf.PI * frequencies[f] * detune * t) / (f + 1);
            }
            float swell = 0.7f + 0.3f * Mathf.Sin(t * 2f * Mathf.PI / LoopSeconds);
            buffer[i] += sum * amplitude * swell;
        }
    }

    private static void AddChimes(float[] buffer, System.Random rng, int count, float amplitude, float[] scale)
    {
        for (int c = 0; c < count; c++)
        {
            float start = NextFloat(rng) * LoopSeconds;
            float freq = scale[rng.Next(scale.Length)];
            AddBell(buffer, start, 2.4f, freq, amplitude * (0.6f + NextFloat(rng) * 0.4f));
        }
    }

    private static void AddTone(float[] buffer, float start, float duration, float freqStart, float freqEnd, float amplitude, float attack)
    {
        int from = Mathf.RoundToInt(start * SampleRate);
        int length = Mathf.RoundToInt(duration * SampleRate);
        float phase = 0f;
        for (int i = 0; i < length; i++)
        {
            int index = from + i;
            if (index >= buffer.Length) break;
            float t = (float)i / length;
            float freq = Mathf.Lerp(freqStart, freqEnd, t);
            phase += 2f * Mathf.PI * freq / SampleRate;
            float seconds = (float)i / SampleRate;
            float envelope = Mathf.Min(1f, seconds / Mathf.Max(0.001f, attack)) * (1f - t) * (1f - t);
            buffer[index] += Mathf.Sin(phase) * amplitude * envelope;
        }
    }

    private static void AddBell(float[] buffer, float start, float duration, float freq, float amplitude)
    {
        int from = Mathf.RoundToInt(start * SampleRate);
        int length = Mathf.RoundToInt(duration * SampleRate);
        for (int i = 0; i < length; i++)
        {
            int index = from + i;
            if (index >= buffer.Length) break;
            float seconds = (float)i / SampleRate;
            float envelope = Mathf.Min(1f, seconds / 0.004f) * Mathf.Exp(-seconds * 2.2f);
            float tone = Mathf.Sin(2f * Mathf.PI * freq * seconds)
                       + 0.35f * Mathf.Sin(2f * Mathf.PI * freq * 2.76f * seconds) * Mathf.Exp(-seconds * 3f)
                       + 0.2f * Mathf.Sin(2f * Mathf.PI * freq * 5.4f * seconds) * Mathf.Exp(-seconds * 6f);
            buffer[index] += tone * amplitude * envelope;
        }
    }
}
