using UnityEngine;

public enum Difficulty { Kolay, Normal, Zor }

/// <summary>
/// Ana menüde seçilen zorluk. PlayerPrefs'te saklanır; GameManager (süre, can) ve TowerGenerator
/// (testere ve renk değiştiren platform olasılığı) oyun başında okur.
/// </summary>
public static class DifficultySettings
{
    public const string Key = "Zorluk";

    public struct Preset
    {
        public float timeMultiplier;   // başlangıç süresi çarpanı
        public int extraLives;         // başlangıç canına eklenen
        public float hazardMultiplier; // testere ve renk değiştiren platform olasılığı çarpanı
    }

    public static Difficulty Current
    {
        get => (Difficulty)Mathf.Clamp(PlayerPrefs.GetInt(Key, (int)Difficulty.Normal), 0, 2);
        set
        {
            PlayerPrefs.SetInt(Key, (int)value);
            PlayerPrefs.Save();
        }
    }

    public static Preset CurrentPreset => For(Current);

    public static Preset For(Difficulty difficulty)
    {
        switch (difficulty)
        {
            case Difficulty.Kolay: return new Preset { timeMultiplier = 1.3f, extraLives = 2, hazardMultiplier = 0.5f };
            case Difficulty.Zor:   return new Preset { timeMultiplier = 0.8f, extraLives = -1, hazardMultiplier = 1.5f };
            default:               return new Preset { timeMultiplier = 1f, extraLives = 0, hazardMultiplier = 1f };
        }
    }

    public static string ToTurkish(Difficulty difficulty) => difficulty.ToString(); // enum adları zaten Türkçe

    /// <summary>Kolay → Normal → Zor → Kolay.</summary>
    public static Difficulty Next(Difficulty difficulty) => (Difficulty)(((int)difficulty + 1) % 3);
}
