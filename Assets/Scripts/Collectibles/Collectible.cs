using UnityEngine;

/// <summary>
/// Oyuncunun içinden geçerek aldığı tüm nesnelerin ortak temel sınıfı (Hafta 3: abstract class).
/// Trigger kontrolü, "Player" etiketi kontrolü ve çift toplama koruması tek yerde yazılır.
/// Alt sınıflar yalnızca OnCollected içinde ne olacağını söyler.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public abstract class Collectible : MonoBehaviour
{
    bool collected;

    /// <summary>Kontrol noktası gibi sahnede kalması gerekenler false döndürür.</summary>
    protected virtual bool DestroyOnCollect => true;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (collected || !other.CompareTag("Player")) return;

        GameManager gm = GameManager.Instance;
        if (gm == null || !gm.IsPlaying) return;

        // Destroy kare sonunda çalışır; aynı karede ikinci tetiklenmeyi bu bayrak engeller
        collected = true;
        OnCollected(gm, other);
        if (DestroyOnCollect) Destroy(gameObject);
    }

    protected abstract void OnCollected(GameManager gm, Collider2D player);
}
