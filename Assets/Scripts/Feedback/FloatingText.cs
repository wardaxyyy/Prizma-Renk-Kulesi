using TMPro;
using UnityEngine;

/// <summary>
/// Toplanan nesnenin üstünde yükselip solan puan yazısı (+6, -2, +8 sn).
/// Oyuncu rengin tutup tutmadığını HUD'a bakmadan anlar.
/// </summary>
public class FloatingText : MonoBehaviour
{
    public static readonly Color Good = new Color(0.45f, 0.95f, 0.55f);
    public static readonly Color Bad = new Color(1f, 0.45f, 0.45f);

    const float Life = 0.8f;
    const float RiseSpeed = 1.2f;

    TextMeshPro text;
    Color color;
    float age;

    public static void Spawn(Vector3 position, string message, Color color)
    {
        var go = new GameObject("PuanYazisi");
        go.transform.position = position + Vector3.up * 0.6f;
        FloatingText ft = go.AddComponent<FloatingText>();
        ft.text = go.AddComponent<TextMeshPro>();
        ft.text.text = message;
        ft.text.fontSize = 5f;
        ft.text.fontStyle = FontStyles.Bold;
        ft.text.alignment = TextAlignmentOptions.Center;
        ft.text.color = color;
        ft.text.sortingOrder = 30;
        ft.color = color;
    }

    /// <summary>Pozitif puanın önüne + koyar.</summary>
    public static string Signed(int value) => value > 0 ? "+" + value : value.ToString();

    void Update()
    {
        age += Time.deltaTime;
        if (age >= Life)
        {
            Destroy(gameObject);
            return;
        }
        transform.position += Vector3.up * (RiseSpeed * Time.deltaTime);
        color.a = 1f - age / Life;
        text.color = color;
    }
}
