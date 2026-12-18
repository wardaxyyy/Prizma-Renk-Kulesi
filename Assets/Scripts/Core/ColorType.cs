using UnityEngine;

/// <summary>
/// Oyundaki renk kimlikleri. İlk üçü oyuncunun seçebileceği renklerdir.
/// Notr: her renkteki oyuncu için katı olan (beyaz) platformlar.
/// </summary>
public enum ColorType
{
    Kirmizi = 0,
    Yesil = 1,
    Mavi = 2,
    Notr = 3
}

/// <summary>
/// ColorType ile ekranda görünen Color arasındaki tek dönüşüm noktası.
/// Ders örneğinde renk karşılaştırması doğrudan Color.red ile yapılıyordu;
/// burada mantık enum ile yürür, Color yalnızca görüntü içindir.
/// </summary>
public static class ColorPalette
{
    public const int PlayableColorCount = 3;

    public static Color ToColor(ColorType type)
    {
        switch (type)
        {
            case ColorType.Kirmizi: return new Color(0.95f, 0.32f, 0.38f);
            case ColorType.Yesil: return new Color(0.36f, 0.86f, 0.48f);
            case ColorType.Mavi: return new Color(0.35f, 0.60f, 1.00f);
            default: return new Color(0.93f, 0.93f, 0.96f);
        }
    }

    public static string ToTurkish(ColorType type)
    {
        switch (type)
        {
            case ColorType.Kirmizi: return "KIRMIZI";
            case ColorType.Yesil: return "YEŞİL";
            case ColorType.Mavi: return "MAVİ";
            default: return "NÖTR";
        }
    }

    public static ColorType RandomPlayable()
    {
        return (ColorType)Random.Range(0, PlayableColorCount);
    }
}
