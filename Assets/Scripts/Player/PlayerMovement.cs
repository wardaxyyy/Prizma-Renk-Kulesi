using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Yatay hareket, zıplama, zemin kontrolü, yön çevirme ve Animator parametreleri.
/// Ders örneğindeki (Hafta 10-12) PlayerMovement temel alındı. Eklenenler:
///  - Girdi Update'te okunur, fizik FixedUpdate'te uygulanır (tuş kaçırma olmaz).
///  - Zıplama tamponu (jump buffer) ve coyote time.
///  - Zemin kontrolü oyuncunun rengine göre filtrelenir: geçilebilir platform zemin sayılmaz.
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(Animator), typeof(PlayerColor))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Yatay hareket")]
    public float moveSpeed = 6f;

    [Header("Zıplama")]
    public float jumpForce = 12f;
    [Tooltip("İki zıplama arasındaki en kısa süre (sn)")]
    public float jumpFreq = 0.2f;
    [SerializeField] float jumpBufferTime = 0.12f;
    [SerializeField] float coyoteTime = 0.1f;

    [Header("Zemin kontrolü")]
    public Transform foot;
    public float groundRadius = 0.15f;
    public LayerMask groundMask;

    public bool IsGrounded { get; private set; }

    Rigidbody2D playerRB2D;
    Animator playerAnimator;
    PlayerColor playerColor;

    float moveX;
    bool isFacingRight = true;
    float nextJumpTime;
    float lastJumpPressTime = float.NegativeInfinity;
    float lastGroundedTime = float.NegativeInfinity;
    ContactFilter2D groundFilter;
    readonly List<Collider2D> groundHits = new List<Collider2D>();

    void Awake()
    {
        playerRB2D = GetComponent<Rigidbody2D>();
        playerAnimator = GetComponent<Animator>();
        playerColor = GetComponent<PlayerColor>();
        groundFilter.useTriggers = false;
    }

    void Update()
    {
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying)
        {
            moveX = 0f;
            return;
        }

        // GetAxisRaw: -1, 0, 1 döner; GetAxis'teki yumuşatma olmadığı için kontrol daha keskin
        moveX = Input.GetAxisRaw("Horizontal");

        if (Input.GetButtonDown("Jump") || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
            lastJumpPressTime = Time.time;

        playerAnimator.SetFloat("playerSpeed", Mathf.Abs(moveX));

        if (moveX < 0 && isFacingRight) FlipFace();
        else if (moveX > 0 && !isFacingRight) FlipFace();
    }

    void FixedUpdate()
    {
        CheckGround();

        bool jumpBuffered = Time.time - lastJumpPressTime <= jumpBufferTime;
        bool canUseCoyote = Time.time - lastGroundedTime <= coyoteTime;

        if (jumpBuffered && canUseCoyote && Time.timeSinceLevelLoad > nextJumpTime)
        {
            // Dikey hızı sıfırla: her zıplama aynı yüksekliğe çıksın
            playerRB2D.linearVelocity = new Vector2(playerRB2D.linearVelocity.x, 0f);
            // Impulse: kuvveti tek seferde uygular (Force modu ise kuvveti zamana yayar)
            playerRB2D.AddForce(Vector2.up * jumpForce, ForceMode2D.Impulse);
            Sfx.Play(SfxType.Jump);
            nextJumpTime = Time.timeSinceLevelLoad + jumpFreq;
            lastJumpPressTime = float.NegativeInfinity;
            lastGroundedTime = float.NegativeInfinity;
        }

        playerRB2D.linearVelocity = new Vector2(moveX * moveSpeed, playerRB2D.linearVelocity.y);
    }

    void CheckGround()
    {
        IsGrounded = false;

        // Yukarı çıkarken tek yönlü platformun içinden geçiyorsak zemin sayma
        if (playerRB2D.linearVelocity.y <= 0.1f)
        {
            // Dersteki OverlapCircle tek collider döndürür. Burada ayağın altındaki tüm
            // collider'lar alınıp renge göre süzülür. Liste tekrar kullanılır, her karede bellek ayrılmaz.
            groundFilter.SetLayerMask(groundMask);
            Physics2D.OverlapCircle(foot.position, groundRadius, groundFilter, groundHits);
            foreach (Collider2D hit in groundHits)
            {
                if (hit.TryGetComponent(out ColorPlatform platform) && !platform.IsSolidFor(playerColor.Current))
                    continue;
                IsGrounded = true;
                break;
            }
        }

        if (IsGrounded) lastGroundedTime = Time.time;
        playerAnimator.SetBool("isGrounded", IsGrounded);
    }

    void FlipFace()
    {
        isFacingRight = !isFacingRight;
        Vector3 tempScale = transform.localScale;
        tempScale.x *= -1;
        transform.localScale = tempScale;
    }

    void OnDrawGizmosSelected()
    {
        if (foot == null) return;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(foot.position, groundRadius);
    }
}
