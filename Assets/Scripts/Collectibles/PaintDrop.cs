using UnityEngine;

/// <summary>Damla şekli. Sayısal değeri puan çarpanıdır (ders örneğindeki ShapeType ile aynı fikir).</summary>
public enum ShapeType { Daire = 1, Kare = 2, Ucgen = 3 }

/// <summary>
/// Gökten düşen boya damlası.
/// Puan = şekil çarpanı x (oyuncunun o anki rengi damlanın rengiyle aynıysa +2, değilse -1).
/// Ders örneğinde puan nesne doğarken (Start) sabitlenirdi. Burada yakalandığı anda
/// oyuncunun rengine göre hesaplanır. Rengi tutan damla ayrıca 1 boya mermisi verir.
/// </summary>
[RequireComponent(typeof(SpriteRenderer), typeof(Rigidbody2D))]
public class PaintDrop : Collectible
{
    public ShapeType shapeType = ShapeType.Daire;
    [SerializeField] int matchMultiplier = 2;
    [SerializeField] int mismatchMultiplier = -1;

    public ColorType DropColor { get; private set; }

    SpriteRenderer spriteRenderer;
    Rigidbody2D rb2D;
    Camera cam;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        rb2D = GetComponent<Rigidbody2D>();
        cam = Camera.main;
    }

    public void SetColor(ColorType color)
    {
        DropColor = color;
        spriteRenderer.color = ColorPalette.ToColor(color);
    }

    /// <summary>Kinematic gövde: yerçekimi yerine sabit hızla düşer, hızı spawner belirler.</summary>
    public void SetFallSpeed(float speed)
    {
        rb2D.linearVelocity = Vector2.down * speed;
    }

    void Update()
    {
        // Kameranın altına düşen damlayı temizle
        if (transform.position.y < cam.transform.position.y - cam.orthographicSize - 2f)
            Destroy(gameObject);
    }

    public int GetScoreFor(ColorType playerColor)
    {
        int multiplier = playerColor == DropColor ? matchMultiplier : mismatchMultiplier;
        return (int)shapeType * multiplier;
    }

    protected override void OnCollected(GameManager gm, Collider2D player)
    {
        bool match = PlayerColor.Instance.Current == DropColor;
        int score = GetScoreFor(PlayerColor.Instance.Current);
        gm.AddScore(score);
        if (match) gm.AddAmmo(1);

        Sfx.Play(match ? SfxType.Good : SfxType.Bad);
        PaintBurst.Spawn(transform.position, ColorPalette.ToColor(DropColor));
        FloatingText.Spawn(transform.position, FloatingText.Signed(score), match ? FloatingText.Good : FloatingText.Bad);
    }
}
