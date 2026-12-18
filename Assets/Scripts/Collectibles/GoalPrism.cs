using UnityEngine;

/// <summary>Kulenin tepesindeki prizma. Dokunan oyuncu bölümü kazanır.</summary>
public class GoalPrism : Collectible
{
    [SerializeField] float bobHeight = 0.2f;
    [SerializeField] float bobSpeed = 2f;

    Vector3 basePosition;

    void Start()
    {
        basePosition = transform.position;
    }

    void Update()
    {
        transform.position = basePosition + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobHeight);
    }

    protected override void OnCollected(GameManager gm, Collider2D player)
    {
        gm.Win();
    }
}
