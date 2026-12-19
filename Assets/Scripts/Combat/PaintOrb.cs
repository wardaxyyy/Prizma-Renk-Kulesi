using UnityEngine;

/// <summary>
/// Oyuncunun fırlattığı boya topu. Yerçekimiyle eğri çizerek uçar.
/// Çarptığı nesne IPaintable ise ona kendi rengini verir:
/// platform o renge boyanır, testere yok olur.
/// Collider trigger'dır: tek yönlü platformların altından gelirken de platformu algılar.
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(SpriteRenderer))]
public class PaintOrb : MonoBehaviour
{
    [SerializeField] float lifeTime = 3f;

    public ColorType PaintColor { get; private set; }

    Rigidbody2D rb2D;
    SpriteRenderer spriteRenderer;
    bool splashed;

    void Awake()
    {
        rb2D = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void Start()
    {
        Destroy(gameObject, lifeTime);
    }

    public void Launch(ColorType color, Vector2 impulse)
    {
        PaintColor = color;
        spriteRenderer.color = ColorPalette.ToColor(color);
        rb2D.AddForce(impulse, ForceMode2D.Impulse);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (splashed || other.CompareTag("Player")) return;

        if (other.TryGetComponent(out IPaintable paintable))
        {
            paintable.Paint(PaintColor);
            Splash();
        }
        else if (!other.isTrigger)
        {
            Splash(); // zemine vb. çarptı
        }
    }

    void Splash()
    {
        splashed = true;
        PaintBurst.Spawn(transform.position, ColorPalette.ToColor(PaintColor), 8, 3f);
        Sfx.Play(SfxType.Splash);
        Destroy(gameObject);
    }
}
