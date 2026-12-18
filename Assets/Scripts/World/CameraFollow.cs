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

    void LateUpdate()
    {
        if (target == null) return;

        float targetY = Mathf.Max(minY, target.position.y + verticalOffset);
        Vector3 position = transform.position;
        position.y = Mathf.SmoothDamp(position.y, targetY, ref velocityY, smoothTime);
        transform.position = position;
    }
}
