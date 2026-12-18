using UnityEngine;

/// <summary>
/// Renkli platform. Oyuncu yalnızca kendi rengindeki ya da nötr platformlara basabilir.
/// Diğer renklerde Physics2D.IgnoreCollision ile çarpışma kapatılır ve platform yarı saydam görünür.
/// Boya topu çarparsa (IPaintable) platformun rengi değişir.
/// </summary>
[RequireComponent(typeof(SpriteRenderer), typeof(Collider2D))]
public class ColorPlatform : MonoBehaviour, IPaintable
{
    [SerializeField] ColorType platformColor = ColorType.Notr;
    [SerializeField, Range(0f, 1f)] float ghostAlpha = 0.25f;
    [Tooltip("Kontrol noktası platformları boyanamaz; oyuncu orada her zaman güvende olmalı")]
    public bool paintable = true;

    SpriteRenderer spriteRenderer;
    Collider2D platformCollider;

    public ColorType PlatformColor => platformColor;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        platformCollider = GetComponent<Collider2D>();
    }

    // Event aboneliği OnEnable/OnDisable çiftinde: yok edilen platform event'te asılı kalmaz.
    void OnEnable()
    {
        PlayerColor.ColorChanged += Refresh;
        RefreshForCurrentPlayer();
    }

    void OnDisable()
    {
        PlayerColor.ColorChanged -= Refresh;
    }

    public bool IsSolidFor(ColorType playerColor)
    {
        return platformColor == ColorType.Notr || platformColor == playerColor;
    }

    public void SetColor(ColorType color)
    {
        platformColor = color;
        RefreshForCurrentPlayer();
    }

    public void Paint(ColorType color)
    {
        if (paintable) SetColor(color);
    }

    void RefreshForCurrentPlayer()
    {
        if (PlayerColor.Instance != null) Refresh(PlayerColor.Instance.Current);
        else ApplyVisual(true);
    }

    void Refresh(ColorType playerColor)
    {
        bool solid = IsSolidFor(playerColor);
        Physics2D.IgnoreCollision(PlayerColor.Instance.bodyCollider, platformCollider, !solid);
        ApplyVisual(solid);
    }

    void ApplyVisual(bool solid)
    {
        Color color = ColorPalette.ToColor(platformColor);
        color.a = solid ? 1f : ghostAlpha;
        spriteRenderer.color = color;
    }
}
