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
    [Tooltip("0 = sabit renk. Büyükse platform bu aralıkla (sn) sıradaki renge geçer")]
    [SerializeField] float cycleInterval = 0f;

    const float CycleWarningTime = 0.6f; // renk değişmeden önce yanıp sönme süresi

    SpriteRenderer spriteRenderer;
    Collider2D platformCollider;
    float cycleTimer;
    bool solidForPlayer = true;

    public ColorType PlatformColor => platformColor;
    public bool IsCycling => cycleInterval > 0f;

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

    /// <summary>Platformu zamanla renk değiştiren platforma çevirir; 0 verilirse sabitlenir.</summary>
    public void SetCycling(float interval)
    {
        cycleInterval = interval;
        cycleTimer = interval;
    }

    void Update()
    {
        if (!IsCycling || GameManager.Instance == null || !GameManager.Instance.IsPlaying) return;

        cycleTimer -= Time.deltaTime;
        if (cycleTimer <= 0f)
        {
            cycleTimer = cycleInterval;
            SetColor((ColorType)(((int)platformColor + 1) % ColorPalette.PlayableColorCount));
        }
        ApplyVisual(solidForPlayer); // nabız ve uyarı yanıp sönmesi her kare güncellenir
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
        if (!paintable) return;
        SetColor(color);
        cycleTimer = cycleInterval; // boyanan platform yeni renginde tam bir tur kalır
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
        solidForPlayer = solid;
        Color color = ColorPalette.ToColor(platformColor);
        if (IsCycling)
        {
            // Hafif parlama nabzı: bu platformun renk değiştireceğini belli eder
            color = Color.Lerp(color, Color.white, 0.15f + 0.15f * Mathf.Sin(Time.time * 4f));
            bool warning = cycleTimer < CycleWarningTime && Mathf.Repeat(Time.time * 8f, 1f) < 0.5f;
            color.a = (solid ? 1f : ghostAlpha) * (warning ? 0.35f : 1f);
        }
        else
        {
            color.a = solid ? 1f : ghostAlpha;
        }
        spriteRenderer.color = color;
    }
}
