using UnityEngine;

/// <summary>
/// Ekranın bir kenarından çıkan oyuncu karşı kenardan girer.
/// Ders örneğindeki PlayerMirror ile aynı fikir. Fark: sınır sabit 2.81 değil,
/// kameranın genişliğinden hesaplanır; her en-boy oranında çalışır.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerWrap : MonoBehaviour
{
    [SerializeField] float edgeOffset = 0.05f;

    Rigidbody2D rb2D;
    Camera cam;

    void Awake()
    {
        rb2D = GetComponent<Rigidbody2D>();
        cam = Camera.main;
    }

    void FixedUpdate()
    {
        float halfWidth = cam.orthographicSize * cam.aspect;
        float x = rb2D.position.x;

        if (x > halfWidth)
            rb2D.position = new Vector2(-halfWidth + edgeOffset, rb2D.position.y);
        else if (x < -halfWidth)
            rb2D.position = new Vector2(halfWidth - edgeOffset, rb2D.position.y);
    }
}
