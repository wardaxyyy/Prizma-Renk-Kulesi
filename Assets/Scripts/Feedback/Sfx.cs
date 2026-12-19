using System;
using System.Collections.Generic;
using UnityEngine;

public enum SfxType { Jump, Color, Good, Bad, Throw, Splash, Hurt, Pickup, Bounce, Win, Lose, Tick }

/// <summary>
/// Kodla sentezlenen 8-bit ses efektleri. Projede ses dosyası yoktur:
/// her ses ilk çalındığında AudioClip.Create ile örnek örnek üretilir ve önbelleğe alınır.
/// Arka plan müziği de aynı yolla üretilir: Am-F-C-G akorlarında 8 saniyelik bir arpej döngüsü.
/// M tuşu sesi açar/kapatır, tercih PlayerPrefs ile saklanır.
/// Kullanım: Sfx.Play(SfxType.Jump); Sfx.StartMusic();
/// </summary>
public static class Sfx
{
    const int SampleRate = 44100;
    public const string MutedKey = "SesKapali";

    static AudioSource source;
    static AudioSource music;
    static readonly Dictionary<SfxType, AudioClip> clips = new Dictionary<SfxType, AudioClip>();

    public static bool Muted => PlayerPrefs.GetInt(MutedKey, 0) == 1;
    public static bool MusicPlaying => music != null && music.isPlaying;

    public static void Play(SfxType type)
    {
        EnsureSources();
        source.PlayOneShot(GetClip(type));
    }

    /// <summary>Müzik zaten çalıyorsa bir şey yapmaz: menüden oyuna geçince müzik kesilmeden sürer.</summary>
    public static void StartMusic()
    {
        EnsureSources();
        if (music.isPlaying) return;
        music.clip = BuildMusic();
        music.Play();
    }

    public static void ToggleMute()
    {
        PlayerPrefs.SetInt(MutedKey, Muted ? 0 : 1);
        PlayerPrefs.Save();
        AudioListener.volume = Muted ? 0f : 1f;
    }

    static void EnsureSources()
    {
        if (source != null) return;
        var go = new GameObject("Sfx");
        UnityEngine.Object.DontDestroyOnLoad(go); // sahne değişse de çalan ses kesilmesin
        source = go.AddComponent<AudioSource>();
        music = go.AddComponent<AudioSource>();
        music.loop = true;
        music.volume = 0.5f;
        go.AddComponent<MuteKey>();
        AudioListener.volume = Muted ? 0f : 1f;
    }

    /// <summary>Sfx nesnesiyle sahneler arasında yaşar; M tuşunu her sahnede dinler.</summary>
    class MuteKey : MonoBehaviour
    {
        void Update()
        {
            if (Input.GetKeyDown(KeyCode.M)) ToggleMute();
        }
    }

    public static AudioClip GetClip(SfxType type)
    {
        // Unity null kontrolü: domain reload kapalıyken önceki Play oturumundan kalan yok edilmiş klibi yeniden üret
        if (!clips.TryGetValue(type, out AudioClip clip) || clip == null)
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
            case SfxType.Tick:   return Sweep(type, 0.05f, 1200f, 1200f, 0.08f, true);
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

    /// <summary>
    /// 120 BPM, 4 ölçü (8 sn) döngü: her ölçü bir akor (Am, F, C, G), sekizlik notalarla arpej (kare dalga)
    /// ve akorun kök sesinde bas (üçgen dalga). Her arpej notası kendi içinde söner.
    /// </summary>
    static AudioClip BuildMusic()
    {
        const float noteLength = 0.25f;
        float[][] chords =
        {
            new[] { 220.00f, 261.63f, 329.63f }, // Am
            new[] { 174.61f, 220.00f, 261.63f }, // F
            new[] { 261.63f, 329.63f, 392.00f }, // C
            new[] { 196.00f, 246.94f, 293.66f }, // G
        };
        int[] pattern = { 0, 1, 2, 1, 0, 1, 2, 1 };
        int count = Mathf.CeilToInt(noteLength * 32 * SampleRate);
        var data = new float[count];
        for (int i = 0; i < count; i++)
        {
            float t = (float)i / SampleRate;
            int note = (int)(t / noteLength);
            float[] chord = chords[(note / 8) % 4];
            float inNote = t - note * noteLength;
            float decay = 1f - inNote / noteLength;
            float lead = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * chord[pattern[note % 8]] * 2f * t)) * 0.035f * decay;
            float bass = (Mathf.PingPong(t * chord[0] * 0.5f * 2f, 1f) * 2f - 1f) * 0.09f; // üçgen dalga
            data[i] = lead + bass;
        }
        AudioClip clip = AudioClip.Create("Muzik", count, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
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
