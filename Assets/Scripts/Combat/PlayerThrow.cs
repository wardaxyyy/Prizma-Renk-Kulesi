using UnityEngine;

/// <summary>
/// Sol tık ile fare yönüne, oyuncunun o anki renginde boya topu fırlatır.
/// Ders örneğindeki PlayerThrow (Instantiate + barrel) temel alındı. Eklenenler:
/// yön fareden hesaplanır, mermi sınırlıdır (GameManager.Ammo) ve atışlar arasında bekleme var.
/// </summary>
[RequireComponent(typeof(PlayerColor))]
public class PlayerThrow : MonoBehaviour
{
    public PaintOrb throwableObject;
    public Transform barrel;
    [SerializeField] float throwForce = 11f;
    [SerializeField] float throwCooldown = 0.3f;

    [Header("Nişan önizlemesi")]
    [SerializeField] int previewDots = 10;
    [Tooltip("Noktalar arası süre (sn): nokta i, topun i × bu süre sonraki konumudur")]
    [SerializeField] float previewStep = 0.06f;

    PlayerColor playerColor;
    Camera cam;
    float nextThrowTime;
    public float ThrowForce => throwForce;
    Rigidbody2D orbBody;
    SpriteRenderer[] dots;
    ContactFilter2D solidFilter;
    readonly RaycastHit2D[] hits = new RaycastHit2D[4];

    void Awake()
    {
        playerColor = GetComponent<PlayerColor>();
        cam = Camera.main;
    }

    void Start()
    {
        orbBody = throwableObject.GetComponent<Rigidbody2D>();
        solidFilter.useTriggers = false; // top trigger'lardan (damla, kristal) geçer, katı collider'da patlar
        var root = new GameObject("NisanOnizleme").transform;
        dots = new SpriteRenderer[previewDots];
        for (int i = 0; i < dots.Length; i++)
        {
            dots[i] = new GameObject("Nokta").AddComponent<SpriteRenderer>();
            dots[i].transform.SetParent(root, false);
            dots[i].sprite = PaintBurst.Pixel;
            dots[i].sortingOrder = 15;
        }
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        UpdatePreview(gm != null && gm.IsPlaying && gm.Ammo > 0);
        if (gm == null || !gm.IsPlaying) return;

        if (Input.GetMouseButtonDown(0) && Time.time >= nextThrowTime)
            ThrowObject(gm);
    }

    void ThrowObject(GameManager gm)
    {
        if (!gm.TryUseAmmo()) return;
        nextThrowTime = Time.time + throwCooldown;

        PaintOrb orb = Instantiate(throwableObject, barrel.position, Quaternion.identity);
        orb.Launch(playerColor.Current, AimDirection() * throwForce);
        Sfx.Play(SfxType.Throw);
    }

    /// <summary>Ekran koordinatını dünya koordinatına çevirip namludan fareye birim yön vektörü verir.</summary>
    Vector2 AimDirection()
    {
        Vector2 mouseWorld = cam.ScreenToWorldPoint(Input.mousePosition);
        Vector2 direction = (mouseWorld - (Vector2)barrel.position).normalized;
        return direction == Vector2.zero ? Vector2.up : direction;
    }

    /// <summary>
    /// Eğik atış: p(t) = p0 + v0·t + ½·g·t². Impulse kuvveti hızı tek seferde (kuvvet / kütle) kadar değiştirir,
    /// topun yerçekimi Physics2D.gravity × gravityScale'dir. Çarpışmalar hesaba katılmaz.
    /// </summary>
    public Vector2 PredictPosition(Vector2 origin, Vector2 direction, float t)
    {
        Vector2 v0 = direction * (throwForce / orbBody.mass);
        Vector2 g = Physics2D.gravity * orbBody.gravityScale;
        return origin + v0 * t + 0.5f * g * t * t;
    }

    void UpdatePreview(bool visible)
    {
        if (dots == null) return;
        Vector2 direction = visible ? AimDirection() : Vector2.zero;
        Color color = ColorPalette.ToColor(playerColor.Current);
        Vector2 previous = barrel.position;
        bool blocked = false;
        for (int i = 0; i < dots.Length; i++)
        {
            Vector2 point = PredictPosition(barrel.position, direction, (i + 1) * previewStep);
            blocked = blocked || (visible && HitsSolid(previous, point));
            previous = point;
            dots[i].enabled = visible && !blocked; // top ilk çarpacağı yerde patlar: yol orada biter
            if (!dots[i].enabled) continue;
            dots[i].transform.position = point;
            color.a = 0.8f * (1f - (float)i / dots.Length); // uzaklaştıkça solar
            dots[i].color = color;
        }
    }

    /// <summary>İki nokta arasında oyuncu dışında katı bir collider var mı?</summary>
    bool HitsSolid(Vector2 from, Vector2 to)
    {
        int count = Physics2D.Linecast(from, to, solidFilter, hits);
        for (int i = 0; i < count; i++)
            if (!hits[i].collider.CompareTag("Player")) return true;
        return false;
    }
}
