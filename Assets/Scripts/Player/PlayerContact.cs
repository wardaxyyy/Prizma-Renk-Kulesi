using UnityEngine;

/// <summary>
/// Düşmana (Enemy etiketi) çarpınca can kaybı ve son kontrol noktasında yeniden doğma.
/// Ders örneğindeki PlayerContact'in devamı. Eklenen: kontrol noktası ve kısa süreli dokunulmazlık.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerContact : MonoBehaviour
{
    [SerializeField] float invulnerableDuration = 1.2f;
    public SpriteRenderer bodyRenderer;

    Rigidbody2D rb2D;
    Vector3 respawnPosition;
    float invulnerableUntil;

    void Awake()
    {
        rb2D = GetComponent<Rigidbody2D>();
        respawnPosition = transform.position;
    }

    void Update()
    {
        // Dokunulmazken yanıp sön
        bool invulnerable = Time.time < invulnerableUntil;
        bodyRenderer.enabled = !invulnerable || Mathf.Repeat(Time.time * 10f, 1f) > 0.5f;
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Enemy"))
            TakeHit("Testereye yakalandın!");
    }

    public void SetCheckpoint(Vector3 position)
    {
        respawnPosition = position;
    }

    void TakeHit(string reason)
    {
        GameManager gm = GameManager.Instance;
        if (Time.time < invulnerableUntil || gm == null || !gm.IsPlaying) return;

        invulnerableUntil = Time.time + invulnerableDuration;
        PaintBurst.Spawn(transform.position, FloatingText.Bad, 14, 5f);
        gm.LoseLife(reason);
        Respawn();
    }

    void Respawn()
    {
        rb2D.linearVelocity = Vector2.zero;
        rb2D.position = respawnPosition;
        transform.position = respawnPosition;
    }
}
