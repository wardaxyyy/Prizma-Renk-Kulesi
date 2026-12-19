using UnityEngine;

/// <summary>
/// Sol tık ile fare yönüne, oyuncunun o anki renginde boya topu fırlatır.
/// Ders örneğindeki PlayerThrow (Instantiate + barrel) temel alındı. Eklenenler:
/// yön fareden hesaplanır, mermi sınırlıdır (GameManager.Ammo) ve atışlar arasında bekleme var.
/// </summary>
[RequireComponent(typeof(PlayerColor))]
public class PlayerThrow : MonoBehaviour
{
    public PaintOrb throwableObject;
    public Transform barrel;
    [SerializeField] float throwForce = 11f;
    [SerializeField] float throwCooldown = 0.3f;

    PlayerColor playerColor;
    Camera cam;
    float nextThrowTime;

    void Awake()
    {
        playerColor = GetComponent<PlayerColor>();
        cam = Camera.main;
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || !gm.IsPlaying) return;

        if (Input.GetMouseButtonDown(0) && Time.time >= nextThrowTime)
            ThrowObject(gm);
    }

    void ThrowObject(GameManager gm)
    {
        if (!gm.TryUseAmmo()) return;
        nextThrowTime = Time.time + throwCooldown;

        // Ekran koordinatını dünya koordinatına çevir, namludan fareye yön vektörü
        Vector2 mouseWorld = cam.ScreenToWorldPoint(Input.mousePosition);
        Vector2 direction = (mouseWorld - (Vector2)barrel.position).normalized;
        if (direction == Vector2.zero) direction = Vector2.up;

        PaintOrb orb = Instantiate(throwableObject, barrel.position, Quaternion.identity);
        orb.Launch(playerColor.Current, direction * throwForce);
        Sfx.Play(SfxType.Throw);
    }
}
