using UnityEngine;

/// <summary>
/// Kontrol noktası bayrağı. Oyuncu geçince yeniden doğma noktası burası olur ve bayrak yeşile döner.
/// Sahnede kalır (DestroyOnCollect = false).
/// </summary>
public class Checkpoint : Collectible
{
    [SerializeField] int score = 5;
    [SerializeField] Color inactiveColor = new Color(0.6f, 0.6f, 0.65f);
    [SerializeField] Color activeColor = new Color(0.36f, 0.86f, 0.48f);
    public SpriteRenderer flagRenderer;

    protected override bool DestroyOnCollect => false;

    void Start()
    {
        flagRenderer.color = inactiveColor;
    }

    protected override void OnCollected(GameManager gm, Collider2D player)
    {
        PlayerContact contact = player.GetComponentInParent<PlayerContact>();
        if (contact != null) contact.SetCheckpoint(transform.position);
        flagRenderer.color = activeColor;
        gm.AddScore(score);
        Sfx.Play(SfxType.Pickup);
        FloatingText.Spawn(transform.position, "Kontrol noktası", activeColor);
    }
}
