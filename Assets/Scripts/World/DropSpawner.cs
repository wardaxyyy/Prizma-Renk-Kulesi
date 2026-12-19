using UnityEngine;

/// <summary>
/// Kameranın üstünde rastgele şekil ve renkte boya damlası üretir.
/// Ders örneğindeki Spawner ile aynı sayaç mantığı: time -= Time.deltaTime, sıfırlanınca Instantiate.
/// Fark: konum sabit aralık yerine kameraya göre hesaplanır. Oyuncu yükseldikçe damlalar
/// daha sık ve daha hızlı düşer.
/// </summary>
public class DropSpawner : MonoBehaviour
{
    public PaintDrop[] objects;

    [Tooltip("Başlangıçtaki iki damla arası süre aralığı (sn)")]
    [SerializeField] Vector2 spawnInterval = new Vector2(1.3f, 2.4f);
    [Tooltip("Kule tepesinde aralık bu oranla çarpılır")]
    [SerializeField, Range(0.2f, 1f)] float intervalAtTop = 0.55f;
    [SerializeField] Vector2 fallSpeed = new Vector2(2.2f, 4.5f);
    [SerializeField] float edgePadding = 0.6f;
    [Tooltip("Her renge uyan gökkuşağı damlası olasılığı")]
    [SerializeField, Range(0f, 1f)] float rainbowChance = 0.06f;

    public float time = 2f;

    Camera cam;

    void Awake()
    {
        cam = Camera.main;
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || !gm.IsPlaying) return;

        time -= Time.deltaTime;
        if (time > 0f) return;

        float progress = gm.Progress;
        float halfWidth = cam.orthographicSize * cam.aspect - edgePadding;
        Vector3 position = new Vector3(
            Random.Range(-halfWidth, halfWidth),
            cam.transform.position.y + cam.orthographicSize + 1f,
            0f);

        PaintDrop drop = Instantiate(objects[Random.Range(0, objects.Length)], position, Quaternion.identity);
        drop.SetColor(ColorPalette.RandomPlayable());
        if (Random.value < rainbowChance) drop.SetRainbow();
        drop.SetFallSpeed(Mathf.Lerp(fallSpeed.x, fallSpeed.y, progress));

        time = Random.Range(spawnInterval.x, spawnInterval.y) * Mathf.Lerp(1f, intervalAtTop, progress);
    }
}
