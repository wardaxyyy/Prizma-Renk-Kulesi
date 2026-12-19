using UnityEngine;

/// <summary>
/// Boya sıçraması: küçük kare parçacıklar saçılır, yerçekimiyle düşer ve solarak kaybolur.
/// Projede ParticleSystem modülü yok; birkaç SpriteRenderer bu iş için yeterli.
/// Kullanım: PaintBurst.Spawn(konum, renk);
/// </summary>
public class PaintBurst : MonoBehaviour
{
    static Sprite pixel;

    /// <summary>2x2 oyun pikseli büyüklüğünde beyaz kare sprite (parçacık ve çizgiler için).</summary>
    public static Sprite Pixel
    {
        get
        {
            // 4x4 beyaz doku, 32 PPU ile 0.125 birim: oyunun 16 PPU piksel ızgarasında 2x2 piksel
            if (pixel == null)
                pixel = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 32f);
            return pixel;
        }
    }

    SpriteRenderer spriteRenderer;
    Color color;
    Vector2 velocity;
    float age;
    float life;

    public static void Spawn(Vector3 position, Color color, int count = 10, float speed = 4f)
    {
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("BoyaParcacik");
            go.transform.position = position;
            PaintBurst p = go.AddComponent<PaintBurst>();
            p.spriteRenderer = go.AddComponent<SpriteRenderer>();
            p.spriteRenderer.sprite = Pixel;
            p.spriteRenderer.color = color;
            p.spriteRenderer.sortingOrder = 20;
            p.color = color;
            p.velocity = Random.insideUnitCircle.normalized * (speed * Random.Range(0.4f, 1f)) + Vector2.up * (speed * 0.5f);
            p.life = Random.Range(0.35f, 0.6f);
        }
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= life)
        {
            Destroy(gameObject);
            return;
        }
        velocity += Physics2D.gravity * Time.deltaTime;
        transform.position += (Vector3)(velocity * Time.deltaTime);
        color.a = 1f - age / life;
        spriteRenderer.color = color;
    }
}
