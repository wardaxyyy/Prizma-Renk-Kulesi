using UnityEngine;

/// <summary>Toplanınca süre kazandıran kristal. Dikkat çekmek için yukarı aşağı süzülür.</summary>
public class TimeCrystal : Collectible
{
    [SerializeField] float bonusSeconds = 8f;
    [SerializeField] float bobHeight = 0.15f;
    [SerializeField] float bobSpeed = 3f;

    Vector3 basePosition;
    float phase;

    void Start()
    {
        basePosition = transform.position;
        phase = Random.value * Mathf.PI * 2f;
    }

    void Update()
    {
        transform.position = basePosition + Vector3.up * (Mathf.Sin(Time.time * bobSpeed + phase) * bobHeight);
    }

    protected override void OnCollected(GameManager gm, Collider2D player)
    {
        gm.AddTime(bonusSeconds);
    }
}
