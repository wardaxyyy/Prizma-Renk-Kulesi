using System;
using System.Collections.Generic;
using UnityEngine;

public enum SfxType { Jump, Color, Good, Bad, Throw, Splash, Hurt, Pickup, Bounce, Win, Lose }

/// <summary>
/// Kodla sentezlenen 8-bit ses efektleri. Projede ses dosyası yoktur:
/// her ses ilk çalındığında AudioClip.Create ile örnek örnek üretilir ve önbelleğe alınır.
/// Kullanım: Sfx.Play(SfxType.Jump);
/// </summary>
public static class Sfx
{
    const int SampleRate = 44100;

    static AudioSource source;
    static readonly Dictionary<SfxType, AudioClip> clips = new Dictionary<SfxType, AudioClip>();

    public static void Play(SfxType type)
    {
        if (source == null)
        {
            var go = new GameObject("Sfx");
            UnityEngine.Object.DontDestroyOnLoad(go); // sahne değişse de çalan ses kesilmesin
            source = go.AddComponent<AudioSource>();
        }
        source.PlayOneShot(GetClip(type));
    }

    public static AudioClip GetClip(SfxType type)
    {
        if (!clips.TryGetValue(type, out AudioClip clip))
            clips[type] = clip = Build(type);
        return clip;
    }

    static AudioClip Build(SfxType type)
    {
        switch (type)
        {
            case SfxType.Jump:   return Sweep(type, 0.12f, 280f, 560f, 0.15f, true);
            case SfxType.Color:  return Sweep(type, 0.07f, 700f, 950f, 0.10f, true);
            case SfxType.Good:   return Notes(type, 0.07f, 0.15f, 660f, 990f);
            case SfxType.Bad:    return Sweep(type, 0.20f, 220f, 110f, 0.15f, true);
            case SfxType.Throw:  return Sweep(type, 0.10f, 900f, 400f, 0.25f, false);
            case SfxType.Splash: return Noise(type, 0.15f, 0.20f);
            case SfxType.Hurt:   return Sweep(type, 0.30f, 180f, 60f, 0.20f, true);
            case SfxType.Pickup: return Notes(type, 0.06f, 0.13f, 880f, 1175f, 1568f);
            case SfxType.Bounce: return Sweep(type, 0.18f, 200f, 900f, 0.30f, false);
            case SfxType.Win:    return Notes(type, 0.12f, 0.15f, 523f, 659f, 784f, 1047f);
            default:             return Notes(type, 0.18f, 0.15f, 392f, 330f, 262f); // Lose
        }
    }

    /// <summary>Frekansı f0'dan f1'e kayan kare ya da sinüs dalga.</summary>
    static AudioClip Sweep(SfxType type, float duration, float f0, float f1, float volume, bool square)
    {
        float phase = 0f; // faz biriktirilir: frekans değişirken dalga kopmaz, tık sesi olmaz
        return Synthesize(type, duration, t =>
        {
            phase += Mathf.Lerp(f0, f1, t / duration) / SampleRate;
            float s = Mathf.Sin(2f * Mathf.PI * phase);
            return volume * (square ? Mathf.Sign(s) : s);
        });
    }

    /// <summary>Art arda çalan kısa kare dalga notaları (arpej).</summary>
    static AudioClip Notes(SfxType type, float noteLength, float volume, params float[] frequencies)
    {
        return Synthesize(type, noteLength * frequencies.Length, t =>
        {
            float f = frequencies[Mathf.Min(frequencies.Length - 1, (int)(t / noteLength))];
            return volume * Mathf.Sign(Mathf.Sin(2f * Mathf.PI * f * t));
        });
    }

    static AudioClip Noise(SfxType type, float duration, float volume)
    {
        var random = new System.Random(7); // sabit tohum: ses her açılışta aynı
        return Synthesize(type, duration, _ => volume * (float)(random.NextDouble() * 2.0 - 1.0));
    }

    static AudioClip Synthesize(SfxType type, float duration, Func<float, float> wave)
    {
        int count = Mathf.CeilToInt(duration * SampleRate);
        var data = new float[count];
        for (int i = 0; i < count; i++)
        {
            float t = (float)i / SampleRate;
            float envelope = Mathf.Min(1f, t / 0.005f) * (1f - t / duration); // 5 ms atak, doğrusal sönüm
            data[i] = wave(t) * envelope;
        }
        AudioClip clip = AudioClip.Create(type.ToString(), count, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
