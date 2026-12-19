using UnityEngine;

/// <summary>
/// Platform üzerinde gidip gelen dönen testere ("Enemy" etiketli).
/// Kinematic Rigidbody2D, FixedUpdate içinde MovePosition ile sürülür. Böylece dinamik oyuncuyla
/// çarpışma olayları (OnCollisionEnter2D) üretir ama fizik onu itemez.
/// Boya topu değerse yok olur ve puan verir (IPaintable).
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class SawEnemy : MonoBehaviour, IPaintable
{
    [SerializeField] float patrolRange = 1f;
    [SerializeField] float patrolSpeed = 1.5f;
    [SerializeField] float spinSpeed = 360f;
    [SerializeField] int destroyScore = 5;
    [Tooltip("Dönen görsel (alt nesne). Gövde dönmez, yalnızca görüntü döner.")]
    public Transform visual;

    Rigidbody2D rb2D;
    Vector2 startPosition;
    float phase;

    void Awake()
    {
        rb2D = GetComponent<Rigidbody2D>();
    }

    void Start()
    {
        startPosition = rb2D.position;
        phase = Random.value * 10f;
    }

    public void SetPatrol(float range, float speed)
    {
        patrolRange = range;
        patrolSpeed = speed;
    }

    void Update()
    {
        visual.Rotate(0f, 0f, -spinSpeed * Time.deltaTime);
    }

    void FixedUpdate()
    {
        // PingPong 0..2*range arasında gidip gelir; -range kaydırarak merkeze alıyoruz
        float offset = Mathf.PingPong((Time.time + phase) * patrolSpeed, patrolRange * 2f) - patrolRange;
        rb2D.MovePosition(startPosition + Vector2.right * offset);
    }

    public void Paint(ColorType color)
    {
        if (GameManager.Instance != null) GameManager.Instance.AddScore(destroyScore);
        PaintBurst.Spawn(transform.position, ColorPalette.ToColor(color), 16, 5f);
        FloatingText.Spawn(transform.position, FloatingText.Signed(destroyScore), FloatingText.Good);
        Destroy(gameObject);
    }
}
