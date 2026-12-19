using UnityEngine;

/// <summary>
/// Kamera oyuncuyu yalnızca dikeyde yumuşak takip eder.
/// LateUpdate kullanılır: oyuncu o karede hareketini bitirdikten sonra kamera konumlanır, titreme olmaz.
/// </summary>
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    [SerializeField] float smoothTime = 0.25f;
    [SerializeField] float verticalOffset = 2f;
    [SerializeField] float minY = 3f;

    float velocityY;

    static CameraFollow instance;
    float baseX;
    float shakeEnd;
    float shakeDuration = 1f;
    float shakeMagnitude;

    void Awake()
    {
        instance = this;
        baseX = transform.position.x;
    }

    /// <summary>Kamerayı kısa süre yatayda titretir (hasar alınca).</summary>
    public static void Shake(float duration = 0.25f, float magnitude = 0.2f)
    {
        if (instance == null) return;
        // Gerçek zaman: oyun bitip timeScale 0 olsa da sarsıntı söner
        instance.shakeEnd = Time.unscaledTime + duration;
        instance.shakeDuration = duration;
        instance.shakeMagnitude = magnitude;
    }

    void LateUpdate()
    {
        if (target == null) return;

        float targetY = Mathf.Max(minY, target.position.y + verticalOffset);
        Vector3 position = transform.position;
        position.y = Mathf.SmoothDamp(position.y, targetY, ref velocityY, smoothTime);
        float shake = Mathf.Max(0f, shakeEnd - Time.unscaledTime) / shakeDuration;
        position.x = baseX + Random.Range(-1f, 1f) * shakeMagnitude * shake;
        transform.position = position;
    }
}
