using UnityEngine;

/// <summary>
/// Arka plandaki yıldızlar. Kameradan daha yavaş hareket eder (parallax), derinlik hissi verir.
/// DefaultExecutionOrder(100): CameraFollow'un LateUpdate'inden sonra çalışır; kamera o karedeki
/// son konumuna geçmiş olur ve yıldızlar titremez.
/// </summary>
[DefaultExecutionOrder(100)]
public class Starfield : MonoBehaviour
{
    public Sprite starSprite;
    [SerializeField] int starCount = 220;
    [SerializeField] Vector2 areaX = new Vector2(-20f, 20f);
    [SerializeField] Vector2 areaY = new Vector2(-10f, 80f);
    [SerializeField, Range(0f, 1f)] float parallax = 0.6f;

    Transform cam;

    void Start()
    {
        cam = Camera.main.transform;
        for (int i = 0; i < starCount; i++)
        {
            GameObject star = new GameObject("Yildiz");
            star.transform.SetParent(transform, false);
            star.transform.localPosition = new Vector3(Random.Range(areaX.x, areaX.y), Random.Range(areaY.x, areaY.y), 0f);
            star.transform.localScale = Vector3.one * Random.Range(0.5f, 1.3f);

            SpriteRenderer sr = star.AddComponent<SpriteRenderer>();
            sr.sprite = starSprite;
            sr.sortingOrder = -20;
            sr.color = new Color(1f, 1f, 1f, Random.Range(0.15f, 0.8f));
        }
    }

    void LateUpdate()
    {
        transform.position = new Vector3(0f, cam.position.y * parallax, 0f);
    }
}
