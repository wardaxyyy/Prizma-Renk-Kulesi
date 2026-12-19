using UnityEngine;

/// <summary>
/// Sarı zıplama pedi. Üstüne düşen oyuncuyu sabit hızla yukarı fırlatır.
/// Hız doğrudan atanır; böylece sıçrama yüksekliği düşüş hızına bağlı kalmaz.
/// Bu yüzden fizik materyalinin bounciness değeri burada kullanılmaz.
/// </summary>
public class BouncePad : MonoBehaviour
{
    [SerializeField] float bounceSpeed = 17f;

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (!collision.gameObject.CompareTag("Player")) return;

        Rigidbody2D body = collision.rigidbody;
        if (body == null || body.position.y < transform.position.y) return; // yalnızca üstten gelince

        body.linearVelocity = new Vector2(body.linearVelocity.x, bounceSpeed);
        Sfx.Play(SfxType.Bounce);
    }
}
